using System.Globalization;
using System.Text;
using ProjectH.Scripting.API;

namespace ProjectH.Scripting;

/// <summary>
/// What a typed class name becomes. IsValid == (Problem == null). When valid, ClassName and FileName are set;
/// when not, both are null.
/// </summary>
public sealed record NewFileName(bool IsValid, string? ClassName, string? FileName, string? Problem);

/// <summary>The project's files: the entry file, and the naming rules and starting text of a new class file (spec 008).</summary>
public static class ProjectFiles
{
    public const string EntryFileName = "main.ai";
    public const int MaxClassNameLength = 40;

    /// <summary>The starting text of main.ai when the project folder has none (spec 031 B11).</summary>
    public const string SampleMainSource =
        "# Run plays main.ai once. Apply saves it and plays it over and over.\n" +
        "var name = 'world'\n" +
        "print(\"Hello, \" + name + \"!\")\n" +
        "wait_month()";

    private const string Extension = ".ai";

    private static readonly char[] Separators = [' ', '_', '-'];

    /// <summary>
    /// F7. Turns what the player typed into a class name and a file name, or says what is wrong with it.
    /// existingFileNames are the names of the files already in the project, "main.ai" included.
    /// When several problems apply, the first in F7's table is reported.
    /// </summary>
    public static NewFileName NameNewFile(string typed, IEnumerable<string> existingFileNames)
    {
        ArgumentNullException.ThrowIfNull(typed);
        ArgumentNullException.ThrowIfNull(existingFileNames);

        var text = typed.Trim(' ');
        if (text.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
        {
            text = text[..^Extension.Length];
        }

        var words = text.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
        {
            return Refused("Type a name for the class.");
        }

        foreach (var character in text.EnumerateRunes())
        {
            if (!IsAsciiLetterOrDigit(character) && !(character.IsBmp && Separators.Contains((char)character.Value)))
            {
                return Refused($"A name can only hold the letters A to Z, digits, spaces, _ and -, not {Show(character)}.");
            }
        }

        var className = string.Concat(words.Select(word => char.ToUpperInvariant(word[0]) + word[1..]));

        if (!char.IsAsciiLetter(className[0]))
        {
            return Refused("A class name must start with a letter.");
        }

        if (className.Length > MaxClassNameLength)
        {
            return Refused($"A class name can be at most {MaxClassNameLength} characters long; this one has {className.Length}.");
        }

        if (string.Equals(className + Extension, EntryFileName, StringComparison.OrdinalIgnoreCase))
        {
            return Refused($"{EntryFileName} is the program that runs, so a class cannot be called Main.");
        }

        var module = CityModules.All.FirstOrDefault(info => string.Equals(info.Name, className, StringComparison.OrdinalIgnoreCase));
        if (module is not null)
        {
            return Refused($"{module.Name} is a built-in module. Choose another name.");
        }

        if (BuiltinEnums.NameIgnoringCase(className) is { } enumName)
        {
            return Refused($"{enumName} is a built-in enum. Choose another name.");
        }

        var fileName = className + Extension;
        var existing = existingFileNames.FirstOrDefault(name => string.Equals(name, fileName, StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
        {
            return Refused($"{existing} already exists.");
        }

        return new NewFileName(IsValid: true, className, fileName, Problem: null);
    }

    /// <summary>
    /// F8. The starting text of a new class file: a comment on how to import it and a small working class.
    /// Whether the name is taken or reserved is NameNewFile's job, not checked here.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="className"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="className"/> is not a name NameNewFile can produce.</exception>
    public static string NewClassSource(string className)
    {
        ArgumentNullException.ThrowIfNull(className);
        if (className.Length is 0 or > MaxClassNameLength
            || !char.IsAsciiLetterUpper(className[0])
            || !className.All(char.IsAsciiLetterOrDigit))
        {
            throw new ArgumentException(
                $"'{className}' is not a class name: it needs 1 to {MaxClassNameLength} letters A to Z and digits, starting with an upper-case letter.",
                nameof(className));
        }

        return new StringBuilder()
            .Append($"# {className}{Extension} holds one class. Use it from {EntryFileName} with: import {className}\n")
            .Append($"class {className}:\n")
            .Append("    var count = 0\n")
            .Append('\n')
            .Append("    function add(amount):\n")
            .Append("        this.count = this.count + amount\n")
            .Append("        return this.count\n")
            .ToString();
    }

    /// <summary>
    /// Spec 069 N2: New File's naming rules for a rename of <paramref name="currentFileName"/>, the file being renamed not
    /// counted as taken. A name that comes out exactly the current one gives IsValid false with ClassName and FileName
    /// set and Problem null. Stub added by the qa-agent in RED.
    /// </summary>
    public static NewFileName NameRenamedFile(string typed, string currentFileName, IEnumerable<string> existingFileNames)
        => throw new NotImplementedException();

    /// <summary>
    /// Spec 069 N5, N6: a new dictionary holding the project's files after renaming <paramref name="oldFileName"/>'s class
    /// to <paramref name="newClassName"/>; with <paramref name="updateReferences"/>, the class, its imports and its uses
    /// are renamed too. Never changes <paramref name="files"/>. Stub added by the qa-agent in RED.
    /// </summary>
    public static IReadOnlyDictionary<string, string> RenameFile(
        IReadOnlyDictionary<string, string> files, string oldFileName, string newClassName, bool updateReferences)
        => throw new NotImplementedException();

    /// <summary>
    /// Spec 069 D2, N5: the files with an <c>import className</c> line, in Files-list order. Never changes
    /// <paramref name="files"/>. Stub added by the qa-agent in RED.
    /// </summary>
    public static IReadOnlyList<string> ImportersOf(IReadOnlyDictionary<string, string> files, string className)
        => throw new NotImplementedException();

    private static bool IsAsciiLetterOrDigit(Rune character) => character.IsAscii && char.IsAsciiLetterOrDigit((char)character.Value);

    /// <summary>A character as the player can read it: quoted, or as its code when it cannot be seen (U+0009 for a tab).</summary>
    private static string Show(Rune character)
    {
        var invisible = Rune.IsWhiteSpace(character)
            || Rune.GetUnicodeCategory(character) is UnicodeCategory.Control or UnicodeCategory.Format;
        return invisible ? $"U+{character.Value:X4}" : $"'{character}'";
    }

    private static NewFileName Refused(string problem) => new(IsValid: false, ClassName: null, FileName: null, problem);
}
