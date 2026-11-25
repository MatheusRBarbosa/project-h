using System.Globalization;
using System.Runtime.ExceptionServices;
using System.Text;

namespace ProjectH.Scripting.Tests;

// The support types live in the tests' own namespace on purpose: a name declared here always wins
// over a type or namespace the implementation may add later under ProjectH.Scripting.

/// <summary>
/// How every criterion of spec 001 is checked: the program goes through <see cref="AiScript.Run"/>
/// with an <see cref="IScriptOutput"/> that records each WriteLine call.
/// </summary>
public static class Script
{
    /// <summary>
    /// A run that has not returned after this long fails its test instead of hanging the suite.
    /// It is the "returns within 10 seconds" of AC-50 and the "Run returns" of AC-48.
    /// </summary>
    public static readonly TimeSpan ReturnDeadline = TimeSpan.FromSeconds(10);

    /// <summary>A source listing as the spec shows it: every line, the last one included, ends with "\n".</summary>
    public static string Listing(params string[] lines) => string.Concat(lines.Select(line => line + "\n"));

    /// <summary>A table row of the spec whose lines are separated by "/": joined with "\n", no line ending after the last line.</summary>
    public static string Joined(params string[] lines) => string.Join("\n", lines);

    /// <summary>Runs the program. Null options are the default options.</summary>
    public static RunOutcome Run(string source, ScriptOptions? options = null, string? label = null)
        => RunOnOwnThread(source, options, culture: null, label);

    /// <summary>
    /// Runs the program while <paramref name="cultureName"/> is the current culture.
    /// The culture is set only on the thread created for this run, and restored on it before the thread
    /// ends, so it cannot reach the calling test or any test running in parallel.
    /// </summary>
    public static RunOutcome RunWithCulture(string cultureName, string source, string? label = null)
        => RunOnOwnThread(source, options: null, CultureInfo.GetCultureInfo(cultureName), label);

    private static RunOutcome RunOnOwnThread(string source, ScriptOptions? options, CultureInfo? culture, string? label)
        => RunOnOwnThread(
            output => AiScript.Run(source, output, options),
            "AiScript.Run",
            culture,
            (printed, result) => new RunOutcome(label, source, options, printed, result));

    /// <summary>
    /// Runs <paramref name="run"/> on a thread created for it, with the default stack size, and waits at most
    /// <see cref="ReturnDeadline"/>. Every run of the language tests (spec 001, 004 and 005) goes through here,
    /// so they all run on the same kind of thread.
    /// </summary>
    internal static RunOutcome RunOnOwnThread(
        Func<IScriptOutput, ScriptResult> run,
        string what,
        CultureInfo? culture,
        Func<IReadOnlyList<string>, ScriptResult?, RunOutcome> outcome)
    {
        var output = new RecordingOutput();
        ScriptResult? result = null;
        ExceptionDispatchInfo? thrown = null;

        var thread = new Thread(() =>
        {
            var previousCulture = CultureInfo.CurrentCulture;
            try
            {
                if (culture is not null)
                {
                    CultureInfo.CurrentCulture = culture;
                }

                result = run(output);
            }
            catch (Exception exception)
            {
                thrown = ExceptionDispatchInfo.Capture(exception);
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        })
        {
            IsBackground = true,
            Name = what,
        };

        thread.Start();
        if (!thread.Join(ReturnDeadline))
        {
            var unfinished = outcome(output.Snapshot(), null);
            Assert.Fail(unfinished.Describe([$"{what} did not return within {ReturnDeadline.TotalSeconds:0} seconds."]));
        }

        thrown?.Throw();
        return outcome(output.Snapshot(), result);
    }
}

/// <summary>Records every WriteLine call, in order.</summary>
public sealed class RecordingOutput : IScriptOutput
{
    private readonly List<string> _lines = [];

    public void WriteLine(string text)
    {
        lock (_lines)
        {
            _lines.Add(text);
        }
    }

    public IReadOnlyList<string> Snapshot()
    {
        lock (_lines)
        {
            return _lines.ToArray();
        }
    }
}

/// <summary>
/// What one run did: the strings passed to WriteLine and the returned result.
/// The Should… methods follow "How to read them" in spec 001 and report every mismatch at once,
/// together with the source, the output and the result.
/// </summary>
public sealed class RunOutcome
{
    private const int MaxListedLines = 12;

