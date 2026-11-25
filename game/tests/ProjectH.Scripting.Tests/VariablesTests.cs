namespace ProjectH.Scripting.Tests;

/// <summary>Spec 001, "Variables": AC-17 to AC-23. The failing programs are in <see cref="FailingPrograms"/>.</summary>
public class VariablesTests
{
    [Fact]
    public void AC17_create_change_and_change_kind()
    {
        var source = Script.Listing(
            "var count = 1",
            "var label = 'items'",
            "count = count + 2",
            "print(count, label)",
            "label = 10",
            "print(label)");

        Script.Run(source).ShouldSucceedPrinting("3 items", "10");
    }

    [Fact]
    public void AC18_a_name_may_contain_a_keyword()
    {
        var source = Script.Listing(
            "var classroom = 1",
            "var iffy = 2",
            "var format = 3",
            "var _x1 = 4",
            "print(classroom, iffy, format, _x1)");

        Script.Run(source).ShouldSucceedPrinting("1 2 3 4");
    }

    [Fact]
    public void AC19_a_block_uses_and_changes_outer_variables_and_its_own_variables_end_with_it()
    {
        // Prints "3 2", "3", then fails with Runtime at line 7, column 7, message contains "y".
        FailingPrograms.Check("AC-19");
    }

    [Fact]
    public void AC20_a_nested_block_may_reuse_an_outer_name()
    {
        var source = Script.Listing(
            "var x = 1",
            "if true:",
            "    var x = 2",
            "    print(x)",
            "print(x)");

        Script.Run(source).ShouldSucceedPrinting("2", "1");
    }

    [Fact]
    public void AC21_a_loop_body_is_a_fresh_scope_on_every_iteration()
    {
        var source = Script.Listing(
            "var i = 0",
            "while i < 3:",
            "    var twice = i * 2",
            "    print(twice)",
            "    i = i + 1");

        Script.Run(source).ShouldSucceedPrinting("0", "2", "4");
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-22", MemberType = typeof(FailingPrograms))]
    public void AC22_variable_errors(string program)
    {
        FailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-23", MemberType = typeof(FailingPrograms))]
    public void AC23_error_columns_count_from_1_and_a_tab_is_one_column(string program)
    {
        FailingPrograms.Check(program);
    }
}
