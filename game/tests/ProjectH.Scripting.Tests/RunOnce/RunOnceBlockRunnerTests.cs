using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Simulation;

namespace ProjectH.Scripting.Tests.RunOnce;

/// <summary>
/// Spec 070, the run_once button as the program runner sees it: <see cref="ProgramRunner.RunOnceBlock"/> and
/// <see cref="ProgramMode.RunOnceBlock"/>. AC-5 to AC-16 and AC-27, the parts the runner decides (the console's lines, the
/// button's words and the save folder are the Godot side's, Game/RunOnceGameTests.cs), and sentences of rules 6 to 9 that
/// no criterion spells out (AC&lt;n&gt;_R&lt;k&gt;_...).
///
/// Spec 030's conventions: "Advance(s)" is <c>runner.Advance(s, output, city)</c> with a fresh <see cref="RunRecording"/>
/// (printed lines as their text, errors as "[Kind error at file:line]"); one slot is 0.2 clock seconds; a position is
/// "file:line", or "end" when the runner has none. The city is a new CityState with Economy.Budget 100000 unless the test
/// says otherwise. Every runner and city is the test's own.
/// </summary>
public class RunOnceBlockRunnerTests
{
    private const string Main = "main.ai";

    private const double Slot = 0.2;

    /// <summary>AC-2's main.ai, which AC-5 clicks.</summary>
    private const string Ac2Main = "print(\"a\")\nrun_once:\n    print(\"s\")\nprint(\"b\")";

    /// <summary>AC-6's Bank.ai: the attribute var balance = 100 and a withdraw(amount) that subtracts and returns the balance.</summary>
    private const string BankClass =
        "class Bank:\n" +
        "    var balance = 100\n" +
        "    function withdraw(amount):\n" +
        "        this.balance = this.balance - amount\n" +
        "        return this.balance";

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

    private static CityState NewCity(Action<CityState>? set = null)
        => City.Make(c =>
        {
            c.Economy.Budget = 100000;
            set?.Invoke(c);
        });

    private static IReadOnlyList<string> Advance(ProgramRunner runner, double seconds, CityState? city = null)
        => AdvanceRecording(runner, seconds, city).Entries;

    private static RunRecording AdvanceRecording(ProgramRunner runner, double seconds, CityState? city = null)
    {
        var output = new RunRecording();
        runner.Advance(seconds, output, city ?? NewCity());
        return output;
    }

    private static string Position(ProgramRunner runner)
        => runner.CurrentFile is null && runner.CurrentLine is null
            ? "end"
            : $"{runner.CurrentFile ?? "null"}:{(runner.CurrentLine is int line ? line.ToString() : "null")}";

    /// <summary>One slot at a time until the runner runs nothing (at most <paramref name="limit"/>): the position after each slot, and everything recorded.</summary>
    private static (List<string> Positions, List<string> Recorded) SlotsToTheEnd(ProgramRunner runner, CityState? city = null, int limit = 50)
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

    /// <summary>A runner on which the button was clicked for <paramref name="files"/>, the click having succeeded.</summary>
    private static ProgramRunner Clicked(Dictionary<string, string> files)
    {
        var runner = new ProgramRunner();
        var result = runner.RunOnceBlock(files);
        ShouldSucceed(result, "Setup: RunOnceBlock");
        return runner;
    }

    private static ProgramRunner Applied(string main)
    {
        var runner = new ProgramRunner();
        ShouldSucceed(runner.Apply(MainOnly(main)), "Setup: Apply");
        return runner;
    }

    private static (ProgramMode Mode, bool Waiting, string Position) State(ProgramRunner runner)
        => (runner.Mode, runner.IsWaiting, Position(runner));

    // ------------------------------------------------------------------ Contract

    [Fact]
    public void Contract_ProgramMode_RunOnceBlock_comes_after_None_Once_and_Always()
    {
        Assert.Equal(
            ["None", "Once", "Always", "RunOnceBlock"],
            Enum.GetNames<ProgramMode>());
    }

