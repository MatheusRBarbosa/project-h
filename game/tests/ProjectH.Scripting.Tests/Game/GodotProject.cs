using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// The Godot side of the game (scenes, theme, project settings, assets) is not a C# library the tests can
// reference. It is checked in two ways:
//
// - by reading the files under game/ (GameFiles), for what a criterion says about files;
// - by running the headless check scripts in game/tests/godot/ (GodotChecks), for what a criterion says
//   about the running game. Each check of a script is shown as one xUnit test with the same name.
//
// The Godot-backed tests carry the trait Category=Godot. They need bash, the Godot .NET build that
// game/tools/godot.sh points to (GODOT4_MONO overrides it), and a built game assembly (`dotnet build game/ProjectH.sln`,
// which `dotnet test game/ProjectH.sln` does first). Before anything else they run Godot's headless
// import once (`--import`), so assets added since the last import are imported; that is the same command
// the project documents, and like it, it writes Godot's own files (.godot/, *.import).
// Every Godot run here has user data, config and cache folders of its own (HeadlessGodot.Run), so none touches the
// player's user:// folder, where the game keeps the player's code since spec 010.
// To leave the Godot-backed tests out: dotnet test game/ProjectH.sln --filter "Category!=Godot".
// To run the language tests alone:     dotnet test game/ProjectH.sln --filter "FullyQualifiedName!~Tests.Game".

/// <summary>The files of the Godot project, found from where the tests run.</summary>
internal static class GameFiles
{
    /// <summary>The <c>game/</c> folder: the Godot project root, the folder holding <c>project.godot</c>.</summary>
    public static string Root { get; } = FindRoot();

    /// <summary>The absolute path of a file or folder given relative to <c>game/</c>, with forward slashes.</summary>
    public static string PathOf(string relativePath)
        => Path.GetFullPath(Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar)));

    /// <summary>
    /// The files under a folder of <c>game/</c>, as paths relative to <c>game/</c> with forward slashes,
    /// sorted. Empty when the folder does not exist.
    /// </summary>
    public static IReadOnlyList<string> FilesUnder(string relativeFolder)
    {
        var folder = PathOf(relativeFolder);
        if (!Directory.Exists(folder))
        {
            return [];
        }

        return Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Select(Relative)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// The files that belong to the Godot project: everything under <c>game/</c> except Godot's cache,
    /// build output and the folders Godot is told to skip (Scripting, tests, tools).
    /// </summary>
    public static IReadOnlyList<string> GodotProjectFiles()
    {
        string[] skipped = [".godot", "Scripting", "tests", "tools", "bin", "obj"];
        var folders = Directory.EnumerateDirectories(Root)
            .Where(folder => !skipped.Contains(Path.GetFileName(folder), StringComparer.OrdinalIgnoreCase));

        return Directory.EnumerateFiles(Root)
            .Concat(folders.SelectMany(folder => Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)))
            .Select(Relative)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    public static string Relative(string absolutePath)
        => Path.GetRelativePath(Root, absolutePath).Replace(Path.DirectorySeparatorChar, '/');

    private static string FindRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "project.godot")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException(
            $"No project.godot was found in any folder above {AppContext.BaseDirectory}: the tests must run from inside game/.");
    }
}

/// <summary>What one run of Godot printed and how it ended.</summary>
internal sealed record GodotRun(string Arguments, int? ExitCode, IReadOnlyList<string> Output)
{
    /// <summary>False when the run was stopped because it did not end in time.</summary>
    public bool Finished => ExitCode is not null;

    /// <summary>
    /// A line Godot marks as an error (<c>ERROR:</c>, <c>USER ERROR:</c>), a script error
    /// (<c>SCRIPT ERROR:</c>, <c>USER SCRIPT ERROR:</c>) or an unhandled C# exception. Warnings are not errors.
    /// </summary>
    private static readonly Regex ErrorLine = new(@"^\s*(USER )?(SCRIPT )?ERROR:|(?i:unhandled exception)", RegexOptions.Compiled);

    /// <summary>The error lines of the output, as spec 003 AC-22 defines "error".</summary>
    public IReadOnlyList<string> Errors => Output.Where(line => ErrorLine.IsMatch(line)).ToArray();

