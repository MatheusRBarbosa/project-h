using System.Globalization;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 001, "Step limit": AC-48 to AC-50. No test depends on the exact step at which the limit trips:
/// every program is at least 5 times under its limit or clearly over it.
/// "Run returns" is enforced by <see cref="Script.Run"/>, which fails a test whose run has not returned
/// after <see cref="Script.ReturnDeadline"/> (10 seconds).
/// </summary>
public class StepLimitTests
{
    [Fact]
    public void AC48_an_endless_loop_ends_with_a_step_limit_error_instead_of_hanging()
    {
        // MaxSteps 1000. Returns, fails with Runtime, message contains "step limit".
        var outcome = FailingPrograms.Check("AC-48");

        var problems = new List<string>();
        var line = outcome.Result!.Error!.Line;
        if (line is not (1 or 2))
        {
            problems.Add($"Expected Error.Line to be 1 or 2, but it is {line}.");
        }

        if (outcome.Printed.Count is < 1 or > 1000)
        {
            problems.Add($"Expected between 1 and 1000 printed lines, but there were {outcome.Printed.Count}.");
        }

        if (outcome.Printed.Any(printed => printed != "tick"))
        {
            problems.Add("Expected every printed line to be \"tick\".");
        }

        outcome.Verify(problems);
    }

    [Fact]
    public void AC49_a_short_loop_stays_under_the_limit()
    {
        // 13 steps with a limit of 100.
        var source = Script.Listing(
            "var total = 0",
            "for i in range(5):",
            "    total = total + i",
            "print(total)");

        Script.Run(source, new ScriptOptions(MaxSteps: 100)).ShouldSucceedPrinting("10");
    }

    [Fact]
    public void AC49_the_same_program_with_a_long_loop_hits_the_limit_and_prints_nothing()
    {
        // range(1000) with a limit of 100: Runtime, message contains "step limit", prints nothing.
        FailingPrograms.Check("AC-49 range(1000)");
    }

    [Fact]
    public void AC50_the_default_step_limit_is_one_million()
    {
        Assert.Equal(1000000, new ScriptOptions().MaxSteps);
    }

    [Fact]
    public void AC50_null_options_let_a_loop_print_ten_thousand_lines()
    {
        // About 20,000 steps, 50 times under the default limit.
        var source = Script.Listing(
            "for i in range(10000):",
            "    print(i)");
        var tenThousandLines = Enumerable.Range(0, 10000)
            .Select(i => i.ToString(CultureInfo.InvariantCulture))
            .ToArray();

        Script.Run(source, options: null).ShouldSucceedPrinting(tenThousandLines);
    }

    [Fact]
    public void AC50_null_options_stop_an_endless_loop_within_10_seconds()
    {
        // Run without options. Returns within Script.ReturnDeadline, fails with Runtime,
        // message contains "step limit".
        FailingPrograms.Check("AC-50 endless loop");
    }
}
