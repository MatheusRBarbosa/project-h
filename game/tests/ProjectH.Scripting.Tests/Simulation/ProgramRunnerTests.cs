using System.Reflection;
using System.Runtime.ExceptionServices;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 030 (the program runner: main.ai runs line by line, once or over and over): AC-1 to AC-19, on the public
/// contract <see cref="ProgramRunner"/> and <see cref="IRunOutput"/>.
///
/// "Advance(s)" is <c>runner.Advance(s, output, city)</c> with a fresh <see cref="RunRecording"/> each call, which keeps
/// printed lines and errors in one ordered list; "records" is what that call recorded. A printed line is recorded as its
/// text, an error as "[Kind error at file:line]". The city is a new CityState with Economy.Budget 100000 unless the test
/// says otherwise. Tests named AC&lt;n&gt;_P&lt;k&gt;_… check a sentence of rule P&lt;k&gt; that the criterion does not
/// spell out, under the criterion closest to it. Every runner and city is the test's own: nothing is shared.
/// </summary>
public class ProgramRunnerTests
{
    private const string Main = "main.ai";

    /// <summary>One slot of game-clock time: 1 / LinesPerSecond.</summary>
    private const double Slot = 0.2;

    /// <summary>An Advance that has not returned after this long fails its test instead of hanging the suite.</summary>
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    // ------------------------------------------------------------------ helpers

    private static Dictionary<string, string> MainOnly(string source) => new(StringComparer.Ordinal) { [Main] = source };

    private static CityState NewCity(Action<CityState>? set = null)
        => City.Make(c =>
        {
            c.Economy.Budget = 100000;
            set?.Invoke(c);
        });

    private static string Err(ScriptErrorKind kind, string file, int line) => $"[{kind} error at {file}:{line}]";

    private static ProgramRunner RunMain(string source) => Started(MainOnly(source), apply: false);

    private static ProgramRunner ApplyMain(string source) => Started(MainOnly(source), apply: true);

    private static ProgramRunner Started(Dictionary<string, string> files, bool apply)
    {
        var runner = new ProgramRunner();
        ShouldSucceed(apply ? runner.Apply(files) : runner.Run(files), apply ? "Setup Apply" : "Setup Run");
        return runner;
    }

    private static void ShouldSucceed(ScriptResult result, string what)
    {
        Assert.NotNull(result);
        Assert.True(result.Success, $"{what}: expected Success true, got false with {result.Error}.");
        Assert.Null(result.Error);
    }

    private static void ShouldFail(ScriptResult result, ScriptErrorKind kind, int line, string what, string file = Main)
    {
        Assert.NotNull(result);
        Assert.False(result.Success, $"{what}: expected Success false with a {kind} error, got Success true.");
        Assert.NotNull(result.Error);
        Assert.True(result.Error!.Kind == kind && result.Error.File == file && result.Error.Line == line,
            $"{what}: expected a {kind} error at {file} line {line}, got {result.Error}.");
    }

    /// <summary>One Advance with a fresh recording: what it recorded, in order.</summary>
    private static IReadOnlyList<string> Advance(ProgramRunner runner, double clockSeconds, CityState? city = null)
        => AdvanceRecording(runner, clockSeconds, city).Entries;

    private static RunRecording AdvanceRecording(ProgramRunner runner, double clockSeconds, CityState? city = null)
    {
        var output = new RunRecording();
        runner.Advance(clockSeconds, output, city ?? NewCity());
        return output;
    }

    /// <summary>An Advance run on a thread of its own, which must return within <see cref="Deadline"/>.</summary>
    private static IReadOnlyList<string> AdvanceWithin(ProgramRunner runner, double clockSeconds, CityState? city = null)
    {
        var output = new RunRecording();
        city ??= NewCity();
        ExceptionDispatchInfo? thrown = null;
        var thread = new Thread(() =>
        {
            try
            {
                runner.Advance(clockSeconds, output, city);
            }
            catch (Exception exception)
            {
                thrown = ExceptionDispatchInfo.Capture(exception);
            }
        })
        {
            IsBackground = true,
            Name = "ProgramRunner.Advance",
        };

        thread.Start();
        Assert.True(thread.Join(Deadline),
            $"Advance({clockSeconds}) did not return within {Deadline.TotalSeconds:0} seconds; it recorded [{string.Join(", ", output.Entries.Take(20))}].");
        thrown?.Throw();
        return output.Entries;
    }

    private static void ShouldRecord(IReadOnlyList<string> recorded, string what, params string[] expected)
        => Assert.True(recorded.SequenceEqual(expected),
            $"{what}: expected [{string.Join(", ", expected)}], got [{string.Join(", ", recorded)}].");

    private static string Position(ProgramRunner runner)
    {
        var file = runner.CurrentFile;
        var line = runner.CurrentLine;
        return file is null && line is null ? "null" : $"{file ?? "null"}:{(line is int l ? l.ToString() : "null")}";
    }

    private static void ShouldBeIdle(ProgramRunner runner, string what)
    {
        var problems = new List<string>();
        if (runner.Mode != ProgramMode.None)
        {
            problems.Add($"Mode {runner.Mode}, expected None");
        }

        if (runner.IsWaiting)
        {
            problems.Add("IsWaiting true, expected false");
        }

        if (runner.CurrentFile is not null || runner.CurrentLine is not null)
        {
            problems.Add($"current position {Position(runner)}, expected null");
        }

        Assert.True(problems.Count == 0, $"{what}: {string.Join("; ", problems)}.");
    }

    /// <summary>
    /// Advances one slot at a time, <paramref name="slots"/> times, on one city: the position after each slot, and what
    /// each slot recorded.
    /// </summary>
    private static (List<string> Positions, List<IReadOnlyList<string>> Recorded) Slots(ProgramRunner runner, int slots, CityState? city = null)
    {
        city ??= NewCity();
        var positions = new List<string>();
        var recorded = new List<IReadOnlyList<string>>();
        for (var i = 0; i < slots; i++)
        {
            recorded.Add(Advance(runner, Slot, city));
            positions.Add(Position(runner));
        }

        return (positions, recorded);
    }

    private static void ShouldBeAt(List<string> positions, string what, params string[] expected)
        => Assert.True(positions.SequenceEqual(expected),
            $"{what}: expected the positions [{string.Join(", ", expected)}], got [{string.Join(", ", positions)}].");

    private static string[] InMain(params int[] lines) => lines.Select(line => $"{Main}:{line}").ToArray();

    // ------------------------------------------------------------------ AC-1 Nothing running

    [Fact]
    public void AC1_a_new_runner_runs_nothing_and_LinesPerSecond_is_5()
    {
        var runner = new ProgramRunner();

        ShouldBeIdle(runner, "A new runner");
        Assert.Equal(5.0, ProgramRunner.LinesPerSecond);
    }

    [Fact]
    public void AC1_Advance_on_a_new_runner_records_nothing_and_leaves_the_city_unchanged()
    {
        var runner = new ProgramRunner();
        var city = NewCity(c =>
        {
            c.Housing.BuildingCount = 2;
            c.Population.Count = 100;
        });
        var before = City.Snapshot(city);

        ShouldRecord(Advance(runner, 10, city), "Advance(10) on a new runner");

        var problems = City.AfterwardsProblems(before, city);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        ShouldBeIdle(runner, "After Advance(10) on a new runner");
    }

    [Fact]
    public void AC1_Stop_and_MonthBegan_on_a_new_runner_change_nothing()
    {
        var runner = new ProgramRunner();

        runner.Stop();
        ShouldBeIdle(runner, "After Stop() on a new runner");
        runner.MonthBegan();
        ShouldBeIdle(runner, "After MonthBegan() on a new runner");
        ShouldRecord(Advance(runner, 1), "Advance(1) after Stop and MonthBegan on a new runner");
    }