    internal RunOutcome(
        string? label,
        string source,
        ScriptOptions? options,
        IReadOnlyList<string> printed,
        ScriptResult? result,
        IReadOnlyList<KeyValuePair<string, string?>>? files = null)
    {
        Label = label;
        Source = source;
        Options = options;
        Printed = printed;
        Result = result;
        Files = files;
    }

    public string? Label { get; }

    /// <summary>The source of a single-file run; for a project (spec 005), the text of main.ai.</summary>
    public string Source { get; }

    /// <summary>Spec 005: the files of a project run, in the order given; null for a single-file run.</summary>
    public IReadOnlyList<KeyValuePair<string, string?>>? Files { get; }

    public ScriptOptions? Options { get; }

    /// <summary>The strings passed to WriteLine, in order.</summary>
    public IReadOnlyList<string> Printed { get; }

    public ScriptResult? Result { get; }

    /// <summary>"Succeeds": Success == true and Error == null.</summary>
    public RunOutcome ShouldSucceed() => Verify(SuccessProblems());

    /// <summary>"Prints: …" with no "Fails": exactly these WriteLine calls, in order, and the run succeeds.</summary>
    public RunOutcome ShouldSucceedPrinting(params string[] expected)
        => Verify([.. PrintProblems(expected), .. SuccessProblems()]);

    /// <summary>
    /// "Fails with K at line L": Success == false, Error.Kind == K, Error.Line == L.
    /// A null <paramref name="kind"/>, <paramref name="line"/>, <paramref name="column"/> or
    /// <paramref name="prints"/> means the criterion does not state it, so it is not asserted.
    /// Message parts are compared ignoring case.
    /// </summary>
    public RunOutcome ShouldFail(
        ScriptErrorKind? kind,
        int? line,
        int? column = null,
        string[]? messageContains = null,
        string[]? prints = null,
        string? file = null,
        string[]? messageDoesNotContain = null)
    {
        var problems = new List<string>();
        if (prints is not null)
        {
            problems.AddRange(PrintProblems(prints));
        }

        problems.AddRange(FailureProblems(kind, line, column, messageContains ?? []));

        // Spec 005: "Fails with K in F": Error.File == F. Null: not asserted.
        if (file is not null && Result?.Error is { } error && !string.Equals(error.File, file, StringComparison.Ordinal))
        {
            problems.Add($"Expected Error.File == {Literal(file)}, but it is {Literal(error.File)}.");
        }

        foreach (var part in messageDoesNotContain ?? [])
        {
            if (Result?.Error?.Message is { } message && message.Contains(part, StringComparison.OrdinalIgnoreCase))
            {
                problems.Add($"Expected Error.Message not to contain {Literal(part)} (ignoring case).");
            }
        }

        return Verify(problems);
    }

    /// <summary>Fails the test if there is any problem, showing the whole outcome.</summary>
    public RunOutcome Verify(IReadOnlyCollection<string> problems)
    {
        if (problems.Count > 0)
        {
            Assert.Fail(Describe(problems));
        }

        return this;
    }

    private List<string> SuccessProblems()
    {
        var problems = new List<string>();
        if (Result is null)
        {
            problems.Add("AiScript.Run returned null.");
            return problems;
        }

        if (!Result.Success)
        {
            problems.Add("Expected the run to succeed (Success == true), but Success is false.");
        }

        if (Result.Error is not null)
        {
            problems.Add("Expected Error == null.");
        }

        return problems;
    }

    private List<string> FailureProblems(ScriptErrorKind? kind, int? line, int? column, string[] messageContains)
    {
        var problems = new List<string>();
        if (Result is null)
        {
            problems.Add("AiScript.Run returned null.");
            return problems;
        }

        if (Result.Success)
        {
            problems.Add("Expected the run to fail (Success == false), but Success is true.");
        }

        var error = Result.Error;
        if (error is null)
        {
            problems.Add("Expected a non-null Error.");
            return problems;
        }

        if (kind is not null && error.Kind != kind)
        {
            problems.Add($"Expected Error.Kind == {kind}, but it is {error.Kind}.");
        }

        if (line is not null && error.Line != line)
        {
            problems.Add($"Expected Error.Line == {line}, but it is {error.Line}.");
        }

        if (column is not null && error.Column != column)
        {
            problems.Add($"Expected Error.Column == {column}, but it is {error.Column}.");
        }

        foreach (var part in messageContains)
        {
            if (error.Message is null || !error.Message.Contains(part, StringComparison.OrdinalIgnoreCase))
            {
                problems.Add($"Expected Error.Message to contain {Literal(part)} (ignoring case).");
            }
        }

        return problems;
    }

