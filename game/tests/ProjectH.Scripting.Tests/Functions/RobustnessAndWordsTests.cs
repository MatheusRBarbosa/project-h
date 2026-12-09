using System.Text;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 004 (functions), "Robustness and words": AC-30 to AC-33. A run that throws, or that kills the process
/// (a stack overflow takes the whole test run with it), fails here; a run that has not returned after
/// <see cref="Script.ReturnDeadline"/> (10 seconds) fails its test.
/// </summary>
public class FunctionsRobustnessAndWordsTests
{
    [Fact]
    public void AC30_ten_thousand_definitions_then_a_call_to_the_last_one()
    {
        var source = new StringBuilder();
        for (var i = 0; i < 10_000; i++)
        {
            source.Append("function f").Append(i).Append("():\n");
            source.Append("    return ").Append(i).Append('\n');
        }

        source.Append("print(f9999())\n");

        Script.Run(source.ToString(), label: "004 AC-30 row 1: 10,000 definitions").ShouldSucceedPrinting("9999");
    }

    [Fact]
    public void AC30_a_call_with_200000_arguments_fails_at_line_3()
    {
        FunctionFailingPrograms.Check("004 AC-30 row 2: 200,000 arguments");
    }

    [Fact]
    public void AC30_endless_recursion_inside_nested_expressions_fails_with_a_runtime_error()
    {
        // Message not asserted (spec 004, "Not defined by this spec").
        FunctionFailingPrograms.Check("004 AC-30 row 3: nested expression around endless recursion");
    }

    [Fact]
    public void AC31_runs_do_not_share_functions()
    {
        Script.Run(Script.Joined("function stored():", "    return 1"), label: "004 AC-31 first run")
            .ShouldSucceedPrinting();

        // Second call: `print(stored())` fails with Runtime at line 1, message contains "stored".
        FunctionFailingPrograms.Check("004 AC-31 second run: print(stored())");
    }

    [Theory]
    [MemberData(nameof(FunctionFailingPrograms.AllRows), MemberType = typeof(FunctionFailingPrograms))]
    public void AC32_error_fields_are_always_filled(string program)
    {
        var outcome = FunctionFailingPrograms.Get(program).Run();

        var problems = new List<string>();
        var error = outcome.Result?.Error;
        if (error is null)
        {
            problems.Add("Expected a non-null Error.");
        }
        else
        {
            if (error.Line < 1)
            {
                problems.Add($"Expected Error.Line >= 1, but it is {error.Line}.");
            }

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
        }

        outcome.Verify(problems);
    }

    // Spec 005 (C11, AC-28) replaces the count of AC-33: the keywords are now 22 words (23 since spec 070), checked exactly by
    // ErrorsLimitsAndWordsTests.AC28_keywords_are_exactly_the_22_words_and_run_once_of_spec_070_each_once_in_any_order. What remains of
    // AC-33 here is that the 18 words of spec 001, `function` and `return` included, are all still keywords.
    [Fact]
    public void AC33_the_18_words_of_spec_001_including_function_and_return_are_still_keywords()
    {
        string[] the18Words =
        [
            "var", "if", "elif", "else", "while", "for", "in", "and", "or", "not", "true", "false", "null",
            "function", "class", "return", "break", "continue",
        ];

        var keywords = AiScript.Keywords;

        Assert.NotNull(keywords);
        Assert.Contains("function", keywords);
        Assert.Contains("return", keywords);
        Assert.All(the18Words, word => Assert.Contains(word, keywords));
    }
}
