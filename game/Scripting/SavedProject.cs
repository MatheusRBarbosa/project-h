using System.Text;
using System.Text.Unicode;

namespace ProjectH.Scripting;

/// <summary>
/// One file found directly in the project folder: its name as on disk, and its bytes. Readable (spec 010 C2): false
/// when the Godot side could not open or read it; Content is then not looked at (pass an empty array).
/// </summary>
public sealed record FoundFile(string Name, byte[] Content, bool Readable = true);

/// <summary>A .ai file that was not loaded, and why (spec 010 S2).</summary>
public sealed record IgnoredFile(string Name, string Reason);

/// <summary>
/// Files: project file name -> text, always holding "main.ai" (ordinal keys).
/// Ignored: in ordinal order of Name.
/// Notice: the launch line of S7, or null when there is nothing to say.
/// </summary>
public sealed record LoadedProject(IReadOnlyDictionary<string, string> Files, IReadOnlyList<IgnoredFile> Ignored, string? Notice)
{
    /// <summary>C1. Project file name -> name on disk, for every file loaded from disk. A main.ai filled with the sample is not in it.</summary>
    public IReadOnlyDictionary<string, string> DiskNames { get; init; } = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>
    /// C2. Project files the game must not write this session: only ever "main.ai", when a main.ai on disk could not be
    /// read and no readable one was loaded. Otherwise empty.
    /// </summary>
    public IReadOnlyList<string> ReadOnlyFiles { get; init; } = [];
}

/// <summary>
/// Loading the project folder and saving its files (spec 010). The game lists the folder and reads and writes
/// bytes; which files count, how their bytes become text and back, and which files need writing are decided here.
/// </summary>
public static class SavedProject
{
    private const string Extension = ".ai";

    /// <summary>Decodes UTF-8, putting U+FFFD in place of each invalid sequence (Unicode's maximal subparts).</summary>
    private static readonly UTF8Encoding Utf8NoMark = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

    private static readonly byte[] ByteOrderMark = [0xEF, 0xBB, 0xBF];

    /// <summary>S2.3: a file the folder holds as main.ai, in any case (main.ai, Main.ai, MAIN.AI).</summary>
    internal static bool IsEntryFile(string fileName)
        => string.Equals(fileName, ProjectFiles.EntryFileName, StringComparison.OrdinalIgnoreCase);

    /// <summary>S2. ArgumentNullException for null input, items, names or contents; ArgumentException for two identical names.</summary>
    public static LoadedProject Load(IEnumerable<FoundFile> found)
    {
        ArgumentNullException.ThrowIfNull(found);

        var byName = new SortedDictionary<string, FoundFile>(StringComparer.Ordinal);
        foreach (var file in found)
        {
            ArgumentNullException.ThrowIfNull(file, nameof(found));
            ArgumentNullException.ThrowIfNull(file.Name, nameof(found));
            ArgumentNullException.ThrowIfNull(file.Content, nameof(found));
            if (!byName.TryAdd(file.Name, file))
            {
                throw new ArgumentException($"The file {file.Name} is listed twice.", nameof(found));
            }
        }

        // Everything below goes through the names in ordinal order, so the listing order never matters.
        var aiFiles = byName.Keys.Where(name => name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)).ToArray();
        var files = new Dictionary<string, string>(StringComparer.Ordinal);
        var diskNames = new Dictionary<string, string>(StringComparer.Ordinal);
        var ignored = new List<IgnoredFile>();
        var notUtf8 = new List<string>();
        var readOnly = new List<string>();

        // S2.7: a file that could not be read is ignored, and is no candidate under S2.3 or S2.4.
        var unreadable = aiFiles.Where(name => !byName[name].Readable).ToArray();
        ignored.AddRange(unreadable.Select(name => new IgnoredFile(name, "it could not be read")));
        var readable = aiFiles.Where(name => byName[name].Readable).ToArray();

        void Take(string diskName, string projectName)
        {
            files[projectName] = Decode(byName[diskName].Content, out var replaced);
            diskNames[projectName] = diskName;
            if (replaced)
            {
                notUtf8.Add(diskName);
            }
        }

