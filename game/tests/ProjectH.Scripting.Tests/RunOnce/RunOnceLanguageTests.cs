using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Simulation;

namespace ProjectH.Scripting.Tests.RunOnce;

/// <summary>
/// Spec 070 (run_once: a block of one-time instructions in main.ai, run only by a run_once button in the Files card), the
/// language side: AC-1 to AC-4, AC-19 to AC-21, and sentences of rules 1 to 4 that no criterion spells out (named
/// AC&lt;n&gt;_R&lt;k&gt;_..., under the criterion closest to them).
///
/// "Run" and "Apply" are <see cref="ProgramRunner.Run"/> and <see cref="ProgramRunner.Apply"/>, paced by
/// <c>Advance(seconds, output, city)</c> with a fresh <see cref="RunRecording"/> each call (spec 030's conventions); "the
/// button" is <see cref="ProgramRunner.RunOnceBlock"/>. The console lines (<c>Running main.ai once.</c>, <c>Finished.</c>)
/// are the Godot side's (Game/RunOnceGameTests.cs); here the slots and what they print are checked. Every runner and city is
/// the test's own.
/// </summary>
public class RunOnceLanguageTests
{
    private const string Main = "main.ai";

    /// <summary>One slot of game-clock time: 1 / LinesPerSecond.</summary>
    private const double Slot = 0.2;

    /// <summary>AC-2's main.ai.</summary>
    private const string Ac2Main = "print(\"a\")\nrun_once:\n    print(\"s\")\nprint(\"b\")";

    // ------------------------------------------------------------------ helpers

    private static Dictionary<string, string> MainOnly(string source) => new(StringComparer.Ordinal) { [Main] = source };

