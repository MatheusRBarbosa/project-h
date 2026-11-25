namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 004 (functions), "Language rules" F1 to F11. The acceptance criteria are examples of these rules;
/// the programs here are other examples the rules state directly: the same rule in another block, the other
/// side of a rule. Each test is named after the rule it reads from. Nothing here covers what the spec lists
/// under "Not defined by this spec".
///
/// This class also holds what replaces the `function` and `return` rows of spec 001 that expected
/// "not supported yet" (F11): spec 001 AC-37 row 1, and the `function` / `return` rows of
/// <see cref="LanguageRulesTests"/>' R2 theory that no spec 004 criterion (AC-28, AC-36, AC-37) took over.
/// </summary>
public class FunctionRulesTests
{
    private const ScriptErrorKind Parse = ScriptErrorKind.Parse;
    private const ScriptErrorKind Runtime = ScriptErrorKind.Runtime;

    private static readonly string[] Nothing = [];

    private static RunOutcome Prints(string source, params string[] expected)
        => Script.Run(source).ShouldSucceedPrinting(expected);

    /// <summary>
    /// The run fails as stated and, as spec 001 R10 and spec 004 AC-32 ask of every error, Line and Column
    /// are 1 or more and Message is a non-empty text without the file name.
    /// </summary>
    private static RunOutcome Fails(
        string source,
        ScriptErrorKind? kind,
        int? line,
        int? column = null,
        string[]? message = null,
        string[]? prints = null)
    {
        var outcome = Script.Run(source).ShouldFail(kind, line, column, message, prints);

        var problems = new List<string>();
        var error = outcome.Result!.Error!;
        if (error.Column < 1)
        {
            problems.Add($"Expected Error.Column >= 1, but it is {error.Column}.");
        }

        if (string.IsNullOrEmpty(error.Message))
        {
            problems.Add("Expected Error.Message not to be empty.");
        }
        else if (error.Message.Contains("main.ai", StringComparison.Ordinal))
        {
            problems.Add("Expected Error.Message not to contain \"main.ai\".");
        }

        return outcome.Verify(problems);
    }

    /// <summary>A Parse error caused by `function` or `return`: the message no longer says "not supported yet".</summary>
    private static RunOutcome FailsWithoutNotSupportedYet(string source, int line, int? column = null)
        => FunctionFailingPrograms.ShouldNotSayNotSupportedYet(Fails(source, Parse, line, column, prints: Nothing));

    // ---- F1. Definition ----

    [Fact]
    public void F1_a_comment_may_follow_the_colon_of_a_definition()
    {
        var source = Script.Listing(
            "function f(a, b):  # adds",
            "    return a + b # the sum",
            "print(f(1, 2))");

        Prints(source, "3");
    }

    // ---- F2. Where functions can be defined ----

    [Theory]
    [InlineData("while false:\n    function f():\n        return 1", 2, 5)]
    [InlineData("if false:\n    print(1)\nelif true:\n    function f():\n        return 1", 4, 5)]
    [InlineData("if false:\n    print(1)\nelse:\n    function f():\n        return 1", 4, 5)]
    [InlineData("function outer():\n    if true:\n        function inner():\n            return 1\n    return 1", 3, 9)]
    [InlineData("for i in range(2):\n    while false:\n        function f():\n            return 1", 3, 9)]
    public void F2_a_function_line_inside_any_block_is_a_parse_error_at_the_word_function(string source, int line, int column)
    {
        FailsWithoutNotSupportedYet(source, line, column);
    }

    // ---- F3. Names ----

    [Theory]
    [InlineData("function while():\n    return 1")]
    [InlineData("function true():\n    return 1")]
    [InlineData("function return():\n    return 1")]
    [InlineData("function function():\n    return 1")]
    [InlineData("function f(a, b, a):\n    return a")]
    [InlineData("function f(if):\n    return 1")]
    [InlineData("function f(return):\n    return 1")]
    public void F3_keywords_as_names_and_repeated_parameters_are_parse_errors(string source)
    {
        FailsWithoutNotSupportedYet(source, line: 1);
    }

    // ---- F4. A definition is known in the whole program ----

    [Fact]
    public void F4_the_run_goes_on_after_the_block_of_a_definition()
    {
        var source = Script.Listing(
            "var x = 1",
            "function f():",
            "    x = 100",
            "    print(\"body\")",
            "x = x + 1",
            "print(x)");

        Prints(source, "2");
    }

    // ---- F6. What a function body can see ----

    [Fact]
    public void F6_a_nested_block_in_the_body_may_reuse_a_parameter_name()
    {
        var source = Script.Listing(
            "function f(a):",
            "    if true:",
            "        var a = 2",
            "        print(a)",
            "    print(a)",
            "f(1)");

        Prints(source, "2", "1");
    }

    [Fact]
    public void F6_every_call_in_progress_has_its_own_parameters_and_variables()
    {
        var source = Script.Listing(
            "function depth(n):",
            "    var mine = n * 10",
            "    if n > 0:",
            "        depth(n - 1)",
            "    return n + mine",
            "print(depth(3))");

        Prints(source, "33");
    }

