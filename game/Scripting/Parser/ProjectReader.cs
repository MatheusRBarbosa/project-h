using ProjectH.Scripting.API;
using ProjectH.Scripting.Lexer;

namespace ProjectH.Scripting.Parser;

/// <summary>
/// Reads a project: main.ai and every class file it reaches through imports, directly or through other files.
/// Files nobody reaches are never read. Imports are followed depth-first from main.ai, in the order they are
/// written, with a stack of its own rather than recursion, so a chain of thousands of imports cannot exhaust
/// the thread's stack. Unknown and circular imports are Parse errors at the name of the import. An import of a
/// built-in city module (<see cref="CityModules"/>) is not a file and is not followed.
/// </summary>
internal static class ProjectReader
{
    public const string MainFile = "main.ai";
    public const string Extension = ".ai";

    /// <summary>
    /// The files reached from main.ai in set-up order: every class after the classes it imports, each once,
    /// and main.ai last. <paramref name="sources"/> maps file name to text, compared case-sensitively.
    /// </summary>
    public static IReadOnlyList<ScriptFile> Read(IReadOnlyDictionary<string, string> sources, IReadOnlyCollection<string> builtinNames)
    {
        var main = ScriptParser.ParseMain(ScriptLexer.Tokenize(sources[MainFile], MainFile), MainFile, builtinNames);

        var ordered = new List<ScriptFile>();
        var finished = new HashSet<string>(StringComparer.Ordinal);
        var path = new List<Following>();     // the files being followed, main.ai first
        var onPath = new Dictionary<string, int>(StringComparer.Ordinal); // class name -> index in path

        path.Add(new Following(main));
        while (path.Count > 0)
        {
            var current = path[^1];
            if (current.NextImport == current.File.Imports.Count)
            {
                path.RemoveAt(path.Count - 1);
                if (current.File.Class is { } finishedClass)
                {
                    onPath.Remove(finishedClass.Name.Text);
                    finished.Add(finishedClass.Name.Text);
                }

                ordered.Add(current.File);
                continue;
            }

            var import = current.File.Imports[current.NextImport++];
            var name = import.Text;

            // A built-in module needs no file and no set-up; a player file of the same name is never read.
            if (finished.Contains(name) || CityModules.IsModule(name))
            {
                continue;
            }

            if (onPath.TryGetValue(name, out var index))
            {
                throw Circular(import, path, index);
            }

            onPath.Add(name, path.Count);
            path.Add(new Following(ReadClass(import, sources, builtinNames)));
        }

        return ordered;
    }

    private static ScriptFile ReadClass(Token import, IReadOnlyDictionary<string, string> sources, IReadOnlyCollection<string> builtinNames)
    {
        var name = import.Text;
        if (name + Extension == MainFile)
        {
            throw Error(import, $"'{name}' cannot be imported: it is the program that runs, not a class.");
        }

        var file = name + Extension;
        if (!sources.TryGetValue(file, out var source))
        {
            var module = CityModules.ByName.Keys.FirstOrDefault(module => string.Equals(module, name, StringComparison.OrdinalIgnoreCase));
            var hint = module is null ? "" : $" Did you mean the built-in module '{module}'?";
            throw Error(import, $"There is no class named '{name}' to import: the project has no file {file}. Upper and lower case matter.{hint}");
        }

        return ScriptParser.ParseClass(ScriptLexer.Tokenize(source, file), file, name, builtinNames);
    }

    /// <summary>The import <paramref name="import"/> names the file at <paramref name="index"/> in the path, which is still being followed.</summary>
    private static ScriptException Circular(Token import, List<Following> path, int index)
    {
        var name = import.Text;
        var importer = path[^1].File.Class!.Name.Text;
        if (name == importer)
        {
            return Error(import, $"This import is circular: {importer} cannot import itself.");
        }

        // The circle, from the class imported here round to it again: A -> B -> C -> A. Long ones are shortened.
        var circle = path.Skip(index).Select(step => step.File.Class!.Name.Text).Append(name).ToList();
        var shown = circle.Count <= 6
            ? string.Join(" -> ", circle)
            : string.Join(" -> ", circle.Take(3)) + " -> ... -> " + string.Join(" -> ", circle.TakeLast(2));
        return Error(import, $"This import is circular: {shown}. {name} already imports {importer}, directly or through other classes, so {importer} cannot import {name}.");
    }

    private static ScriptException Error(Token token, string message) => new(ScriptErrorKind.Parse, message, token);

    /// <summary>A file whose imports are being followed, and the next one to follow.</summary>
    private sealed class Following(ScriptFile file)
    {
        public ScriptFile File { get; } = file;

        public int NextImport { get; set; }
    }
}