    /// <summary>P3: "With nothing running, time is not counted."</summary>
    [Fact]
    public void AC1_P3_time_that_passes_with_nothing_running_is_not_counted()
    {
        var runner = new ProgramRunner();
        Advance(runner, 0.15);

        ShouldSucceed(runner.Run(MainOnly("print(1)")), "Run of print(1)");

        ShouldRecord(Advance(runner, 0.1), "Advance(0.1) after Run, 0.15 having passed before it with nothing running");
        ShouldRecord(Advance(runner, 0.1), "The next Advance(0.1)", "1");
    }

    // ------------------------------------------------------------------ AC-2 Run starts, runs nothing yet

    [Fact]
    public void AC2_Run_succeeds_sets_Mode_Once_and_runs_nothing_yet()
    {
        var runner = new ProgramRunner();
        var city = NewCity(c => c.Housing.BuildingCount = 2);
        var before = City.Snapshot(city);

        var result = runner.Run(MainOnly("print(1)\nprint(2)\nprint(3)"));

        ShouldSucceed(result, "Run of print(1) / print(2) / print(3)");
        Assert.Equal(ProgramMode.Once, runner.Mode);
        Assert.False(runner.IsWaiting);
        Assert.Null(runner.CurrentFile);
        Assert.Null(runner.CurrentLine);
        var problems = City.AfterwardsProblems(before, city);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>P2: "Nothing runs at that moment": Run takes no output, and no slot has passed, so nothing is recorded by the next Advance(0).</summary>
    [Fact]
    public void AC2_P2_Advance_of_zero_after_Run_records_nothing()
    {
        var runner = RunMain("print(1)");

        ShouldRecord(Advance(runner, 0), "Advance(0) right after Run");
        Assert.Null(runner.CurrentLine);
        Assert.Equal(ProgramMode.Once, runner.Mode);
    }

    // ------------------------------------------------------------------ AC-3 The pace

    [Fact]
    public void AC3_one_line_per_slot_of_0_2_clock_seconds_and_leftover_time_carries_over()
    {
        var runner = RunMain("print(1)\nprint(2)\nprint(3)");

        ShouldRecord(Advance(runner, 0.2), "First Advance(0.2)", "1");
        Assert.Equal(Main, runner.CurrentFile);
        Assert.Equal(1, runner.CurrentLine);

        ShouldRecord(Advance(runner, 0.1), "Advance(0.1)");
        ShouldRecord(Advance(runner, 0.1), "The next Advance(0.1)", "2");
        Assert.Equal(2, runner.CurrentLine);

        ShouldRecord(Advance(runner, 0.2), "Third Advance(0.2)", "3");
        Assert.Equal(ProgramMode.Once, runner.Mode);
        Assert.Equal(3, runner.CurrentLine);

        ShouldRecord(Advance(runner, 0.2), "The end-of-pass slot");
        ShouldBeIdle(runner, "After the end-of-pass slot of a Run");
    }

    [Fact]
    public void AC3_Advance_of_1_is_five_slots_and_Advance_of_0_6_is_exactly_three()
    {
        var source = string.Join("\n", Enumerable.Range(1, 10).Select(n => $"print({n})"));
        var runner = RunMain(source);

        ShouldRecord(Advance(runner, 1), "Advance(1)", "1", "2", "3", "4", "5");
        ShouldRecord(Advance(runner, 0.6), "Advance(0.6)", "6", "7", "8");
        Assert.Equal(8, runner.CurrentLine);
    }

    /// <summary>P3: "Counting tolerates rounding", over several calls whose sum is a whole number of slots.</summary>
    [Fact]
    public void AC3_P3_counting_tolerates_rounding_across_calls()
    {
        var source = string.Join("\n", Enumerable.Range(1, 10).Select(n => $"print({n})"));
        var runner = RunMain(source);

        var recorded = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            recorded.AddRange(Advance(runner, 0.1)); // 0.1 six times: 0.6000000000000001 in doubles
        }

        ShouldRecord(recorded, "Advance(0.1) six times", "1", "2", "3");

        recorded.Clear();
        recorded.AddRange(Advance(runner, 0.3));
        recorded.AddRange(Advance(runner, 0.3));
        ShouldRecord(recorded, "Advance(0.3) twice", "4", "5", "6");
    }

    /// <summary>P3: "Starting, replacing or stopping a program resets the leftover to 0."</summary>
    [Fact]
    public void AC3_P3_replacing_a_program_resets_the_leftover_time()
    {
        var runner = RunMain("print(\"A\")");
        ShouldRecord(Advance(runner, 0.15), "Advance(0.15) of the first program");

        ShouldSucceed(runner.Run(MainOnly("print(\"B\")")), "Run of print(\"B\")");

        ShouldRecord(Advance(runner, 0.1), "Advance(0.1) after the replacing Run");
        ShouldRecord(Advance(runner, 0.1), "The next Advance(0.1)", "B");
    }

    [Fact]
    public void AC3_P3_stopping_then_starting_again_counts_from_zero()
    {
        var runner = RunMain("print(\"A\")");
        ShouldRecord(Advance(runner, 0.15), "Advance(0.15) of the first program");
        runner.Stop();

        ShouldSucceed(runner.Apply(MainOnly("print(\"B\")")), "Apply of print(\"B\") after Stop");

        ShouldRecord(Advance(runner, 0.1), "Advance(0.1) after Stop and Apply");
        ShouldRecord(Advance(runner, 0.1), "The next Advance(0.1)", "B");
    }

    // ------------------------------------------------------------------ AC-4 What takes a slot

    [Fact]
    public void AC4_while_and_if_elif_else_conditions_each_take_a_slot()
    {
        var runner = RunMain(string.Join("\n",
            "var i = 0",
            "while i < 2:",
            "    i = i + 1",
            "if i == 5:",
            "    print(\"no\")",
            "elif i == 2:",
            "    print(\"yes\")",
            "else:",
            "    print(\"never\")"));

        var (positions, recorded) = Slots(runner, 9);

        ShouldBeAt(positions, "AC-4 while / if / elif / else", InMain(1, 2, 3, 2, 3, 2, 4, 6, 7));
        for (var i = 0; i < 8; i++)
        {
            ShouldRecord(recorded[i], $"Slot {i + 1}");
        }

        ShouldRecord(recorded[8], "Slot 9", "yes");
        Assert.Equal(ProgramMode.Once, runner.Mode);

        ShouldRecord(Advance(runner, Slot), "Slot 10, the end of the pass");
        ShouldBeIdle(runner, "After the end-of-pass slot");
    }

    [Fact]
    public void AC4_a_for_loop_takes_a_slot_for_each_check_including_the_last()
    {
        var runner = RunMain("for i in range(2):\n    print(i)");

        var (positions, recorded) = Slots(runner, 5);

        ShouldBeAt(positions, "AC-4 for i in range(2)", InMain(1, 2, 1, 2, 1));
        ShouldRecord(recorded.SelectMany(r => r).ToList(), "Slots 1 to 5", "0", "1");
        ShouldRecord(recorded[1], "Slot 2", "0");
        ShouldRecord(recorded[3], "Slot 4", "1");
        Assert.Equal(ProgramMode.Once, runner.Mode);

        ShouldRecord(Advance(runner, Slot), "Slot 6, the end of the pass");
        ShouldBeIdle(runner, "After the end-of-pass slot");
    }

    [Fact]
    public void AC4_comments_blank_lines_and_imports_take_no_slot()
    {
        var runner = RunMain("# note\n\nimport Housing\nprint(1)");

        ShouldRecord(Advance(runner, Slot), "First Advance(0.2)", "1");
        Assert.Equal(Main, runner.CurrentFile);
        Assert.Equal(4, runner.CurrentLine);
    }

