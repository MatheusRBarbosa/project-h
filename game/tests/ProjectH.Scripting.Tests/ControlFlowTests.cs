namespace ProjectH.Scripting.Tests;

/// <summary>Spec 001, "if, while, for": AC-24 to AC-30. The failing programs are in <see cref="FailingPrograms"/>.</summary>
public class ControlFlowTests
{
    [Theory]
    [InlineData(7, "medium")]
    [InlineData(3, "small")]
    [InlineData(50, "large")]
    [InlineData(500, "huge")]
    public void AC24_if_elif_else_runs_exactly_one_branch(int n, string branch)
    {
        var source = Script.Listing(
            $"var n = {n}",
            "if n < 5:",
            """    print("small")""",
            "elif n < 10:",
            """    print("medium")""",
            "elif n < 100:",
            """    print("large")""",
            "else:",
            """    print("huge")""",
            """print("done")""");

        Script.Run(source).ShouldSucceedPrinting(branch, "done");
    }

    [Fact]
    public void AC25_nested_if_and_if_without_else()
    {
        var source = Script.Listing(
            "var a = 5",
            "if a > 1:",
            "    if a > 3:",
            """        print("big")""",
            "    else:",
            """        print("mid")""",
            """    print("after inner")""",
            "if a > 100:",
            """    print("never")""",
            """print("end")""");

        Script.Run(source).ShouldSucceedPrinting("big", "after inner", "end");
    }

    [Fact]
    public void AC26_while_runs_its_block_while_the_condition_is_truthy()
    {
        Script.Run(CountDownFrom(3)).ShouldSucceedPrinting("3", "2", "1", "liftoff");
    }

    [Fact]
    public void AC26_while_checks_the_condition_before_the_first_iteration()
    {
        Script.Run(CountDownFrom(0)).ShouldSucceedPrinting("liftoff");
    }

    private static string CountDownFrom(int start) => Script.Listing(
        $"var i = {start}",
        "while i > 0:",
        "    print(i)",
        "    i = i - 1",
        """print("liftoff")""");

    [Theory]
    [InlineData("for i in range(3):", new[] { "0", "1", "2" })]
    [InlineData("for i in range(2, 5):", new[] { "2", "3", "4" })]
    [InlineData("for i in range(1, 2 + 2):", new[] { "1", "2", "3" })]
    [InlineData("for i in range(-1, 2):", new[] { "-1", "0", "1" })]
    [InlineData("for i in range(0):", new string[0])]
    [InlineData("for i in range(-3):", new string[0])]
    [InlineData("for i in range(5, 5):", new string[0])]
    [InlineData("for i in range(5, 2):", new string[0])]
    public void AC27_for_in_range(string header, string[] prints)
    {
        // The body is the single line `    print(i)`.
        var source = Script.Listing(header, "    print(i)");

        Script.Run(source).ShouldSucceedPrinting(prints);
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-27 error", MemberType = typeof(FailingPrograms))]
    public void AC27_for_in_range_errors_fail_at_line_1_and_print_nothing(string program)
    {
        FailingPrograms.Check(program);
    }

    [Fact]
    public void AC27_range_outside_a_for_header_fails_at_line_1()
    {
        // `var r = range(3)`: Parse or Runtime, the kind is not asserted.
        FailingPrograms.Check("AC-27 var r = range(3)");
    }

    [Fact]
    public void AC28_range_bounds_are_read_once_and_the_loop_variable_ends_with_the_loop()
    {
        // Prints "3 10", then fails with Runtime at line 7, message contains "i".
        FailingPrograms.Check("AC-28");
    }

    [Fact]
    public void AC29_loop_variable_does_not_touch_an_outer_variable_and_loops_nest()
    {
        var source = Script.Listing(
            "var i = 100",
            "for i in range(2):",
            "    print(i)",
            "print(i)",
            "for row in range(2):",
            "    for col in range(2):",
            "        print(row, col)");

        Script.Run(source).ShouldSucceedPrinting("0", "1", "100", "0 0", "0 1", "1 0", "1 1");
    }

    [Fact]
    public void AC30_loop_and_condition_together()
    {
        var source = Script.Listing(
            "for i in range(1, 6):",
            "    if i % 2 == 0:",
            """        print(i, "even")""",
            "    else:",
            """        print(i, "odd")""");

        Script.Run(source).ShouldSucceedPrinting("1 odd", "2 even", "3 odd", "4 even", "5 odd");
    }
}