    // ------------------------------------------------------------------ AC-5 The click

    [Fact]
    public void AC5_the_click_succeeds_with_Mode_RunOnceBlock_and_runs_nothing_yet()
    {
        var runner = new ProgramRunner();
        var city = NewCity();
        var before = City.Snapshot(city);

        var result = runner.RunOnceBlock(MainOnly(Ac2Main));

        ShouldSucceed(result, "RunOnceBlock of AC-2's main.ai");
        Assert.Equal(ProgramMode.RunOnceBlock, runner.Mode);
        Assert.False(runner.IsWaiting);
        Assert.Null(runner.CurrentFile);
        Assert.Null(runner.CurrentLine);
        var problems = City.AfterwardsProblems(before, city);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC5_the_block_prints_s_in_the_slot_of_main_3_then_an_end_slot_then_nothing_runs()
    {
        var runner = Clicked(MainOnly(Ac2Main));

        var (positions, recorded) = SlotsToTheEnd(runner);

        ShouldBe(recorded, "What the block printed", "s");
        ShouldBe(positions, "The position after each slot", $"{Main}:3", "end");
        Assert.Equal(ProgramMode.None, runner.Mode);
        ShouldBe(Advance(runner, 5), "Advance(5) after the block ended");
    }

    [Fact]
    public void AC5_the_first_slot_runs_0_2_clock_seconds_after_the_click()
    {
        var runner = Clicked(MainOnly(Ac2Main));

        ShouldBe(Advance(runner, 0.1), "Advance(0.1) right after the click");
        Assert.Equal(ProgramMode.RunOnceBlock, runner.Mode);
        ShouldBe(Advance(runner, 0.1), "The next Advance(0.1)", "s");
        Assert.Equal(ProgramMode.RunOnceBlock, runner.Mode);
        Assert.Equal(3, runner.CurrentLine);
    }

    /// <summary>R7: "main.ai's lines outside the block never run", above it included: what they would change stays unchanged.</summary>
    [Fact]
    public void AC5_R7_main_ais_lines_outside_the_block_never_run()
    {
        var city = NewCity(c => c.Housing.BuildingCount = 5);
        var runner = Clicked(MainOnly("import Housing\nHousing.expand()\nrun_once:\n    print(Housing.building_count)\nHousing.expand()"));

        var (_, recorded) = SlotsToTheEnd(runner, city);

        ShouldBe(recorded, "What the block printed", "5");
        Assert.Equal(5, city.Housing.BuildingCount);
    }

    // ------------------------------------------------------------------ AC-6, AC-27 Classes are set up first

    [Fact]
    public void AC6_Bank_ais_attribute_slot_comes_before_main_3_and_90_is_printed()
    {
        var runner = Clicked(Files((Main, "import Bank\nrun_once:\n    print(Bank.withdraw(10))"), ("Bank.ai", BankClass)));

        var (positions, recorded) = SlotsToTheEnd(runner);

        ShouldBe(recorded, "What the block printed", "90");
        // Spec 030 P4: the lines of the method the block's line calls take slots of their own, after the line's.
        ShouldBe(positions, "The position after each slot", "Bank.ai:2", $"{Main}:3", "Bank.ai:4", "Bank.ai:5", "end");
    }

    [Fact]
    public void AC27_classes_reached_through_other_classes_are_set_up_first_B_then_A()
    {
        var files = Files(
            (Main, "import A\nrun_once:\n    print(A.get())"),
            ("A.ai", "import B\nclass A:\n    var a = 1\n    function get():\n        return B.b + this.a"),
            ("B.ai", "class B:\n    var b = 10"));
        var runner = Clicked(files);

        var (positions, recorded) = SlotsToTheEnd(runner);

        ShouldBe(recorded, "What the block printed", "11");
        // Spec 030 P4: then the line of get() the block's line calls.
        ShouldBe(positions, "The position after each slot", "B.ai:2", "A.ai:3", $"{Main}:3", "A.ai:5", "end");
    }

    /// <summary>R7: only the classes main.ai reaches are set up, "exactly as at the start of a Run pass".</summary>
    [Fact]
    public void AC27_R7_a_class_main_ai_does_not_reach_is_not_set_up()
    {
        var files = Files(
            (Main, "import Bank\nrun_once:\n    print(Bank.balance)"),
            ("Bank.ai", BankClass),
            ("Other.ai", "class Other:\n    var x = 1 / 0"));
        var runner = Clicked(files);

        var (positions, recorded) = SlotsToTheEnd(runner);

        ShouldBe(recorded, "What the block printed", "100");
        ShouldBe(positions, "The position after each slot", "Bank.ai:2", $"{Main}:3", "end");
    }

    /// <summary>R7: "attributes top to bottom, one slot each".</summary>
    [Fact]
    public void AC27_R7_each_attribute_takes_one_slot_top_to_bottom()
    {
        var files = Files(
            (Main, "import Pair\nrun_once:\n    print(Pair.first + Pair.second)"),
            ("Pair.ai", "class Pair:\n    var first = 1\n    var second = 2"));
        var runner = Clicked(files);

        var (positions, recorded) = SlotsToTheEnd(runner);

        ShouldBe(recorded, "What the block printed", "3");
        ShouldBe(positions, "The position after each slot", "Pair.ai:2", "Pair.ai:3", $"{Main}:3", "end");
    }

    // ------------------------------------------------------------------ AC-7, AC-8 Once per click, Runtime errors

    [Fact]
    public void AC7_each_click_builds_one_house_and_Apply_never_runs_the_block()
    {
        const string main = "import Housing\nrun_once:\n    Housing.expand()\nprint(Housing.building_count)";
        var city = NewCity(c =>
        {
            c.Housing.BuildingCount = 3;
            c.Economy.Budget = 2 * Tuning.HouseCost + 100;
        });
        var runner = new ProgramRunner();

        ShouldSucceed(runner.RunOnceBlock(MainOnly(main)), "First click");
        SlotsToTheEnd(runner, city);
        Assert.Equal(4, city.Housing.BuildingCount);

        ShouldSucceed(runner.RunOnceBlock(MainOnly(main)), "Second click");
        SlotsToTheEnd(runner, city);
        Assert.Equal(5, city.Housing.BuildingCount);

        ShouldSucceed(runner.Apply(MainOnly(main)), "Apply");
        // Two slots per pass: the print, the end of the pass.
        var printed = Advance(runner, 6 * Slot, city);
        ShouldBe(printed, "What three passes of Apply printed", "5", "5", "5");
        Assert.Equal(5, city.Housing.BuildingCount);
    }

    [Fact]
    public void AC8_a_Runtime_error_is_written_in_its_slot_and_ends_the_block()
    {
        var runner = Clicked(MainOnly("run_once:\n    print(1 / 0)\n    print(\"after\")"));

        var output = AdvanceRecording(runner, 5);

        ShouldBe(output.Entries, "What Advance(5) recorded", $"[Runtime error at {Main}:2]");
        Assert.Single(output.Errors);
        Assert.Equal(ProgramMode.None, runner.Mode);
        Assert.Null(runner.CurrentLine);
        ShouldBe(Advance(runner, 5), "Advance(5) after the error");
    }

    // ------------------------------------------------------------------ AC-9 Scope

    [Fact]
    public void AC9_a_var_of_the_block_is_known_in_the_block()
    {
        var runner = Clicked(MainOnly("run_once:\n    var x = 1\n    print(x)"));

        var (_, recorded) = SlotsToTheEnd(runner);

        ShouldBe(recorded, "What the block printed", "1");
    }

    [Fact]
    public void AC9_a_top_level_variable_of_main_ai_is_the_usual_unknown_name_error_in_the_block()
    {
        var alone = new RunRecording();
        var usual = AiScript.Run("print(n)", alone);
        Assert.True(usual.Error is { Kind: ScriptErrorKind.Runtime }, $"Setup: print(n) alone gives {usual.Error}, not a Runtime error.");
        var runner = Clicked(MainOnly("var n = 5\nrun_once:\n    print(n)"));

        var output = AdvanceRecording(runner, 5);

        Assert.True(output.Errors.Count == 1, $"Expected one error, recorded [{string.Join(", ", output.Entries)}].");
        var error = output.Errors[0];
        Assert.Equal(ScriptErrorKind.Runtime, error.Kind);
        Assert.Equal(Main, error.File);
        Assert.Equal(3, error.Line);
        Assert.Equal(usual.Error!.Message, error.Message);
        Assert.Equal(ProgramMode.None, runner.Mode);
    }

    [Fact]
    public void AC9_a_function_of_main_ai_can_be_called_from_the_block()
    {
        var runner = Clicked(MainOnly("function f():\n    return 7\nrun_once:\n    print(f())"));

        var (_, recorded) = SlotsToTheEnd(runner);

        ShouldBe(recorded, "What the block printed", "7");
    }

    /// <summary>R4: "a function defined below the block can be used too": main.ai's functions are known in the whole file.</summary>
    [Fact]
    public void AC9_R4_a_function_defined_below_the_block_can_be_called_from_it()
    {
        var runner = Clicked(MainOnly("run_once:\n    print(f())\nfunction f():\n    return 8"));

        var (_, recorded) = SlotsToTheEnd(runner);

        ShouldBe(recorded, "What the block printed", "8");
    }

    // ------------------------------------------------------------------ AC-10 wait_month

    [Fact]
    public void AC10_wait_month_in_the_block_waits_for_the_next_month()
    {
        var runner = Clicked(MainOnly("run_once:\n    print(\"s1\")\n    wait_month()\n    print(\"s2\")"));

        ShouldBe(Advance(runner, 1), "Advance(1): print, wait_month", "s1");
        Assert.True(runner.IsWaiting, "After wait_month(): expected IsWaiting true.");
        Assert.Equal(ProgramMode.RunOnceBlock, runner.Mode);
        Assert.Equal(3, runner.CurrentLine);
        ShouldBe(Advance(runner, 5), "Advance(5) while waiting");

        runner.MonthBegan();

        ShouldBe(Advance(runner, Slot), "Advance(0.2) after MonthBegan", "s2");
        ShouldBe(Advance(runner, Slot), "The end slot");
        Assert.Equal(ProgramMode.None, runner.Mode);
    }

    // ------------------------------------------------------------------ AC-11 No block

    [Fact]
    public void AC11_no_block_returns_Success_false_with_Error_null()
    {
        var runner = new ProgramRunner();

        var result = runner.RunOnceBlock(MainOnly("print(\"m\")"));

        Assert.NotNull(result);
        Assert.False(result.Success, "RunOnceBlock of a main.ai with no block: expected Success false.");
        Assert.Null(result.Error);
        Assert.Equal(ProgramMode.None, runner.Mode);
        ShouldBe(Advance(runner, 1), "Advance(1) after the click");
    }

    [Fact]
    public void AC11_no_block_leaves_an_applied_program_with_the_same_mode_line_and_wait()
    {
        var runner = Applied("print(\"a\")\nwait_month()\nprint(\"b\")");
        ShouldBe(Advance(runner, 2 * Slot), "Setup: Advance(0.4): print, wait_month", "a");
        var before = State(runner);
        Assert.Equal((ProgramMode.Always, true, $"{Main}:2"), before);

        var result = runner.RunOnceBlock(MainOnly("print(\"other\")"));

        Assert.False(result.Success);
        Assert.Null(result.Error);
        Assert.Equal(before, State(runner));
        runner.MonthBegan();
        ShouldBe(Advance(runner, Slot), "Advance(0.2) after MonthBegan: the applied program goes on", "b");
    }

    // ------------------------------------------------------------------ AC-12 The check fails

    [Fact]
    public void AC12_a_Parse_error_in_main_ai_is_returned_and_the_applied_program_goes_on()
    {
        var runner = Applied("print(\"a\")\nwait_month()\nprint(\"b\")");
        Advance(runner, 2 * Slot);
        var before = State(runner);

        var result = runner.RunOnceBlock(MainOnly("run_once:\n    print(1"));

        Assert.False(result.Success);
        Assert.True(result.Error is { Kind: ScriptErrorKind.Parse, File: Main, Line: 2 }, $"Expected a Parse error at main.ai:2, got {result.Error}.");
        Assert.Equal(before, State(runner));
        runner.MonthBegan();
        ShouldBe(Advance(runner, Slot), "Advance(0.2) after MonthBegan", "b");
    }

    [Fact]
    public void AC12_a_Parse_error_in_an_imported_file_is_returned_and_the_applied_program_goes_on()
    {
        var runner = Applied("print(\"a\")\nwait_month()\nprint(\"b\")");
        Advance(runner, 2 * Slot);
        var before = State(runner);

        var result = runner.RunOnceBlock(Files(
            (Main, "import Bank\nrun_once:\n    print(Bank.balance)"),
            ("Bank.ai", "class Bank:\n    var balance = (")));

        Assert.False(result.Success);
        Assert.True(result.Error is { Kind: ScriptErrorKind.Parse, File: "Bank.ai" }, $"Expected a Parse error in Bank.ai, got {result.Error}.");
        Assert.Equal(before, State(runner));
    }

    /// <summary>R6: the check comes first: a main.ai with an error and no block is the error, not "no block".</summary>
    [Fact]
    public void AC12_R6_a_failing_check_without_a_block_returns_the_error()
    {
        var runner = new ProgramRunner();

        var result = runner.RunOnceBlock(MainOnly("print(1"));

        Assert.False(result.Success);
        Assert.True(result.Error is { Kind: ScriptErrorKind.Parse, Line: 1 }, $"Expected a Parse error at main.ai:1, got {result.Error}.");
    }

    /// <summary>R6: "tokens and syntax of main.ai and of every file it reaches through import": a file it does not reach is not checked.</summary>
    [Fact]
    public void AC12_R6_a_broken_file_main_ai_does_not_import_does_not_fail_the_click()
    {
        var runner = new ProgramRunner();

        var result = runner.RunOnceBlock(Files((Main, "run_once:\n    print(\"s\")"), ("Broken.ai", "class Broken:\n    var x = (")));

        ShouldSucceed(result, "RunOnceBlock with an unreached broken file");
        ShouldBe(SlotsToTheEnd(runner).Recorded, "What the block printed", "s");
    }

    // ------------------------------------------------------------------ AC-13 The click replaces the applied program

    [Fact]
    public void AC13_a_click_drops_the_applied_program_which_does_not_come_back()
    {
        var runner = Applied("print(\"A\")");
        ShouldBe(Advance(runner, Slot), "Setup: the applied program's first line", "A");

        ShouldSucceed(runner.RunOnceBlock(MainOnly("print(\"A\")\nrun_once:\n    print(\"s\")")), "The click");

        Assert.Equal(ProgramMode.RunOnceBlock, runner.Mode);
        ShouldBe(Advance(runner, 2 * Slot), "Advance(0.4): the block's line, its end slot", "s");
        Assert.Equal(ProgramMode.None, runner.Mode);
        ShouldBe(Advance(runner, 5), "Advance(5) after the block ended: the applied program does not come back");
    }

    /// <summary>R6: "the block starts ... from its first line": leftover time of the program it replaced is not carried over.</summary>
    [Fact]
    public void AC13_R6_the_click_starts_the_count_of_time_from_zero()
    {
        var runner = Applied("print(\"A\")\nprint(\"B\")");
        Advance(runner, 0.15);

        ShouldSucceed(runner.RunOnceBlock(MainOnly("run_once:\n    print(\"s\")")), "The click");

        ShouldBe(Advance(runner, 0.1), "Advance(0.1) after the click");
        ShouldBe(Advance(runner, 0.1), "The next Advance(0.1)", "s");
    }

    // ------------------------------------------------------------------ AC-14, AC-15 Stop, Run and Apply while it plays

    [Fact]
    public void AC14_Stop_while_the_block_plays_ends_it_and_what_it_changed_stays()
    {
        var city = NewCity(c => c.Housing.BuildingCount = 2);
        var runner = Clicked(MainOnly("import Housing\nrun_once:\n    Housing.expand()\n    wait_month()\n    Housing.expand()"));
        Advance(runner, 2 * Slot, city);
        Assert.Equal(3, city.Housing.BuildingCount);

        runner.Stop();

        Assert.Equal(ProgramMode.None, runner.Mode);
        Assert.False(runner.IsWaiting);
        Assert.Null(runner.CurrentLine);
        runner.MonthBegan();
        ShouldBe(Advance(runner, 5, city), "Advance(5) after Stop and MonthBegan");
        Assert.Equal(3, city.Housing.BuildingCount);
    }

    [Fact]
    public void AC15_Run_while_the_block_plays_starts_main_ai_once_in_its_place()
    {
        var files = MainOnly("run_once:\n    print(\"s\")\n    wait_month()\nprint(\"m\")");
        var runner = Clicked(files);
        ShouldBe(Advance(runner, 2 * Slot), "Setup: the block's print and wait_month", "s");

        ShouldSucceed(runner.Run(files), "Run while the block plays");

        Assert.Equal(ProgramMode.Once, runner.Mode);
        Assert.False(runner.IsWaiting);
        var (positions, recorded) = SlotsToTheEnd(runner);
        ShouldBe(recorded, "What the Run printed", "m");
        ShouldBe(positions, "The position after each slot", $"{Main}:4", "end");
    }

    [Fact]
    public void AC15_Apply_while_the_block_plays_starts_the_applied_program_in_its_place()
    {
        var files = MainOnly("run_once:\n    print(\"s\")\n    wait_month()\nprint(\"m\")");
        var runner = Clicked(files);
        Advance(runner, 2 * Slot);

        ShouldSucceed(runner.Apply(files), "Apply while the block plays");

        Assert.Equal(ProgramMode.Always, runner.Mode);
        ShouldBe(Advance(runner, 4 * Slot), "Two passes of the applied program", "m", "m");
    }

    /// <summary>R8: "a second click runs it again, from its first line", also while the first plays.</summary>
    [Fact]
    public void AC15_R8_a_click_while_the_block_waits_starts_it_again_from_its_first_line()
    {
        var files = MainOnly("run_once:\n    print(\"s1\")\n    wait_month()\n    print(\"s2\")");
        var runner = Clicked(files);
        Advance(runner, 2 * Slot);

        ShouldSucceed(runner.RunOnceBlock(files), "A second RunOnceBlock while the first waits");

        Assert.Equal(ProgramMode.RunOnceBlock, runner.Mode);
        Assert.False(runner.IsWaiting);
        ShouldBe(Advance(runner, Slot), "Advance(0.2) after the second click", "s1");
    }

    // ------------------------------------------------------------------ AC-16 A copy of the files at the click

    [Fact]
    public void AC16_the_block_runs_the_texts_given_at_the_click_even_if_the_dictionary_changes_after()
    {
        var files = MainOnly("run_once:\n    print(\"edited\")");
        var runner = Clicked(files);

        files[Main] = "run_once:\n    print(\"changed later\")";

        ShouldBe(SlotsToTheEnd(runner).Recorded, "What the block printed", "edited");
    }
}
