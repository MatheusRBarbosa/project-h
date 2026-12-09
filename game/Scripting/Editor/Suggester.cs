using ProjectH.Scripting.API;
using ProjectH.Scripting.Runtime;

namespace ProjectH.Scripting.Editor;

/// <summary>
/// Works out what can be typed at one position (spec 009, S2-S13). Lines and columns are 0-based here. The rules
/// are tried in the spec's order and the first that applies decides the list.
/// </summary>
internal sealed class Suggester
{
    private static readonly string[] ValueStarts =
        ["=", "(", ",", "+", "-", "*", "/", "%", "==", "!=", "<", "<=", ">", ">=", "if", "elif", "while", "return", "not", "and", "or"];

    private static readonly string[] Print = ["values"];
    private static readonly string[] Range = ["start", "end"];

    private readonly Project _project;
    private readonly SourceFile _file;
    private readonly int _line;
    private readonly int _column;
    private readonly List<Suggestion> _result = [];
    private readonly HashSet<(string, SuggestionKind)> _given = [];

    private int _indent;

    /// <summary>Where the word being typed starts on the caret's line (the caret itself when the word is empty).</summary>
    private int _wordStart;
    private List<int> _enclosing = [];
    private List<string>? _imports;

    public Suggester(Project project, int line, int column)
    {
        _project = project;
        _file = project.Current;
        _line = line;
        _column = column;
    }

    private bool IsClassFile => !_project.IsMain;

    /// <summary>The names this file imports; the caret's own line does not count.</summary>
    private List<string> Imports => _imports ??= _project.Imports(_file, _line);

    public IReadOnlyList<Suggestion> Run()
    {
        if (Prepare() is { } before)
        {
            Decide(before);
        }

        return _result;
    }

    /// <summary>Spec 021 A8: the position is an A4 position and the word being typed is empty.</summary>
    public bool OpensList() => Prepare() is { } before && _wordStart == _column && OptionsMethod(before)?.FirstArgumentEnum is not null;

    /// <summary>
    /// The pieces of the line before the word being typed, with the place worked out (S4); null where nothing is
    /// suggested at all (S3).
    /// </summary>
    private List<Piece>? Prepare()
    {
        var text = _file.Lines[_line];
        var beforeCaret = LineLexer.Read(text, _column, 0, out var inText);
        var word = _column;
        while (word > 0 && LineLexer.IsWordPart(text[word - 1]))
        {
            word--;
        }

        // S3: nothing in a string or a comment, or for a word that starts with a digit.
        if (inText || (word < _column && char.IsAsciiDigit(text[word])))
        {
            return null;
        }

        _wordStart = word;
        var before = word == _column ? beforeCaret : LineLexer.Read(text, word, 0, out _);

        // S4: a line of only spaces and tabs has the indentation of the whitespace before the caret.
        _indent = _file.Ignored[_line] && _file.Indents[_line] == text.Length ? _column : _file.Indents[_line];
        _enclosing = Enclosing();
        return before;
    }

