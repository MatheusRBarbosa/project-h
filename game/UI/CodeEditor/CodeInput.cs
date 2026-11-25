using System;
using System.Collections.Generic;
using Godot;
using ProjectH.Scripting.Editor;
using GodotArray = Godot.Collections.Array<Godot.Collections.Dictionary>;

namespace ProjectH.UI;

/// <summary>
/// The code area (%CodeInput) with code assistance (spec 009): Godot's own completion list, filled from
/// <see cref="CodeAssist.Suggest"/>, and a tooltip from <see cref="CodeAssist.Describe"/>. What can be typed and
/// what it means come from Scripting; this node only turns them into list entries, narrows the list as letters are
/// typed (E3), writes the chosen entry (E4) and opens the list by itself (E2).
/// </summary>
public partial class CodeInput : CodeEdit
{
    private static readonly StringName TooltipLook = "TooltipLabel";
    private static readonly StringName ListLook = "completion";
    private static readonly StringName FunctionIcon = "kind_function";
    private static readonly StringName VariableIcon = "kind_variable";
    private static readonly StringName ModuleIcon = "kind_module";
    private static readonly StringName KeywordIcon = "kind_keyword";

    /// <summary>The list's box as the theme gives it, before <see cref="FitListBorder"/> narrows its right margin.</summary>
    private StyleBox? _themeListStyle;

    /// <summary>A copy of <see cref="_themeListStyle"/> whose right margin <see cref="FitListBorder"/> narrows; made once.</summary>
    private StyleBox? _narrowListStyle;

    /// <summary>Spec 009: descriptions wrap at this many pixels of text width.</summary>
    private const float DescriptionWidth = 280;

    /// <summary>Display text and Godot kind of each entry of the open list -> its description, or null.</summary>
    private readonly Dictionary<(string Display, int Kind), string?> _descriptions = [];

    /// <summary>Where the word being completed starts: the caret's line and the column of its first letter, when the list was asked for.</summary>
    private (int Line, int Column) _word = (-1, -1);

    /// <summary>The project's files, with the open file's current text, and the open file's name. Set by the code editor.</summary>
    public Func<(IReadOnlyDictionary<string, string> Files, string FileName)>? Project { get; set; }

    /// <summary>The description of the highlighted entry of the open list (E5), or null when there is none or the list is closed.</summary>
    public string? HighlightedDescription
    {
        get
        {
            var index = GetCodeCompletionSelectedIndex();
            if (index < 0 || index >= GetCodeCompletionOptions().Count)
            {
                return null;
            }

            var option = GetCodeCompletionOption(index);
            return _descriptions.GetValueOrDefault((option["display_text"].AsString(), option["kind"].AsInt32()));
        }
    }

    public override void _Ready()
    {
        CodeCompletionEnabled = true;
        CodeCompletionRequested += FillList;
    }

