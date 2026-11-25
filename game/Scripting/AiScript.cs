using ProjectH.Scripting.API;
using ProjectH.Scripting.Parser;
using ProjectH.Scripting.Runtime;

namespace ProjectH.Scripting;

/// <summary>
/// Public entry point of the ai language. Contract of specs 001 and 005.
/// </summary>
public static class AiScript
{
    /// <summary>
    /// Runs a program made of main.ai alone: the same as <see cref="RunProject"/> with the single file
    /// "main.ai" -> <paramref name="source"/>.
    /// </summary>
    public static ScriptResult Run(string source, IScriptOutput output, ScriptOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(output);
        return RunProject(new Dictionary<string, string> { [ProjectReader.MainFile] = source }, output, options);
    }

    /// <summary>
    /// Runs a project: file name -> source text, with "main.ai" as the entry point. Only main.ai and the files
    /// it reaches through imports are read: source text -> tokens -> syntax trees, then every class is set up,
    /// imported classes first, and main.ai runs from top to bottom. It stops at the first wait_month() (spec 024 W9): a
    /// success with IsWaiting true, keeping nothing for later.
    /// Whatever is wrong with the program comes back in the result, never as an exception.
    /// With a Lex or Parse error in any file read, nothing runs; with a Runtime error, what was printed before it stays.
    /// The built-in city modules read and change <see cref="ScriptOptions.City"/>: their methods write into it as
    /// they run, and those changes stay whether the run succeeds or stops with a Runtime error.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="files"/> or <paramref name="output"/> is null.</exception>
    /// <exception cref="ArgumentException">A text is null, or there is no "main.ai".</exception>
    public static ScriptResult RunProject(IReadOnlyDictionary<string, string> files, IScriptOutput output, ScriptOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(output);

        // A copy of our own, so file names are compared case-sensitively whatever the caller's dictionary does.
        var sources = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, text) in files)
        {
            sources[name] = text ?? throw new ArgumentException($"The text of the file '{name}' is null.", nameof(files));
        }

        if (!sources.ContainsKey(ProjectReader.MainFile))
        {
            throw new ArgumentException($"A project needs a file named {ProjectReader.MainFile}: it is the program that runs.", nameof(files));
        }

        options ??= new ScriptOptions();
        ScriptRun run;
        try
        {
            run = ScriptRun.Start(sources);
        }
        catch (ScriptException problem)
        {
            return new ScriptResult(Success: false, problem.Error);
        }

        // Without a city of the host's, a fresh all-zero one that is thrown away afterwards.
        return run.Continue(output, options.City ?? new CityState(), options.MaxSteps);
    }

    /// <summary>The keywords and reserved words of the language, for the editor to highlight.</summary>
    public static IReadOnlyList<string> Keywords => Lexer.Keywords.Words;
}
