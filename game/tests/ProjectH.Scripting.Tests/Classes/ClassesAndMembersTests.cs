namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 005 (classes, files and imports), "Classes, attributes, methods": AC-1 to AC-10. Projects go through
/// <see cref="AiScript.RunProject"/> (through <see cref="Project"/>); the failing
/// ones are in <see cref="ClassFailingProjects"/>, where each row carries exactly what its criterion states.
/// </summary>
public class ClassesAndMembersTests
{
    [Fact]
    public void AC1_a_class_used_from_main_ai()
    {
        var main = Project.MainFile(Script.Listing(
            "import Traffic",
            "print(Traffic.speed)",
            "print(Traffic.describe())"));

        Project.Run(SpecFiles.Traffic, main).ShouldSucceedPrinting("3", "speed 3");
    }

    [Fact]
    public void AC2_changing_a_public_attribute_from_outside_and_a_method_changing_its_class()
    {
        Project.Run(SpecFiles.Counter, SpecFiles.CounterMain).ShouldSucceedPrinting("13 13", "many");
    }

    [Fact]
    public void AC3_one_shared_object_for_every_file_that_imports_it()
    {
        Project.Run(SpecFiles.Counter, SpecFiles.AddsOne, SpecFiles.AddsHundred, SpecFiles.DiamondMain)
            .ShouldSucceedPrinting("102");
    }

    [Fact]
    public void AC4_methods_with_parameters_locals_this_calls_and_recursion_100_deep()
    {
        var calc = Project.File("Calc.ai", Script.Listing(
            "class Calc:",
            "    function sum_of_squares(a, b):",
            "        var total = this.square(a) + this.square(b)",
            "        return total",
            "    function square(n):",
            "        return n * n",
            "    function sum_to(n):",
            "        if n == 0:",
            "            return 0",
            "        return n + this.sum_to(n - 1)"));
        var main = Project.MainFile(Script.Listing(
            "import Calc",
            "print(Calc.sum_of_squares(3, 4), Calc.sum_to(100))"));

        Project.Run(calc, main).ShouldSucceedPrinting("25 5050");
    }

    [Fact]
    public void AC5_attribute_initial_values_run_top_to_bottom()
    {
        var order = Project.File("Order.ai", Script.Listing(
            "class Order:",
            "    var a = 1",
            "    var b = this.a + 1",
            "    var c = this.twice(this.b)",
            "    function twice(n):",
            "        return n * 2"));
        var main = Project.MainFile(Script.Joined("import Order", "print(Order.a, Order.b, Order.c)"));

        Project.Run(order, main).ShouldSucceedPrinting("1 2 4");
    }

    [Fact]
    public void AC5_reading_an_attribute_that_is_set_below_fails_in_its_file_and_main_never_starts()
    {
        // Prints nothing. Fails with Runtime in Early.ai at line 2, column 18, message contains "b".
        ClassFailingProjects.Check("005 AC-5 Early");
    }

    [Fact]
    public void AC6_set_up_order_imported_classes_first_each_once_all_before_main()
    {
        var c = Project.File("C.ai", Script.Listing(
            "class C:",
            "    var ready = this.announce()",
            "    function announce():",
            "        print(\"C set up\")",
            "        return true"));
        var a = Project.File("A.ai", Script.Listing(
            "import C",
            "class A:",
            "    var ready = this.announce()",
            "    function announce():",
            "        print(\"A set up, C ready: \" + C.ready)",
            "        return true"));
        var b = Project.File("B.ai", Script.Listing(
            "import C",
            "class B:",
            "    var ready = this.announce()",
            "    function announce():",
            "        print(\"B set up\")",
            "        return true"));
        var main = Project.MainFile(Script.Listing(
            "import A",
            "import B",
            "print(\"main starts\")"));

        Project.Run(c, a, b, main).ShouldSucceedPrinting("C set up", "A set up, C ready: true", "B set up", "main starts");
    }

    [Fact]
    public void AC7_runs_do_not_share_anything()
    {
        // Two runs of the AC-2 project, each with its own output.
        Project.Run(SpecFiles.Counter, SpecFiles.CounterMain).ShouldSucceedPrinting("13 13", "many");
        Project.Run(SpecFiles.Counter, SpecFiles.CounterMain).ShouldSucceedPrinting("13 13", "many");
    }

    [Fact]
    public void AC8_public_and_private_inside_the_class()
    {
        var main = Project.MainFile(Script.Joined("import Bank", "print(Bank.name, Bank.withdraw(10))"));

        Project.Run(SpecFiles.Bank, main).ShouldSucceedPrinting("city bank 85");
    }

    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-9", MemberType = typeof(ClassFailingProjects))]
    public void AC9_private_members_cannot_be_reached_from_other_files(string project)
    {
        ClassFailingProjects.Check(project);
    }

    [Theory]
    [MemberData(nameof(ClassFailingProjects.Rows), "005 AC-10", MemberType = typeof(ClassFailingProjects))]
    public void AC10_misplaced_public_and_private_are_parse_errors(string project)
    {
        ClassFailingProjects.Check(project);
    }
}
