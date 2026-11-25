namespace ProjectH.Scripting.Tests;

/// <summary>Spec 001, "Running and printing": AC-1 to AC-7.</summary>
public class RunningAndPrintingTests
{
    [Fact]
    public void AC1_hello_world()
    {
        Script.Run(Script.Listing("""print("Hello, world!")"""))
            .ShouldSucceedPrinting("Hello, world!");
    }

    [Theory]
    [InlineData("")]
    [InlineData("\n\n")]
    [InlineData("   \n\t\n")]
    [InlineData("# only a comment")]
    [InlineData("# one\n\n# two\n")]
    public void AC2_empty_programs_succeed_and_print_nothing(string source)
    {
        Script.Run(source).ShouldSucceedPrinting();
    }

    [Fact]
    public void AC3_comments_and_blank_lines_are_ignored()
    {
        var source = Script.Listing(
            "# header comment",
            """print("a")  # trailing comment""",
            "",
            "    # an indented comment between statements",
            """print("#not a comment")""");

        Script.Run(source).ShouldSucceedPrinting("a", "#not a comment");
    }

    [Fact]
    public void AC4_print_joins_its_arguments_with_one_space()
    {
        var source = Script.Listing(
            """print(1, "two", true, false, null)""",
            "print()",
            """print("a" , 2)""");

        Script.Run(source).ShouldSucceedPrinting("1 two true false null", "", "a 2");
    }

    [Fact]
    public void AC5_windows_line_endings_and_no_line_ending_after_the_last_line()
    {
        const string source = "var a = 1\r\nif a == 1:\r\n    print(\"ok\")\r\nprint(\"end\")";

        Script.Run(source).ShouldSucceedPrinting("ok", "end");
    }

    [Fact]
    public void AC6_runs_do_not_share_anything()
    {
        Script.Run("var a = 1", label: "AC-6 first run").ShouldSucceed();

        // Second call: `print(a)` fails with Runtime at line 1.
        FailingPrograms.Check("AC-6 second run: print(a)");
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.AllRows), MemberType = typeof(FailingPrograms))]
    public void AC7_run_returns_a_result_for_every_failing_program(string program)
    {
        // An exception thrown by Run fails this test: Script.Run does not catch anything.
        var outcome = FailingPrograms.Get(program).Run();

        var problems = new List<string>();
        if (outcome.Result is null)
        {
            problems.Add("AiScript.Run returned null.");
        }
        else
        {
            if (outcome.Result.Success)
            {
                problems.Add("Expected the problem to be reported in the result (Success == false), but Success is true.");
            }

            if (outcome.Result.Error is null)
            {
                problems.Add("Expected the problem to be reported in the result (a non-null Error).");
            }
        }

        outcome.Verify(problems);
    }

    [Fact]
    public void AC7_null_source_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => AiScript.Run(null!, new RecordingOutput()));
    }

    [Fact]
    public void AC7_null_output_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => AiScript.Run("print(1)", null!));
    }
}