    /// <summary>P4: "else takes none": a taken else goes straight from the if condition to its body.</summary>
    [Fact]
    public void AC4_P4_else_takes_no_slot()
    {
        var runner = RunMain("if false:\n    print(\"a\")\nelse:\n    print(\"b\")");

        var (positions, recorded) = Slots(runner, 2);

        ShouldBeAt(positions, "if false / else", InMain(1, 4));
        ShouldRecord(recorded[1], "Slot 2", "b");
        ShouldRecord(Advance(runner, Slot), "Slot 3, the end of the pass");
        ShouldBeIdle(runner, "After the end-of-pass slot");
    }

    /// <summary>P4: "each elif condition that gets checked": an elif after a true if is not checked.</summary>
    [Fact]
    public void AC4_P4_an_elif_after_a_true_if_is_not_checked()
    {
        var runner = RunMain("if true:\n    print(\"a\")\nelif true:\n    print(\"b\")\nprint(\"c\")");

        var (positions, recorded) = Slots(runner, 3);

        ShouldBeAt(positions, "if true / elif", InMain(1, 2, 5));
        ShouldRecord(recorded.SelectMany(r => r).ToList(), "Slots 1 to 3", "a", "c");
    }

    /// <summary>P4: function definitions take no slot; the call takes its slot, then each statement of the body.</summary>
    [Fact]
    public void AC4_P4_function_definitions_take_no_slot_and_the_body_runs_a_slot_per_statement()
    {
        var runner = RunMain(string.Join("\n",
            "function f():",
            "    print(\"a\")",
            "    print(\"b\")",
            "f()",
            "print(\"c\")"));

        var (positions, recorded) = Slots(runner, 4);

        ShouldBeAt(positions, "f() / print(\"c\")", InMain(4, 2, 3, 5));
        ShouldRecord(recorded[0], "Slot 1, the call");
        ShouldRecord(recorded[1], "Slot 2", "a");
        ShouldRecord(recorded[2], "Slot 3", "b");
        ShouldRecord(recorded[3], "Slot 4", "c");
    }

    /// <summary>P4: "reaching the end of main.ai takes one slot of its own": also for an empty program run once.</summary>
    [Fact]
    public void AC4_P4_an_empty_main_run_once_ends_in_its_first_slot()
    {
        var runner = RunMain("");

        Assert.Equal(ProgramMode.Once, runner.Mode);
        ShouldRecord(Advance(runner, Slot), "The only slot of an empty main.ai");
        ShouldBeIdle(runner, "After the end-of-pass slot of an empty main.ai");
    }

    // ------------------------------------------------------------------ AC-5 Files, functions and classes

    private static Dictionary<string, string> BankProject() => new(StringComparer.Ordinal)
    {
        ["Bank.ai"] = "class Bank:\n    var balance = 100\n    function withdraw(a):\n        this.balance = this.balance - a\n        return this.balance",
        [Main] = "import Bank\nprint(Bank.withdraw(10))",
    };

    [Fact]
    public void AC5_class_set_up_calls_and_returns_each_take_their_slot_in_their_own_file()
    {
        var runner = Started(BankProject(), apply: false);

        var (positions, recorded) = Slots(runner, 4);

        ShouldBeAt(positions, "AC-5 Bank project", "Bank.ai:2", "main.ai:2", "Bank.ai:4", "Bank.ai:5");
        ShouldRecord(recorded[0], "Slot 1");
        ShouldRecord(recorded[1], "Slot 2");
        ShouldRecord(recorded[2], "Slot 3");
        ShouldRecord(recorded[3], "Slot 4", "90");
        Assert.Equal(ProgramMode.Once, runner.Mode);

        ShouldRecord(Advance(runner, Slot), "Slot 5, the end of the pass");
        ShouldBeIdle(runner, "After the end-of-pass slot");
    }

    // ------------------------------------------------------------------ AC-6 Apply goes over and over

    [Fact]
    public void AC6_Apply_runs_the_program_over_and_over_with_an_end_slot_between_passes()
    {
        var runner = new ProgramRunner();

        ShouldSucceed(runner.Apply(MainOnly("print(1)")), "Apply of print(1)");
        Assert.Equal(ProgramMode.Always, runner.Mode);
        Assert.Null(runner.CurrentLine);

        ShouldRecord(Advance(runner, 1), "Advance(1): print, end, print, end, print", "1", "1", "1");
        Assert.Equal(ProgramMode.Always, runner.Mode);
        Assert.Equal(1, runner.CurrentLine);
    }

    [Fact]
    public void AC6_an_empty_applied_main_records_nothing_and_Advance_returns()
    {
        var runner = ApplyMain("");

        ShouldRecord(AdvanceWithin(runner, 1), "Advance(1) of an empty applied main.ai");
        Assert.Equal(ProgramMode.Always, runner.Mode);
    }

    /// <summary>P5: the position is null after an end-of-pass slot in Always mode, until the next slot.</summary>
    [Fact]
    public void AC6_P5_the_position_is_null_after_an_end_of_pass_slot_in_Always_mode()
    {
        var runner = ApplyMain("print(1)");

        var (positions, _) = Slots(runner, 3);

        ShouldBeAt(positions, "Apply of print(1): print, end, print", "main.ai:1", "null", "main.ai:1");
        Assert.Equal(ProgramMode.Always, runner.Mode);
    }

    // ------------------------------------------------------------------ AC-7 Every pass starts fresh

    [Fact]
    public void AC7_every_pass_sets_the_classes_up_again()
    {
        var runner = Started(BankProject(), apply: true);

        ShouldRecord(Advance(runner, 2), "Advance(2), two passes of the Bank project", "90", "90");
        Assert.Equal(ProgramMode.Always, runner.Mode);
    }

    /// <summary>P7: "keeps nothing from the pass before": a variable of main.ai starts again.</summary>
    [Fact]
    public void AC7_P7_variables_of_main_start_again_in_every_pass()
    {
        // Slots: var, assignment, print, end.
        var runner = ApplyMain("var n = 0\nn = n + 1\nprint(n)");

        ShouldRecord(Advance(runner, 2.4), "Advance(2.4), three passes", "1", "1", "1");
    }

    /// <summary>P7: "except the city": what a pass changed in the city stays for the next.</summary>
    [Fact]
    public void AC7_P7_the_city_carries_over_from_one_pass_to_the_next()
    {
        var city = NewCity(c => c.Housing.BuildingCount = 0);
        var runner = ApplyMain("import Housing\nHousing.expand()\nprint(Housing.building_count)");

        // Slots per pass: expand, print, end.
        ShouldRecord(Advance(runner, 1.2, city), "Advance(1.2), two passes", "1", "2");
        Assert.Equal(2, city.Housing.BuildingCount);
    }

    // ------------------------------------------------------------------ AC-8 Runtime errors

    private const string DivideByZero = "print(1)\nprint(1 / 0)\nprint(3)";

    [Fact]
    public void AC8_a_Runtime_error_ends_a_Run_and_is_written_in_its_slot()
    {
        var runner = RunMain(DivideByZero);

        var output = AdvanceRecording(runner, 0.4);

        ShouldRecord(output.Entries, "Advance(0.4)", "1", Err(ScriptErrorKind.Runtime, Main, 2));
        Assert.Single(output.Errors);
        ShouldBeIdle(runner, "After the Runtime error of a Run");
        ShouldRecord(Advance(runner, 1), "Advance(1) after the error");
    }

    [Fact]
    public void AC8_a_Runtime_error_in_Apply_starts_a_new_pass_at_the_next_slot()
    {
        var runner = ApplyMain(DivideByZero);

        var error = Err(ScriptErrorKind.Runtime, Main, 2);
        ShouldRecord(Advance(runner, 1.2), "Advance(1.2), 6 slots", "1", error, "1", error, "1", error);
        Assert.Equal(ProgramMode.Always, runner.Mode);
    }

