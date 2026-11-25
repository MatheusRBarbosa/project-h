namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 004 (functions), "Recursion and limits": AC-18 to AC-20. "Returns within 10 seconds" is enforced by
/// <see cref="Script.Run"/>, which fails a test whose run has not returned after
/// <see cref="Script.ReturnDeadline"/>. No test depends on the exact depth at which the call limit trips
/// (not defined by the spec): only "100 deep succeeds" and "endless fails".
/// </summary>
public class FunctionsRecursionAndLimitsTests
{
    [Fact]
    public void AC18_recursion_and_mutual_recursion()
    {
        var source = Script.Listing(
            "function factorial(n):",
            "    if n <= 1:",
            "        return 1",
            "    return n * factorial(n - 1)",
            "function sum_to(n):",
            "    if n == 0:",
            "        return 0",
            "    return n + sum_to(n - 1)",
            "function is_even(n):",
            "    if n == 0:",
            "        return true",
            "    return is_odd(n - 1)",
            "function is_odd(n):",
            "    if n == 0:",
            "        return false",
            "    return is_even(n - 1)",
            "print(factorial(5), sum_to(100))",
            "print(is_even(10), is_odd(7), is_even(99))");

        Script.Run(source).ShouldSucceedPrinting("120 5050", "true true false");
    }

    [Fact]
    public void AC19_endless_recursion_stops_with_an_error()
    {
        // Prints "before". Fails with Runtime at line 3, message contains "function calls".
        FunctionFailingPrograms.Check("004 AC-19 forever");
    }

    [Fact]
    public void AC19_endless_mutual_recursion_stops_with_an_error()
    {
        // Prints nothing. Fails with Runtime, Error.Line is 2 or 4, message contains "function calls".
        var outcome = FunctionFailingPrograms.Check("004 AC-19 ping pong");

        var line = outcome.Result!.Error!.Line;
        outcome.Verify(line is 2 or 4 ? [] : [$"Expected Error.Line to be 2 or 4, but it is {line}."]);
    }

    [Fact]
    public void AC20_function_bodies_count_toward_the_step_limit()
    {
        // MaxSteps 1000. Run returns, fails with Runtime, message contains "step limit".
        var outcome = FunctionFailingPrograms.Check("004 AC-20 tick");

        var problems = new List<string>();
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
    public void AC20_an_endless_loop_inside_a_function_stops_under_the_default_limit()
    {
        // Default options. Returns within 10 seconds, fails with Runtime, Error.Line is 2 or 3,
        // message contains "step limit".
        var outcome = FunctionFailingPrograms.Check("004 AC-20 spin");

        var line = outcome.Result!.Error!.Line;
        outcome.Verify(line is 2 or 3 ? [] : [$"Expected Error.Line to be 2 or 3, but it is {line}."]);
    }
}
