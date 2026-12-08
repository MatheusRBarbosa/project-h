using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Godot;
using ProjectH.Scripting;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.UI;

/// <summary>
/// The IDE screen (spec 002): the player writes ai code and plays main.ai with Run (once) or Apply (over and over,
/// saved), from the Files card (spec 031). The layout lives in CodeEditor.tscn. This script only sets up the editor,
/// keeps the text of each file, hands them to a <see cref="ProgramRunner"/> and shows what it says: nothing here reads
/// ai code. The stage passes the clock's time (<see cref="Advance"/>) and months (<see cref="MonthBegan"/>) on; the
/// runner decides what runs and when.
///
/// The Files card lists the project's files (spec 008). One file is open in the code area at a time; a right
/// click on the card offers New File, whose names follow <see cref="ProjectFiles.NameNewFile"/>.
///
/// The files are kept as .ai files in <see cref="SaveFolder"/> (spec 010): read once when the editor enters the
/// tree, applied at once, silently (spec 031 B9), and written only by a successful Apply (spec 015 A4).
/// <see cref="SavedProject"/> decides what is loaded, the bytes written and which files need writing; this script only
/// lists the folder and reads and writes bytes.
///
/// The running program works on the city given with <see cref="UseCity"/> (the stage's %City, spec 011), and the
/// Modules panel shows that city. With no city given, the panel shows zeros (C4).
/// </summary>
public partial class CodeEditor : PanelContainer
{
    /// <summary>The console keeps the last this many lines, under a notice of how many went (spec 031 B7).</summary>
    private const int MaxConsoleLines = 1000;

    /// <summary>The id of the one entry of the Files menu.</summary>
    private const int NewFileMenuId = 0;

    // Spec 031 B2 to B5 and B7: the words of the buttons and the console's own lines.
    private const string RunWord = "Run";
    private const string ApplyWord = "Apply";
    private const string StopWord = "Stop";
    private const string RunningLine = "Running main.ai once.";
    private const string AppliedLine = "Applied. main.ai runs over and over until you press Stop.";
    private const string FinishedLine = "Finished.";
    private const string StoppedLine = "Stopped.";

    // Spec 068 E1, E2: the console's lines once the city has failed.
    private const string FailedLine = "The city failed. The program stopped.";
    private const string SavedWhileFailedLine = "Saved. main.ai runs when a new city starts.";

    // Spec 068 E2: the city has failed; nothing starts until the stage starts over (a new editor).
    private bool _cityFailed;

    /// <summary>Theme variations of the dialog's preview line (UI/Theme/ProjectTheme.tres).</summary>
    private static readonly StringName FileNameLook = "FileNamePreview";
    private static readonly StringName ProblemLook = "FileNameProblem";
    private static readonly StringName SecondaryButtonLook = "SecondaryButton";

    /// <summary>Spec 032 H3: the Run line colour, a theme colour of the code area (CodeEdit in the project theme).</summary>
    private static readonly StringName RunLineLook = "run_line_color";

    /// <summary>The project folder: a user:// path or an absolute one. Read once, when the editor enters the tree.</summary>
    [Export]
    public string SaveFolder { get; set; } = "user://project";

    /// <summary>File name -> its text. The open file's text is in the code area and copied here when it matters.</summary>
    private Dictionary<string, string> _files = new(StringComparer.Ordinal);

    /// <summary>File name -> the text last loaded from or written to disk, as far as the game knows (spec 010 S6).</summary>
    private readonly Dictionary<string, string> _onDisk = new(StringComparer.Ordinal);

    /// <summary>Project file name -> its name on disk, for the files loaded from disk (spec 010 C1).</summary>
    private readonly Dictionary<string, string> _diskNames = new(StringComparer.Ordinal);

    /// <summary>The project files never written this session (spec 010 S2.7).</summary>
    private HashSet<string> _readOnlyFiles = new(StringComparer.Ordinal);

    /// <summary>The .ai files in the folder that were not loaded: taken names for New File (spec 010 S8).</summary>
    private string[] _ignoredFiles = [];