    /// <summary>The output with the lines of the check protocol left out, shortened to what fits a test message.</summary>
    public string Describe(int maxLines = 40)
    {
        var lines = Output.Where(line => !line.StartsWith("##", StringComparison.Ordinal) && line.Trim().Length > 0).ToArray();
        var text = new StringBuilder();
        text.AppendLine($"godot {Arguments}");
        text.AppendLine(Finished ? $"Exit code: {ExitCode}" : "Stopped: it did not end in time.");
        text.AppendLine(lines.Length == 0 ? "Output: (nothing besides the check results)" : "Output:");
        foreach (var line in lines.Take(maxLines))
        {
            text.AppendLine($"  {line}");
        }

        if (lines.Length > maxLines)
        {
            text.AppendLine($"  … ({lines.Length - maxLines} more lines)");
        }

        return text.ToString();
    }
}

/// <summary>Runs the game's Godot headless, through <c>game/tools/godot.sh</c>, the one place that knows where Godot is.</summary>
internal static class HeadlessGodot
{
    /// <summary>A Godot run that has not ended after this long is stopped and fails its tests instead of hanging the suite.</summary>
    public static readonly TimeSpan Deadline = TimeSpan.FromSeconds(120);

    /// <summary>The colour codes Godot adds to some of its lines.</summary>
    private static readonly Regex AnsiColour = new(@"\x1B\[[0-9;]*m", RegexOptions.Compiled);

    private static readonly Lazy<GodotRun> LazyImport = new(ImportAssets);

    private static readonly Lazy<GodotRun> LazySmokeRun = new(() =>
    {
        _ = Import;
        return Run("--quit-after", "60");
    });

    /// <summary>
    /// The headless import of the project's assets, run once per test run and before any other Godot run,
    /// so the checks never see assets that were added or changed but not imported yet.
    /// What is returned is an import of a project whose assets were already imported: see <see cref="ImportAssets"/>.
    /// </summary>
    public static GodotRun Import => LazyImport.Value;

    /// <summary>The project started headless and left to run 60 frames. Run once per test run, after the import.</summary>
    public static GodotRun SmokeRun => LazySmokeRun.Value;

    /// <summary>
    /// Spec 003 AC-22: the very first import after assets are added is not judged, because Godot loads the
    /// project theme before it has imported the fonts the theme uses and prints errors once. So an import
    /// that prints errors is run a second time, and the second run is the one that counts.
    /// </summary>
    private static GodotRun ImportAssets()
    {
        var run = Run("--import");
        return run.Errors.Count == 0 ? run : Run("--import");
    }

    /// <summary>
    /// Runs <c>godot --headless --path game</c> followed by <paramref name="arguments"/>.
    /// Every run gets a fresh, empty folder of its own, deleted afterwards, and Godot's per-user folders are pointed
    /// inside it: on Linux Godot puts <c>user://</c> under <c>$XDG_DATA_HOME</c>, the editor's settings under
    /// <c>$XDG_CONFIG_HOME</c> and its cache under <c>$XDG_CACHE_HOME</c>; on Windows all of it is under
    /// <c>%APPDATA%</c>. All four variables are set (see <see cref="Isolate"/>). Since spec 010
    /// the game reads and writes the player's code in <c>user://project</c>; this way no test run, the headless run
    /// of the main scene included, ever reads or writes the player's real save, or anything else of the player's
    /// in <c>user://</c>. The import then runs with the editor's default settings.
    /// </summary>
    public static GodotRun Run(params string[] arguments)
    {
        var appData = Path.Combine(Path.GetTempPath(), "ProjectH-tests", "userdata-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(appData);
            return Start(arguments, appData);
        }
        finally
        {
            try
            {
                Directory.Delete(appData, recursive: true);
                Directory.Delete(Path.GetDirectoryName(appData)!);
            }
            catch (IOException)
            {
                // Left in the temporary folder (or the shared parent is still in use); never the player's.
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }

    private static GodotRun Start(string[] arguments, string appData)
    {
        var wrapper = GameFiles.PathOf("tools/godot.sh");
        var start = new ProcessStartInfo(wrapper)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = GameFiles.Root,
        };

        Isolate(start, appData);

        string[] all = ["--headless", "--path", GameFiles.Root, .. arguments];
        foreach (var argument in all)
        {
            start.ArgumentList.Add(argument);
        }

        var shown = "--headless --path game " + string.Join(' ', arguments);
        var output = new List<string>();
        void Collect(object sender, DataReceivedEventArgs received)
        {
            if (received.Data is not null)
            {
                lock (output)
                {
                    output.Add(AnsiColour.Replace(received.Data, ""));
                }
            }
        }

        using var process = new Process { StartInfo = start };
        process.OutputDataReceived += Collect;
        process.ErrorDataReceived += Collect;

        try
        {
            process.Start();
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException(
                $"Could not start {wrapper}: {exception.Message}. The Godot-backed tests need it to exist and be executable (chmod +x), with bash on PATH.",
                exception);
        }

        process.StandardInput.Close();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        if (!process.WaitForExit(Deadline))
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            lock (output)
            {
                return new GodotRun(shown, ExitCode: null, output.ToArray());
            }
        }

        // The overload without a timeout also waits for the last output lines to be delivered.
        process.WaitForExit();
        lock (output)
        {
            return new GodotRun(shown, process.ExitCode, output.ToArray());
        }
    }

