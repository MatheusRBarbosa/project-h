using System.Text;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 004 (functions): tests added in the verify pass, for rules the RED tests reached only loosely.
///
/// - F5: an error inside an argument is reported before the argument-count error (AC-34 covers only "what the
///   arguments print stays printed").
/// - F10: statements inside a body count one step each. AC-20 would also pass if only loop iterations counted.
/// - F9: "Whatever the program does, Run returns a result and the process does not crash." Endless recursion
///   reached through every place a call can stand (F8), and recursion under deep lines and deep blocks. A stack
///   overflow would end the whole test run, so these fail loudly if the guard is ever lost. Where the line is
///   long, only "Runtime" is asserted ("Not defined by this spec": which error a very deep line inside an
///   endless recursion gives); where every line is short, the call limit's "function calls" is asserted.
/// </summary>
public class FunctionsVerifyGapTests
{
    private const ScriptErrorKind Runtime = ScriptErrorKind.Runtime;

    private static string Repeat(string text, int count) => new StringBuilder(text.Length * count).Insert(0, text, count).ToString();

    // ---- F5 ----

    [Fact]
    public void F5_an_error_inside_an_argument_is_reported_before_the_argument_count_error()
    {
        var source = Script.Listing(
            "function pair(a, b):",
            "    return a + b",
            "print(pair(1 / 0))");

        Script.Run(source).ShouldFail(Runtime, line: 3, column: 14, messageContains: ["zero"], prints: []);
    }

    [Fact]
    public void F5_a_wrong_count_deep_inside_a_recursion_is_reported_at_that_call()
    {
        var source = Script.Listing(
            "function f(n):",
            "    if n == 150:",
            "        return f()",
            "    return f(n + 1)",
            "f(0)");

        Script.Run(source).ShouldFail(Runtime, line: 3, column: 16, messageContains: ["f"], prints: []);
    }

    // ---- F10 ----

    [Fact]
    public void F10_every_statement_of_a_body_counts_one_step()
    {
        // With MaxSteps 5 the body cannot finish: `f()` and the five prints are six statements. Whether the
        // definition line counts is not defined by the spec, so the run stops after "d" (it does not count)
        // or after "c" (it counts). If the body's statements did not count, all five lines would print.
        var source = Script.Listing(
            "function f():",
            """    print("a")""",
            """    print("b")""",
            """    print("c")""",
            """    print("d")""",
            """    print("e")""",
            "f()");

        var outcome = Script.Run(source, new ScriptOptions(MaxSteps: 5))
            .ShouldFail(Runtime, line: null, messageContains: ["step limit"]);

        var printed = string.Join(",", outcome.Printed);
        outcome.Verify(printed is "a,b,c,d" or "a,b,c"
            ? []
            : [$"Expected the run to stop inside the body after \"a,b,c,d\" or \"a,b,c\", but it printed \"{printed}\"."]);
    }

    // ---- F9: endless recursion through every place a call can stand, short lines ----

    [Theory]
    [InlineData("in a while condition", "function f(n):\n    while f(n + 1):\n        print(1)\n    return true\nf(0)")]
    [InlineData("in a for header", "function f(n):\n    for i in range(f(n + 1)):\n        print(1)\n    return 1\nf(0)")]
    [InlineData("in an if condition", "function f(n):\n    if f(n + 1):\n        print(1)\n    return true\nf(0)")]
    [InlineData("in an argument of itself", "function f(n):\n    return f(f(n + 1))\nf(0)")]
    [InlineData("in an argument of print", "function f(n):\n    print(f(n + 1))\nf(0)")]
    [InlineData("in a var", "function f(n):\n    var x = f(n + 1)\nf(0)")]
    [InlineData("in an assignment to a top-level variable", "var t = 0\nfunction f(n):\n    t = f(n + 1)\nf(0)")]
    [InlineData("in a loop of the body", "function f(n):\n    for i in range(10):\n        f(n + 1)\nf(0)")]
    [InlineData("in an endless loop of the body", "function f(n):\n    while true:\n        f(n + 1)\nf(0)")]
    [InlineData("three functions in a ring", "function a(n):\n    return b(n + 1)\nfunction b(n):\n    return c(n + 1)\nfunction c(n):\n    return a(n + 1)\na(0)")]
    [InlineData("called from a top-level loop", "function f(n):\n    return f(n + 1)\nfor i in range(5):\n    f(i)")]
    public void F9_endless_recursion_with_short_lines_stops_with_the_call_limit(string where, string source)
    {
        Script.Run(source, label: $"004 F9 endless recursion {where}")
            .ShouldFail(Runtime, line: null, messageContains: ["function calls"], prints: []);
    }