    /// <summary>
    /// E2: the list opens by itself after a typed '.', after a typed letter or '_' that starts a word, and after a
    /// typed '(' where Scripting says the argument has fixed options (spec 021 A8). E6: any key hides the tooltip.
    /// </summary>
    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true })
        {
            HideTooltip();
        }

        if (@event is InputEventKey { Pressed: true, CtrlPressed: false, AltPressed: false, MetaPressed: false } key
            && key.Unicode is >= 32 and <= char.MaxValue)
        {
            var typed = (char)key.Unicode;
            if (typed is '.' or '_' || char.IsLetter(typed))
            {
                // After CodeEdit has put the character in the text.
                Callable.From(() => OpenAfterTyping(typed)).CallDeferred();
            }
            else if (typed == '(')
            {
                Callable.From(OpenWhereOptionsAre).CallDeferred();
            }
        }

        // Godot keeps the event; only this C# wrapper is let go, so no finalizer is left to run at quit (see _Notification).
        @event.Dispose();
    }

    /// <summary>
    /// Godot shows a control's tooltip in a PopupPanel it adds to that control, and has no call to hide it; a key
    /// press does not hide it either. It reappears once the mouse leaves the word and rests on one again.
    /// </summary>
    private void HideTooltip()
    {
        foreach (var child in GetChildren(includeInternal: true))
        {
            if (child is PopupPanel { Visible: true } tooltip)
            {
                tooltip.Hide();
            }
        }
    }

    private void OpenAfterTyping(char typed)
    {
        var line = GetLine(GetCaretLine());
        var column = CaretIndex(line);
        if (column == 0 || column > line.Length || line[column - 1] != typed)
        {
            return; // The character did not go into the text at the caret.
        }

        var startsWord = typed == '.' || column == 1 || !IsWordPart(line[column - 2]);
        if (startsWord && GetCodeCompletionSelectedIndex() < 0)
        {
            RequestCodeCompletion(true);
        }
    }

    /// <summary>Spec 021 A7: opens the list when CodeAssist.OpensListAt says the caret is where an argument's options go.</summary>
    private void OpenWhereOptionsAre()
    {
        if (Project is null || GetCodeCompletionSelectedIndex() >= 0)
        {
            return;
        }

        var caretLine = GetCaretLine();
        var (files, fileName) = Project();
        if (CodeAssist.OpensListAt(files, fileName, caretLine + 1, CaretIndex(GetLine(caretLine)) + 1))
        {
            RequestCodeCompletion(true);
        }
    }

    /// <summary>E1: the entries are exactly CodeAssist.Suggest at the caret, over every file of the project.</summary>
    private void FillList()
    {
        _descriptions.Clear();
        var caretLine = GetCaretLine();
        var caretColumn = CaretIndex(GetLine(caretLine));
        _word = (caretLine, WordStart(GetLine(caretLine), caretColumn));

        if (Project is not null)
        {
            var (files, fileName) = Project();
            var keywordColour = GetThemeColor("keyword_color");
            var textColour = GetThemeColor("font_color");

            // Godot counts lines and columns from 0; S1 positions from 1, and columns in UTF-16 units like a C# string.
            foreach (var suggestion in CodeAssist.Suggest(files, fileName, caretLine + 1, caretColumn + 1))
            {
                var kind = KindOf(suggestion.Kind);
                var callable = suggestion.Kind is SuggestionKind.Function or SuggestionKind.Method;
                var display = callable ? suggestion.Name + "()" : suggestion.Name;
                // The option keeps its own reference to the theme's icon; this wrapper is let go at once.
                using var icon = GetThemeIcon(IconOf(suggestion.Kind));
                AddCodeCompletionOption(
                    kind,
                    display,
                    suggestion.Name,
                    suggestion.Kind == SuggestionKind.Keyword ? keywordColour : textColour,
                    icon,
                    value: callable ? suggestion.Parameters.Count : -1);
                _descriptions[(display, (int)kind)] = suggestion.Description;
            }
        }

        UpdateCodeCompletionOptions(true);
    }

    /// <summary>
    /// E3: keeps the entries that hold the letters typed since the list opened, in that order, ignoring case.
    /// Entries starting with exactly what was typed come first, then those starting with it in another case, then
    /// the rest; otherwise the order of the suggestions. Moving off the word, or typing a character that cannot be
    /// part of a name, gives no entries, which closes the list.
    /// </summary>
    public override GodotArray _FilterCodeCompletionCandidates(GodotArray candidates)
    {
        var shown = new GodotArray();
        var caretLine = GetCaretLine();
        var line = GetLine(caretLine);
        var caretColumn = CaretIndex(line);
        if (caretLine != _word.Line || WordStart(line, caretColumn) != _word.Column)
        {
            return shown;
        }

        var typed = line[_word.Column..caretColumn];
        var exact = new List<Godot.Collections.Dictionary>();
        var otherCase = new List<Godot.Collections.Dictionary>();
        var inside = new List<Godot.Collections.Dictionary>();
        foreach (var candidate in candidates)
        {
            var name = candidate["insert_text"].AsString();
            if (name.StartsWith(typed, StringComparison.Ordinal))
            {
                exact.Add(candidate);
            }
            else if (name.StartsWith(typed, StringComparison.OrdinalIgnoreCase))
            {
                otherCase.Add(candidate);
            }
            else if (HoldsInOrder(name, typed))
            {
                inside.Add(candidate);
            }
        }

        foreach (var candidate in exact)
        {
            shown.Add(candidate);
        }

        foreach (var candidate in otherCase)
        {
            shown.Add(candidate);
        }

        foreach (var candidate in inside)
        {
            shown.Add(candidate);
        }

        return shown;
    }

    /// <summary>
    /// E4: the word being typed becomes the entry's name; a function or method gets "()" unless a '(' follows,
    /// with the caret between the brackets when it has parameters. Tab (replace) also takes the rest of the word.
    /// </summary>
    public override void _ConfirmCodeCompletion(bool replace)
    {
        var index = GetCodeCompletionSelectedIndex();
        if (index < 0)
        {
            CancelCodeCompletion();
            return;
        }

        var option = GetCodeCompletionOption(index);
        var name = option["insert_text"].AsString();
        var parameters = option["default_value"].AsInt32();
        var callable = option["kind"].AsInt32() == (int)CodeCompletionKind.Function;

        var caretLine = GetCaretLine();
        var line = GetLine(caretLine);
        var caretColumn = CaretIndex(line);
        var start = WordStart(line, caretColumn);
        var end = caretColumn;
        while (replace && end < line.Length && IsWordPart(line[end]))
        {
            end++;
        }

        BeginComplexOperation();
        var startColumn = ToColumn(line, start);
        RemoveText(caretLine, startColumn, caretLine, ToColumn(line, end));
        SetCaretLine(caretLine, false);
        SetCaretColumn(startColumn, false);
        var bracketFollows = end < line.Length && line[end] == '(';
        var written = callable && !bracketFollows ? name + "()" : name;
        InsertTextAtCaret(written);
        var caret = startColumn + name.Length;
        if (callable && !bracketFollows)
        {
            caret += parameters > 0 ? 1 : 2;
        }

        SetCaretColumn(caret, false);
        EndComplexOperation();
        CancelCodeCompletion();

        // Spec 021 A7: after a method that takes an enum, its options open between the brackets.
        if (callable)
        {
            Callable.From(OpenWhereOptionsAre).CallDeferred();
        }
    }

    /// <summary>E6: the description of the word under the mouse (CodeAssist.Describe), never over the gutter or while the list is open.</summary>
    public override string _GetTooltip(Vector2 atPosition)
    {
        if (Project is null || GetCodeCompletionSelectedIndex() >= 0 || atPosition.X < GetTotalGutterWidth())
        {
            return "";
        }

        var at = GetLineColumnAtPos((Vector2I)atPosition, false, false);
        if (at.X < 0 || at.Y < 0)
        {
            return "";
        }

        // Godot gives the nearest place between two characters; the character under the mouse is the one to its
        // left when the mouse is left of that place. GetRectAtLineColumn(line, c) is the box of the character
        // before column c, so the place at column c is where the box at c + 1 starts (or where the box at c ends,
        // at the end of the line).
        var line = at.Y;
        var text = GetLine(line);
        var place = at.X < ToColumn(text, text.Length)
            ? GetRectAtLineColumn(line, at.X + 1).Position.X
            : GetRectAtLineColumn(line, at.X).End.X;
        var column = atPosition.X < place ? at.X - 1 : at.X;
        var character = ToIndex(text, column);
        if (column < 0 || character >= text.Length)
        {
            return "";
        }

        var (files, fileName) = Project();
        return CodeAssist.Describe(files, fileName, line + 1, character + 1) ?? "";
    }

    /// <summary>
    /// The tooltip's text wraps at 280 px; a shorter text gives a narrower box (spec 009 look values). Godot asks
    /// for a custom tooltip even where there is no text: null then, so no empty box appears.
    /// </summary>
    public override GodotObject? _MakeCustomTooltip(string forText)
    {
        if (string.IsNullOrEmpty(forText))
        {
            return null;
        }

        var label = new Label { Text = forText, ThemeTypeVariation = TooltipLook };
        // The label is measured before Godot puts it in the tooltip, outside the tree, where it would resolve the
        // theme's default font size (14) instead of TooltipLabel's (13) and wrap differently from how it is drawn.
        // Its font comes from here, through this control, which is in the tree.
        label.AddThemeFontOverride("font", GetThemeFont("font", TooltipLook));
        label.AddThemeFontSizeOverride("font_size", GetThemeFontSize("font_size", TooltipLook));
        FitWrapped(label, DescriptionWidth);
        return label;
    }

    /// <summary>
    /// Makes an autowrapped label as wide as its text, up to <paramref name="maxWidth"/>, and lays its lines out at
    /// that width now, so its minimum height is right before any container sizes it.
    /// </summary>
    public static void FitWrapped(Label label, float maxWidth)
    {
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var font = label.GetThemeFont("font");
        var size = label.GetThemeFontSize("font_size");
        // Wrapped at maxWidth as the label wraps (word-smart), the box is as wide as the widest line: maxWidth is
        // where the text wraps, not how wide the label is.
        using var paragraph = new TextParagraph();
        paragraph.AddString(label.Text, font, size);
        paragraph.Width = maxWidth;
        paragraph.BreakFlags = TextServer.LineBreakFlag.Mandatory | TextServer.LineBreakFlag.WordBound | TextServer.LineBreakFlag.Adaptive;
        var widest = 0f;
        for (var line = 0; line < paragraph.GetLineCount(); line++)
        {
            widest = Mathf.Max(widest, paragraph.GetLineWidth(line));
        }

        var width = Mathf.Min(maxWidth, Mathf.Ceil(widest));
        label.CustomMinimumSize = new Vector2(width, 0);
        // A wrapping label measures its height at its current width: give it the new width first, then let it
        // take the height its lines need at that width.
        label.Size = new Vector2(width, 0);
        label.UpdateMinimumSize();
        label.Size = new Vector2(width, 0);
    }

    /// <summary>
    /// The theme's icon for a kind of entry (E1a): one per group, so entries of a group share one texture. The
    /// icons fill the slot Godot keeps at the left of every row.
    /// </summary>
    private static StringName IconOf(SuggestionKind kind) => kind switch
    {
        SuggestionKind.Function or SuggestionKind.Method => FunctionIcon,
        SuggestionKind.Variable or SuggestionKind.Attribute or SuggestionKind.EnumMember => VariableIcon,
        SuggestionKind.Module or SuggestionKind.Class or SuggestionKind.Enum => ModuleIcon,
        _ => KeywordIcon,
    };

    private static CodeCompletionKind KindOf(SuggestionKind kind) => kind switch
    {
        SuggestionKind.Function or SuggestionKind.Method => CodeCompletionKind.Function,
        SuggestionKind.Variable => CodeCompletionKind.Variable,
        SuggestionKind.Module or SuggestionKind.Class or SuggestionKind.Enum => CodeCompletionKind.Class,
        SuggestionKind.Attribute => CodeCompletionKind.Member,
        SuggestionKind.EnumMember => CodeCompletionKind.Enum,
        _ => CodeCompletionKind.PlainText,
    };

    /// <summary>
    /// The list's right border is fitted every frame from where the caret was last drawn: Godot only works the
    /// caret's position out while drawing, so it is not known yet when the list's entries change.
    /// </summary>
    public override void _Process(double delta)
    {
        if (GetCodeCompletionSelectedIndex() >= 0)
        {
            FitListBorder(ShownEntries());
        }
    }

    /// <summary>Where Godot draws the suggestion list with its box, in this control's coordinates, for the entries shown now.</summary>
    public Rect2 CompletionListRect()
    {
        var (position, inner, scroll) = ListPlace(ShownEntries());
        var style = GetThemeStylebox(ListLook);
        return new Rect2(position - style.GetOffset(), inner + style.GetMinimumSize() + new Vector2(scroll, 0));
    }

    private List<string> ShownEntries()
    {
        var entries = new List<string>();
        foreach (var option in GetCodeCompletionOptions())
        {
            entries.Add(option["display_text"].AsString());
        }

        return entries;
    }

    /// <summary>
    /// Where Godot puts the list's entries (top left, size without the box, scrollbar width), worked out as
    /// CodeEdit's drawing does: CodeEdit does not expose it. Below the caret's line, or above it when there is no
    /// room below; at the caret, or flush with this control's right side when it would not fit.
    /// </summary>
    private (Vector2 Position, Vector2 Inner, float Scroll) ListPlace(IReadOnlyCollection<string> entries)
    {
        var row = GetLineHeight();
        var font = GetThemeFont("font");
        var fontSize = GetThemeFontSize("font_size");
        var maxLines = GetThemeConstant("completion_lines");

        var longest = 0f;
        foreach (var entry in entries)
        {
            longest = Mathf.Max(longest, font.GetStringSize(entry, HorizontalAlignment.Left, -1, fontSize).X);
        }

        longest = Mathf.Min(longest, GetThemeConstant("completion_max_width") * fontSize);
        // Between the icon area (one row square) and the text Godot leaves a gap that is not in the theme; measured
        // on screen, it is the width of one space of the code font, in whole pixels.
        var iconGap = Mathf.Floor(font.GetStringSize(" ", HorizontalAlignment.Left, -1, fontSize).X);
        var inner = new Vector2(longest + iconGap + row + 2, Mathf.Min(entries.Count, maxLines) * row);
        float scroll = entries.Count > maxLines ? GetThemeConstant("completion_scroll_width") : 0;

        var caret = GetCaretDrawPos();
        var lineSpacing = GetThemeConstant("line_spacing");
        var total = GetThemeStylebox(ListLook).GetMinimumSize().Y + inner.Y;
        var fitsBelow = caret.Y + row + total <= Size.Y;
        var fitsAbove = caret.Y - row > total;
        var y = !fitsBelow && fitsAbove ? caret.Y - total - row + lineSpacing : caret.Y + lineSpacing / 2f;
        var x = caret.X + inner.X + scroll > Size.X ? Size.X - inner.X - scroll : caret.X;
        return (new Vector2(x, y), inner, scroll);
    }

    /// <summary>
    /// Keeps the list's right border inside this control (spec 009 look values). TextEdit clips its drawing to
    /// its own rectangle, and Godot puts the list flush with the right side when it does not fit at the caret: then
    /// the box's right margin would be cut off with its border. So the right margin of the theme's box shrinks to
    /// the room left, down to 0 when the list is flush right.
    /// </summary>
    private void FitListBorder(IReadOnlyCollection<string> entries)
    {
        _themeListStyle ??= GetThemeStylebox(ListLook);
        var (position, inner, scroll) = ListPlace(entries);
        var room = Size.X - (position.X + inner.X + scroll);
        var margin = Mathf.Clamp(Mathf.Floor(room), 0, _themeListStyle.GetMargin(Side.Right));
        if (margin >= _themeListStyle.GetMargin(Side.Right))
        {
            if (HasThemeStyleboxOverride(ListLook))
            {
                RemoveThemeStyleboxOverride(ListLook);
            }

            return;
        }

        _narrowListStyle ??= (StyleBox)_themeListStyle.Duplicate();
        if (_narrowListStyle.ContentMarginRight != margin)
        {
            _narrowListStyle.ContentMarginRight = margin;
        }

        if (!HasThemeStyleboxOverride(ListLook))
        {
            AddThemeStyleboxOverride(ListLook, _narrowListStyle);
        }
    }

    /// <summary>
    /// Lets go of the C# wrapper of the narrowed box while Godot is running. A wrapper of a RefCounted that only C#
    /// still holds is otherwise freed by the garbage collector's finalizer, which can run while Godot shuts down
    /// and crash the game on quit.
    /// </summary>
    public override void _Notification(int what)
    {
        if (what == NotificationPredelete)
        {
            _narrowListStyle?.Dispose();
            _narrowListStyle = null;
        }
    }

    /// <summary>Where the caret is in the C# text of its line: Godot counts one column per character, a C# string two units for a character outside the BMP (an emoji).</summary>
    private int CaretIndex(string line) => ToIndex(line, GetCaretColumn());

    /// <summary>A Godot column of a line -> the index in its C# string.</summary>
    private static int ToIndex(string line, int column)
    {
        var index = 0;
        for (var counted = 0; counted < column && index < line.Length; counted++)
        {
            index += char.IsSurrogatePair(line, index) ? 2 : 1;
        }

        return index;
    }

    /// <summary>An index in a line's C# string -> its Godot column.</summary>
    private static int ToColumn(string line, int index)
    {
        var column = 0;
        for (var at = 0; at < index && at < line.Length; at += char.IsSurrogatePair(line, at) ? 2 : 1)
        {
            column++;
        }

        return column;
    }

    private static bool IsWordPart(char c) => c == '_' || char.IsLetter(c) || char.IsAsciiDigit(c);

    private static int WordStart(string line, int column)
    {
        var start = Math.Min(column, line.Length);
        while (start > 0 && IsWordPart(line[start - 1]))
        {
            start--;
        }

        return start;
    }

    /// <summary>Whether <paramref name="name"/> holds the letters of <paramref name="typed"/> in that order, ignoring case.</summary>
    private static bool HoldsInOrder(string name, string typed)
    {
        var at = 0;
        foreach (var c in name)
        {
            if (at < typed.Length && char.ToLowerInvariant(c) == char.ToLowerInvariant(typed[at]))
            {
                at++;
            }
        }

        return at == typed.Length;
    }
}
