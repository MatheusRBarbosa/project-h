using System.Runtime.ExceptionServices;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 024, added in the verify pass. The interpreter became resumable (a pause can sit inside any expression, condition
/// or call), so these check rules W1, W2 and W3 where the criteria do not reach: a wait inside an expression with other
/// operands, inside a loop's condition, at the bottom of deep recursion, an error after resuming inside a class file.
///
/// Spec 031 B12 retires CityRoutine; these move onto <see cref="ProgramRunner"/> (spec 024 AC-2 to AC-12 "move to spec
/// 030's runner"), each started with Run. "A month" is <c>MonthBegan()</c> then <c>Advance(1000)</c>: the program runs to
/// its next wait or its end. W6's test (the step limit in a resumed part) is retired: W6 no longer applies to the game's
/// runs (spec 030 P10, ProgramRunnerTests.AC16_P10_a_paced_program_runs_past_the_one_off_step_limit); spec 004's call
/// limit still applies and is kept below.
/// </summary>
public class WaitMonthVerifyGapsTests
{
    private const string Main = "main.ai";

    private static ProgramRunner Run(Dictionary<string, string> files)
    {
        var runner = new ProgramRunner();
        var result = runner.Run(files);
        Assert.True(result.Success, $"Setup: Run failed with {result.Error}.");
        return runner;
    }

    private static ProgramRunner Run(string main) => Run(new Dictionary<string, string>(StringComparer.Ordinal) { [Main] = main });

    /// <summary>One month on a thread with the default stack, which must return within 10 seconds: what it recorded.</summary>
    private static RunRecording Month(ProgramRunner runner)
    {
        var output = new RunRecording();
        ExceptionDispatchInfo? thrown = null;
        var thread = new Thread(() =>
        {
            try
            {
                runner.MonthBegan();
                runner.Advance(1000, output, new CityState());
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

    private static void ShouldBe(ProgramRunner runner, string what, bool waiting, params string[] printed)
    {
        var lines = Month(runner).Entries;
        Assert.True(runner.IsWaiting == waiting, $"{what}: expected IsWaiting {waiting}, got {runner.IsWaiting} (recorded [{string.Join(", ", lines)}]).");
        Assert.True(lines.SequenceEqual(printed), $"{what}: expected [{string.Join(", ", printed)}], got [{string.Join(", ", lines)}].");
    }

    /// <summary>W2: a wait inside a call that is one operand of an expression; the other operands and print's other values are kept.</summary>
    [Fact]
    public void W2_a_wait_inside_an_operand_keeps_the_rest_of_the_expression()
    {
        var runner = Run("function f():\n    wait_month()\n    return 2\nvar a = 10\nprint(a + 1 + f(), \"x\" + a)");

        ShouldBe(runner, "month 1", waiting: true);
        ShouldBe(runner, "month 2", waiting: false, "13 x10");
    }

    /// <summary>W2 "loop position": a wait inside the call in a while condition, evaluated again each round.</summary>
    [Fact]
    public void W2_a_wait_inside_a_while_condition_is_resumed_each_round()
    {
        var runner = Run("function ok(i):\n    wait_month()\n    return i < 2\nvar i = 0\nwhile ok(i):\n    print(i)\n    i = i + 1\nprint(\"end\")");

        ShouldBe(runner, "month 1", waiting: true);
        ShouldBe(runner, "month 2", waiting: true, "0");
        ShouldBe(runner, "month 3", waiting: true, "1");
        ShouldBe(runner, "month 4", waiting: false, "end");
    }

    /// <summary>W2 "function … call in progress": a wait at the bottom of 190 calls in progress, resumed and unwound.</summary>
    [Fact]
    public void W2_a_wait_at_the_bottom_of_deep_recursion_resumes_and_unwinds()
    {
        var runner = Run("function down(n):\n    if n == 0:\n        wait_month()\n        return 0\n    return 1 + down(n - 1)\nprint(down(190))");

        ShouldBe(runner, "month 1", waiting: true);
        ShouldBe(runner, "month 2", waiting: false, "190");
    }

    /// <summary>The call limit (spec 004, kept by spec 030 P10) still holds when the calls go on after a wait.</summary>
    [Fact]
    public void W2_the_call_limit_still_holds_after_resuming()
    {
        var runner = Run("function down(n):\n    if n == 150:\n        wait_month()\n    return down(n + 1)\nprint(down(0))");

        ShouldBe(runner, "month 1", waiting: true);
        var month = Month(runner);
        Assert.True(month.Errors.Count == 1, $"Month 2: expected one error, got [{string.Join(", ", month.Entries)}].");
        Assert.Equal(ScriptErrorKind.Runtime, month.Errors[0].Kind);
        Assert.Contains("200", month.Errors[0].Message, StringComparison.Ordinal);
        Assert.False(runner.IsWaiting);
    }

    /// <summary>W3: an error after resuming inside a class method is reported in that file, at its line.</summary>
    [Fact]
    public void W3_an_error_after_resuming_in_a_class_method_is_in_that_file()
    {
        var runner = Run(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Counter.ai"] = "class Counter:\n    function go():\n        wait_month()\n        return 1 / 0",
            [Main] = "import Counter\nprint(Counter.go())",
        });

        ShouldBe(runner, "month 1", waiting: true);
        ShouldBe(runner, "month 2", waiting: false, "[Runtime error at Counter.ai:4]");
    }

    /// <summary>W1: inside a for loop's range arguments, and as a return value: the value is null.</summary>
    [Fact]
    public void W1_wait_month_returned_by_a_function_is_null()
    {
        var runner = Run("function pause():\n    return wait_month()\nprint(pause())\nfor i in range(2):\n    print(i)");

        ShouldBe(runner, "month 1", waiting: true);
        ShouldBe(runner, "month 2", waiting: false, "null", "0", "1");
    }

    /// <summary>
    /// The resumable interpreter must still be quick enough for spec 001 AC-50 when every round makes a call (the path
    /// that is not a no-call expression): a run that reaches the default step limit of 1,000,000 returns within Script.Run's
    /// deadline of 10 seconds, as AC-50 asks of a loop.
    /// </summary>
    [Fact]
    public void Default_step_limit_with_a_call_each_round_returns_within_the_deadline()
        => Script.Run("function add(a, b):\n    return a + b\nvar i = 0\nwhile true:\n    i = add(i, 1)", label: "024 verify speed")
            .ShouldFail(ScriptErrorKind.Runtime, line: null, messageContains: ["step limit"]);
}
