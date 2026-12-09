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
    /// set and Problem null. A name differing from the current one only in upper and lower case is valid.
    /// </summary>
    public static NewFileName NameRenamedFile(string typed, string currentFileName, IEnumerable<string> existingFileNames)
    {
        ArgumentNullException.ThrowIfNull(typed);
        ArgumentNullException.ThrowIfNull(currentFileName);
        ArgumentNullException.ThrowIfNull(existingFileNames);

        var others = existingFileNames.Where(name => !string.Equals(name, currentFileName, StringComparison.OrdinalIgnoreCase));
        var name = NameNewFile(typed, others);
        return name.IsValid && string.Equals(name.FileName, currentFileName, StringComparison.Ordinal)
            ? name with { IsValid = false }
            : name;
    }

    /// <summary>
    /// Spec 069 N5, N6: a new dictionary holding the project's files after renaming <paramref name="oldFileName"/>'s class
    /// to <paramref name="newClassName"/>. With <paramref name="updateReferences"/>, the renamed file and every file with an
    /// <c>import Old</c> line get every whole word Old outside strings and comments, and not right after a dot, replaced
    /// by the new name. Never changes <paramref name="files"/>.
    /// </summary>
    /// <exception cref="ArgumentNullException">An argument is null.</exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="oldFileName"/> is not one of the files or is main.ai, or <paramref name="newClassName"/> is not
    /// exactly the class name of a valid <see cref="NameRenamedFile"/>.
    /// </exception>
    public static IReadOnlyDictionary<string, string> RenameFile(
        IReadOnlyDictionary<string, string> files, string oldFileName, string newClassName, bool updateReferences)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(oldFileName);
        ArgumentNullException.ThrowIfNull(newClassName);

        if (!files.ContainsKey(oldFileName) || string.Equals(oldFileName, EntryFileName, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"'{oldFileName}' is not a class file of the project.", nameof(oldFileName));
        }

        var name = NameRenamedFile(newClassName, oldFileName, files.Keys);
        if (!name.IsValid || name.ClassName != newClassName)
        {
            throw new ArgumentException($"'{newClassName}' is not a valid new name for {oldFileName}.", nameof(newClassName));
        }

        var oldClassName = ClassNameOf(oldFileName);
        var result = new Dictionary<string, string>(files.Count, StringComparer.Ordinal);
        foreach (var (fileName, text) in files)
        {
            var renamed = fileName == oldFileName;
            var changes = updateReferences && (renamed || Imports(text, oldClassName));
            result.Add(renamed ? name.FileName! : fileName, changes ? RenameWord(text, oldClassName, newClassName) : text);
        }

        return result;
    }

    /// <summary>
    /// Spec 069 D2, N5: the files with an <c>import className</c> line, in Files-list order (<see cref="InFileListOrder"/>).
    /// Never changes <paramref name="files"/>.
    /// </summary>
    public static IReadOnlyList<string> ImportersOf(IReadOnlyDictionary<string, string> files, string className)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(className);

        return InFileListOrder(files.Where(file => Imports(file.Value, className)).Select(file => file.Key));
    }

    /// <summary>
    /// The Files list's order (spec 008 AC-35): main.ai first, then the other files in natural order, as Finder sorts: a
    /// run of digits compares as a number (File2 before File10), everything else ignoring case.
    /// </summary>
    public static IReadOnlyList<string> InFileListOrder(IEnumerable<string> fileNames)
    {
        ArgumentNullException.ThrowIfNull(fileNames);

        return fileNames
            .OrderBy(name => name == EntryFileName ? 0 : 1)
            .ThenBy(name => name, Comparer<string>.Create(CompareNaturally))
            .ToArray();
    }

    /// <summary>
    /// Natural order: a run of digits compares as a number, everything else ignoring case. Names that are still equal
    /// (File2 and File02) fall back to a plain comparison ignoring case, then an ordinal one.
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
        if (rest != 0)
        {
            return rest;
        }

        var ignoringCase = StringComparer.OrdinalIgnoreCase.Compare(a, b);
        return ignoringCase != 0 ? ignoringCase : string.CompareOrdinal(a, b);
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

    /// <summary>The class a file holds: its name without the .ai extension.</summary>
    private static string ClassNameOf(string fileName)
        => fileName.EndsWith(Extension, StringComparison.OrdinalIgnoreCase) ? fileName[..^Extension.Length] : fileName;

    /// <summary>
    /// N5: the text has a line whose first two whole words, outside a comment, are <c>import</c> and the class name,
    /// with only spaces and tabs before and between them.
    /// </summary>
    private static bool Imports(string text, string className)
    {
        if (className.Length == 0)
        {
            return false;
        }

        foreach (var line in text.Split('\n'))
        {
            var at = SkipBlanks(line, 0);
            if (!line.AsSpan(at).StartsWith("import", StringComparison.Ordinal))
            {
                continue;
            }

            var afterImport = at + "import".Length;
            var nameStart = SkipBlanks(line, afterImport);
            if (nameStart == afterImport || !line.AsSpan(nameStart).StartsWith(className, StringComparison.Ordinal))
            {
                continue;
            }

            var nameEnd = nameStart + className.Length;
            if (nameEnd == line.Length || !IsWordCharacter(line[nameEnd]))
            {
                return true;
            }
        }

        return false;
    }

    private static int SkipBlanks(string line, int at)
    {
        while (at < line.Length && line[at] is ' ' or '\t')
        {
            at++;
        }

        return at;
    }

    /// <summary>
    /// N5: every whole word <paramref name="oldWord"/> outside strings and comments, and not right after a dot, becomes
    /// <paramref name="newWord"/>. Strings and comments are read line by line as the language reads them: a string runs
    /// from a quote to the next same quote not escaped by a backslash, or to the end of its line; a comment from a # outside
    /// a string to the end of its line.
    /// </summary>
    private static string RenameWord(string text, string oldWord, string newWord)
    {
        var result = new StringBuilder(text.Length);
        var at = 0;
        while (at < text.Length)
        {
            var character = text[at];
            if (character is '"' or '\'')
            {
                var end = at + 1;
                while (end < text.Length && text[end] != '\n' && text[end] != character)
                {
                    end += text[end] == '\\' && end + 1 < text.Length && text[end + 1] != '\n' ? 2 : 1;
                }

                if (end < text.Length && text[end] == character)
                {
                    end++;
                }

                result.Append(text, at, end - at);
                at = end;
            }
            else if (character == '#')
            {
                var end = text.IndexOf('\n', at);
                end = end < 0 ? text.Length : end;
                result.Append(text, at, end - at);
                at = end;
            }
            else if (IsWordCharacter(character))
            {
                var end = at;
                while (end < text.Length && IsWordCharacter(text[end]))
                {
                    end++;
                }

                var afterDot = at > 0 && text[at - 1] == '.';
                var isOld = end - at == oldWord.Length && string.CompareOrdinal(text, at, oldWord, 0, oldWord.Length) == 0;
                if (isOld && !afterDot)
                {
                    result.Append(newWord);
                }
                else
                {
                    result.Append(text, at, end - at);
                }

                at = end;
            }
            else
            {
                result.Append(character);
                at++;
            }
        }

        return result.ToString();
    }

    private static bool IsWordCharacter(char character) => char.IsAsciiLetterOrDigit(character) || character == '_';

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