    private void Decide(List<Piece> before)
    {
        var count = before.Count;
        var last = count > 0 ? before[^1] : default;

        // S5: import lines.
        if (before.Exists(piece => piece.Is("import")))
        {
            if (count == 1 && _indent == 0 && OnlyImportsAbove())
            {
                Importable();
            }

            return;
        }

        // S6: after a dot.
        if (count > 0 && last.Is("."))
        {
            AfterDot(before);
            return;
        }

        // Spec 021 A4: the first argument of a method that takes an enum gets exactly the enum's values, in full.
        if (OptionsMethod(before) is { FirstArgumentEnum: { } options } method)
        {
            foreach (var member in method.FirstArgumentMembers ?? MembersOf(options))
            {
                Add($"{options}.{member}", SuggestionKind.EnumMember, description: BuiltinEnums.Describe(options, member));
            }

            return;
        }

        // S7: a new function or class: its name and parameters are new names.
        var lead = SourceFile.Lead(before);
        if (count > lead && (before[lead].Is("function") || before[lead].Is("class")))
        {
            return;
        }

        // S8: for lines.
        if (count > 0 && before[0].Is("for") && count <= 3)
        {
            if (count == 2 && before[1].IsName)
            {
                Keyword("in");
            }
            else if (count == 3 && before[1].IsName && before[2].Is("in"))
            {
                Add("range", SuggestionKind.Function, Range);
            }

            return;
        }

        // S9: after var, public or private.
        if (count > 0 && last.Is("var"))
        {
            return;
        }

        if (count > 0 && (last.Is("public") || last.Is("private")))
        {
            if (count == 1 && DirectlyInClassBody)
            {
                Keywords("var", "function");
            }

            return;
        }

        // S10: the start of a line.
        if (count == 0)
        {
            LineStart();
            return;
        }

        // S11: inside an expression. Before an = (after var NAME, or after an assignment target alone on its
        // line: x, Name.member, this.member) nothing comes but the =, so nothing is suggested.
        var afterVarName = count >= 2 && before[^2].Is("var") && last.IsName;
        var assignmentTarget = (count == 1 && last.IsName)
            || (count == 3 && (before[0].IsName || before[0].Is("this")) && before[1].Is(".") && last.IsName);
        if (afterVarName || assignmentTarget)
        {
            return;
        }

        if (last.Kind is PieceKind.Number or PieceKind.String || last.IsName || last.Is(")") || last.Is("true") || last.Is("false") || last.Is("null"))
        {
            Keywords("and", "or");
        }
        else if (Array.Exists(ValueStarts, last.Is))
        {
            Keywords("true", "false", "null", "not");
            if (ThisAllowed(before))
            {
                Keyword("this");
            }

            Names();
            Enums();
        }
    }

    /// <summary>
    /// Spec 021 A4: the method whose first argument the word being typed is, in a call Module.method( on this line (only
    /// spaces after the bracket), Module being a module this file imports. Its FirstArgumentEnum (and, spec 043 E4, its
    /// FirstArgumentMembers) give what the word can be. Null anywhere else.
    /// </summary>
    private CityMethod? OptionsMethod(List<Piece> before)
    {
        var count = before.Count;
        if (count < 4 || !before[^1].Is("(") || !before[^2].IsName || !before[^3].Is(".") || !before[^4].IsName
            || (count >= 5 && before[^5].Is(".")))
        {
            return null;
        }

        // Only spaces lie between the bracket and the word.
        var text = _file.Lines[_line];
        var at = _wordStart;
        while (at > 0 && text[at - 1] == ' ')
        {
            at--;
        }

        if (at == 0 || text[at - 1] != '(')
        {
            return null;
        }

        var moduleName = before[^4].Text;
        return CityModules.ByName.TryGetValue(moduleName, out var module)
            && Imports.Contains(moduleName)
            && module.Methods.TryGetValue(before[^2].Text, out var method)
                ? method
                : null;
    }

    private static IReadOnlyList<string> MembersOf(string enumName) => BuiltinEnums.All.First(info => info.Name == enumName).Members;

    // ---- Places (S4) ----

    /// <summary>The lines that enclose the caret's line, nearest first (S4).</summary>
    private List<int> Enclosing()
    {
        var lines = new List<int>();
        var below = _indent;
        for (var line = _line - 1; line >= 0 && below > 0; line--)
        {
            if (!_file.Ignored[line] && _file.Indents[line] < below)
            {
                lines.Add(line);
                below = _file.Indents[line];
            }
        }

        return lines;
    }

    private bool InFunction => _enclosing.Exists(line => _file.Starts(line) == "function");

    /// <summary>
    /// In a method: in a function whose line sits directly in a class body (S10). A function of a class file
    /// outside any class block is a function, not a method: no this.
    /// </summary>
    private bool InMethod
    {
        get
        {
            var at = _enclosing.FindIndex(line => _file.Starts(line) == "function");
            return IsClassFile && at >= 0 && at + 1 < _enclosing.Count && _file.Starts(_enclosing[at + 1]) == "class";
        }
    }

    private bool DirectlyInClassBody => _enclosing.Count > 0 && _file.Starts(_enclosing[0]) == "class";

    /// <summary>The caret is in an attribute's initial value: directly in the class body, on a var line, after its =.</summary>
    private bool InAttributeValue(List<Piece> before)
    {
        var lead = SourceFile.Lead(before);
        return DirectlyInClassBody && before.Count > lead && before[lead].Is("var") && before.Exists(piece => piece.Is("="));
    }