    /// <summary>P5 with P7: the slot that ended in an error ran that line, so the position is on it.</summary>
    [Fact]
    public void AC8_P5_after_an_error_slot_in_Always_mode_the_position_is_the_failing_line()
    {
        var runner = ApplyMain(DivideByZero);

        var (positions, _) = Slots(runner, 3);

        ShouldBeAt(positions, "print(1), the error, the next pass", InMain(1, 2, 1));
    }

    // ------------------------------------------------------------------ AC-9 wait_month

    [Fact]
    public void AC9_wait_month_pauses_until_MonthBegan_and_time_before_it_is_not_counted()
    {
        var runner = RunMain("print(\"a\")\nwait_month()\nprint(\"b\")");

        ShouldRecord(Advance(runner, 0.4), "Advance(0.4)", "a");
        Assert.True(runner.IsWaiting, "After wait_month(): expected IsWaiting true.");
        Assert.Equal(2, runner.CurrentLine);
        Assert.Equal(ProgramMode.Once, runner.Mode);

        ShouldRecord(Advance(runner, 10), "Advance(10) while waiting");
        Assert.True(runner.IsWaiting, "After Advance(10) while waiting: expected IsWaiting still true.");

        Advance(runner, 0.15);
        runner.MonthBegan();
        Assert.False(runner.IsWaiting, "After MonthBegan(): expected IsWaiting false.");

        ShouldRecord(Advance(runner, 0.1), "Advance(0.1) after MonthBegan");
        ShouldRecord(Advance(runner, 0.1), "The next Advance(0.1)", "b");
        Assert.Equal(3, runner.CurrentLine);

        ShouldRecord(Advance(runner, 0.2), "The end-of-pass slot");
        ShouldBeIdle(runner, "After the end of the pass");
    }

    /// <summary>P8: "CurrentLine stays on the wait_month() line while waiting."</summary>
    [Fact]
    public void AC9_P8_the_position_stays_on_wait_month_while_waiting()
    {
        var runner = RunMain("print(\"a\")\nwait_month()\nprint(\"b\")");
        Advance(runner, 0.4);

        Advance(runner, 7);

        Assert.Equal(Main, runner.CurrentFile);
        Assert.Equal(2, runner.CurrentLine);
    }

    /// <summary>P8: time left in the Advance that reached wait_month() is not counted either: the next line is a full slot after MonthBegan.</summary>
    [Fact]
    public void AC9_P8_time_left_in_the_Advance_that_reached_wait_month_is_not_counted()
    {
        var runner = RunMain("print(\"a\")\nwait_month()\nprint(\"b\")");

        ShouldRecord(Advance(runner, 0.5), "Advance(0.5): print, wait_month, 0.1 left", "a");
        Assert.True(runner.IsWaiting);
        runner.MonthBegan();

        ShouldRecord(Advance(runner, 0.1), "Advance(0.1) after MonthBegan");
        ShouldRecord(Advance(runner, 0.1), "The next Advance(0.1)", "b");
    }

    /// <summary>P8: the program goes on "with every variable, loop and call as it was".</summary>
    [Fact]
    public void AC9_P8_a_wait_inside_a_function_goes_on_inside_that_call()
    {
        var runner = RunMain(string.Join("\n",
            "function f():",
            "    print(\"in\")",
            "    wait_month()",
            "    return 5",
            "print(f())"));

        var (positions, recorded) = Slots(runner, 3);
        ShouldBeAt(positions, "print(f()), print(\"in\"), wait_month()", InMain(5, 2, 3));
        ShouldRecord(recorded.SelectMany(r => r).ToList(), "Slots 1 to 3", "in");
        Assert.True(runner.IsWaiting);

        runner.MonthBegan();

        ShouldRecord(Advance(runner, Slot), "The slot after MonthBegan: return 5", "5");
        Assert.Equal(4, runner.CurrentLine);
        ShouldRecord(Advance(runner, Slot), "The end of the pass");
        ShouldBeIdle(runner, "After the end of the pass");
    }

    // ------------------------------------------------------------------ AC-10 MonthBegan is not remembered

    [Fact]
    public void AC10_MonthBegan_before_the_wait_is_not_remembered()
    {
        var runner = RunMain("print(\"x\")\nwait_month()\nprint(\"y\")");

        runner.MonthBegan();
        ShouldRecord(Advance(runner, 0.4), "Advance(0.4) after an early MonthBegan", "x");
        Assert.True(runner.IsWaiting, "Expected the program to wait: the earlier MonthBegan is not remembered.");

        ShouldRecord(Advance(runner, 5), "Advance(5) while waiting");

        runner.MonthBegan();
        ShouldRecord(Advance(runner, 0.2), "Advance(0.2) after MonthBegan", "y");
    }

    // ------------------------------------------------------------------ AC-11 A loop paced by months

    [Fact]
    public void AC11_a_loop_with_wait_month_builds_once_a_month_whatever_the_time_in_between()
    {
        var city = NewCity(c => c.Housing.BuildingCount = 0);
        var runner = ApplyMain("import Housing\nwhile true:\n    Housing.expand()\n    wait_month()");

        for (var month = 1; month <= 3; month++)
        {
            AdvanceWithin(runner, 1, city);
            runner.MonthBegan();
            Assert.True(city.Housing.BuildingCount == month,
                $"After month {month}: expected BuildingCount {month}, got {city.Housing.BuildingCount}.");
        }

        Assert.Equal(ProgramMode.Always, runner.Mode);
    }

    // ------------------------------------------------------------------ AC-12 One at a time

    [Fact]
    public void AC12_Run_replaces_an_applied_program_which_does_not_come_back()
    {
        var runner = ApplyMain("print(\"A\")");
        ShouldRecord(Advance(runner, 0.2), "Advance(0.2) of the applied program", "A");

        ShouldSucceed(runner.Run(MainOnly("print(\"B\")")), "Run of print(\"B\")");
        Assert.Equal(ProgramMode.Once, runner.Mode);

        ShouldRecord(Advance(runner, 0.2), "Advance(0.2) after Run", "B");
        ShouldRecord(Advance(runner, 1), "Advance(1) after B ran");
        ShouldBeIdle(runner, "After the Run ended");
    }

    [Fact]
    public void AC12_Apply_replaces_a_Run_before_any_time_passes()
    {
        var runner = RunMain("print(\"B\")");

        ShouldSucceed(runner.Apply(MainOnly("print(\"A\")")), "Apply of print(\"A\")");

        Assert.Equal(ProgramMode.Always, runner.Mode);
        ShouldRecord(Advance(runner, 0.2), "Advance(0.2) after Apply", "A");
    }

    /// <summary>P2: the dropped program is gone even when it was waiting at wait_month().</summary>
    [Fact]
    public void AC12_P2_starting_a_program_drops_one_that_was_waiting()
    {
        var runner = RunMain("print(\"a\")\nwait_month()\nprint(\"b\")");
        Advance(runner, 0.4);
        Assert.True(runner.IsWaiting);

        ShouldSucceed(runner.Apply(MainOnly("print(\"A\")")), "Apply while waiting");
        Assert.False(runner.IsWaiting, "After Apply: expected IsWaiting false.");
        Assert.Null(runner.CurrentLine);

        runner.MonthBegan();
        ShouldRecord(Advance(runner, 0.4), "Advance(0.4) after Apply and MonthBegan", "A");
    }

    // ------------------------------------------------------------------ AC-13 A failed check changes nothing

    [Fact]
    public void AC13_a_failed_Run_or_Apply_returns_the_Parse_error_and_the_applied_program_goes_on()
    {
        var runner = ApplyMain("print(\"A\")");

        ShouldFail(runner.Run(MainOnly("if 1 > 0")), ScriptErrorKind.Parse, 1, "Run of if 1 > 0");
        ShouldFail(runner.Apply(MainOnly("if 1 > 0")), ScriptErrorKind.Parse, 1, "Apply of if 1 > 0");

        Assert.Equal(ProgramMode.Always, runner.Mode);
        ShouldRecord(Advance(runner, 0.2), "Advance(0.2) after the failed checks", "A");
    }