        // S2.3: the exact spelling wins, otherwise the first in ordinal order.
        var entries = readable.Where(IsEntryFile).ToArray();
        var entry = entries.Contains(ProjectFiles.EntryFileName) ? ProjectFiles.EntryFileName : entries.FirstOrDefault();
        if (entry is null)
        {
            files[ProjectFiles.EntryFileName] = ProjectFiles.SampleMainSource;
            // The sample must never overwrite a main.ai that is there but could not be read (S2.7).
            if (unreadable.Any(IsEntryFile))
            {
                readOnly.Add(ProjectFiles.EntryFileName);
            }
        }
        else
        {
            Take(entry, ProjectFiles.EntryFileName);
            ignored.AddRange(entries.Where(name => name != entry)
                .Select(name => new IgnoredFile(name, $"{entry} is the file loaded as {ProjectFiles.EntryFileName}")));
        }

        // S2.4: a class file is loaded only under the very name New File would give it.
        foreach (var name in readable.Where(name => !IsEntryFile(name)))
        {
            var named = ProjectFiles.NameNewFile(name, files.Keys.Order(StringComparer.Ordinal).ToArray());
            if (named.IsValid && named.FileName == name)
            {
                Take(name, name);
            }
            else
            {
                ignored.Add(new IgnoredFile(name, named.IsValid ? $"New File would name it {named.FileName}" : named.Problem!));
            }
        }

        ignored.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
        notUtf8.Sort(StringComparer.Ordinal);
        return new LoadedProject(files, ignored, Notice(ignored, notUtf8, readOnly))
        {
            DiskNames = diskNames,
            ReadOnlyFiles = readOnly,
        };
    }

    /// <summary>S4. UTF-8 without a byte-order mark, \n line endings. ArgumentNullException for null.</summary>
    public static byte[] Encode(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Utf8NoMark.GetBytes(NormaliseLineEnds(text));
    }

    /// <summary>
    /// S6. Names in current whose text differs from saved, or that saved does not have, in ordinal order.
    /// ArgumentNullException for null.
    /// </summary>
    public static IReadOnlyList<string> FilesToSave(IReadOnlyDictionary<string, string> saved, IReadOnlyDictionary<string, string> current)
    {
        ArgumentNullException.ThrowIfNull(saved);
        ArgumentNullException.ThrowIfNull(current);

        return current
            .Where(file => !saved.TryGetValue(file.Key, out var text) || !string.Equals(text, file.Value, StringComparison.Ordinal))
            .Select(file => file.Key)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>S2.2: UTF-8 without a leading byte-order mark, \n line ends; replaced is true when bytes were not UTF-8.</summary>
    private static string Decode(byte[] bytes, out bool replaced)
    {
        var start = bytes.AsSpan().StartsWith(ByteOrderMark) ? ByteOrderMark.Length : 0;
        var content = bytes.AsSpan(start);
        replaced = !Utf8.IsValid(content);
        return NormaliseLineEnds(Utf8NoMark.GetString(content));
    }

    private static string NormaliseLineEnds(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

    /// <summary>S7: one line naming each ignored file with its reason, and each file whose bytes were not all UTF-8.</summary>
    private static string? Notice(IReadOnlyList<IgnoredFile> ignored, IReadOnlyList<string> notUtf8, IReadOnlyList<string> readOnly)
    {
        var parts = new List<string>();
        if (ignored.Count > 0)
        {
            parts.Add("Not loaded from the project folder: "
                + string.Join("; ", ignored.Select(file => $"{file.Name} ({file.Reason.TrimEnd('.')})")) + ".");
        }

        if (notUtf8.Count > 0)
        {
            parts.Add($"Not valid UTF-8, unreadable bytes shown as �: {string.Join(", ", notUtf8)}.");
        }

        if (readOnly.Count > 0)
        {
            parts.Add($"{string.Join(", ", readOnly)} shows the sample program and is not saved until the next launch.");
        }

        return parts.Count == 0 ? null : string.Join(" ", parts);
    }
}