    /// <summary>this is offered and this. works in a class file, in a method body or an attribute's initial value.</summary>
    private bool ThisAllowed(List<Piece> before) => IsClassFile && (InMethod || InAttributeValue(before));

    /// <summary>Every line above the caret's (blank and comment lines aside) is an import line.</summary>
    private bool OnlyImportsAbove()
    {
        for (var line = 0; line < _line; line++)
        {
            if (!_file.Ignored[line] && (_file.Head(line) is not [var first, ..] || !first.Is("import")))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Spec 070: a line of the file other than the caret's opens a run_once: block at the top level.</summary>
    private bool HasRunOnceLine()
    {
        for (var line = 0; line < _file.Lines.Length; line++)
        {
            if (line != _line && !_file.Ignored[line] && _file.Indents[line] == 0
                && _file.Head(line) is [var first, var second, ..] && first.Is("run_once") && second.Is(":"))
            {
                return true;
            }
        }

        return false;
    }

    private bool HasClassLine(int from, int to)
    {
        for (var line = from; line < to; line++)
        {
            if (line != _line && !_file.Ignored[line] && _file.Starts(line) == "class")
            {
                return true;
            }
        }

        return false;
    }

    // ---- S5, S6 ----

    private void Importable()
    {
        foreach (var module in CityModules.All)
        {
            if (!Imports.Contains(module.Name))
            {
                Module(module.Name);
            }
        }

        foreach (var name in _project.Classes)
        {
            if (name != _project.OwnClass && !Imports.Contains(name))
            {
                Add(name, SuggestionKind.Class);
            }
        }
    }

    private void AfterDot(List<Piece> before)
    {
        if (before.Count < 2 || (before.Count >= 3 && before[^3].Is(".")))
        {
            return;
        }

        var target = before[^2];
        if (target.IsName && BuiltinEnums.IsEnum(target.Text))
        {
            // Spec 021 A3: the members of a built-in enum, by their short names. No import needed.
            foreach (var member in MembersOf(target.Text))
            {
                Add(member, SuggestionKind.EnumMember, description: BuiltinEnums.Describe(target.Text, member));
            }
        }
        else if (target.Is("this"))
        {
            if (ThisAllowed(before))
            {
                ClassMembers(_file, privateToo: true);
            }
        }
        else if (target.IsName && Imports.Contains(target.Text))
        {
            if (CityModules.ByName.TryGetValue(target.Text, out var module))
            {
                foreach (var variable in module.Info.Variables)
                {
                    Add(variable, SuggestionKind.Attribute, description: module.MemberDescriptions[variable]);
                }

                foreach (var method in module.Info.Methods)
                {
                    Add(method.Name, SuggestionKind.Method, method.Parameters, module.MemberDescriptions[method.Name]);
                }
            }
            else if (_project.IsClass(target.Text))
            {
                ClassMembers(_project.File(target.Text + ".ai"), privateToo: false);
            }
        }
    }

    private void ClassMembers(SourceFile file, bool privateToo)
    {
        var skipped = file == _file ? _line : -1;
        foreach (var member in _project.MembersOf(file, skipped))
        {
            if (privateToo || !member.IsPrivate)
            {
                Add(member.Name, member.IsMethod ? SuggestionKind.Method : SuggestionKind.Attribute, member.Parameters);
            }
        }
    }

    // ---- S10 ----

    private void LineStart()
    {
        if (_project.IsMain)
        {
            if (InFunction)
            {
                Keywords("var", "if", "while", "for", "return");
            }
            else
            {
                Keywords("var", "if", "while", "for");
                if (_indent == 0)
                {
                    Keyword("function");
                    if (!HasRunOnceLine())
                    {
                        Keyword("run_once");
                    }

                    if (OnlyImportsAbove())
                    {
                        Keyword("import");
                    }
                }
            }

            ElifAndElse();
            Names();
        }
        else if (InFunction)
        {
            Keywords("var", "if", "while", "for", "return");
            if (InMethod)
            {
                Keyword("this");
            }

            ElifAndElse();
            Names();
        }
        else if (DirectlyInClassBody)
        {
            Keywords("var", "function", "public", "private");
        }
        else if (_indent == 0 && !HasClassLine(0, _line))
        {
            if (OnlyImportsAbove())
            {
                Keyword("import");
            }

            if (!HasClassLine(0, _file.Lines.Length))
            {
                Keyword("class");
            }
        }
    }

    /// <summary>elif and else when the nearest line above at the caret's indentation, with nothing less indented in between, starts with if or elif.</summary>
    private void ElifAndElse()
    {
        for (var line = _line - 1; line >= 0; line--)
        {
            if (_file.Ignored[line] || _file.Indents[line] > _indent)
            {
                continue;
            }

            if (_file.Indents[line] == _indent && _file.Head(line) is [var first, ..] && (first.Is("if") || first.Is("elif")))
            {
                Keywords("elif", "else");
            }

            return;
        }
    }

    // ---- S12 ----

    private void Names()
    {
        Add("print", SuggestionKind.Function, Print);
        Add(Builtins.WaitMonth, SuggestionKind.Function, description: Builtins.WaitMonthDescription);

        foreach (var name in Imports)
        {
            if (CityModules.IsModule(name))
            {
                Module(name);
            }
            else if (_project.IsClass(name))
            {
                Add(name, SuggestionKind.Class);
            }
        }

        if (_project.IsMain)
        {
            for (var line = 0; line < _file.Lines.Length; line++)
            {
                if (line != _line && _file.FunctionOf(line) is { } function)
                {
                    Add(function, SuggestionKind.Function, _file.ParametersOf(line) ?? []);
                }
            }
        }

        Variables();
    }

    /// <summary>Spec 021 A2: the built-in enums, wherever a value can be typed, in every file, imported or not.</summary>
    private void Enums()
    {
        foreach (var info in BuiltinEnums.All)
        {
            Add(info.Name, SuggestionKind.Enum, description: BuiltinEnums.Describe(info.Name));
        }
    }

    private void Variables()
    {
        var function = EnclosingFunctionLine();
        if (IsClassFile && function < 0)
        {
            return; // A class body outside its methods, or outside any class: no variables.
        }

        // A var above, with nothing less indented than it between it and the caret. In a class file only the
        // method's own lines count, so the class's attributes are never bare names.
        var smallest = _indent;
        for (var line = _line - 1; line > (IsClassFile ? function : -1); line--)
        {
            if (_file.Ignored[line])
            {
                continue;
            }

            var indent = _file.Indents[line];
            if (indent <= smallest && _file.VariableOf(line) is { } variable)
            {
                Add(variable, SuggestionKind.Variable);
            }

            smallest = Math.Min(smallest, indent);
        }

        // The parameters of the enclosing function and the variables of the enclosing for loops.
        foreach (var line in _enclosing)
        {
            if (_file.Starts(line) == "function")
            {
                foreach (var parameter in _file.ParametersOf(line) ?? [])
                {
                    Add(parameter, SuggestionKind.Variable);
                }
            }
            else if (_file.LoopVariableOf(line) is { } loopVariable)
            {
                Add(loopVariable, SuggestionKind.Variable);
            }
        }

        // A function of main.ai sees every top-level var of the program (spec 004).
        if (_project.IsMain && function >= 0)
        {
            for (var line = 0; line < _file.Lines.Length; line++)
            {
                if (line != _line && _file.Indents[line] == 0 && _file.VariableOf(line) is { } variable)
                {
                    Add(variable, SuggestionKind.Variable);
                }
            }
        }
    }

    private int EnclosingFunctionLine()
    {
        foreach (var line in _enclosing)
        {
            if (_file.Starts(line) == "function")
            {
                return line;
            }
        }

        return -1;
    }

    // ---- Adding ----

    private void Keyword(string word) => Add(word, SuggestionKind.Keyword);

    private void Keywords(params string[] words)
    {
        foreach (var word in words)
        {
            Keyword(word);
        }
    }

    private void Module(string name) => Add(name, SuggestionKind.Module, description: CityModules.Describe(name));

    /// <summary>Adds a suggestion unless one with the same name and kind is already there (S12).</summary>
    private void Add(string name, SuggestionKind kind, IReadOnlyList<string>? parameters = null, string? description = null)
    {
        if (_given.Add((name, kind)))
        {
            _result.Add(new Suggestion(name, kind, parameters ?? [], description));
        }
    }
}