    [Fact]
    public void AC13_a_failed_Run_on_a_new_runner_leaves_Mode_None()
    {
        var runner = new ProgramRunner();

        ShouldFail(runner.Run(MainOnly("if 1 > 0")), ScriptErrorKind.Parse, 1, "Run of if 1 > 0");

        ShouldBeIdle(runner, "After a failed Run on a new runner");
        ShouldRecord(Advance(runner, 1), "Advance(1) after a failed Run");
    }

    /// <summary>P2: a Lex error fails the check too, and nothing changes.</summary>
    [Fact]
    public void AC13_P2_a_Lex_error_fails_the_check_and_the_program_goes_on()
    {
        var runner = ApplyMain("print(\"A\")");

        ShouldFail(runner.Run(MainOnly("print(1)\nprint(\"abc)")), ScriptErrorKind.Lex, 2, "Run with an unclosed string on line 2");

        Assert.Equal(ProgramMode.Always, runner.Mode);
        ShouldRecord(Advance(runner, 0.2), "Advance(0.2) after the failed Run", "A");
    }

    /// <summary>P2: imports and class file rules are part of the check; the error is in the file it is in.</summary>
    [Fact]
    public void AC13_P2_errors_in_imports_and_imported_files_fail_the_check()
    {
        var runner = new ProgramRunner();

        var missing = runner.Apply(MainOnly("import Nowhere\nprint(1)"));
        Assert.False(missing.Success, "Apply importing a file that does not exist: expected Success false.");
        Assert.NotNull(missing.Error);
        Assert.Equal(ScriptErrorKind.Parse, missing.Error!.Kind);

        var broken = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Bus.ai"] = "class Bus:\nvar x = 1",
            [Main] = "import Bus\nprint(Bus.x)",
        };
        var badlyIndented = runner.Run(broken);
        Assert.False(badlyIndented.Success, "Run importing a badly indented Bus.ai: expected Success false.");
        Assert.NotNull(badlyIndented.Error);
        Assert.True(badlyIndented.Error!.Kind == ScriptErrorKind.Parse && badlyIndented.Error.File == "Bus.ai",
            $"Run importing a badly indented Bus.ai: expected a Parse error in Bus.ai, got {badlyIndented.Error}.");

