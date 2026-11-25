using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 024 (wait_month(): code that waits for the next month).
///
/// One-off runs (W9, W7, W8 on <see cref="AiScript"/>) are tested here as they always were.
///
/// Spec 031 ("Changes to earlier specs", spec 024) retires CityRoutine (B12): "AC-2 to AC-12 and AC-13 move to spec 030's
/// runner and AC-12 here. Their CityRoutine versions are retired." W3 is replaced by spec 030 P6 and P7, W6 no longer
/// applies to the game's runs (spec 030 P10), W10 is replaced by spec 031 B7. So:
/// - where a spec 030 test already covers a criterion on <see cref="ProgramRunner"/>, the CityRoutine test is gone and
///   its replacement is named in the comment where it stood (see "Retired" below);
/// - where none does (W1 and W2's sentences about what a wait keeps, W4's failed Apply, W8 after a wait, and the
///   automatable parts of AC-16), the test is moved onto the runner here, unchanged in what it checks.
///
/// "A month" on the runner is <c>MonthBegan()</c> then <c>Advance(1000)</c> (5,000 slots, far more than any program here
/// needs to reach its next wait or its end). A Run (mode Once) stops at its end; an Apply (mode Always) starts a new pass
/// and goes on to its next wait. "Prints" is what that Advance recorded (spec 030's <see cref="RunRecording"/>: printed
/// lines, and errors as "[Kind error at file:line]"). Every runner and city is the test's own.
/// </summary>
public class WaitMonthTests
{
    private const string Main = "main.ai";

    /// <summary>AC-2's code: one round of the loop a month.</summary>
    private const string Ac2Code = "var n = 0\nwhile true:\n    n = n + 1\n    print(n)\n    wait_month()";

    /// <summary>Game-clock time given to one month: far more than any program here needs between two waits.</summary>
    private const double MonthOfTime = 1000;

    private static Dictionary<string, string> MainOnly(string source) => new(StringComparer.Ordinal) { [Main] = source };

    private static ProgramRunner Started(Dictionary<string, string> files, bool apply)
    {
        var runner = new ProgramRunner();
        var result = apply ? runner.Apply(files) : runner.Run(files);
        Assert.True(result.Success, $"Setup: {(apply ? "Apply" : "Run")} failed with {result.Error}.");
        return runner;
    }

    private static ProgramRunner Run(string mainSource) => Started(MainOnly(mainSource), apply: false);