    private List<string> PrintProblems(string[] expected)
    {
        var problems = new List<string>();
        if (Printed.SequenceEqual(expected, StringComparer.Ordinal))
        {
            return problems;
        }

        var problem = new StringBuilder();
        problem.Append(expected.Length == 0
            ? "Expected no WriteLine call"
            : $"Expected exactly {expected.Length} WriteLine call(s): {List(expected)}");
        problem.Append($", but there were {Printed.Count}.");

        var common = Math.Min(expected.Length, Printed.Count);
        for (var i = 0; i < common; i++)
        {
            if (!string.Equals(expected[i], Printed[i], StringComparison.Ordinal))
            {
                problem.Append($" First difference at call {i + 1}: expected {Literal(expected[i])}, got {Literal(Printed[i])}.");
                break;
            }
        }

        problems.Add(problem.ToString());
        return problems;
    }

    internal string Describe(IReadOnlyCollection<string> problems)
    {
        var text = new StringBuilder();
        text.AppendLine(Label is null ? "The run is not what the criterion states:" : $"{Label}: the run is not what the criterion states:");
        foreach (var problem in problems)
        {
            text.AppendLine($"  - {problem}");
        }

        text.AppendLine();
        if (Files is null)
        {
            text.AppendLine($"Source as a C# string: {Literal(Source)}");
            AppendListing(text, Source);
        }
        else
        {
            const int maxListedFiles = 6;
            text.AppendLine($"Project of {Files.Count} file(s), run with AiScript.RunProject:");
            foreach (var (name, fileText) in Files.Take(maxListedFiles))
            {
                text.AppendLine($"  {name} as a C# string: {Literal(fileText)}");
                if (fileText is not null)
                {
                    AppendListing(text, fileText);
                }
            }

            if (Files.Count > maxListedFiles)
            {
                text.AppendLine($"  … ({Files.Count - maxListedFiles} more files)");
            }
        }

        text.AppendLine($"Options: {(Options is null ? "default" : $"MaxSteps = {Options.MaxSteps}")}");
        text.AppendLine($"WriteLine calls ({Printed.Count}): {List(Printed)}");
        text.Append("Result: ");
        text.Append(Result switch
        {
            null => "none",
            { Error: null } => $"Success = {Result.Success}, Error = null",
            { Error: var error } => $"Success = {Result.Success}, Error = {error.Kind} in {Literal(error.File)} at line {error.Line}, column {error.Column}: {Literal(error.Message)}",
        });
        return text.ToString();
    }

    private static void AppendListing(StringBuilder text, string source)
    {
        var lines = source.Split('\n');
        if (lines[^1].Length == 0)
        {
            // The source is empty or ends with a line ending: there is no line after it to show.
            lines = lines[..^1];
        }

        for (var i = 0; i < Math.Min(lines.Length, MaxListedLines); i++)
        {
            text.AppendLine($"  {i + 1,3} | {lines[i].Replace("\t", "<TAB>").Replace("\r", "<CR>")}");
        }

        if (lines.Length > MaxListedLines)
        {
            text.AppendLine($"      | … ({lines.Length - MaxListedLines} more lines)");
        }
    }

    private static string List(IReadOnlyList<string> lines)
    {
        if (lines.Count == 0)
        {
            return "(none)";
        }

        var shown = string.Join(", ", lines.Take(MaxListedLines).Select(Literal));
        return lines.Count > MaxListedLines ? $"{shown}, … ({lines.Count - MaxListedLines} more)" : shown;
    }

    /// <summary>The text as a C# string literal, so tabs, line endings and quotes are visible.</summary>
    private static string Literal(string? text)
    {
        if (text is null)
        {
            return "null";
        }

        const int maxLength = 600;
        var shown = text.Length > maxLength ? text[..maxLength] : text;
        var literal = "\"" + Visible(shown).Replace("\n", "\\n") + "\"";
        return text.Length > maxLength ? $"{literal}… ({text.Length} characters)" : literal;
    }

    /// <summary>One line of text with backslashes, quotes, tabs and carriage returns escaped.</summary>
    private static string Visible(string text) => text
        .Replace("\\", "\\\\")
        .Replace("\"", "\\\"")
        .Replace("\t", "\\t")
        .Replace("\r", "\\r");
}
