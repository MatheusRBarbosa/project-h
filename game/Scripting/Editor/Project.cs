using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Editor;

/// <summary>A player's class member as read from its file (S6): an attribute or a method, public or private.</summary>
internal sealed record ClassMember(string Name, bool IsMethod, bool IsPrivate, IReadOnlyList<string> Parameters);

/// <summary>The project's files as code assistance reads them: the open file, the player's classes, and what each file imports.</summary>
internal sealed class Project
{
    private const string Extension = ".ai";

    private readonly IReadOnlyDictionary<string, string> _texts;
    private readonly Dictionary<string, SourceFile> _files = new(StringComparer.Ordinal);

    public Project(IReadOnlyDictionary<string, string> texts, string currentFile)
    {
        _texts = texts;
        Current = File(currentFile);
        IsMain = currentFile == ProjectFiles.EntryFileName;
        OwnClass = IsMain ? null : ClassNameOf(currentFile);
    }

    /// <summary>The file the caret is in.</summary>
    public SourceFile Current { get; }

    public bool IsMain { get; }

    /// <summary>The class a class file gives (Bank for Bank.ai), or null.</summary>
    public string? OwnClass { get; }

    /// <summary>
    /// The player's classes: each file Name.ai other than main.ai, whose Name could be a class name. A file named
    /// like a built-in module or a built-in enum never is one: that name always means the module or enum (S12, spec 021 A5). Sorted, for a stable order.
    /// </summary>
    public IEnumerable<string> Classes => _texts.Keys
        .Select(ClassNameOf)
        .OfType<string>()
        .Order(StringComparer.Ordinal);

    /// <summary>Whether a name is one of <see cref="Classes"/>.</summary>
    public bool IsClass(string name) => _texts.ContainsKey(name + Extension) && ClassNameOf(name + Extension) == name;

    /// <summary>The names a file imports, in order and once each, leaving out the line <paramref name="skippedLine"/>.</summary>
    public List<string> Imports(SourceFile file, int skippedLine = -1)
    {
        var names = new List<string>();
        for (var line = 0; line < file.Lines.Length; line++)
        {
            if (line != skippedLine && file.Imported(line) is { } name && !names.Contains(name))
            {
                names.Add(name);
            }
        }

        return names;
    }

    /// <summary>
    /// The members of the class in a file (S6): the lines directly in the block of its first class line, read as
    /// [public|private] var NAME or [public|private] function NAME(PARAMS. Lines that cannot be read are skipped,
    /// and so is <paramref name="skippedLine"/> (the caret's own line in its own file).
    /// </summary>
    public List<ClassMember> MembersOf(SourceFile file, int skippedLine)
    {
        var members = new List<ClassMember>();
        var classLine = -1;
        for (var line = 0; line < file.Lines.Length && classLine < 0; line++)
        {
            if (!file.Ignored[line] && file.Starts(line) == "class")
            {
                classLine = line;
            }
        }

        if (classLine < 0)
        {
            return members;
        }

        var classIndent = file.Indents[classLine];
        var smallest = int.MaxValue;
        for (var line = classLine + 1; line < file.Lines.Length; line++)
        {
            if (file.Ignored[line])
            {
                continue;
            }

            var indent = file.Indents[line];
            if (indent <= classIndent)
            {
                break;
            }

            // Directly in the class block: no line since the class line is indented less than this one.
            var direct = indent <= smallest;
            smallest = Math.Min(smallest, indent);
            if (!direct || line == skippedLine)
            {
                continue;
            }

            var isPrivate = file.Head(line) is [var first, ..] && first.Is("private");
            if (file.VariableOf(line) is { } variable)
            {
                members.Add(new ClassMember(variable, IsMethod: false, isPrivate, []));
            }
            else if (file.FunctionOf(line) is { } function && file.ParametersOf(line) is { } parameters)
            {
                members.Add(new ClassMember(function, IsMethod: true, isPrivate, parameters));
            }
        }

        return members;
    }

    public SourceFile File(string name)
    {
        if (!_files.TryGetValue(name, out var file))
        {
            file = new SourceFile(name, _texts[name]);
            _files[name] = file;
        }

        return file;
    }

    private static string? ClassNameOf(string fileName)
    {
        if (fileName == ProjectFiles.EntryFileName || !fileName.EndsWith(Extension, StringComparison.Ordinal))
        {
            return null;
        }

        var name = fileName[..^Extension.Length];
        var valid = name.Length > 0
            && (name[0] == '_' || char.IsLetter(name[0]))
            && name.All(LineLexer.IsWordPart)
            && !CityModules.IsModule(name)
            && !BuiltinEnums.IsEnum(name);
        return valid ? name : null;
    }
}
