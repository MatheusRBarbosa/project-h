namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 004 (functions), "Errors": AC-21 to AC-29. Every failing program is in
/// <see cref="FunctionFailingPrograms"/>, where each row carries exactly what its criterion states.
/// </summary>
public class FunctionsErrorsTests
{
    [Theory]
    [MemberData(nameof(FunctionFailingPrograms.Rows), "004 AC-21", MemberType = typeof(FunctionFailingPrograms))]
    public void AC21_an_error_inside_a_function_points_into_the_function(string program)
    {
        FunctionFailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FunctionFailingPrograms.Rows), "004 AC-22", MemberType = typeof(FunctionFailingPrograms))]
    public void AC22_wrong_number_of_arguments(string program)
    {
        FunctionFailingPrograms.Check(program);
    }

    [Fact]
    public void AC23_a_functions_name_is_not_a_value()
    {
        FunctionFailingPrograms.Check("004 AC-23");
    }

    [Fact]
    public void AC24_unknown_and_miscased_function_names()
    {
        FunctionFailingPrograms.Check("004 AC-24");
    }

    [Theory]
    [MemberData(nameof(FunctionFailingPrograms.Rows), "004 AC-25", MemberType = typeof(FunctionFailingPrograms))]
    public void AC25_definition_mistakes_are_parse_errors(string program)
    {
        FunctionFailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FunctionFailingPrograms.Rows), "004 AC-26", MemberType = typeof(FunctionFailingPrograms))]
    public void AC26_names_a_function_cannot_have(string program)
    {
        FunctionFailingPrograms.Check(program);
    }

    [Fact]
    public void AC26_function_names_are_case_sensitive()
    {
        var source = Script.Joined(
            "function area():",
            "    return 1",
            "function Area():",
            "    return 2",
            "print(area(), Area())");

        Script.Run(source).ShouldSucceedPrinting("1 2");
    }

    [Theory]
    [MemberData(nameof(FunctionFailingPrograms.Rows), "004 AC-27", MemberType = typeof(FunctionFailingPrograms))]
    public void AC27_functions_only_at_the_top_level(string program)
    {
        FunctionFailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FunctionFailingPrograms.Rows), "004 AC-28", MemberType = typeof(FunctionFailingPrograms))]
    public void AC28_return_outside_a_function(string program)
    {
        FunctionFailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FunctionFailingPrograms.Rows), "004 AC-29", MemberType = typeof(FunctionFailingPrograms))]
    public void AC29_class_break_and_continue_are_still_reserved_also_inside_functions(string program)
    {
        FunctionFailingPrograms.Check(program);
    }

    // ---- Added after RED (answers to the qa-agent) ----

    [Fact]
    public void AC34_arguments_are_evaluated_before_the_argument_count_is_checked()
    {
        // Prints "x". Fails with Runtime at line 6, column 7, message contains "pair".
        FunctionFailingPrograms.Check("004 AC-34");
    }

    [Theory]
    [MemberData(nameof(FunctionFailingPrograms.Rows), "004 AC-36 row", MemberType = typeof(FunctionFailingPrograms))]
    public void AC36_return_in_the_middle_of_a_line_points_at_return(string program)
    {
        FunctionFailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FunctionFailingPrograms.Rows), "004 AC-37 row", MemberType = typeof(FunctionFailingPrograms))]
    public void AC37_function_in_the_middle_of_a_line_points_at_function(string program)
    {
        FunctionFailingPrograms.Check(program);
    }

    [Fact]
    public void AC37_a_line_starting_with_function_is_a_definition_so_function_1_is_a_parse_error_at_line_1()
    {
        FunctionFailingPrograms.Check("004 AC-37 function(1)");
    }
}