    /// <summary>The files in the folder when Create was last pressed: also taken names (spec 010 C3).</summary>
    private string[] _foundAtCreate = [];

    /// <summary>The console's lines, oldest first, at most <see cref="MaxConsoleLines"/> (B7).</summary>
    private readonly Queue<ConsoleLine> _consoleLines = new();

    /// <summary>The lines added since the console was last drawn, when none had to go.</summary>
    private readonly List<ConsoleLine> _undrawnLines = [];

    /// <summary>How many lines went since the console was last replaced (B7).</summary>
    private int _droppedLines;

    /// <summary>True when the console must be drawn again from all its lines, not just added to.</summary>
    private bool _redrawConsole;

    /// <summary>True when a Runtime error was written since the latest Advance began.</summary>
    private bool _errorWritten;

    private string _folder = "";
    private bool _loaded;

    private string _openFile = ProjectFiles.EntryFileName;

    /// <summary>The 0-based line of the code area last given the Run line colour, or -1 (spec 032).</summary>
    private int _runLine = -1;

    /// <summary>True when the code area's text changed since the highlight was last shown, so lines may have moved.</summary>
    private bool _textMoved = true;

    private readonly ConsoleOutput _output;
    private CodeInput _codeInput = null!;
    private RichTextLabel _console = null!;
    private CityState? _city;
    private ModulesPanel _modulesPanel = null!;
    private ItemList _fileList = null!;
    private TabBar _fileTab = null!;
    private PopupMenu _filesMenu = null!;
    private ConfirmationDialog _newFileDialog = null!;
    private LineEdit _newFileName = null!;
    private Label _newFilePreview = null!;
    private Button _runButton = null!;
    private Button _applyButton = null!;

    public CodeEditor()
    {
        _output = new ConsoleOutput(this);
    }

    /// <summary>Spec 031 B12: the runner that checks and plays main.ai, one program at a time.</summary>
    public ProgramRunner Runner { get; } = new();

    /// <summary>The runner's mode now, "None", "Once" or "Always", readable from GDScript (spec 031 contract).</summary>
    public string RunnerMode => Runner.Mode.ToString();

    public override void _Ready()
    {
        _codeInput = GetNode<CodeInput>("%CodeInput");
        _console = GetNode<RichTextLabel>("%Console");
        _modulesPanel = GetNode<ModulesPanel>("%ModulesPanel");
        _fileList = GetNode<ItemList>("%FileList");
        _fileTab = GetNode<TabBar>("%FileTab");
        _filesMenu = GetNode<PopupMenu>("%FilesMenu");
        _newFileDialog = GetNode<ConfirmationDialog>("%NewFileDialog");
        _newFileName = GetNode<LineEdit>("%NewFileName");
        _newFilePreview = GetNode<Label>("%NewFilePreview");
        _runButton = GetNode<Button>("%RunButton");
        _applyButton = GetNode<Button>("%ApplyButton");
        _modulesPanel.ShowCity(_city ?? new CityState());

        LoadProject();
        ApplyAtLaunch();

        // The code area keeps its own reference to the highlighter, so the C# wrapper is let go at once. Left to
        // the garbage collector, its finalizer can run while Godot shuts down and crash the game on quit.
        using (var highlighter = CreateHighlighter(_codeInput))
        {
            _codeInput.SyntaxHighlighter = highlighter;
        }

        _codeInput.Text = _files[_openFile];
        _codeInput.ClearUndoHistory();
        _codeInput.GrabFocus();

        // Spec 032: typing moves line backgrounds along with their lines, and setting the text drops them all.
        _codeInput.TextChanged += () => _textMoved = true;
        _codeInput.TextSet += () => _textMoved = true;
        ShowRunLine();

        // Code assistance (spec 009) works on every file of the project, the open one with its current text.
        _codeInput.Project = () =>
        {
            _files[_openFile] = _codeInput.Text;
            return (_files, _openFile);
        };
        ShowFileList();

        // B2: a button reading Stop stops the program; otherwise Run runs and Apply applies.
        _runButton.Pressed += () =>
        {
            if (Runner.Mode == ProgramMode.Once)
            {
                Stop();
            }
            else
            {
                Run();
            }
        };
        _applyButton.Pressed += () =>
        {
            if (Runner.Mode == ProgramMode.Always)
            {
                Stop();
            }
            else
            {
                Apply();
            }
        };

        _fileList.ItemSelected += index => OpenFile(_fileList.GetItemText((int)index));
        // A right click anywhere on the Files card: on the list (which keeps the click to itself) or on the rest of the card.
        _fileList.GuiInput += OnFilesCardInput;
        GetNode<Control>("%FilesPanel").GuiInput += OnFilesCardInput;
        _filesMenu.IdPressed += id =>
        {
            if (id == NewFileMenuId)
            {
                OpenNewFileDialog();
            }
        };

        _newFileDialog.GetCancelButton().ThemeTypeVariation = SecondaryButtonLook;
        // Enter in the field confirms the dialog, unless Create is disabled. The dialog closes only when the file is
        // created, so a name refused at Create keeps it open (spec 010 C3).
        _newFileDialog.DialogHideOnOk = false;
        _newFileDialog.RegisterTextEnter(_newFileName);
        _newFileDialog.Confirmed += CreateNewFile;
        _newFileDialog.Canceled += _newFileDialog.Hide;
        // A click behind the modal dialog does nothing, but Godot still takes the keyboard from it; give it back.
        _newFileDialog.FocusExited += () => Callable.From(KeepNewFileDialogFocused).CallDeferred();
        _newFileName.TextChanged += ShowNewFileName;
        // The preview wraps, so its height follows its text and its width. A dialog only grows on its own; fit it
        // to its content again whenever the preview's needs change.
        _newFilePreview.MinimumSizeChanged += () => Callable.From(_newFileDialog.ResetSize).CallDeferred();
    }

