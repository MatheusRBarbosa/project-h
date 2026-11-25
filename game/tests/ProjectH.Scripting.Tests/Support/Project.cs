namespace ProjectH.Scripting.Tests;

/// <summary>
/// How every criterion of spec 005 (classes, files and imports) is checked: the files go through
/// <see cref="AiScript.RunProject"/> with an <see cref="IScriptOutput"/> that records each WriteLine call, on a
/// thread of its own exactly like <see cref="Script.Run"/> (default stack size, 10-second deadline).
///
/// A file is a (name, text) pair. Files are handed over in the order written, which is also the order the
/// failure report lists them in; the spec does not let the order of the dictionary matter.
/// </summary>
public static class Project
{
    /// <summary>Runs the project with default options.</summary>
    public static RunOutcome Run(params (string Name, string Text)[] files) => Run(files, options: null);

    /// <summary>Runs the project. Null options are the default options.</summary>
    public static RunOutcome Run(IReadOnlyList<(string Name, string Text)> files, ScriptOptions? options, string? label = null)
    {
        var dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, text) in files)
        {
            dictionary.Add(name, text);
        }

        var listed = files.Select(file => new KeyValuePair<string, string?>(file.Name, file.Text)).ToArray();
        var main = dictionary.TryGetValue("main.ai", out var mainText) ? mainText : "";

        return Script.RunOnOwnThread(
            output => AiScript.RunProject(dictionary, output, options),
            "AiScript.RunProject",
            culture: null,
            (printed, result) => new RunOutcome(label, main, options, printed, result, listed));
    }

    /// <summary>A file of the project: <c>File("Traffic.ai", text)</c>.</summary>
    public static (string Name, string Text) File(string name, string text) => (name, text);

    /// <summary>"main.ai" with this text.</summary>
    public static (string Name, string Text) MainFile(string text) => ("main.ai", text);

    /// <summary>
    /// Checks AC-24 for a failing run: Error.File is one of the project's files, Error.Line is within that file
    /// (1 for an empty file), Error.Column is 1 or more, and Error.Message is not empty and does not contain
    /// Error.File + ":" + Error.Line.
    /// </summary>
    public static List<string> ErrorFieldProblems(RunOutcome outcome)
    {
        var problems = new List<string>();
        var error = outcome.Result?.Error;
        if (error is null)
        {
            problems.Add("Expected a non-null Error.");
            return problems;
        }

        var files = outcome.Files ?? [new KeyValuePair<string, string?>("main.ai", outcome.Source)];
        var file = files.FirstOrDefault(pair => string.Equals(pair.Key, error.File, StringComparison.Ordinal));
        if (file.Key is null)
        {
            problems.Add($"Expected Error.File to be the name of one of the project's files ({string.Join(", ", files.Take(6).Select(pair => pair.Key))}{(files.Count > 6 ? ", …" : "")}), but it is \"{error.File}\".");
        }
        else
        {
            var lineCount = (file.Value ?? "").Count(c => c == '\n') + 1;
            if (error.Line < 1 || error.Line > lineCount)
            {
                problems.Add($"Expected Error.Line between 1 and {lineCount} (the lines of {file.Key}), but it is {error.Line}.");
            }
        }

        if (error.Column < 1)
        {
            problems.Add($"Expected Error.Column >= 1, but it is {error.Column}.");
        }

        if (string.IsNullOrEmpty(error.Message))
        {
            problems.Add("Expected Error.Message not to be empty.");
        }
        else if (error.Message.Contains($"{error.File}:{error.Line}", StringComparison.Ordinal))
        {
            problems.Add($"Expected Error.Message not to contain its own position \"{error.File}:{error.Line}\".");
        }

        return problems;
    }
}

/// <summary>
/// The files spec 005 names in "How to read them": "with Traffic.ai" (AC-1), "with Bank.ai" (AC-8), and the
/// Counter.ai of AC-2 that AC-3 reuses. Sources are listings: every line ends with "\n".
/// </summary>
public static class SpecFiles
{
    public static readonly (string Name, string Text) Traffic = Project.File("Traffic.ai", Script.Listing(
        "class Traffic:",
        "    var speed = 3",
        "    function describe():",
        "        return \"speed \" + this.speed"));

    public static readonly (string Name, string Text) Counter = Project.File("Counter.ai", Script.Listing(
        "class Counter:",
        "    var count = 0",
        "    function bump(by):",
        "        this.count = this.count + by",
        "        return this.count"));

    public static readonly (string Name, string Text) Bank = Project.File("Bank.ai", Script.Listing(
        "class Bank:",
        "    private var balance = 100",
        "    public var name = \"city bank\"",
        "    private function fee():",
        "        return 5",
        "    function withdraw(amount):",
        "        this.balance = this.balance - amount - this.fee()",
        "        return this.balance"));

    /// <summary>AC-2's main.ai.</summary>
    public static readonly (string Name, string Text) CounterMain = Project.MainFile(Script.Listing(
        "import Counter",
        "Counter.bump(2)",
        "Counter.count = Counter.count + 10",
        "print(Counter.bump(1), Counter.count)",
        "Counter.count = \"many\"",
        "print(Counter.count)"));

    /// <summary>AC-3's A.ai and B.ai: two classes that both import Counter.</summary>
    public static readonly (string Name, string Text) AddsOne = Project.File("A.ai", Script.Listing(
        "import Counter",
        "class A:",
        "    function add():",
        "        Counter.bump(1)"));

    public static readonly (string Name, string Text) AddsHundred = Project.File("B.ai", Script.Listing(
        "import Counter",
        "class B:",
        "    function add():",
        "        Counter.bump(100)"));

    public static readonly (string Name, string Text) DiamondMain = Project.MainFile(Script.Listing(
        "import A",
        "import B",
        "import Counter",
        "A.add()",
        "B.add()",
        "A.add()",
        "print(Counter.count)"));
}
