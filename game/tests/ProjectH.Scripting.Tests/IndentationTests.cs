namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 001, "Indentation": AC-41 to AC-47. The exact whitespace matters, so the sources of AC-41, AC-42 and
/// AC-47 are the C# string literals of the spec. The failing programs are in <see cref="FailingPrograms"/>.
/// </summary>
public class IndentationTests
{
    [Fact]
    public void AC41_tabs_work_as_indentation()
    {
        const string source = "var i = 0\nwhile i < 2:\n\tif i == 0:\n\t\tprint(\"first\")\n\ti = i + 1\nprint(\"end\")";

        Script.Run(source).ShouldSucceedPrinting("first", "end");
    }

    [Fact]
    public void AC42_any_consistent_width_works_and_blocks_may_use_different_widths()
    {
        // 2 spaces, then 8.
        const string source = "if true:\n  print(\"a\")\n  if true:\n        print(\"b\")\n  print(\"c\")\nprint(\"d\")";

        Script.Run(source).ShouldSucceedPrinting("a", "b", "c", "d");
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-43", MemberType = typeof(FailingPrograms))]
    public void AC43_a_header_needs_an_indented_block(string program)
    {
        FailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-44", MemberType = typeof(FailingPrograms))]
    public void AC44_unexpected_indentation(string program)
    {
        FailingPrograms.Check(program);
    }

    [Fact]
    public void AC45_going_back_to_an_indentation_that_matches_no_open_block()
    {
        // 8 spaces, then 4: prints nothing and fails with Parse at line 3.
        FailingPrograms.Check("AC-45");
    }

    [Theory]
    [MemberData(nameof(FailingPrograms.Rows), "AC-46", MemberType = typeof(FailingPrograms))]
    public void AC46_tabs_and_spaces_cannot_be_mixed_in_one_file(string program)
    {
        FailingPrograms.Check(program);
    }

    [Fact]
    public void AC47_blank_and_comment_only_lines_never_cause_indentation_errors()
    {
        const string source = "if true:\n    print(\"a\")\n\t# a comment indented with a tab\n\t\n\n# a comment at column 1\n    print(\"b\")\nprint(\"c\")";

        Script.Run(source).ShouldSucceedPrinting("a", "b", "c");
    }
}