    /// <summary>
    /// Spec 032 H2: the highlight is brought up to date every frame, shown or hidden, so it is never more than one frame
    /// behind the runner, even after the code area's text was set from elsewhere.
    /// </summary>
    public override void _Process(double delta) => ShowRunLine();

    /// <summary>
    /// Spec 031 B10: F5 runs main.ai once and Shift+F5 stops whatever runs, wherever the focus is, while the editor is
    /// shown and none of its dialogs or menus is open. Read here, before any control sees the key.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false, Keycode: Key.F5 } key
            || key.CtrlPressed || key.AltPressed || key.MetaPressed
            || !IsVisibleInTree() || MenuOrDialogOpen())
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        if (!key.ShiftPressed)
        {
            Run();
        }
        else if (Runner.Mode != ProgramMode.None)
        {
            Stop();
        }
    }

    /// <summary>The city the running program reads and changes from now on, and the one the Modules panel shows.</summary>
    public void UseCity(CityState city)
    {
        _city = city;
        if (IsNodeReady())
        {
            _modulesPanel.ShowCity(city);
        }
    }

    /// <summary>Gives the code area keyboard focus, keeping its caret where it is.</summary>
    public void FocusCode() => _codeInput.GrabFocus();

    /// <summary>Closes the suggestion list and the description beside it, if they are open (spec 009).</summary>
    public void CloseSuggestions()
    {
        _codeInput.CancelCodeCompletion();
        GetNode<CompletionDescription>("%CompletionDescription").Refresh();
    }

    /// <summary>
    /// Spec 031 B6, B7: <paramref name="clockSeconds"/> of game-clock time passed. The runner runs the slots due on the
    /// city; what they print and their errors join the console's lines, then <c>Finished.</c> when a Run reached its end.
    /// The console shows them at the next <see cref="ShowConsole"/>, which the stage calls once the clock has moved on:
    /// one clock step can cross many months, and the console is drawn once for all of them.
    /// </summary>
    public void Advance(double clockSeconds)
    {
        var before = Runner.Mode;
        _errorWritten = false;
        Runner.Advance(clockSeconds, _output, _city ?? new CityState());

        // B7: after an error that ended it, there is no Finished.
        if (before == ProgramMode.Once && Runner.Mode == ProgramMode.None && !_errorWritten)
        {
            AddConsoleLine(FinishedLine, isError: false);
        }

        ShowMode();
    }

    /// <summary>
    /// Spec 032 H1: tints the line being run, when the runner is in the open file at a line it has now; no other line
    /// is tinted. Only line backgrounds change: never the caret, selection, scroll, focus or the open file (H4).
    /// </summary>
    private void ShowRunLine()
    {
        var count = _codeInput.GetLineCount();
        var target = Runner.CurrentFile == _openFile && Runner.CurrentLine is { } line && line >= 1 && line <= count
            ? line - 1
            : -1;

        if (_textMoved)
        {
            // A tinted line may have moved anywhere: clear every tint but the target's.
            for (var index = 0; index < count; index++)
            {
                if (index != target && _codeInput.GetLineBackgroundColor(index).A > 0)
                {
                    _codeInput.SetLineBackgroundColor(index, Colors.Transparent);
                }
            }

            _textMoved = false;
        }
        else if (_runLine != target && _runLine >= 0 && _runLine < count)
        {
            _codeInput.SetLineBackgroundColor(_runLine, Colors.Transparent);
        }

        if (target >= 0)
        {
            var colour = _codeInput.GetThemeColor(RunLineLook);
            if (_codeInput.GetLineBackgroundColor(target) != colour)
            {
                _codeInput.SetLineBackgroundColor(target, colour);
            }
        }

        _runLine = target;
    }

    /// <summary>
    /// Shows the lines added to the console since it was last drawn. When lines had to go to stay within
    /// <see cref="MaxConsoleLines"/>, the console is drawn again from its lines, under the notice (B7). It follows its
    /// bottom on its own (scroll_following).
    /// </summary>
    public void ShowConsole()
    {
        if (_redrawConsole)
        {
            _console.Clear();
            _redrawConsole = false;
            _undrawnLines.Clear();
            var lines = _droppedLines > 0
                ? _consoleLines.Prepend(new ConsoleLine($"... {_droppedLines} earlier lines not shown", IsError: false))
                : _consoleLines;
            WriteToConsole(lines, first: true);
            return;
        }

        if (_undrawnLines.Count > 0)
        {
            WriteToConsole(_undrawnLines, first: _consoleLines.Count == _undrawnLines.Count);
            _undrawnLines.Clear();
        }
    }

    /// <summary>
    /// Spec 031 B6: a month began, after the stage ran its month step. A program waiting at wait_month() goes on at
    /// its next slot. The Modules panel shows the month step's result.
    /// </summary>
    public void MonthBegan()
    {
        Runner.MonthBegan();
        _modulesPanel.Refresh();
    }

    /// <summary>
    /// Spec 068 E1, E2: the city failed. The program stops as if Stop were pressed (what is saved stays), the console
    /// adds the failure line instead of Stop's own, and Run is off until the stage starts over. The Modules panel shows
    /// the month step's result.
    /// </summary>
    public void CityFailed()
    {
        _cityFailed = true;
        Runner.Stop();
        AddConsoleLine(FailedLine, isError: false);
        ShowConsole();
        ShowMode();
        _modulesPanel.Refresh();
    }

    /// <summary>
    /// Reads the save folder (spec 010 S2): every file directly in it, as bytes. <see cref="SavedProject.Load"/>
    /// decides what they become. The folder is not created here; the first save does that.
    /// </summary>
    private void LoadProject()
    {
        _folder = SaveFolder;
        var found = FilesInFolder().Select(ReadFile).ToArray();

        var loaded = SavedProject.Load(found);
        _files = new Dictionary<string, string>(loaded.Files, StringComparer.Ordinal);
        // What is on disk is what was loaded from it; a main.ai holding the sample has never been written (C1).
        foreach (var (name, diskName) in loaded.DiskNames)
        {
            _onDisk[name] = loaded.Files[name];
            _diskNames[name] = diskName;
        }

        _readOnlyFiles = [.. loaded.ReadOnlyFiles];
        _ignoredFiles = loaded.Ignored.Select(file => file.Name).ToArray();
        _loaded = true;

        if (loaded.Notice is not null)
        {
            AddConsoleLine(loaded.Notice, isError: true);
        }
    }

    /// <summary>
    /// Spec 031 B9 (spec 015 A5): the loaded files are applied as if Apply had been pressed, writing nothing. Only a
    /// failure shows, after the launch notice if there is one; then nothing runs.
    /// </summary>
    private void ApplyAtLaunch()
    {
        var result = Runner.Apply(_files);
        if (result.Error is { } error)
        {
            AddConsoleLine(ErrorLine(error), isError: true);
        }

        ShowConsole();
        ShowMode();
    }

    /// <summary>
    /// Spec 031 B3, and F5 (B10): plays every file as it is now in the editor, once, saving nothing. When the check
    /// fails, the console shows the error and whatever was running goes on.
    /// </summary>
    private void Run()
    {
        if (_cityFailed)
        {
            return;
        }

        _files[_openFile] = _codeInput.Text;
        var result = Runner.Run(_files);
        ReplaceConsole(result.Error is { } error ? new ConsoleLine(ErrorLine(error), IsError: true) : new ConsoleLine(RunningLine, IsError: false));
        ShowConsole();
        ShowMode();
    }

    /// <summary>
    /// Spec 031 B4 (spec 015 A1, A4): plays every file as it is now over and over. When the check fails, the console
    /// shows the error, nothing is saved and whatever was running goes on; when it passes, the console shows the Applied
    /// line, the files are saved and each file that could not be written gets a line after it.
    /// </summary>
    private void Apply()
    {
        _files[_openFile] = _codeInput.Text;
        var result = Runner.Apply(_files);
        if (result.Error is { } error)
        {
            ReplaceConsole(new ConsoleLine(ErrorLine(error), IsError: true));
            ShowConsole();
            ShowMode();
            return;
        }

        if (_cityFailed)
        {
            // Spec 068 E2: the check passed, but nothing starts on a failed city; the files are still saved.
            Runner.Stop();
        }

        ReplaceConsole(new ConsoleLine(_cityFailed ? SavedWhileFailedLine : AppliedLine, IsError: false));
        ShowMode();
        foreach (var failure in Save())
        {
            AddConsoleLine(failure, isError: true);
        }

        ShowConsole();
    }

    /// <summary>Spec 031 B5: the program stops; what is saved stays as it is.</summary>
    private void Stop()
    {
        Runner.Stop();
        AddConsoleLine(StoppedLine, isError: false);
        ShowConsole();
        ShowMode();
    }

    /// <summary>
    /// Spec 031 B2: the words of the two buttons follow the runner's mode. Spec 032 H2: so does the highlight, at once
    /// after every Advance, Run, Apply and Stop.
    /// </summary>
    private void ShowMode()
    {
        _runButton.Text = Runner.Mode == ProgramMode.Once ? StopWord : RunWord;
        _applyButton.Text = Runner.Mode == ProgramMode.Always ? StopWord : ApplyWord;
        _runButton.Disabled = _cityFailed;
        ShowRunLine();
    }

    /// <summary>A dialog or a menu of the editor is open: the New File dialog, the Files menu or a right-click menu.</summary>
    private bool MenuOrDialogOpen()
    {
        foreach (var window in GetViewport().GetEmbeddedSubwindows())
        {
            if (window.Visible && window is PopupMenu or AcceptDialog)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Writes every file whose text differs from what is on disk (spec 010 S6), creating the folder when needed.
    /// Returns the console line of each file that could not be written.
    /// </summary>
    private List<string> Save()
    {
        var failures = new List<string>();
        if (!_loaded)
        {
            return failures;
        }

        // A main.ai standing in for one that could not be read is never written (spec 010 S2.7).
        var toSave = SavedProject.FilesToSave(_onDisk, _files).Where(name => !_readOnlyFiles.Contains(name)).ToArray();
        if (toSave.Length == 0)
        {
            return failures;
        }

        // A regular file in the folder's place also counts as a folder that could not be created.
        var folderMade = DirAccess.MakeDirRecursiveAbsolute(_folder) == Error.Ok && DirAccess.DirExistsAbsolute(_folder);
        foreach (var name in toSave)
        {
            var text = _files[name];
            // A file loaded from disk is written back under its name there (spec 010 C1).
            var problem = folderMade
                ? Write(_diskNames.GetValueOrDefault(name, name), SavedProject.Encode(text))
                : "the project folder could not be created";

            if (problem is null)
            {
                _onDisk[name] = text;
            }
            else
            {
                failures.Add($"Could not save {name}: {problem}.");
            }
        }

        return failures;
    }

    /// <summary>The names of the files directly in the save folder; none when it cannot be opened.</summary>
    private string[] FilesInFolder()
    {
        using var folder = DirAccess.Open(_folder);
        if (folder is null)
        {
            return [];
        }

        folder.IncludeHidden = true;
        return folder.GetFiles();
    }

    /// <summary>The bytes of one file of the save folder, or the file marked as unreadable (spec 010 S2.7).</summary>
    private FoundFile ReadFile(string name)
    {
        using var file = FileAccess.Open(_folder.PathJoin(name), FileAccess.ModeFlags.Read);
        if (file is null)
        {
            return new FoundFile(name, [], Readable: false);
        }

        var length = (long)file.GetLength();
        var bytes = file.GetBuffer(length);
        var error = file.GetError();
        file.Close();
        return bytes.LongLength == length && error is Error.Ok or Error.FileEof
            ? new FoundFile(name, bytes)
            : new FoundFile(name, [], Readable: false);
    }

    /// <summary>Writes the bytes of one file under its name on disk. Null when it worked, otherwise what went wrong, in plain words.</summary>
    private string? Write(string diskName, byte[] bytes)
    {
        using var file = FileAccess.Open(_folder.PathJoin(diskName), FileAccess.ModeFlags.Write);
        if (file is null)
        {
            return "the file could not be opened for writing";
        }

        var stored = file.StoreBuffer(bytes);
        var error = file.GetError();
        file.Close();
        return stored && error == Error.Ok ? null : "the file could not be written";
    }

    /// <summary>
    /// Spec 031 B7: adds one line at the bottom of the console, in the Error colour when <paramref name="isError"/>,
    /// else in the Text colour, shown at the next <see cref="ShowConsole"/>. Past <see cref="MaxConsoleLines"/>, the
    /// oldest line goes and is counted in the notice.
    /// </summary>
    private void AddConsoleLine(string text, bool isError)
    {
        var line = new ConsoleLine(text, isError);
        _consoleLines.Enqueue(line);
        if (_consoleLines.Count > MaxConsoleLines)
        {
            _consoleLines.Dequeue();
            _droppedLines++;
            _redrawConsole = true;
        }
        else
        {
            _undrawnLines.Add(line);
        }
    }

    /// <summary>Replaces the console's content with one line (B3, B4); the notice's count starts again.</summary>
    private void ReplaceConsole(ConsoleLine line)
    {
        _consoleLines.Clear();
        _droppedLines = 0;
        _redrawConsole = true;
        AddConsoleLine(line.Text, line.IsError);
    }

    /// <summary>
    /// Adds the lines to the console, each on a line of its own. Lines in the Text colour that follow each other go in
    /// one piece. AddText shows its text as it is: the console never reads formatting codes out of a program's output.
    /// </summary>
    private void WriteToConsole(IEnumerable<ConsoleLine> lines, bool first)
    {
        var plain = new StringBuilder();
        foreach (var line in lines)
        {
            if (!first)
            {
                plain.Append('\n');
            }

            first = false;
            if (!line.IsError)
            {
                plain.Append(line.Text);
                continue;
            }

            if (plain.Length > 0)
            {
                _console.AddText(plain.ToString());
                plain.Clear();
            }

            _console.PushColor(_console.GetThemeColor("error_color"));
            _console.AddText(line.Text);
            _console.Pop();
        }

        if (plain.Length > 0)
        {
            _console.AddText(plain.ToString());
        }
    }

    private void KeepNewFileDialogFocused()
    {
        if (_newFileDialog.Visible && !_newFileDialog.HasFocus())
        {
            _newFileDialog.GrabFocus();
            _newFileName.GrabFocus();
        }
    }

    /// <summary>
    /// Colours for keywords, strings, numbers and comments. Everything else keeps the plain text colour.
    /// The colours are the project theme's (UI/Theme/ProjectTheme.tres, under CodeEdit), like the rest of the look.
    /// </summary>
    private static CodeHighlighter CreateHighlighter(CodeEdit codeInput)
    {
        var plainColor = codeInput.GetThemeColor("font_color");
        var keywordColor = codeInput.GetThemeColor("keyword_color");
        var stringColor = codeInput.GetThemeColor("string_color");

        var highlighter = new CodeHighlighter
        {
            NumberColor = codeInput.GetThemeColor("number_color"),
            SymbolColor = plainColor,
            FunctionColor = plainColor,
            MemberVariableColor = plainColor,
        };

        foreach (var keyword in AiScript.Keywords)
        {
            highlighter.AddKeywordColor(keyword, keywordColor);
        }

        // A string runs from its quote to the matching one; a comment from '#' to the end of its line.
        // The region that starts first wins, so a '#' inside a string stays part of the string.
        highlighter.AddColorRegion("\"", "\"", stringColor);
        highlighter.AddColorRegion("'", "'", stringColor);
        highlighter.AddColorRegion("#", "", codeInput.GetThemeColor("comment_color"), lineOnly: true);

        return highlighter;
    }

    /// <summary>
    /// Fills the list: main.ai first, then the other files in natural order (spec 008 AC-35). The open file's row
    /// is selected.
    /// </summary>
    private void ShowFileList()
    {
        var others = _files.Keys
            .Where(name => name != ProjectFiles.EntryFileName)
            .Order(Comparer<string>.Create(CompareNaturally));

        _fileList.Clear();
        foreach (var name in others.Prepend(ProjectFiles.EntryFileName))
        {
            _fileList.AddItem(name);
        }

        SelectOpenFile();
    }

    /// <summary>
    /// Natural order, as Finder sorts: a run of digits compares as a number (File2 before File10), everything
    /// else ignoring case. Names that are still equal (File2 and File02) fall back to a plain comparison ignoring case.
    /// </summary>
    private static int CompareNaturally(string a, string b)
    {
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            int order;
            if (char.IsAsciiDigit(a[i]) && char.IsAsciiDigit(b[j]))
            {
                var numberA = DigitRun(a, ref i).TrimStart('0');
                var numberB = DigitRun(b, ref j).TrimStart('0');
                order = numberA.Length != numberB.Length
                    ? numberA.Length.CompareTo(numberB.Length)
                    : string.CompareOrdinal(numberA, numberB);
            }
            else
            {
                order = char.ToLowerInvariant(a[i++]).CompareTo(char.ToLowerInvariant(b[j++]));
            }

            if (order != 0)
            {
                return order;
            }
        }

        var rest = (a.Length - i).CompareTo(b.Length - j);
        return rest != 0 ? rest : StringComparer.OrdinalIgnoreCase.Compare(a, b);
    }

    private static string DigitRun(string text, ref int at)
    {
        var start = at;
        while (at < text.Length && char.IsAsciiDigit(text[at]))
        {
            at++;
        }

        return text[start..at];
    }

    private void SelectOpenFile()
    {
        for (var index = 0; index < _fileList.ItemCount; index++)
        {
            if (_fileList.GetItemText(index) == _openFile)
            {
                _fileList.Select(index);
                _fileList.EnsureCurrentIsVisible();
                return;
            }
        }
    }

    /// <summary>
    /// Shows a file in the code area, keeping the text of the one that was open; nothing is saved (spec 015 A4). Undo
    /// starts empty, so it never brings another file's text back.
    /// </summary>
    private void OpenFile(string fileName)
    {
        if (fileName != _openFile)
        {
            // The list holds what can be typed in the file being left (spec 009 E1).
            _codeInput.CancelCodeCompletion();
            _files[_openFile] = _codeInput.Text;
            _openFile = fileName;
            _codeInput.Text = _files[fileName];
            _codeInput.ClearUndoHistory();
            _fileTab.SetTabTitle(0, fileName);
            // Spec 032 H2: setting the text dropped the highlight; the new file shows its own at once.
            ShowRunLine();
        }

        SelectOpenFile();
        _codeInput.GrabFocus();
    }

    private void OnFilesCardInput(InputEvent input)
    {
        if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } click)
        {
            GetViewport().SetInputAsHandled();
            // In a control's input the global position is in the window's coordinates, where the menu is placed.
            _filesMenu.Position = (Vector2I)click.GlobalPosition;
            _filesMenu.ResetSize();
            _filesMenu.Popup();
        }

        // Godot keeps the event; only this C# wrapper is let go, so no finalizer is left to run at quit.
        input.Dispose();
    }

    private void OpenNewFileDialog()
    {
        _newFileName.Clear();
        ShowNewFileName(_newFileName.Text);
        _newFileDialog.PopupCentered();
        // After the dialog has done its own focusing, so typing goes straight into the field.
        _newFileName.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>The preview line: the file name the typed text makes, or what is wrong with it. Create only when it is valid.</summary>
    private void ShowNewFileName(string typed)
    {
        // Nothing really typed yet (only whitespace of any kind): no problem shown (F5).
        var name = string.IsNullOrWhiteSpace(typed) ? null : ProjectFiles.NameNewFile(typed, TakenNames());
        _newFilePreview.Text = name is null ? "" : name.IsValid ? name.FileName : name.Problem;
        _newFilePreview.ThemeTypeVariation = name is null || name.IsValid ? FileNameLook : ProblemLook;
        _newFileDialog.GetOkButton().Disabled = name is not { IsValid: true };
    }

    /// <summary>
    /// Create, or Enter in the field: adds the file with a small working class and opens it. A file of that name may
    /// have appeared in the folder since launch, so the folder is listed again first (spec 010 C3); when it is
    /// taken, nothing is created and the dialog stays open, showing why.
    /// </summary>
    private void CreateNewFile()
    {
        var typed = _newFileName.Text;
        var name = ProjectFiles.NameNewFile(typed, TakenNames());
        if (name.IsValid)
        {
            _foundAtCreate = FilesInFolder();
            name = ProjectFiles.NameNewFile(typed, TakenNames());
        }

        if (!name.IsValid)
        {
            ShowNewFileName(typed);
            return;
        }

        _newFileDialog.Hide();
        _files.Add(name.FileName!, ProjectFiles.NewClassSource(name.ClassName!));
        ShowFileList();
        OpenFile(name.FileName!);
    }

    /// <summary>
    /// The names New File refuses: the project's files, the ignored files of the folder (spec 010 S8) and the files
    /// found in the folder at the last Create.
    /// </summary>
    private IEnumerable<string> TakenNames() => _files.Keys.Concat(_ignoredFiles).Concat(_foundAtCreate);

    private static string ErrorLine(ScriptError error) => $"{error.File}:{error.Line}:{error.Column}: {error.Message}";

    /// <summary>One line of the console: its text, and whether it shows in the Error colour.</summary>
    private readonly record struct ConsoleLine(string Text, bool IsError);

    /// <summary>
    /// Spec 031 B7: what the running program writes goes to the console as it comes, one print as one line, and each
    /// Runtime error as one line in the usual form.
    /// </summary>
    private sealed class ConsoleOutput(CodeEditor editor) : IRunOutput
    {
        public void WriteLine(string text) => editor.AddConsoleLine(text, isError: false);

        public void WriteError(ScriptError error)
        {
            editor._errorWritten = true;
            editor.AddConsoleLine(ErrorLine(error), isError: true);
        }
    }
}
