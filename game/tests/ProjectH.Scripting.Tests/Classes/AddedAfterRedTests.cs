namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 005 (classes, files and imports), "Added after RED (answers to the qa-agent)": AC-29 to AC-32. The failing
/// projects are in <see cref="ClassFailingProjects"/>, so AC-24 checks their error fields too.
/// </summary>
public class AddedAfterRedTests
{
    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-29", MemberType = typeof(ClassFailingProjects))]
    public void AC29_member_errors_through_this(string project)
    {
        ClassFailingProjects.Check(project);
    }

    [Fact]
    public void AC29_through_this_the_arguments_are_evaluated_before_the_argument_count_is_checked()
    {
        // C6: "calling a method with the wrong number of arguments, with the arguments evaluated first".
        var t = Project.File("T.ai", Script.Listing(
            "class T:",
            "    function show():",
            "        print(\"x\")",
            "        return 1",
            "    function f():",
            "        return this.show(this.show())"));

        var outcome = Project.Run(t, Project.MainFile(Script.Listing("import T", "print(T.f())")))
            .ShouldFail(ScriptErrorKind.Runtime, line: 6, column: 21, messageContains: ["show"], prints: ["x"], file: "T.ai");
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    [Fact]
    public void AC30_each_file_chooses_its_own_indentation()
    {
        var tabs = Project.File("Tabs.ai", "class Tabs:\n\tfunction f():\n\t\treturn 1");
        var main = Project.MainFile("import Tabs\nif true:\n    print(Tabs.f())");

        Project.Run(tabs, main).ShouldSucceedPrinting("1");
    }

    [Fact]
    public void AC30_the_other_way_round_spaces_in_the_class_file_and_tabs_in_main_ai()
    {
        // C10: "main.ai may indent with spaces while a class file indents with tabs, or the other way round".
        var spaces = Project.File("Spaces.ai", "class Spaces:\n    function f():\n        return 2");
        var main = Project.MainFile("import Spaces\nif true:\n\tprint(Spaces.f())");

        Project.Run(spaces, main).ShouldSucceedPrinting("2");
    }

    [Fact]
    public void AC30_mixing_within_one_class_file_is_still_a_parse_error_in_that_file()
    {
        // C10: "Mixing within one file is still a Parse error in that file". Line 3 is the first line indented with
        // spaces after a tab-indented line.
        var mixed = Project.File("Mixed.ai", "class Mixed:\n\tvar a = 1\n    var b = 2");
        var main = Project.MainFile("import Mixed\nif true:\n    print(Mixed.a)");

        var outcome = Project.Run(mixed, main).ShouldFail(ScriptErrorKind.Parse, line: 3, prints: [], file: "Mixed.ai");
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-31", MemberType = typeof(ClassFailingProjects))]
    public void AC31_an_imported_name_cannot_be_given_to_a_member_or_a_loop_variable(string project)
    {
        ClassFailingProjects.Check(project);
    }

    [Fact]
    public void AC32_what_set_up_printed_before_a_runtime_error_stays()
    {
        // Prints "a set". Fails with Runtime in Half.ai at line 3, message contains "zero". main.ai never runs.
        ClassFailingProjects.Check("005 AC-32");
    }
}