    /// <summary>
    /// One month: <c>MonthBegan()</c>, then the program runs to its next wait or its end. Runs on a thread of its own,
    /// which must return within 10 seconds. Returns what was recorded.
    /// </summary>
    private static RunRecording Month(ProgramRunner runner, CityState? city = null)
    {
        city ??= City.Make(c => c.Economy.Budget = 100000);
        var output = new RunRecording();
        ExceptionDispatchInfo? thrown = null;
        var thread = new Thread(() =>
        {
            try
            {
                runner.MonthBegan();
                runner.Advance(MonthOfTime, output, city);
            }
            catch (Exception exception)
            {
                thrown = ExceptionDispatchInfo.Capture(exception);
            }
        });
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(10)), "A month on the runner did not return within 10 seconds.");
        thrown?.Throw();
        return output;
    }

    /// <summary>One month: it recorded exactly <paramref name="printed"/>, and afterwards the runner is waiting or not.</summary>
    private static void ShouldBe(ProgramRunner runner, string what, bool waiting, string[] printed, CityState? city = null)
    {
        var lines = Month(runner, city).Entries;
        var problems = new List<string>();
        if (runner.IsWaiting != waiting)
        {
            problems.Add($"expected IsWaiting {waiting} afterwards, got {runner.IsWaiting}");
        }

        if (!lines.SequenceEqual(printed))
        {
            problems.Add($"expected the output [{string.Join(", ", printed)}], got [{string.Join(", ", lines)}]");
        }

        Assert.True(problems.Count == 0, $"{what}: {string.Join("; ", problems)}.");
    }

    // ---- AC-1 One-off run stops at a wait (W9) ----

    [Fact]
    public void AC1_a_one_off_run_stops_at_wait_month_as_a_waiting_success()
    {
        var outcome = Script.Run("print(1)\nwait_month()\nprint(2)", label: "024 AC-1").ShouldSucceedPrinting("1");

        Assert.True(outcome.Result!.IsWaiting, "AC-1: IsWaiting is false; expected true.");
    }

    [Fact]
    public void AC1_a_one_off_run_without_wait_month_is_not_waiting()
    {
        var outcome = Script.Run("print(1)", label: "024 AC-1 no wait").ShouldSucceedPrinting("1");

        Assert.False(outcome.Result!.IsWaiting);
    }

    /// <summary>W9: "city changes made before it stay", through RunProject too, and nothing is kept for later.</summary>
    [Fact]
    public void AC1_W9_city_changes_before_the_wait_stay_and_a_second_run_starts_from_the_top()
    {
        var city = City.Make(c => c.Economy.Budget = 10000);
        var files = MainOnly("import Housing\nHousing.expand()\nprint(Housing.building_count)\nwait_month()\nHousing.expand()\nprint(\"after\")");

        for (var run = 1; run <= 2; run++)
        {
            var outcome = Project.Run(files.Select(pair => (pair.Key, pair.Value)).ToArray(), City.Options(city), $"024 W9 run {run}")
                .ShouldSucceedPrinting(run.ToString());
            Assert.True(outcome.Result!.IsWaiting, $"W9 run {run}: IsWaiting is false.");
        }

        Assert.Equal(2, city.Housing.BuildingCount);
    }

    /// <summary>W9 / W3: a run that stops with an error is not waiting.</summary>
    [Fact]
    public void AC1_W3_a_failing_run_is_not_waiting()
    {
        var outcome = Script.Run("print(1 / 0)", label: "024 W3 error").ShouldFail(ScriptErrorKind.Runtime, line: 1);

        Assert.False(outcome.Result!.IsWaiting);
    }

    // ---- Retired with CityRoutine (spec 031 B12), each with what replaces it ----
    // - AC2_a_loop_with_wait_month_runs_one_round_a_month: spec 030 AC-11
    //   (ProgramRunnerTests.AC11_a_loop_with_wait_month_builds_once_a_month_whatever_the_time_in_between) and spec 031 AC-12.
    // - AC3_after_the_end_of_main_the_routine_starts_over (W3): spec 030 P7
    //   (ProgramRunnerTests.AC11_P7_an_applied_pass_that_waited_ends_and_starts_again_from_the_top).
    // - AC3_W3_code_without_wait_month_runs_from_the_top_every_month (W3): spec 030 P6, P7
    //   (ProgramRunnerTests.AC6_Apply_runs_the_program_over_and_over_with_an_end_slot_between_passes,
    //   AC7_P7_variables_of_main_start_again_in_every_pass).
    // - AC4_a_while_loop_builds_one_house_a_month_then_prints_done: spec 030 AC-11 and spec 031 AC-12.
    // - AC7_after_the_wait_the_city_is_read_as_it_is_then and AC7_W2_the_resumed_part_works_on_the_city_given_to_that_RunMonth:
    //   spec 030 AC-17 (ProgramRunnerTests.AC17_a_change_to_the_city_between_two_slots_is_seen_by_the_next_line,
    //   AC17_P11_each_Advance_runs_on_the_city_it_is_given).
    // - AC8_W4_Apply_runs_nothing_and_the_new_code_starts_from_the_top: spec 030 AC-2 and AC-12
    //   (ProgramRunnerTests.AC2_Run_succeeds_sets_Mode_Once_and_runs_nothing_yet, AC12_P2_starting_a_program_drops_one_that_was_waiting).
    // - AC9_a_runtime_error_after_a_wait_ends_the_routine (W3): spec 030 AC-8 (P6, P7).
    // - AC10_the_step_limit_counts_each_months_part_on_its_own, AC10_W6_a_part_just_under_the_limit_fits_in_every_month,
    //   AC10_W7_the_step_limit_message_suggests_wait_month: W6 no longer applies to the game's runs, spec 030 P10
    //   (ProgramRunnerTests.AC16_an_endless_loop_runs_until_stopped_without_a_step_limit,
    //   AC16_P10_a_paced_program_runs_past_the_one_off_step_limit). W7's message stays on one-off runs:
    //   AC10_W7_the_step_limit_message_reads_as_W7_gives_it below.
    // - AC12_a_new_routine_is_not_waiting_and_with_nothing_applied_RunMonth_is_not_waiting (W5): spec 030 AC-1
    //   (ProgramRunnerTests.AC1_a_new_runner_runs_nothing_and_LinesPerSecond_is_5) and spec 031 AC-14 (launch).
    // - AC16_nothing_is_printed_or_changed_after_RunMonth_returns: spec 030 AC-19
    //   (ProgramRunnerTests.AC19_everything_is_written_on_the_calling_thread_inside_Advance).
    // - AC16_a_dropped_paused_routine_never_runs_again: spec 030 AC-12 and AC-14
    //   (ProgramRunnerTests.AC12_P2_starting_a_program_drops_one_that_was_waiting, AC14_Stop_while_waiting_drops_the_program_for_good).

    // ---- AC-5 Inside a function and a for loop (W1, W2), on the runner ----

    [Fact]
    public void AC5_a_wait_inside_a_function_called_in_a_for_loop_resumes_where_it_was()
    {
        var runner = Run(
            "function tick(label):\n    print(label + \" a\")\n    wait_month()\n    print(label + \" b\")\nfor i in range(2):\n    tick(\"t\" + i)\nprint(\"over\")");

        ShouldBe(runner, "AC-5 month 1", waiting: true, printed: ["t0 a"]);
        ShouldBe(runner, "AC-5 month 2", waiting: true, printed: ["t0 b", "t1 a"]);
        ShouldBe(runner, "AC-5 month 3", waiting: false, printed: ["t1 b", "over"]);
    }

    /// <summary>W2: "every variable, loop position, function … call in progress": locals of nested calls and a return value.</summary>
    [Fact]
    public void AC5_W2_nested_calls_keep_their_locals_and_return_their_values_after_the_wait()
    {
        var runner = Run(
            "function inner(x):\n    var y = x * 2\n    wait_month()\n    return y + 1\n" +
            "function outer(a):\n    var b = a + 10\n    var c = inner(b)\n    return b + c\n" +
            "var total = 100\nprint(outer(1) + total)");

        ShouldBe(runner, "W2 month 1", waiting: true, printed: []);
        ShouldBe(runner, "W2 month 2", waiting: false, printed: ["134"]);
    }

    // ---- AC-6 Inside a class method, attributes kept (W2), on the runner ----

    /// <summary>
    /// The attributes are kept across the wait. Applied (mode Always), the pass that ends is followed at once by a new one
    /// (spec 030 P7), which sets the class up again: count is 0 again, so the fourth month prints 1.
    /// </summary>
    [Fact]
    public void AC6_a_wait_inside_a_class_method_keeps_the_attributes_and_a_new_pass_sets_them_up_again()
    {
        var runner = Started(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Counter.ai"] = "class Counter:\n    var count = 0\n    function step():\n        this.count = this.count + 1\n        wait_month()\n        return this.count",
            [Main] = "import Counter\nprint(Counter.step())\nprint(Counter.step())",
        }, apply: true);

        ShouldBe(runner, "AC-6 month 1", waiting: true, printed: []);
        ShouldBe(runner, "AC-6 month 2", waiting: true, printed: ["1"]);
        ShouldBe(runner, "AC-6 month 3 (the pass ends and a new one waits)", waiting: true, printed: ["2"]);
        ShouldBe(runner, "AC-6 month 4 (the new pass)", waiting: true, printed: ["1"]);
    }

    /// <summary>W1: it can be called "in a class attribute's initial value": the set-up of the class pauses, then goes on.</summary>
    [Fact]
    public void AC6_W1_a_wait_in_an_attributes_initial_value_pauses_the_set_up()
    {
        var runner = Started(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Bank.ai"] = "class Bank:\n    var w = wait_month()\n    var ready = true",
            [Main] = "import Bank\nprint(Bank.ready, Bank.w)",
        }, apply: false);

        ShouldBe(runner, "W1 month 1", waiting: true, printed: []);
        ShouldBe(runner, "W1 month 2", waiting: false, printed: ["true null"]);
    }

    // ---- AC-8 A failed Apply does not drop a waiting program (W4 "holds for Apply"), on the runner ----

    [Fact]
    public void AC8_a_failed_Apply_keeps_the_waiting_program_and_a_successful_one_drops_it()
    {
        var runner = Started(MainOnly(Ac2Code), apply: true);
        ShouldBe(runner, "AC-8 month 1", waiting: true, printed: ["1"]);
        ShouldBe(runner, "AC-8 month 2", waiting: true, printed: ["2"]);

        var failed = runner.Apply(MainOnly("if 1 > 0"));
        Assert.False(failed.Success);
        Assert.True(runner.IsWaiting, "AC-8: after a failed Apply, IsWaiting is false; expected true.");
        ShouldBe(runner, "AC-8 month 3 after a failed Apply", waiting: true, printed: ["3"]);

        var succeeded = runner.Apply(MainOnly(Ac2Code));
        Assert.True(succeeded.Success);
        Assert.False(runner.IsWaiting, "AC-8: after a successful Apply, IsWaiting is true; expected false.");
        ShouldBe(runner, "AC-8 month 4 after a successful Apply", waiting: true, printed: ["1"]);
    }

    // ---- AC-10 W7 (one-off runs keep the step limit, spec 030 P10) ----

    /// <summary>W7 gives the whole message; a one-off run gets the same text.</summary>
    [Fact]
    public void AC10_W7_the_step_limit_message_reads_as_W7_gives_it()
    {
        Script.Run("while true:\n    var x = 1", new ScriptOptions(MaxSteps: 1000), "024 W7")
            .ShouldFail(ScriptErrorKind.Runtime, line: null, messageContains:
            [
                "The program was stopped because it ran for too long: it reached the step limit of 1000 steps. Look for a loop that never ends. To repeat something once a month, call wait_month() inside the loop.",
            ]);
    }

    // ---- AC-11 Errors (W1, W8) ----

    [Fact]
    public void AC11_wait_month_with_a_value_is_a_runtime_error_at_wait_month()
    {
        Script.Run("wait_month(1)", label: "024 AC-11")
            .ShouldFail(ScriptErrorKind.Runtime, line: 1, column: 1, messageContains: ["wait_month", "no values"]);
    }

    [Fact]
    public void AC11_a_function_named_wait_month_is_a_parse_error_at_the_name()
    {
        Script.Run("function wait_month():\n    return 1", label: "024 AC-11 function")
            .ShouldFail(ScriptErrorKind.Parse, line: 1, column: 10, messageContains: ["wait_month"], prints: []);
    }

    [Fact]
    public void AC11_a_class_method_named_wait_month_is_a_parse_error_at_the_name()
    {
        Project.Run(
                Project.File("Bank.ai", "class Bank:\n    function wait_month():\n        return 1"),
                Project.MainFile("import Bank\nprint(1)"))
            .ShouldFail(ScriptErrorKind.Parse, line: 2, column: 14, messageContains: ["wait_month"], prints: [], file: "Bank.ai");
    }

    /// <summary>W1 "As a value it is null", on the runner.</summary>
    [Fact]
    public void AC11_wait_month_as_a_value_is_null()
    {
        var runner = Run("var x = wait_month()\nprint(x)");

        ShouldBe(runner, "AC-11 month 1", waiting: true, printed: []);
        ShouldBe(runner, "AC-11 month 2", waiting: false, printed: ["null"]);
    }

    /// <summary>W8: "wait_month(1): Runtime error at wait_month" wherever it is, also after a wait; it ends a Run.</summary>
    [Fact]
    public void AC11_W8_wait_month_with_a_value_after_a_wait_is_the_same_error_and_ends_the_run()
    {
        var runner = Run("wait_month()\n    \nif true:\n    wait_month(2, 3)");

        ShouldBe(runner, "W8 month 1", waiting: true, printed: []);
        var month = Month(runner);
        Assert.True(month.Errors.Count == 1, $"W8 month 2: expected one error, got [{string.Join(", ", month.Entries)}].");
        var error = month.Errors[0];
        Assert.Equal(ScriptErrorKind.Runtime, error.Kind);
        Assert.Equal(4, error.Line);
        Assert.Equal(5, error.Column);
        Assert.Contains("no values", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(runner.IsWaiting);
        Assert.Equal(ProgramMode.None, runner.Mode);
    }

    // ---- AC-16 [Review], the automatable parts, on the runner (spec 030 AC-19: no thread, task or timer) ----

    /// <summary>
    /// "leaves nothing running (no thread or task left waiting)": once dropped (by a successful Apply), a waiting program
    /// keeps nothing alive. A thread or task parked at the wait would hold the city it was working on; here that city must
    /// be collectable.
    /// </summary>
    [Fact]
    public void AC16_a_dropped_waiting_program_holds_nothing_alive()
    {
        var runner = new ProgramRunner();
        var city = WaitOnANewCity(runner);

        Assert.True(runner.Apply(MainOnly("print(1)")).Success);
        CollectEverything();

        Assert.False(city.IsAlive, "AC-16: after a successful Apply dropped the waiting program, the city it was working on is still held (by a thread, task or the runner).");
        GC.KeepAlive(runner);
    }

    /// <summary>The same for a runner that is itself dropped while waiting (the game closing, a stage freed).</summary>
    [Fact]
    public void AC16_a_runner_dropped_while_waiting_holds_nothing_alive()
    {
        var (runner, city) = WaitingRunnerNobodyKeeps();
        CollectEverything();

        Assert.False(runner.IsAlive, "AC-16: a waiting ProgramRunner nobody refers to is still alive (held by a thread or task).");
        Assert.False(city.IsAlive, "AC-16: the city of a waiting program nobody refers to is still alive.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference WaitOnANewCity(ProgramRunner runner)
    {
        var city = City.Make(c => c.Housing.BuildingCount = 3);
        Assert.True(runner.Apply(MainOnly("import Housing\nvar kept = Housing.building_count\nwait_month()\nprint(kept)")).Success);
        runner.Advance(1, new RunRecording(), city);
        Assert.True(runner.IsWaiting, "Setup: expected the program to wait at wait_month().");
        return new WeakReference(city);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Runner, WeakReference City) WaitingRunnerNobodyKeeps()
    {
        var runner = new ProgramRunner();
        var city = WaitOnANewCity(runner);
        return (new WeakReference(runner), city);
    }

    private static void CollectEverything()
    {
        for (var i = 0; i < 3; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
    }
}

/// <summary>Spec 024 AC-16 on the runner: the thread count, in the Timing collection so it runs alone.</summary>
[Collection("Timing")]
public class WaitMonthThreadCountTests
{
    [Fact]
    public void AC16_waiting_and_dropping_many_programs_leaves_no_thread_behind_when_run_alone()
        => WaitMonthThreadCount.Check();
}

internal static class WaitMonthThreadCount
{
    private const int Runners = 40;

    public static void Check()
    {
        // Warm up: whatever the first wait creates once (a pool, a scheduler) is not a leak.
        WaitAndDrop(3);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        var before = Process.GetCurrentProcess().Threads.Count;

        WaitAndDrop(Runners);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        var after = Process.GetCurrentProcess().Threads.Count;

        Assert.True(after - before < Runners / 2,
            $"AC-16: {Runners} programs waiting at wait_month() and dropped left {after - before} more threads in the process ({before} before, {after} after).");
    }

    private static void WaitAndDrop(int count)
    {
        for (var i = 0; i < count; i++)
        {
            var runner = new ProgramRunner();
            Assert.True(runner.Apply(new Dictionary<string, string>(StringComparer.Ordinal) { ["main.ai"] = "var i = 0\nwhile true:\n    i = i + 1\n    wait_month()" }).Success);
            runner.Advance(1, new RunRecording(), new CityState());
            Assert.True(runner.IsWaiting, "Setup: expected the program to wait at wait_month().");
            Assert.True(runner.Apply(new Dictionary<string, string>(StringComparer.Ordinal) { ["main.ai"] = "print(1)" }).Success);
        }
    }
}