    private static Dictionary<string, string> Files(params (string Name, string Text)[] files)
    {
        var dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, text) in files)
        {
            dictionary[name] = text;
        }

        return dictionary;
    }

    private static CityState NewCity() => City.Make(c => c.Economy.Budget = 100000);

    private static IReadOnlyList<string> Advance(ProgramRunner runner, double seconds, CityState? city = null)
    {
        var output = new RunRecording();
        runner.Advance(seconds, output, city ?? NewCity());
        return output.Entries;
    }

    private static string Position(ProgramRunner runner)
        => runner.CurrentFile is null && runner.CurrentLine is null
            ? "end"
            : $"{runner.CurrentFile ?? "null"}:{(runner.CurrentLine is int line ? line.ToString() : "null")}";

    /// <summary>One slot at a time until the runner runs nothing (at most <paramref name="limit"/> slots): the position after each, and everything recorded.</summary>
    private static (List<string> Positions, List<string> Recorded) SlotsToTheEnd(ProgramRunner runner, int limit = 50, CityState? city = null)
    {
        city ??= NewCity();
        var positions = new List<string>();
        var recorded = new List<string>();
        for (var i = 0; i < limit && runner.Mode != ProgramMode.None; i++)
        {
            recorded.AddRange(Advance(runner, Slot, city));
            positions.Add(Position(runner));
        }

        return (positions, recorded);
    }

    private static void ShouldBe(IEnumerable<string> actual, string what, params string[] expected)
    {
        var got = actual.ToArray();
        Assert.True(got.SequenceEqual(expected), $"{what}: expected [{string.Join(", ", expected)}], got [{string.Join(", ", got)}].");
    }

    private static void ShouldSucceed(ScriptResult result, string what)
    {
        Assert.NotNull(result);
        Assert.True(result.Success, $"{what}: expected Success true, got false with {result.Error}.");
        Assert.Null(result.Error);
    }

    private static ScriptError ShouldFailWith(ScriptResult result, ScriptErrorKind kind, string what)
    {
        Assert.NotNull(result);
        Assert.False(result.Success, $"{what}: expected Success false with a {kind} error, got Success true.");
        Assert.True(result.Error is not null, $"{what}: expected a {kind} error, got Error null.");
        Assert.True(result.Error!.Kind == kind, $"{what}: expected a {kind} error, got {result.Error}.");
        return result.Error;
    }

    /// <summary>AiScript.RunProject of the files: its result and what it printed.</summary>
    private static (ScriptResult Result, IReadOnlyList<string> Printed) RunProject(Dictionary<string, string> files, CityState? city = null)
    {
        var output = new RunRecording();
        var result = AiScript.RunProject(files, output, new ScriptOptions(City: city ?? NewCity()));
        return (result, output.Entries);
    }

    // ------------------------------------------------------------------ AC-1 The keyword

    [Fact]
    public void AC1_Keywords_contains_run_once()
    {
        Assert.Contains("run_once", AiScript.Keywords);
    }

    [Fact]
    public void AC1_Keywords_has_23_words_each_once()
    {
        var keywords = AiScript.Keywords;

        Assert.Equal(23, keywords.Count);
        Assert.Equal(23, keywords.Distinct(StringComparer.Ordinal).Count());
    }

    // ------------------------------------------------------------------ AC-2, AC-3 Run and Apply skip the block

    [Fact]
    public void AC2_Run_prints_a_and_b_with_slots_main_1_main_4_and_the_end()
    {
        var runner = new ProgramRunner();
        ShouldSucceed(runner.Run(MainOnly(Ac2Main)), "Run of AC-2's main.ai");

        var (positions, recorded) = SlotsToTheEnd(runner);

        ShouldBe(recorded, "What the Run printed", "a", "b");
        ShouldBe(positions, "The position after each slot of the Run", $"{Main}:1", $"{Main}:4", "end");
    }

    [Fact]
    public void AC3_Apply_prints_a_b_three_times_in_three_passes_and_never_s()
    {
        var runner = new ProgramRunner();
        ShouldSucceed(runner.Apply(MainOnly(Ac2Main)), "Apply of AC-2's main.ai");
        var city = NewCity();

        // Three slots per pass: line 1, line 4, the end of the pass.
        var recorded = Advance(runner, 9 * Slot, city);

        ShouldBe(recorded, "What three passes of Apply printed", "a", "b", "a", "b", "a", "b");
        Assert.Equal(ProgramMode.Always, runner.Mode);
    }

    /// <summary>R3: "the header and its lines take no slot ... and its lines are never highlighted by those passes".</summary>
    [Fact]
    public void AC3_R3_no_slot_of_an_Apply_pass_is_on_the_header_or_a_line_of_the_block()
    {
        var runner = new ProgramRunner();
        ShouldSucceed(runner.Apply(MainOnly("run_once:\n    print(\"s\")\n    print(\"t\")\nprint(\"m\")")), "Apply");
        var city = NewCity();

        var positions = new List<string>();
        var recorded = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            recorded.AddRange(Advance(runner, Slot, city));
            positions.Add(Position(runner));
        }

        ShouldBe(recorded, "What three passes printed", "m", "m", "m");
        ShouldBe(positions, "The position after each slot", $"{Main}:4", "end", $"{Main}:4", "end", $"{Main}:4", "end");
    }

    /// <summary>R3: a block with a loop that never ends and a wait_month() is skipped all the same.</summary>
    [Fact]
    public void AC3_R3_a_block_that_would_never_end_is_skipped_by_Run()
    {
        var runner = new ProgramRunner();
        ShouldSucceed(runner.Run(MainOnly("run_once:\n    while true:\n        wait_month()\nprint(\"after\")")), "Run");

        var (positions, recorded) = SlotsToTheEnd(runner);

        ShouldBe(recorded, "What the Run printed", "after");
        ShouldBe(positions, "The position after each slot", $"{Main}:4", "end");
    }

    // ------------------------------------------------------------------ AC-4 Checked with the rest, never run

    [Fact]
    public void AC4_a_Parse_error_inside_the_block_fails_Run_at_main_2()
    {
        var runner = new ProgramRunner();

        var error = ShouldFailWith(runner.Run(MainOnly("run_once:\n    print(\"s\"")), ScriptErrorKind.Parse, "Run");

        Assert.Equal(Main, error.File);
        Assert.Equal(2, error.Line);
        Assert.Equal(ProgramMode.None, runner.Mode);
    }

    [Fact]
    public void AC4_a_Parse_error_inside_the_block_fails_Apply_at_main_2()
    {
        var runner = new ProgramRunner();

        var error = ShouldFailWith(runner.Apply(MainOnly("run_once:\n    print(\"s\"")), ScriptErrorKind.Parse, "Apply");

        Assert.Equal(Main, error.File);
        Assert.Equal(2, error.Line);
        Assert.Equal(ProgramMode.None, runner.Mode);
    }

    [Fact]
    public void AC4_a_line_of_the_block_that_would_divide_by_zero_never_runs_in_a_Run()
    {
        var runner = new ProgramRunner();
        ShouldSucceed(runner.Run(MainOnly("run_once:\n    print(1 / 0)\nprint(\"x\")")), "Run");
        var city = NewCity();
        var output = new RunRecording();

        for (var i = 0; i < 10 && runner.Mode != ProgramMode.None; i++)
        {
            runner.Advance(Slot, output, city);
        }

        ShouldBe(output.Entries, "What the Run recorded", "x");
        Assert.Empty(output.Errors);
        Assert.Equal(ProgramMode.None, runner.Mode);
    }

    // ------------------------------------------------------------------ AC-21 AiScript.RunProject skips it too

    [Fact]
    public void AC21_RunProject_on_AC2s_main_prints_a_and_b_only()
    {
        var (result, printed) = RunProject(MainOnly(Ac2Main));

        ShouldSucceed(result, "RunProject of AC-2's main.ai");
        ShouldBe(printed, "What RunProject printed", "a", "b");
    }

    [Fact]
    public void AC21_R3_RunProject_changes_nothing_in_the_city_from_the_block()
    {
        var city = NewCity();
        city.Housing.BuildingCount = 4;

        var (result, printed) = RunProject(MainOnly("import Housing\nrun_once:\n    Housing.expand()\nprint(Housing.building_count)"), city);

        ShouldSucceed(result, "RunProject");
        ShouldBe(printed, "What RunProject printed", "4");
        Assert.Equal(4, city.Housing.BuildingCount);
    }

    [Fact]
    public void AC21_R3_RunProject_reports_a_Parse_error_inside_the_block()
    {
        var (result, printed) = RunProject(MainOnly("print(\"x\")\nrun_once:\n    print(\"s\""));

        var error = ShouldFailWith(result, ScriptErrorKind.Parse, "RunProject");
        Assert.Equal(3, error.Line);
        Assert.Empty(printed);
    }

    // ------------------------------------------------------------------ AC-19 Where run_once may not stand

    /// <summary>AC-19's projects: a label, then main.ai, then the other files as name, text pairs.</summary>
    public static TheoryData<string, string, string, string> MisplacedRunOnce => new()
    {
        { "in a class file, before the class", "import Bank\nprint(\"x\")", "Bank.ai", "run_once:\n    print(1)\nclass Bank:\n    var a = 1" },
        { "in a class file, in the class body", "import Bank\nprint(\"x\")", "Bank.ai", "class Bank:\n    var a = 1\n    run_once:\n        print(1)" },
        { "in a class file, in a method", "import Bank\nprint(\"x\")", "Bank.ai", "class Bank:\n    var a = 1\n    function f():\n        run_once:\n            print(1)" },
        { "indented inside an if", "print(\"x\")\nif true:\n    run_once:\n        print(1)", "", "" },
        { "indented inside a while", "print(\"x\")\nwhile false:\n    run_once:\n        print(1)", "", "" },
        { "indented inside a for", "print(\"x\")\nfor i in range(2):\n    run_once:\n        print(1)", "", "" },
        { "indented inside a function", "print(\"x\")\nfunction f():\n    run_once:\n        print(1)", "", "" },
        { "indented inside another run_once", "print(\"x\")\nrun_once:\n    run_once:\n        print(1)", "", "" },
        { "two run_once blocks", "print(\"x\")\nrun_once:\n    print(1)\nrun_once:\n    print(2)", "", "" },
        { "run_once without the colon", "print(\"x\")\nrun_once\n    print(1)", "", "" },
        { "run_once with brackets", "print(\"x\")\nrun_once():\n    print(1)", "", "" },
        { "a line after the colon", "print(\"x\")\nrun_once: print(1)", "", "" },
        { "no indented line after it", "print(\"x\")\nrun_once:", "", "" },
        { "only an indented comment line after it", "print(\"x\")\nrun_once:\n    # set up the city", "", "" },
        { "a variable named run_once", "print(\"x\")\nvar run_once = 1", "", "" },
        { "a function named run_once", "print(\"x\")\nfunction run_once():\n    return 1", "", "" },
    };

    [Theory]
    [MemberData(nameof(MisplacedRunOnce))]
    public void AC19_RunProject_fails_with_a_Parse_error_naming_run_once_and_prints_nothing(string label, string main, string otherName, string otherText)
    {
        var files = otherName == "" ? MainOnly(main) : Files((Main, main), (otherName, otherText));

        var (result, printed) = RunProject(files);

        var error = ShouldFailWith(result, ScriptErrorKind.Parse, $"RunProject, {label}");
        Assert.True(error.Message.Contains("run_once", StringComparison.Ordinal),
            $"RunProject, {label}: the Parse error's message does not contain run_once: \"{error.Message}\" ({error.File}:{error.Line}).");
        Assert.True(printed.Count == 0, $"RunProject, {label}: printed [{string.Join(", ", printed)}]; nothing runs.");
    }

    [Theory]
    [MemberData(nameof(MisplacedRunOnce))]
    public void AC19_Run_and_the_button_fail_with_the_Parse_error_naming_run_once_and_start_nothing(string label, string main, string otherName, string otherText)
    {
        var files = otherName == "" ? MainOnly(main) : Files((Main, main), (otherName, otherText));
        var runner = new ProgramRunner();

        var run = ShouldFailWith(runner.Run(files), ScriptErrorKind.Parse, $"Run, {label}");
        Assert.Contains("run_once", run.Message, StringComparison.Ordinal);
        Assert.Equal(ProgramMode.None, runner.Mode);

        var click = ShouldFailWith(runner.RunOnceBlock(files), ScriptErrorKind.Parse, $"RunOnceBlock, {label}");
        Assert.Contains("run_once", click.Message, StringComparison.Ordinal);
        Assert.Equal(ProgramMode.None, runner.Mode);
        ShouldBe(Advance(runner, 1), $"Advance(1) after both failed, {label}");
    }

    [Fact]
    public void AC19_a_class_file_holding_run_once_gives_its_error_in_that_file()
    {
        var (result, _) = RunProject(Files((Main, "import Bank\nprint(\"x\")"), ("Bank.ai", "class Bank:\n    var a = 1\n    run_once:\n        print(1)")));

        var error = ShouldFailWith(result, ScriptErrorKind.Parse, "RunProject");
        Assert.Equal("Bank.ai", error.File);
    }

    /// <summary>Rule 1: "a block of only comments is the same Parse error as an empty one, at the run_once: line".</summary>
    [Theory]
    [InlineData("print(\"x\")\nrun_once:", 2)]
    [InlineData("print(\"x\")\nrun_once:\n    # set up the city", 2)]
    [InlineData("print(\"x\")\nrun_once:\n    # set up the city\n\n    # and more\nprint(\"y\")", 2)]
    [InlineData("print(\"x\")\nrun_once:\n\nprint(\"y\")", 2)]
    public void AC19_R1_an_empty_or_comment_only_block_is_a_Parse_error_at_the_run_once_line(string main, int line)
    {
        var (result, _) = RunProject(MainOnly(main));

        var error = ShouldFailWith(result, ScriptErrorKind.Parse, $"RunProject of {main.Replace("\n", " / ")}");
        Assert.Equal(Main, error.File);
        Assert.Equal(line, error.Line);
    }

    [Fact]
    public void AC19_R1_a_comment_only_block_gives_the_same_message_as_an_empty_one()
    {
        var (empty, _) = RunProject(MainOnly("print(\"x\")\nrun_once:"));
        var (comments, _) = RunProject(MainOnly("print(\"x\")\nrun_once:\n    # set up the city"));

        var a = ShouldFailWith(empty, ScriptErrorKind.Parse, "Empty block");
        var b = ShouldFailWith(comments, ScriptErrorKind.Parse, "Comment-only block");
        Assert.Equal(a.Message, b.Message);
    }

    /// <summary>Rule 1: "Nothing but a comment may follow the :".</summary>
    [Fact]
    public void AC19_R1_a_comment_after_the_colon_is_allowed()
    {
        var (result, printed) = RunProject(MainOnly("run_once: # first set-up\n    print(\"s\")\nprint(\"m\")"));

        ShouldSucceed(result, "RunProject with a comment after run_once:");
        ShouldBe(printed, "What RunProject printed", "m");
    }

    /// <summary>
    /// Rule 2: "using run_once as a name (variable, function, parameter, member, loop variable, file), is a Parse error too".
    /// Only AC-19's two cases (var, function) must name run_once in the message; these must be Parse errors.
    /// </summary>
    [Theory]
    [InlineData("a parameter", "function f(run_once):\n    return 1\nprint(\"x\")", "", "")]
    [InlineData("a loop variable", "print(\"x\")\nfor run_once in range(2):\n    print(1)", "", "")]
    [InlineData("an assignment", "print(\"x\")\nrun_once = 1", "", "")]
    [InlineData("an attribute", "import Bank\nprint(\"x\")", "Bank.ai", "class Bank:\n    var run_once = 1")]
    [InlineData("a method", "import Bank\nprint(\"x\")", "Bank.ai", "class Bank:\n    var a = 1\n    function run_once():\n        return 1")]
    [InlineData("a file imported by that name", "import run_once\nprint(\"x\")", "", "")]
    public void AC19_R2_run_once_as_a_name_is_a_Parse_error(string label, string main, string otherName, string otherText)
    {
        var files = otherName == "" ? MainOnly(main) : Files((Main, main), (otherName, otherText));

        var (result, printed) = RunProject(files);

        ShouldFailWith(result, ScriptErrorKind.Parse, $"RunProject, run_once as {label}");
        Assert.Empty(printed);
    }

    /// <summary>Rule 2: allowed "after the import lines like any other statement": first, between lines, last.</summary>
    [Theory]
    [InlineData("run_once:\n    print(\"s\")\nprint(\"m\")")]
    [InlineData("import Housing\nrun_once:\n    print(\"s\")\nprint(\"m\")")]
    [InlineData("print(\"m\")\nrun_once:\n    print(\"s\")")]
    [InlineData("function f():\n    return 1\nrun_once:\n    print(\"s\")\nprint(\"m\")")]
    public void AC19_R2_one_block_at_the_top_level_of_main_ai_is_allowed_anywhere_after_the_imports(string main)
    {
        var (result, printed) = RunProject(MainOnly(main));

        ShouldSucceed(result, $"RunProject of {main.Replace("\n", " / ")}");
        ShouldBe(printed, "What RunProject printed", "m");
    }

    /// <summary>Rule 4: "return in it is the usual 'outside a function' error".</summary>
    [Fact]
    public void AC19_R4_return_in_the_block_is_the_usual_outside_a_function_error()
    {
        var (usual, _) = RunProject(MainOnly("print(\"x\")\nreturn 1"));
        var (inBlock, printed) = RunProject(MainOnly("print(\"x\")\nrun_once:\n    return 1"));

        var expected = ShouldFailWith(usual, ScriptErrorKind.Parse, "Setup: return at the top level");
        var error = ShouldFailWith(inBlock, ScriptErrorKind.Parse, "return in the run_once block");
        Assert.Equal(expected.Message, error.Message);
        Assert.Equal(3, error.Line);
        Assert.Empty(printed);
    }

    // ------------------------------------------------------------------ AC-20 import after the block

    [Fact]
    public void AC20_an_import_after_the_block_is_the_usual_Parse_error_for_Run()
    {
        var (usual, _) = RunProject(MainOnly("print(\"s\")\nimport Housing"));
        var expected = ShouldFailWith(usual, ScriptErrorKind.Parse, "Setup: an import after a line");
        var runner = new ProgramRunner();

        var error = ShouldFailWith(runner.Run(MainOnly("run_once:\n    print(\"s\")\nimport Housing")), ScriptErrorKind.Parse, "Run");

        Assert.Equal(expected.Message, error.Message);
        Assert.Equal(Main, error.File);
        Assert.Equal(3, error.Line);
    }

    [Fact]
    public void AC20_an_import_after_the_block_is_the_usual_Parse_error_for_the_button()
    {
        var (usual, _) = RunProject(MainOnly("print(\"s\")\nimport Housing"));
        var expected = ShouldFailWith(usual, ScriptErrorKind.Parse, "Setup: an import after a line");
        var runner = new ProgramRunner();

        var error = ShouldFailWith(runner.RunOnceBlock(MainOnly("run_once:\n    print(\"s\")\nimport Housing")), ScriptErrorKind.Parse, "RunOnceBlock");

        Assert.Equal(expected.Message, error.Message);
        Assert.Equal(3, error.Line);
        Assert.Equal(ProgramMode.None, runner.Mode);
    }
}