        ShouldBeIdle(runner, "After two failed checks on a new runner");
    }

    /// <summary>P2: "nothing changes: the program running so far goes on as it was", its leftover time included.</summary>
    [Fact]
    public void AC13_P2_a_failed_check_keeps_the_leftover_time_and_the_position()
    {
        var runner = RunMain("print(1)\nprint(2)");
        ShouldRecord(Advance(runner, 0.3), "Advance(0.3)", "1");

        ShouldFail(runner.Apply(MainOnly("if 1 > 0")), ScriptErrorKind.Parse, 1, "Apply of if 1 > 0");

        Assert.Equal(ProgramMode.Once, runner.Mode);
        Assert.Equal(1, runner.CurrentLine);
        ShouldRecord(Advance(runner, 0.1), "Advance(0.1) after the failed Apply", "2");
    }

    // ------------------------------------------------------------------ AC-14 Stop

    [Fact]
    public void AC14_Stop_drops_the_program_and_keeps_what_it_did_to_the_city()
    {
        var city = NewCity(c => c.Housing.BuildingCount = 0);
        var runner = ApplyMain("import Housing\nHousing.expand()\nprint(\"x\")");

        ShouldRecord(Advance(runner, 0.2, city), "Advance(0.2): expand");
        runner.Stop();

        ShouldBeIdle(runner, "After Stop()");
        Assert.Equal(1, city.Housing.BuildingCount);
        ShouldRecord(Advance(runner, 5, city), "Advance(5) after Stop");
        Assert.Equal(1, city.Housing.BuildingCount);
    }

    [Fact]
    public void AC14_Stop_while_waiting_drops_the_program_for_good()
    {
        var city = NewCity(c => c.Housing.BuildingCount = 0);
        var runner = ApplyMain("import Housing\nHousing.expand()\nwait_month()\nprint(\"x\")");

        ShouldRecord(Advance(runner, 0.4, city), "Advance(0.4): expand, wait_month");
        Assert.True(runner.IsWaiting);
        runner.Stop();

        ShouldBeIdle(runner, "After Stop() while waiting");
        Assert.Equal(1, city.Housing.BuildingCount);

        runner.MonthBegan();
        ShouldBeIdle(runner, "After MonthBegan() following Stop");
        ShouldRecord(Advance(runner, 5, city), "Advance(5) after Stop and MonthBegan");
        Assert.Equal(1, city.Housing.BuildingCount);
    }

    [Fact]
    public void AC14_P9_Stop_twice_does_nothing_more()
    {
        var runner = RunMain("print(1)");
        runner.Stop();
        runner.Stop();

        ShouldBeIdle(runner, "After Stop() twice");
        ShouldRecord(Advance(runner, 1), "Advance(1) after Stop twice");
    }

    // ------------------------------------------------------------------ AC-15 A copy

    [Fact]
    public void AC15_Run_works_on_a_copy_of_the_files()
    {
        var files = MainOnly("print(1)");
        var runner = Started(files, apply: false);

        files[Main] = "print(2)";

        ShouldRecord(Advance(runner, 0.2), "Advance(0.2) after changing the dictionary", "1");
    }

    [Fact]
    public void AC15_Apply_works_on_a_copy_of_the_files_in_every_pass()
    {
        var files = BankProject();
        var runner = Started(files, apply: true);

        files[Main] = "print(2)";
        files["Bank.ai"] = "class Bank:\n    var balance = 0\n    function withdraw(a):\n        return 7";

        ShouldRecord(Advance(runner, 2), "Advance(2), two passes after changing the dictionary", "90", "90");
    }

    // ------------------------------------------------------------------ AC-16 No step limit

    [Fact]
    public void AC16_an_endless_loop_runs_until_stopped_without_a_step_limit()
    {
        var runner = RunMain("var i = 0\nwhile true:\n    i = i + 1");

        ShouldRecord(AdvanceWithin(runner, 1000), "Advance(1000), 5000 slots");

        Assert.Equal(ProgramMode.Once, runner.Mode);
        Assert.True(runner.CurrentLine is 2 or 3, $"Expected the position on line 2 or 3, got {Position(runner)}.");
    }

    [Fact]
    public void AC16_endless_recursion_still_stops_with_the_nested_calls_error()
    {
        var runner = RunMain("function f():\n    f()\nf()");

        var output = new List<string>();
        for (var i = 0; i < 10 && runner.Mode != ProgramMode.None; i++)
        {
            output.AddRange(AdvanceWithin(runner, 100)); // 500 slots each
        }

        ShouldBeIdle(runner, "After endless recursion was stopped");
        Assert.True(output.Count == 1, $"Expected exactly one error recorded, got [{string.Join(", ", output)}].");
        Assert.StartsWith($"[{ScriptErrorKind.Runtime} error at {Main}:", output[0]);
    }

    [Fact]
    public void AC16_the_nested_calls_error_says_function_calls()
    {
        var runner = RunMain("function f():\n    f()\nf()");

        var errors = new List<ScriptError>();
        for (var i = 0; i < 10 && runner.Mode != ProgramMode.None; i++)
        {
            var output = new RunRecording();
            runner.Advance(100, output, NewCity());
            errors.AddRange(output.Errors);
        }

        var error = Assert.Single(errors);
        Assert.Equal(ScriptErrorKind.Runtime, error.Kind);
        Assert.Contains("function calls", error.Message);
    }

    // ------------------------------------------------------------------ AC-17 The city

    [Fact]
    public void AC17_each_slot_runs_on_the_city()
    {
        var city = NewCity(c => c.Housing.BuildingCount = 2);
        var runner = RunMain("import Housing\nHousing.expand()\nprint(Housing.building_count)");

        ShouldRecord(Advance(runner, 0.2, city), "Advance(0.2): expand");
        Assert.Equal(3, city.Housing.BuildingCount);

        ShouldRecord(Advance(runner, 0.2, city), "Advance(0.2): print", "3");
    }

    [Fact]
    public void AC17_a_change_to_the_city_between_two_slots_is_seen_by_the_next_line()
    {
        var city = NewCity(c => c.Housing.BuildingCount = 2);
        var runner = RunMain("import Housing\nHousing.expand()\nprint(Housing.building_count)");
        Advance(runner, 0.2, city);

        city.Housing.BuildingCount = 9;

        ShouldRecord(Advance(runner, 0.2, city), "Advance(0.2) after BuildingCount was set to 9", "9");
    }

    /// <summary>P11: "Each Advance runs its slots on the given city."</summary>
    [Fact]
    public void AC17_P11_each_Advance_runs_on_the_city_it_is_given()
    {
        var first = NewCity(c => c.Housing.BuildingCount = 2);
        var second = NewCity(c => c.Housing.BuildingCount = 20);
        var runner = RunMain("import Housing\nHousing.expand()\nprint(Housing.building_count)");

        Advance(runner, 0.2, first);
        ShouldRecord(Advance(runner, 0.2, second), "Advance(0.2) on the second city", "20");

        Assert.Equal(3, first.Housing.BuildingCount);
        Assert.Equal(20, second.Housing.BuildingCount);
    }

    /// <summary>P11: each Advance prints to the output it is given, and nothing is kept for a later output.</summary>
    [Fact]
    public void AC17_P11_each_Advance_prints_to_the_output_it_is_given()
    {
        var runner = RunMain("print(1)\nprint(2)");
        var city = NewCity();
        var first = new RunRecording();
        var second = new RunRecording();

        runner.Advance(0.2, first, city);
        runner.Advance(0.2, second, city);

        ShouldRecord(first.Entries, "The first output", "1");
        ShouldRecord(second.Entries, "The second output", "2");
    }

    // ------------------------------------------------------------------ AC-18 Bad arguments

    [Fact]
    public void AC18_Advance_with_negative_time_throws_ArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProgramRunner().Advance(-1, new RunRecording(), NewCity()));

        var runner = RunMain("print(1)");
        Assert.Throws<ArgumentOutOfRangeException>(() => runner.Advance(-1, new RunRecording(), NewCity()));
        ShouldRecord(Advance(runner, 0.2), "Advance(0.2) after the throwing call", "1");
    }

    [Fact]
    public void AC18_Advance_with_a_null_output_or_city_throws_ArgumentNullException_also_on_a_new_runner()
    {
        var idle = new ProgramRunner();
        Assert.Throws<ArgumentNullException>(() => idle.Advance(1, null!, NewCity()));
        Assert.Throws<ArgumentNullException>(() => idle.Advance(1, new RunRecording(), null!));

        var running = RunMain("print(1)");
        Assert.Throws<ArgumentNullException>(() => running.Advance(1, null!, NewCity()));
        Assert.Throws<ArgumentNullException>(() => running.Advance(1, new RunRecording(), null!));
    }

    [Fact]
    public void AC18_Run_and_Apply_of_null_throw_ArgumentNullException()
    {
        var runner = new ProgramRunner();

        Assert.Throws<ArgumentNullException>(() => runner.Run(null!));
        Assert.Throws<ArgumentNullException>(() => runner.Apply(null!));
        ShouldBeIdle(runner, "After Run(null) and Apply(null)");
    }

    [Fact]
    public void AC18_Run_or_Apply_without_main_ai_throws_ArgumentException_and_the_program_goes_on()
    {
        var runner = ApplyMain("print(\"A\")");
        var withoutMain = new Dictionary<string, string>(StringComparer.Ordinal) { ["Bus.ai"] = "class Bus:\n    var x = 1" };

        Assert.IsNotType<ArgumentNullException>(Assert.ThrowsAny<ArgumentException>(() => runner.Run(withoutMain)));
        Assert.IsNotType<ArgumentNullException>(Assert.ThrowsAny<ArgumentException>(() => runner.Apply(withoutMain)));
        Assert.IsNotType<ArgumentNullException>(Assert.ThrowsAny<ArgumentException>(() => runner.Run(new Dictionary<string, string>())));

        Assert.Equal(ProgramMode.Always, runner.Mode);
        ShouldRecord(Advance(runner, 0.2), "Advance(0.2) after the throwing calls", "A");
    }

    [Fact]
    public void AC18_Run_or_Apply_with_a_null_text_throws_ArgumentException_and_the_program_goes_on()
    {
        var runner = RunMain("print(\"A\")");
        var nullMain = new Dictionary<string, string>(StringComparer.Ordinal) { [Main] = null! };
        var nullOther = new Dictionary<string, string>(StringComparer.Ordinal) { [Main] = "print(2)", ["Bus.ai"] = null! };

        Assert.ThrowsAny<ArgumentException>(() => runner.Run(nullMain));
        Assert.ThrowsAny<ArgumentException>(() => runner.Apply(nullMain));
        Assert.ThrowsAny<ArgumentException>(() => runner.Run(nullOther));
        Assert.ThrowsAny<ArgumentException>(() => runner.Apply(nullOther));

        Assert.Equal(ProgramMode.Once, runner.Mode);
        ShouldRecord(Advance(runner, 0.2), "Advance(0.2) after the throwing calls", "A");
    }

    [Fact]
    public void AC18_Run_without_main_ai_on_a_new_runner_leaves_it_idle()
    {
        var runner = new ProgramRunner();

        Assert.ThrowsAny<ArgumentException>(() => runner.Run(new Dictionary<string, string>()));

        ShouldBeIdle(runner, "After Run without main.ai on a new runner");
    }

    // ------------------------------------------------------------------ AC-20 Not a number

    public static TheoryData<double> NotANumber => new() { double.NaN, double.PositiveInfinity, double.NegativeInfinity };

    [Theory]
    [MemberData(nameof(NotANumber))]
    public void AC20_Advance_with_NaN_or_infinity_throws_on_a_new_runner(double clockSeconds)
    {
        var runner = new ProgramRunner();

        Assert.Throws<ArgumentOutOfRangeException>(() => runner.Advance(clockSeconds, new RunRecording(), NewCity()));

        ShouldBeIdle(runner, $"After Advance({clockSeconds}) threw on a new runner");
    }

    [Theory]
    [MemberData(nameof(NotANumber))]
    public void AC20_Advance_with_NaN_or_infinity_throws_on_an_Always_program_which_goes_on_unchanged(double clockSeconds)
    {
        var runner = ApplyMain("print(1)\nprint(2)");
        ShouldRecord(Advance(runner, 0.2), "Advance(0.2) before the bad call", "1");

        var output = new RunRecording();
        Assert.Throws<ArgumentOutOfRangeException>(() => runner.Advance(clockSeconds, output, NewCity()));

        ShouldRecord(output.Entries, $"What Advance({clockSeconds}) recorded before throwing");
        Assert.Equal(ProgramMode.Always, runner.Mode);
        Assert.Equal(1, runner.CurrentLine);
        ShouldRecord(Advance(runner, 0.2), $"Advance(0.2) after Advance({clockSeconds}) threw", "2");
    }

    /// <summary>P11: a rejected Advance "changes nothing", so the time left over toward the next slot is kept.</summary>
    [Fact]
    public void AC20_P11_a_rejected_Advance_keeps_the_leftover_time()
    {
        var runner = ApplyMain("print(1)\nprint(2)");
        ShouldRecord(Advance(runner, 0.3), "Advance(0.3)", "1");

        foreach (var clockSeconds in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, -1 })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => runner.Advance(clockSeconds, new RunRecording(), NewCity()));
        }

        ShouldRecord(Advance(runner, 0.1), "Advance(0.1) after the rejected calls", "2");
    }

    // ------------------------------------------------------------------ AC-21 Calls in conditions and several calls on a line

    [Fact]
    public void AC21_calls_in_conditions_take_the_condition_slot_then_the_function_slots()
    {
        var runner = RunMain(string.Join("\n",
            "function f():",
            "    var a = 1",
            "    return a",
            "function g():",
            "    var i = 0",
            "    while i < 1:",
            "        i = i + 1",
            "if f() == 1:",
            "    print(f() + 10)",
            "while g():",
            "    print(\"never\")",
            "print(\"end\")"));

        var (positions, recorded) = Slots(runner, 12);

        ShouldBeAt(positions, "AC-21 calls in conditions", InMain(8, 2, 3, 9, 2, 3, 10, 5, 6, 7, 6, 12));
        for (var i = 0; i < 12; i++)
        {
            var expected = i switch
            {
                5 => new[] { "11" },
                11 => new[] { "end" },
                _ => Array.Empty<string>(),
            };
            ShouldRecord(recorded[i], $"Slot {i + 1} (line {positions[i]})", expected);
        }

        Assert.Equal(ProgramMode.Once, runner.Mode);
        ShouldRecord(Advance(runner, Slot), "Slot 13, the end of the pass");
        ShouldBeIdle(runner, "After the end-of-pass slot");
    }

    [Fact]
    public void AC21_several_calls_on_one_line_run_left_to_right_and_the_line_completes_in_the_last()
    {
        var runner = RunMain("function f():\n    return 1\nfunction g():\n    return 2\nprint(f() + g())");

        var (positions, recorded) = Slots(runner, 3);

        ShouldBeAt(positions, "print(f() + g())", InMain(5, 2, 4));
        ShouldRecord(recorded[0], "Slot 1");
        ShouldRecord(recorded[1], "Slot 2");
        ShouldRecord(recorded[2], "Slot 3", "3");
        ShouldRecord(Advance(runner, Slot), "Slot 4, the end of the pass");
        ShouldBeIdle(runner, "After the end-of-pass slot");
    }

    /// <summary>P4 (calls in more detail): an elif condition that calls a function works the same way.</summary>
    [Fact]
    public void AC21_P4_an_elif_condition_that_calls_a_function()
    {
        var runner = RunMain(string.Join("\n",
            "function f():",
            "    return 2",
            "if false:",
            "    print(\"a\")",
            "elif f() == 2:",
            "    print(\"b\")"));

        var (positions, recorded) = Slots(runner, 4);

        ShouldBeAt(positions, "if false / elif f() == 2", InMain(3, 5, 2, 6));
        ShouldRecord(recorded.SelectMany(r => r).ToList(), "Slots 1 to 4", "b");
        ShouldRecord(recorded[3], "Slot 4", "b");
    }

    /// <summary>P4: a for loop's range(…) arguments are worked out in its first check, and a call there follows the same rule.</summary>
    [Fact]
    public void AC21_P4_a_call_in_the_range_of_a_for_loop()
    {
        var runner = RunMain(string.Join("\n",
            "function n():",
            "    return 2",
            "for i in range(n()):",
            "    print(i)"));

        var (positions, recorded) = Slots(runner, 6);

        ShouldBeAt(positions, "for i in range(n())", InMain(3, 2, 4, 3, 4, 3));
        ShouldRecord(recorded.SelectMany(r => r).ToList(), "Slots 1 to 6", "0", "1");
        ShouldRecord(recorded[2], "Slot 3", "0");
        ShouldRecord(Advance(runner, Slot), "Slot 7, the end of the pass");
        ShouldBeIdle(runner, "After the end-of-pass slot");
    }

    /// <summary>P4: "the last slot of a call nested inside it": a call inside a called function completes both lines.</summary>
    [Fact]
    public void AC21_P4_a_nested_call_completes_every_waiting_line_in_its_last_slot()
    {
        var runner = RunMain(string.Join("\n",
            "function h():",
            "    return 1",
            "function f():",
            "    return h()",
            "print(f())"));

        var (positions, recorded) = Slots(runner, 3);

        ShouldBeAt(positions, "print(f()) with f calling h", InMain(5, 4, 2));
        ShouldRecord(recorded[0], "Slot 1");
        ShouldRecord(recorded[1], "Slot 2");
        ShouldRecord(recorded[2], "Slot 3", "1");
        ShouldRecord(Advance(runner, Slot), "Slot 4, the end of the pass");
        ShouldBeIdle(runner, "After the end-of-pass slot");
    }

    // ------------------------------------------------------------------ AC-19 [Review], the parts a test can see

    [Fact]
    public void AC19_ProgramRunner_and_IRunOutput_are_in_Scripting_Simulation()
    {
        Assert.Equal("ProjectH.Scripting.Simulation", typeof(ProgramRunner).Namespace);
        Assert.Equal("ProjectH.Scripting.Simulation", typeof(IRunOutput).Namespace);
        Assert.Equal("ProjectH.Scripting.Simulation", typeof(ProgramMode).Namespace);
        Assert.True(typeof(IScriptOutput).IsAssignableFrom(typeof(IRunOutput)), "IRunOutput must extend IScriptOutput.");

        var scripting = typeof(ProgramRunner).Assembly;
        Assert.DoesNotContain(scripting.GetReferencedAssemblies(), name => name.Name!.StartsWith("Godot", StringComparison.OrdinalIgnoreCase));

        // A runner works when it is created; this also checks its constructor is usable.
        ShouldBeIdle(new ProgramRunner(), "A new runner");
    }

    /// <summary>"No thread, task or timer: everything happens inside Advance …": output arrives on the calling thread, during the call.</summary>
    [Fact]
    public void AC19_everything_is_written_on_the_calling_thread_inside_Advance()
    {
        var runner = ApplyMain("print(1)\nprint(1 / 0)");
        var output = new RunRecording();

        runner.Advance(1.2, output, NewCity());
        var countWhenReturned = output.Entries.Count;

        Assert.True(countWhenReturned > 0, "Advance(1.2) recorded nothing.");
        Assert.All(output.Threads, id => Assert.Equal(Environment.CurrentManagedThreadId, id));

        // Nothing is written once Advance has returned: the next call starts with an empty recording of its own,
        // and the first one is not written to again.
        runner.Advance(0.2, new RunRecording(), NewCity());
        Assert.Equal(countWhenReturned, output.Entries.Count);
    }

    // ------------------------------------------------------------------ Added in VERIFY: spec sentences no test reached

    /// <summary>
    /// P10: "the runner does not stop long or endless loops". AC-16's 5,000 slots stay far below the one-off step limit
    /// of 1,000,000 steps (D-011), so they would pass even if the limit applied to the whole program. 1,250,000 slots of
    /// a while loop run more than 1,000,000 statements and loop checks, and still record nothing.
    /// </summary>
    [Fact]
    public void AC16_P10_a_paced_program_runs_past_the_one_off_step_limit()
    {
        var runner = RunMain("var i = 0\nwhile true:\n    i = i + 1");

        var recorded = new List<string>();
        for (var i = 0; i < 5; i++)
        {
            recorded.AddRange(AdvanceWithin(runner, 50_000)); // 250,000 slots each
        }

        ShouldRecord(recorded, "1,250,000 slots of an endless loop");
        Assert.Equal(ProgramMode.Once, runner.Mode);
    }

    /// <summary>P7 with P8: an applied pass that waited goes on after MonthBegan, ends, and the next pass starts from the top.</summary>
    [Fact]
    public void AC11_P7_an_applied_pass_that_waited_ends_and_starts_again_from_the_top()
    {
        var runner = ApplyMain("print(\"a\")\nwait_month()\nprint(\"b\")");

        ShouldRecord(Advance(runner, 0.4), "Advance(0.4): a, wait", "a");
        Assert.True(runner.IsWaiting);
        runner.MonthBegan();

        // Slots: b, end of the pass, a, wait_month(); the fifth slot's time is dropped at the wait.
        ShouldRecord(Advance(runner, 1), "Advance(1) after MonthBegan", "b", "a");
        Assert.True(runner.IsWaiting, "The new pass should be waiting at wait_month() again.");
        Assert.Equal(ProgramMode.Always, runner.Mode);
        Assert.Equal(2, runner.CurrentLine);
    }

    /// <summary>P4, P6, P7: a Runtime error in a class attribute's set-up is written in that slot, in the class file.</summary>
    [Fact]
    public void AC8_P7_a_Runtime_error_in_class_set_up_ends_a_Run_and_restarts_an_Apply()
    {
        Dictionary<string, string> Project() => new(StringComparer.Ordinal)
        {
            ["Bus.ai"] = "class Bus:\n    var x = 1 / 0",
            [Main] = "import Bus\nprint(1)",
        };
        var error = Err(ScriptErrorKind.Runtime, "Bus.ai", 2);

        var once = Started(Project(), apply: false);
        ShouldRecord(Advance(once, 1), "Run: Advance(1)", error);
        ShouldBeIdle(once, "After the set-up error of a Run");

        var always = Started(Project(), apply: true);
        ShouldRecord(Advance(always, 0.6), "Apply: Advance(0.6), three slots", error, error, error);
        Assert.Equal(ProgramMode.Always, always.Mode);
        Assert.Equal("Bus.ai", always.CurrentFile);
        Assert.Equal(2, always.CurrentLine);
    }

    // P8 "The rest of the waiting line" and "Several waits on one line" (settled after VERIFIED, 2026-11-18).

    /// <summary>P8: the rest of the waiting line is worked out at the start of the first slot after the wait, which then runs the next thing.</summary>
    [Fact]
    public void AC9_P8_the_rest_of_the_waiting_line_completes_in_the_first_slot_together_with_the_next_thing()
    {
        var runner = RunMain("print(wait_month())\nprint(2)");

        ShouldRecord(Advance(runner, Slot), "Slot 1: print(wait_month()) reaches the wait");
        Assert.True(runner.IsWaiting, "After slot 1: expected IsWaiting true.");
        Assert.Equal(1, runner.CurrentLine);

        runner.MonthBegan();

        ShouldRecord(Advance(runner, 0.1), "Advance(0.1) after MonthBegan: not a full slot yet");
        Assert.Equal(1, runner.CurrentLine);
        ShouldRecord(Advance(runner, 0.1), "The first slot after the wait", "null", "2");
        Assert.Equal(Main, runner.CurrentFile);
        Assert.Equal(2, runner.CurrentLine);
        Assert.False(runner.IsWaiting);
        Assert.Equal(ProgramMode.Once, runner.Mode);

        ShouldRecord(Advance(runner, Slot), "The next slot ends the pass");
        ShouldBeIdle(runner, "After the end of the pass");
    }

    /// <summary>P8: when the rest of the waiting line fails, the error is reported in that first slot and the next thing does not run (Run).</summary>
    [Fact]
    public void AC8_P8_a_failing_rest_of_the_waiting_line_is_reported_in_the_first_slot_and_ends_a_Run()
    {
        var runner = RunMain("var x = wait_month() + 1\nprint(2)");
        Advance(runner, Slot);
        Assert.True(runner.IsWaiting);
        runner.MonthBegan();

        var output = AdvanceRecording(runner, Slot);

        ShouldRecord(output.Entries, "The first slot after the wait", Err(ScriptErrorKind.Runtime, Main, 1));
        ShouldBeIdle(runner, "After the error of a Run (P5: no position once Mode is None)");
        ShouldRecord(Advance(runner, 1), "Advance(1) after the error");
    }

    /// <summary>
    /// P8: the same in Apply, where the position survives the error slot (P5, P7): CurrentLine is the waiting line, the
    /// error's line, and the next thing does not run in that slot. The slot after it starts a new pass.
    /// </summary>
    [Fact]
    public void AC8_P8_a_failing_rest_of_the_waiting_line_leaves_the_position_on_the_waiting_line_in_Apply()
    {
        var runner = ApplyMain("var x = wait_month() + 1\nprint(2)");
        Advance(runner, Slot);
        Assert.True(runner.IsWaiting);
        runner.MonthBegan();

        ShouldRecord(Advance(runner, Slot), "The first slot after the wait", Err(ScriptErrorKind.Runtime, Main, 1));
        Assert.Equal(Main, runner.CurrentFile);
        Assert.Equal(1, runner.CurrentLine);
        Assert.False(runner.IsWaiting, "After the error slot: expected IsWaiting false.");
        Assert.Equal(ProgramMode.Always, runner.Mode);

        // The next slot starts a new pass from the top: line 1 again, which waits again.
        ShouldRecord(Advance(runner, Slot), "The slot after the error: a new pass");
        Assert.True(runner.IsWaiting, "The new pass should wait at line 1.");
        Assert.Equal(1, runner.CurrentLine);
    }

    /// <summary>P8: a second wait_month() on the same line takes the first slot after the wait, keeps the position and waits again.</summary>
    [Fact]
    public void AC9_P8_a_second_wait_on_the_same_line_takes_the_first_slot_and_waits_again()
    {
        var runner = RunMain("print(wait_month(), wait_month())\nprint(2)");

        ShouldRecord(Advance(runner, Slot), "Slot 1: the first wait_month()");
        Assert.True(runner.IsWaiting);
        Assert.Equal(1, runner.CurrentLine);

        runner.MonthBegan();
        ShouldRecord(Advance(runner, Slot), "The first slot after the first wait: the second wait_month()");
        Assert.True(runner.IsWaiting, "After the second wait_month(): expected IsWaiting true.");
        Assert.Equal(Main, runner.CurrentFile);
        Assert.Equal(1, runner.CurrentLine);

        ShouldRecord(Advance(runner, 5), "Advance(5) while waiting the second time");
        Assert.Equal(1, runner.CurrentLine);

        runner.MonthBegan();
        ShouldRecord(Advance(runner, Slot), "The first slot after the second wait", "null null", "2");
        Assert.Equal(2, runner.CurrentLine);
        Assert.False(runner.IsWaiting);
    }
}

/// <summary>
/// Spec 030's recording output: printed lines and errors in one ordered list. A line is kept as its text, an error as
/// "[Kind error at file:line]". The thread of each write is kept too.
/// </summary>
public sealed class RunRecording : IRunOutput
{
    private readonly List<string> _entries = [];
    private readonly List<ScriptError> _errors = [];
    private readonly List<int> _threads = [];

    public IReadOnlyList<string> Entries
    {
        get
        {
            lock (_entries)
            {
                return _entries.ToArray();
            }
        }
    }

    public IReadOnlyList<ScriptError> Errors
    {
        get
        {
            lock (_entries)
            {
                return _errors.ToArray();
            }
        }
    }

    public IReadOnlyList<int> Threads
    {
        get
        {
            lock (_entries)
            {
                return _threads.ToArray();
            }
        }
    }

    public void WriteLine(string text)
    {
        lock (_entries)
        {
            _entries.Add(text);
            _threads.Add(Environment.CurrentManagedThreadId);
        }
    }

    public void WriteError(ScriptError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        lock (_entries)
        {
            _entries.Add($"[{error.Kind} error at {error.File}:{error.Line}]");
            _errors.Add(error);
            _threads.Add(Environment.CurrentManagedThreadId);
        }
    }
}