    /// <summary>
    /// Points every folder Godot keeps per user into <paramref name="root"/>: <c>XDG_DATA_HOME</c> (<c>user://</c>,
    /// under <c>godot/app_userdata/</c>), <c>XDG_CONFIG_HOME</c> (editor settings) and <c>XDG_CACHE_HOME</c> (editor
    /// cache) on Linux and the BSDs, <c>APPDATA</c> on Windows. Godot only reads the XDG variables when they hold an
    /// absolute path, which these do.
    /// </summary>
    private static void Isolate(ProcessStartInfo start, string root)
    {
        foreach (var (variable, folder) in new[]
                 {
                     ("XDG_DATA_HOME", "data"),
                     ("XDG_CONFIG_HOME", "config"),
                     ("XDG_CACHE_HOME", "cache"),
                     ("APPDATA", "appdata"),
                 })
        {
            var path = Path.Combine(root, folder);
            Directory.CreateDirectory(path);
            start.Environment[variable] = path;
        }
    }
}

/// <summary>
/// The results of one headless check script of <c>game/tests/godot/</c>. The script is run once per test
/// run, the first time one of its checks is asked for.
/// </summary>
internal sealed class GodotChecks
{
    private static readonly ConcurrentDictionary<string, Lazy<GodotChecks>> Scripts = new(StringComparer.Ordinal);

    private readonly string _script;
    private readonly GodotRun _run;
    private readonly Dictionary<string, (bool Passed, string Problems)> _results = new(StringComparer.Ordinal);

    private GodotChecks(string script)
    {
        _script = script;
        _ = HeadlessGodot.Import;
        _run = HeadlessGodot.Run("--script", script);

        // One line per check: ##CHECK|<name>|PASS| or ##CHECK|<name>|FAIL|<problem> ;; <problem> …
        foreach (var line in _run.Output)
        {
            var parts = line.Split('|', 4);
            if (parts.Length == 4 && parts[0] == "##CHECK")
            {
                _results[parts[1]] = (parts[2] == "PASS", parts[3]);
            }
        }
    }

    /// <summary>The checks of a script, given as a <c>res://</c> path.</summary>
    public static GodotChecks Of(string script)
        => Scripts.GetOrAdd(script, path => new Lazy<GodotChecks>(() => new GodotChecks(path))).Value;

    /// <summary>The names of the checks the script reported a result for.</summary>
    public IReadOnlyCollection<string> Reported => _results.Keys;

    /// <summary>
    /// Everything Godot printed while running the script. Standard output and standard error are merged as they
    /// arrive, so a line cannot be placed exactly between the lines of one check.
    /// </summary>
    public IReadOnlyList<string> Output => _run.Output;

    /// <summary>The whole run, for messages.</summary>
    public string Describe() => _run.Describe();

    /// <summary>Fails the test unless the script ran the check with this name and it passed.</summary>
    public void ShouldPass(string check)
    {
        if (!_results.TryGetValue(check, out var result))
        {
            Assert.Fail(
                $"The check {check} did not report a result: {_script} has no such check, or the run ended before reaching it.\n\n"
                + _run.Describe());
        }

        if (!result.Passed)
        {
            var problems = result.Problems.Split(" ;; ", StringSplitOptions.RemoveEmptyEntries);
            Assert.Fail(
                $"{check} ({_script}): the running game is not what the criterion states:\n"
                + string.Concat(problems.Select(problem => $"  - {problem}\n")));
        }
    }
}
