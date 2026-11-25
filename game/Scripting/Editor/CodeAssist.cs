using ProjectH.Scripting.API;
using ProjectH.Scripting.Runtime;

namespace ProjectH.Scripting.Editor;

// Contract of spec 009 (code suggestions and descriptions).

/// <summary>What a suggestion is (S6, S12): a word of the language, a function, a variable, a built-in module, a player's class, or a member after a dot.</summary>
// Spec 021 A1 appends Enum (TaxType, ServiceType) and EnumMember (one of their members); existing values keep their order.
public enum SuggestionKind { Keyword, Function, Variable, Module, Class, Attribute, Method, Enum, EnumMember }

/// <summary>One thing that can be typed at a position. Parameters: empty for everything but Function and Method (S13). Description: null unless S13 gives one.</summary>
public sealed record Suggestion(string Name, SuggestionKind Kind, IReadOnlyList<string> Parameters, string? Description);

/// <summary>
/// Code assistance for the editor: what can be typed at a position, and the description of the word at a position.
/// Both read the project's files as they are while the player types, so half-written code and code with errors are
/// the normal case: nothing here uses the parser, and nothing throws for a file's text.
/// </summary>
public static class CodeAssist
{
    /// <summary>
    /// What can be typed at a position (S1-S14), not narrowed by the word being typed. Order not specified.
    /// files: file name -> text, as for AiScript.RunProject; main.ai need not be present.
    /// ArgumentNullException: null files, fileName or file text. ArgumentException: fileName not in files.
    /// ArgumentOutOfRangeException: line or column outside the file (S1).
    /// </summary>
    public static IReadOnlyList<Suggestion> Suggest(IReadOnlyDictionary<string, string> files, string fileName, int line, int column)
    {
        var project = Open(files, fileName, line, column);
        return new Suggester(project, line - 1, column - 1).Run();
    }

    /// <summary>
    /// Spec 021 A8: true exactly when the position is an A4 position (the first argument of a module method that takes
    /// an enum) and the word being typed is empty. The editor opens the list by itself when it is true. Same argument
    /// checks as Suggest.
    /// </summary>
    public static bool OpensListAt(IReadOnlyDictionary<string, string> files, string fileName, int line, int column)
    {
        var project = Open(files, fileName, line, column);
        return new Suggester(project, line - 1, column - 1).OpensList();
    }

    /// <summary>The description of the word containing the character at (line, column) (H), or null. Same argument checks as Suggest.</summary>
    public static string? Describe(IReadOnlyDictionary<string, string> files, string fileName, int line, int column)
    {
        var project = Open(files, fileName, line, column);
        var file = project.Current;
        var text = file.Lines[line - 1];
        var at = column - 1;
        if (at >= text.Length || !LineLexer.IsWordPart(text[at]))
        {
            return null;
        }

        var start = at;
        while (start > 0 && LineLexer.IsWordPart(text[start - 1]))
        {
            start--;
        }

        var end = at;
        while (end < text.Length && LineLexer.IsWordPart(text[end]))
        {
            end++;
        }

        var word = text[start..end];
        var before = LineLexer.Read(text, start, 0, out var inText);
        if (inText || char.IsAsciiDigit(word[0]))
        {
            return null;
        }

        // A module named on an import line.
        if (before.Count == 1 && before[0].Is("import"))
        {
            return CityModules.IsModule(word) ? CityModules.Describe(word) : null;
        }

        var afterDot = before.Count > 0 && before[^1].Is(".");

        // Spec 021 A6: a built-in enum anywhere, and a member it has right after it. No import needed.
        if (!afterDot && BuiltinEnums.IsEnum(word))
        {
            return BuiltinEnums.Describe(word);
        }

        // Spec 025 K3: the builtin wait_month, not a member of that name after a dot.
        if (!afterDot && word == Builtins.WaitMonth)
        {
            return Builtins.WaitMonthDescription;
        }

        if (afterDot && before.Count >= 2 && !(before.Count >= 3 && before[^3].Is(".")) && before[^2].Kind == PieceKind.Word
            && BuiltinEnums.IsEnum(before[^2].Text))
        {
            return BuiltinEnums.Value(before[^2].Text, word) is null ? null : BuiltinEnums.Describe(before[^2].Text, word);
        }

        if (!afterDot)
        {
            // An imported module used before a dot.
            var next = end;
            while (next < text.Length && text[next] is ' ' or '\t')
            {
                next++;
            }

            var beforeDot = next < text.Length && text[next] == '.';
            return beforeDot && CityModules.IsModule(word) && project.Imports(file).Contains(word) ? CityModules.Describe(word) : null;
        }

        // A member after Module., where Module is an imported module not itself after a dot.
        if (before.Count < 2 || (before.Count >= 3 && before[^3].Is(".")))
        {
            return null;
        }

        var module = before[^2];
        if (module.Kind != PieceKind.Word || !CityModules.IsModule(module.Text) || !project.Imports(file).Contains(module.Text))
        {
            return null;
        }

        return CityModules.ByName[module.Text].MemberDescriptions.TryGetValue(word, out var description) ? description : null;
    }

    private static Project Open(IReadOnlyDictionary<string, string> files, string fileName, int line, int column)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(fileName);
        foreach (var (name, text) in files)
        {
            if (text is null)
            {
                throw new ArgumentNullException(nameof(files), $"The text of the file '{name}' is null.");
            }
        }

        if (!files.ContainsKey(fileName))
        {
            throw new ArgumentException($"There is no file named '{fileName}' in the project.", nameof(fileName));
        }

        var project = new Project(files, fileName);
        var lines = project.Current.Lines;
        if (line < 1 || line > lines.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(line), line, $"The file has lines 1 to {lines.Length}.");
        }

        if (column < 1 || column > lines[line - 1].Length + 1)
        {
            throw new ArgumentOutOfRangeException(nameof(column), column, $"Line {line} has columns 1 to {lines[line - 1].Length + 1}.");
        }

        return project;
    }
}
