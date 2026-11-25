namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 005 (classes, files and imports), "this" and "Member access": AC-11 to AC-14. Every program here is in
/// <see cref="ClassFailingProjects"/>, where each row carries exactly what its criterion states.
/// </summary>
public class ThisAndMemberAccessTests
{
    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-11", MemberType = typeof(ClassFailingProjects))]
    public void AC11_misusing_this(string project)
    {
        ClassFailingProjects.Check(project);
    }

    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-12", MemberType = typeof(ClassFailingProjects))]
    public void AC12_a_method_does_not_see_the_variables_or_functions_of_main_ai(string project)
    {
        ClassFailingProjects.Check(project);
    }

    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-13 row", MemberType = typeof(ClassFailingProjects))]
    public void AC13_member_access_errors(string project)
    {
        ClassFailingProjects.Check(project);
    }

    [Fact]
    public void AC13_a_class_used_without_import_fails_and_the_message_says_import()
    {
        ClassFailingProjects.Check("005 AC-13 no import");
    }

    [Fact]
    public void AC13_member_access_on_a_variable_fails_at_the_variable()
    {
        ClassFailingProjects.Check("005 AC-13 x.y on a variable");
    }

    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-14", MemberType = typeof(ClassFailingProjects))]
    public void AC14_malformed_member_access_is_a_parse_error(string project)
    {
        ClassFailingProjects.Check(project);
    }
}
