namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 004 (functions), "What a function can see": AC-10 to AC-17. The failing programs are in
/// <see cref="FunctionFailingPrograms"/>.
/// </summary>
public class FunctionsScopeTests
{
    [Fact]
    public void AC10_parameters_are_copies()
    {
        var source = Script.Listing(
            "var n = 1",
            "function bump(n):",
            "    n = n + 10",
            "    return n",
            "print(bump(n), n)");

        Script.Run(source).ShouldSucceedPrinting("11 1");
    }

    [Fact]
    public void AC11_variables_of_a_call_end_with_it_and_every_call_starts_fresh()
    {
        // Prints "1 1", then fails with Runtime at line 6, message contains "count".
        FunctionFailingPrograms.Check("004 AC-11");
    }

    [Fact]
    public void AC12_a_function_reads_and_changes_top_level_variables()
    {
        var source = Script.Listing(
            "var total = 0",
            "function add_to_total(amount):",
            "    total = total + amount",
            "add_to_total(5)",
            "add_to_total(7)",
            "print(total)");

        Script.Run(source).ShouldSucceedPrinting("12");
    }

    [Fact]
    public void AC13_a_local_var_hides_a_top_level_variable_without_touching_it()
    {
        var source = Script.Listing(
            "var name = \"city\"",
            "function rename():",
            "    var name = \"local\"",
            "    return name",
            "print(rename(), name)");

        Script.Run(source).ShouldSucceedPrinting("local city");
    }

    [Fact]
    public void AC14_a_function_does_not_see_its_callers_variables()
    {
        // Prints nothing. Fails with Runtime at line 2, column 12, message contains "secret".
        FunctionFailingPrograms.Check("004 AC-14");
    }

    [Fact]
    public void AC15_a_function_does_not_see_variables_inside_top_level_blocks()
    {
        // Prints nothing. Fails with Runtime at line 2, message contains "hidden".
        FunctionFailingPrograms.Check("004 AC-15");
    }

    [Fact]
    public void AC16_a_top_level_variable_that_exists_when_the_line_runs_is_seen()
    {
        var source = Script.Listing(
            "var limit = 5",
            "print(get_limit())",
            "function get_limit():",
            "    return limit");

        Script.Run(source).ShouldSucceedPrinting("5");
    }

    [Fact]
    public void AC16_a_top_level_variable_created_after_the_call_is_not_seen()
    {
        // Prints nothing. Fails with Runtime at line 4, message contains "limit".
        FunctionFailingPrograms.Check("004 AC-16 limit created after the call");
    }

    [Fact]
    public void AC17_var_with_a_parameters_name_in_the_bodys_own_block_is_an_error()
    {
        // Prints nothing. Fails with Runtime at line 2.
        FunctionFailingPrograms.Check("004 AC-17");
    }

    [Fact]
    public void AC35_a_function_cannot_see_the_loop_variable_of_the_for_it_is_called_from()
    {
        // Prints nothing. Fails with Runtime at line 2, column 12, message contains "i".
        FunctionFailingPrograms.Check("004 AC-35");
    }
}
