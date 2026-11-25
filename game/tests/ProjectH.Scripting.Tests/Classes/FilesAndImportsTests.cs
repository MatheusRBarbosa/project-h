namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 005 (classes, files and imports), "Class files" and "Imports": AC-15 to AC-22. The failing projects are
/// in <see cref="ClassFailingProjects"/>, where each row carries exactly what its criterion states.
/// </summary>
public class FilesAndImportsTests
{
    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-15", MemberType = typeof(ClassFailingProjects))]
    public void AC15_malformed_class_files_are_parse_errors_in_the_class_file(string project)
    {
        ClassFailingProjects.Check(project);
    }

    [Fact]
    public void AC16_class_in_main_ai_is_a_parse_error_that_no_longer_says_not_supported_yet()
    {
        ClassFailingProjects.Check("005 AC-16");
    }

    [Fact]
    public void AC17_files_that_are_not_reached_are_not_read()
    {
        var main = Project.MainFile("print(\"ok\")");
        var broken = Project.File("Broken.ai", "this is @ not code");
        var lonely = Project.File("Lonely.ai", Script.Joined(
            "class Lonely:",
            "    var x = this.say()",
            "    function say():",
            "        print(\"lonely\")",
            "        return 1"));

        Project.Run(main, broken, lonely).ShouldSucceedPrinting("ok");
    }

    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-18", MemberType = typeof(ClassFailingProjects))]
    public void AC18_malformed_imports_are_parse_errors(string project)
    {
        ClassFailingProjects.Check(project);
    }

    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-19", MemberType = typeof(ClassFailingProjects))]
    public void AC19_unknown_imports_are_parse_errors_at_the_name(string project)
    {
        ClassFailingProjects.Check(project);
    }

    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-20", MemberType = typeof(ClassFailingProjects))]
    public void AC20_circular_imports_are_parse_errors_at_the_import_that_closes_the_circle(string project)
    {
        ClassFailingProjects.Check(project);
    }

    [Fact]
    public void AC20_a_diamond_is_not_circular()
    {
        // The project of AC-3: A and B both import Counter.
        Project.Run(SpecFiles.Counter, SpecFiles.AddsOne, SpecFiles.AddsHundred, SpecFiles.DiamondMain)
            .ShouldSucceedPrinting("102");
    }

    [Fact]
    public void AC21_imports_are_not_passed_on()
    {
        // Prints "1". Fails with Runtime in main.ai at line 3, column 7, message contains "Inner".
        ClassFailingProjects.Check("005 AC-21");
    }

    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-22", MemberType = typeof(ClassFailingProjects))]
    public void AC22_an_imported_name_cannot_be_reused_in_its_file(string project)
    {
        ClassFailingProjects.Check(project);
    }
}