    // ---- F9: endless recursion under deep lines and deep blocks ----

    public static IEnumerable<object[]> DeepRecursions()
    {
        // The recursive call at the deepest leaf of a 198-operation chain.
        yield return ["call at the bottom of a long chain", Script.Listing("function f(n):", "    return f(n + 1)" + Repeat(" + 1", 198), "f(0)")];

        // Nested additions close to the parser's nesting limit, the call innermost.
        yield return ["call inside 95 nested additions", Script.Listing("function f(n):", "    return " + Repeat("(1 + ", 95) + "f(n + 1)" + Repeat(")", 95), "f(0)")];

        // Calls nested in arguments: every one of them recurses.
        yield return ["call nested 95 deep in its own arguments", Script.Listing("function f(n):", "    return " + Repeat("f(", 95) + "n + 1" + Repeat(")", 95), "f(0)")];

        // Nested blocks close to the parser's nesting limit, the call innermost.
        var blocks = new StringBuilder("function f(n):\n");
        for (var depth = 1; depth <= 95; depth++)
        {
            blocks.Append(new string(' ', 4 * depth)).Append("if true:\n");
        }

        blocks.Append(new string(' ', 4 * 96)).Append("f(n + 1)\n").Append("f(0)\n");
        yield return ["call inside 95 nested blocks", blocks.ToString()];

        // Both: nested loops, and a long chain at the innermost.
        var both = new StringBuilder("function f(n):\n");
        for (var depth = 1; depth <= 95; depth++)
        {
            both.Append(new string(' ', 4 * depth)).Append("while true:\n");
        }

        both.Append(new string(' ', 4 * 96)).Append("var x = f(n + 1)" + Repeat(" + 1", 198) + "\n").Append("f(0)\n");
        yield return ["long chain inside 95 nested loops", both.ToString()];

        // A long argument list passed down an endless recursion.
        var parameters = string.Join(", ", Enumerable.Range(0, 2_000).Select(i => "a" + i));
        var arguments = string.Join(", ", Enumerable.Range(0, 2_000).Select(i => i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        yield return ["2,000 parameters passed down", Script.Listing($"function f({parameters}):", $"    return f({parameters})", $"f({arguments})")];
    }

    [Theory]
    [MemberData(nameof(DeepRecursions))]
    public void F9_endless_recursion_under_deep_lines_and_blocks_returns_a_runtime_error(string what, string source)
    {
        var outcome = Script.Run(source, label: $"004 F9 {what}").ShouldFail(Runtime, line: null, prints: []);

        var error = outcome.Result!.Error!;
        outcome.Verify(error.Line >= 1 && error.Column >= 1 && !string.IsNullOrEmpty(error.Message)
            ? []
            : [$"Expected Line >= 1, Column >= 1 and a message (AC-32), but got line {error.Line}, column {error.Column}."]);
    }

    // ---- F9: large programs that must succeed ----

    [Fact]
    public void F9_a_function_with_10000_parameters_is_called_with_10000_arguments()
    {
        var parameters = string.Join(", ", Enumerable.Range(0, 10_000).Select(i => "a" + i));
        var arguments = string.Join(", ", Enumerable.Range(0, 10_000).Select(i => i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        var source = Script.Listing($"function f({parameters}):", "    return a0 + a9999", $"print(f({arguments}))");

        Script.Run(source, label: "004 F9 10,000 parameters").ShouldSucceedPrinting("9999");
    }

    [Fact]
    public void F9_after_deep_recursions_have_returned_the_call_limit_still_holds()
    {
        // Two recursions 151 calls deep return (the count of calls in progress goes back down), then an endless
        // one is still stopped by the call limit. 151 is not the exact limit, which the spec leaves open.
        var source = Script.Listing(
            "function sum_to(n):",
            "    if n == 0:",
            "        return 0",
            "    return n + sum_to(n - 1)",
            "print(sum_to(150))",
            "print(sum_to(150))",
            "function forever(n):",
            "    return forever(n + 1)",
            "forever(0)");

        Script.Run(source).ShouldFail(Runtime, line: 8, messageContains: ["function calls"], prints: ["11325", "11325"]);
    }
}