    // ---- F7. return ----

    [Theory]
    [InlineData("while true:\n    return", 2, 5)]
    [InlineData("for i in range(1):\n    if true:\n        return i", 3, 9)]
    [InlineData("if false:\n    print(1)\nelse:\n    return 1", 4, 5)]
    public void F7_return_in_any_block_of_the_top_level_is_a_parse_error_at_the_word_return(string source, int line, int column)
    {
        FailsWithoutNotSupportedYet(source, line, column);
    }

    [Fact]
    public void F7_return_ends_the_whole_call_from_a_loop_nested_in_a_loop()
    {
        var source = Script.Listing(
            "function find(target):",
            "    for row in range(5):",
            "        for col in range(5):",
            "            if row * 5 + col == target:",
            "                return row * 10 + col",
            "    return -1",
            "print(find(7), find(24), find(25))");

        Prints(source, "12 44 -1");
    }

    // ---- F8. Using a call ----

    [Fact]
    public void F8_a_call_in_a_while_condition()
    {
        var source = Script.Listing(
            "var n = 0",
            "function below(limit):",
            "    return n < limit",
            "while below(3):",
            "    n = n + 1",
            "print(n)");

        Prints(source, "3");
    }

    [Theory]
    [InlineData("function area(w, h):\n    return w * h\nprint(area)")]
    [InlineData("function area(w, h):\n    return w * h\nvar b = area + 1")]
    [InlineData("function area(w, h):\n    return w * h\nif area:\n    print(1)")]
    public void F8_a_function_name_without_parentheses_is_a_runtime_error_naming_it(string source)
    {
        // F8 gives no column for these; AC-23 is the criterion that pins one.
        Fails(source, Runtime, line: 3, message: ["area"], prints: Nothing);
    }

    // ---- F9. Call depth ----

    [Fact]
    public void F9_the_limit_counts_calls_in_progress_not_calls_made()
    {
        var source = Script.Listing(
            "function one():",
            "    return 1",
            "function sum_to(n):",
            "    if n == 0:",
            "        return 0",
            "    return n + sum_to(n - 1)",
            "var total = 0",
            "for i in range(1000):",
            "    total = total + one()",
            "print(total)",
            "print(sum_to(100), sum_to(100), sum_to(100))");

        Prints(source, "1000", "5050 5050 5050");
    }

    [Fact]
    public void F9_a_return_from_inside_loops_ends_the_call_for_the_limit_too()
    {
        var source = Script.Listing(
            "function first(n):",
            "    while true:",
            "        for i in range(3):",
            "            if i == 1:",
            "                return n",
            "var total = 0",
            "for k in range(300):",
            "    total = total + first(1)",
            "print(total)");

        Prints(source, "300");
    }

    // ---- F11. Words: what replaces spec 001's "not supported yet" rows for `function` and `return` ----

    [Fact]
    public void F11_the_spec_001_AC37_function_program_is_now_a_definition_that_runs_nothing()
    {
        // Spec 001 AC-37 row 1. Spec 004 F11 replaces it: the definition is valid and runs nothing (F4).
        Prints(Script.Joined("function foo(a, b):", "    print(a)"));
    }

    [Theory]
    [InlineData("print(1)\nif true:\n    print(2)\n    return", 4, 5)]
    [InlineData("var return = 1", 1, 5)]
    [InlineData("print(1) return", 1, 10)]
    [InlineData("for i in return:\n    print(1)", 1, 10)]
    public void F11_return_outside_a_function_anywhere_is_a_parse_error_at_the_word_return(string source, int line, int column)
    {
        // The `return` rows of spec 001's R2 theory, under F7: Parse at the word `return`, and the message no
        // longer says "not supported yet". The other rows of that theory are spec 004 criteria now:
        // `return` is AC-28 row 2; `var x = return`, `if true: return`, `var x = (1 return)` and `else return`
        // are AC-36 rows 1 to 4.
        FailsWithoutNotSupportedYet(source, line, column);
    }

    [Theory]
    [InlineData("function f():\n    print(return)", 2, 11)]
    [InlineData("function f():\n    if return:\n        print(1)", 2, 8)]
    [InlineData("function f(a):\n    a = return", 2, 9)]
    public void F7_return_in_the_middle_of_a_line_inside_a_function_is_a_parse_error_at_the_word_return(string source, int line, int column)
    {
        FailsWithoutNotSupportedYet(source, line, column);
    }

    [Theory]
    [InlineData("function f():\n    return function", 2, 12)]
    [InlineData("var x = (function)", 1, 10)]
    [InlineData("for i in range(function):\n    print(i)", 1, 16)]
    public void F2_function_anywhere_but_the_start_of_a_line_is_a_parse_error_at_the_word_function(string source, int line, int column)
    {
        // The `function` rows of spec 001's R2 theory are spec 004 AC-37 now (`x = function`,
        // `while function:`, and `function(1)` at line 1 only). These are more places F2 names the same way.
        FailsWithoutNotSupportedYet(source, line, column);
    }
}
