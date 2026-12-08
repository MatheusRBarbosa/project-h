using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 006 (built-in city modules), added in the verify pass: rules M5, M6 and M7 state these directly, and no
/// criterion's table had a row for them. Each failing program also checks spec 005 AC-24's error fields (AC-20).
/// </summary>
public class CityVerifyGapsTests
{
    private static RunOutcome Check(CityFailingProgram program)
    {
        var outcome = program.RunAndCheck();
        outcome.Verify(Project.ErrorFieldProblems(outcome));
        return outcome;
    }

    private static (string Name, string Text) MainAi(string text) => Project.MainFile(text);

    // ---- M5: set_budget ----

    public static IEnumerable<object[]> SetBudgetRows() =>
    [
        // "module is checked before the number": both are wrong, the module error comes.
        ["Economy.set_budget(\"housing\", -1)", "health"],
        ["Economy.set_budget(5, 10)", "health"],
        ["Economy.set_budget(null, 10)", "health"],
        ["Economy.set_budget(\"health\", null)", "0 or more"],
        ["Economy.set_budget(\"health\", true)", "0 or more"],
        ["Economy.set_budget(\"health\")", "set_budget"],
        ["Economy.set_budget()", "set_budget"],
    ];

    [Theory]
    [MemberData(nameof(SetBudgetRows))]
    public void M5_set_budget_checks_the_module_first_then_the_number_and_changes_nothing(string line2, string word)
    {
        // M5: a Runtime error at the method name (line 2, column 9), and no value changes.
        Check(new CityFailingProgram($"006 verify M5 {line2}", [MainAi(Script.Joined("import Economy", line2))])
        {
            Kind = ScriptErrorKind.Runtime,
            Line = 2,
            Column = 9,
            MessageContains = [word],
            City = city => city.Health.Budget = 100,
            Afterwards = [],
        });
    }

    // ---- M5: a wrong number of arguments, for any method ----

    public static IEnumerable<object[]> MethodsWithoutParameters() =>
    [
        ["Housing", "expand"], ["Housing", "contract"],
        ["Commercial", "expand"], ["Commercial", "contract"],
        // Restated by spec 050 (A2): Industry's expand and contract take an optional tier, so (1) is the wrong-tier error below.
        ["Health", "expand"], ["Health", "contract"], ["Health", "hire_staff"], ["Health", "fire_staff"],
    ];

    [Theory]
    [MemberData(nameof(MethodsWithoutParameters))]
    public void M5_every_method_without_parameters_refuses_an_argument_and_changes_nothing(string module, string method)
    {
        // Counts at 5, so a contract() or fire_staff() that ran anyway would show.
        var line2 = $"{module}.{method}(1)";
        Check(new CityFailingProgram($"006 verify M5 {line2}", [MainAi(Script.Joined($"import {module}", line2))])
        {
            Kind = ScriptErrorKind.Runtime,
            Line = 2,
            Column = module.Length + 2,
            MessageContains = [method],
            City = city =>
            {
                city.Housing.BuildingCount = 5;
                city.Commercial.BuildingCount = 5;
                city.Industry.BuildingCount = 5;
                city.Health.BuildingCount = 5;
                city.Health.StaffCount = 5;
            },
            Afterwards = [],
        });
    }

    /// <summary>
    /// Restated by spec 050 (A2): "An argument that is not an IndustryTier is a Runtime error at the method name that lists
    /// BASIC, INTERMEDIATE, HIGH_TECH, and nothing changes" - Industry.expand(1) and contract(1) no longer give the
    /// "takes no argument" error of M5.
    /// </summary>
    [Theory]
    [InlineData("expand")]
    [InlineData("contract")]
    public void M5_Industry_expand_and_contract_refuse_a_number_with_the_tier_error_and_change_nothing(string method)
    {
        var line2 = $"Industry.{method}(1)";
        Check(new CityFailingProgram($"006 verify M5 {line2} (spec 050)", [MainAi(Script.Joined("import Industry", line2))])
        {
            Kind = ScriptErrorKind.Runtime,
            Line = 2,
            Column = 10,
            MessageContains = ["BASIC", "INTERMEDIATE", "HIGH_TECH"],
            City = city =>
            {
                city.Industry.BuildingCount = 5;
                city.Economy.Budget = 10000;
            },
            Afterwards = [],
        });
    }

    // ---- M6: member errors ----

    [Fact]
    public void M6_assigning_to_an_unknown_member_is_the_unknown_member_error()
    {
        Check(new CityFailingProgram("006 verify M6 Housing.size = 1", [MainAi(Script.Joined("import Housing", "Housing.size = 1"))])
        {
            Kind = ScriptErrorKind.Runtime,
            Line = 2,
            Column = 9,
            MessageContains = ["size"],
            City = _ => { },
            Afterwards = [],
        });
    }

    // ---- M6: import rules (spec 005 C8) in class files ----

    [Fact]
    public void M6_a_class_file_cannot_import_a_module_twice()
    {
        Check(new CityFailingProgram("006 verify M6 class file imports Housing twice",
        [
            Project.File("Builder.ai", Script.Listing("import Housing", "import Housing", "class Builder:", "    var x = 1")),
            MainAi("import Builder"),
        ])
        {
            Prints = [],
            Kind = ScriptErrorKind.Parse,
            File = "Builder.ai",
            Line = 2,
            Column = 8,
        });
    }

    [Fact]
    public void M6_a_class_file_that_imports_a_module_cannot_name_an_attribute_after_it()
    {
        Check(new CityFailingProgram("006 verify M6 attribute named Housing",
        [
            Project.File("Builder.ai", Script.Listing("import Housing", "class Builder:", "    var Housing = 1")),
            MainAi("import Builder"),
        ])
        {
            Prints = [],
            Kind = ScriptErrorKind.Parse,
            File = "Builder.ai",
            Line = 3,
            Column = 9,
            MessageContains = ["Housing"],
        });
    }

    [Fact]
    public void M6_a_class_file_that_imports_a_module_cannot_name_a_parameter_after_it()
    {
        Check(new CityFailingProgram("006 verify M6 parameter named Housing",
        [
            Project.File("Builder.ai", Script.Listing(
                "import Housing",
                "class Builder:",
                "    var x = 1",
                "    function f(Housing):",
                "        return 1")),
            MainAi("import Builder"),
        ])
        {
            Prints = [],
            Kind = ScriptErrorKind.Parse,
            File = "Builder.ai",
            Line = 4,
            Column = 16,
            MessageContains = ["Housing"],
        });
    }

    [Fact]
    public void M6_a_built_in_name_imported_from_a_class_file_never_reads_the_player_file()
    {
        // "A built-in name always means the built-in module. If the project also contains a file of that name, the
        // file is never read." Here the import is in a class file, and Health.ai would be a Lex error if read.
        // Spec 018 ("Changes to earlier specs"): hire_staff() needs a free hospital job and someone out of work.
        var city = City.Make(city =>
        {
            city.Health.StaffCount = 2;
            city.Health.BuildingCount = 1;
            city.Population.Count = 10;
        });
        var builder = Project.File("Builder.ai", Script.Listing(
            "import Health",
            "class Builder:",
            "    var hired = Health.hire_staff()"));
        var broken = Project.File("Health.ai", "not @ code");
        var main = Project.MainFile(Script.Listing("import Builder", "import Health", "print(Builder.hired, Health.staff_count)"));

        Project.Run([builder, broken, main], City.Options(city), "006 verify M6 Health.ai from a class file")
            .ShouldSucceedPrinting("true 3");
        Assert.Equal(3, city.Health.StaffCount);
    }

    // ---- M7: a Lex or Parse error changes nothing, in any file ----

    private static readonly (string Name, string Text) Builder = Project.File("Builder.ai", Script.Listing(
        "import Housing",
        "class Builder:",
        "    var first = Housing.expand()"));

    [Fact]
    public void M7_a_parse_error_in_main_ai_changes_nothing_even_when_a_class_set_up_would_act_on_the_city()
    {
        Check(new CityFailingProgram("006 verify M7 parse error in main.ai after Builder",
            [Builder, MainAi(Script.Joined("import Builder", "var x ="))])
        {
            Prints = [],
            Kind = ScriptErrorKind.Parse,
            Line = 2,
            City = city => city.Economy.Budget = 500, // spec 017: enough for the house Builder would build
            Afterwards = [],
        });
    }

    [Fact]
    public void M7_a_parse_error_in_a_class_file_changes_nothing()
    {
        Check(new CityFailingProgram("006 verify M7 parse error in a class file",
        [
            Builder,
            Project.File("Broken.ai", Script.Listing("class Broken:", "    var y =")),
            MainAi(Script.Joined("import Builder", "import Broken", "print(1)")),
        ])
        {
            Prints = [],
            Kind = ScriptErrorKind.Parse,
            File = "Broken.ai",
            Line = 2,
            City = city => city.Economy.Budget = 500, // spec 017: enough for the house Builder would build
            Afterwards = [],
        });
    }

    [Fact]
    public void M7_a_lex_error_in_a_class_file_changes_nothing()
    {
        Check(new CityFailingProgram("006 verify M7 lex error in a class file",
        [
            Builder,
            Project.File("Broken.ai", Script.Listing("class Broken:", "    var y = @")),
            MainAi(Script.Joined("import Builder", "import Broken", "print(1)")),
        ])
        {
            Prints = [],
            Kind = ScriptErrorKind.Lex,
            File = "Broken.ai",
            Line = 2,
            City = city => city.Economy.Budget = 500, // spec 017: enough for the house Builder would build
            Afterwards = [],
        });
    }

    // ---- M7: the step limit leaves every change made so far ----

    [Fact]
    public void M7_an_endless_loop_of_expand_stops_at_the_step_limit_and_keeps_every_building_it_added()
    {
        // Spec 017: far more money than 1000 steps can spend, so every expand() succeeds.
        const double money = 1_000_000_000;
        var city = City.Make(city => city.Economy.Budget = money);
        var outcome = Script.Run(
            Script.Listing("import Housing", "while true:", "    print(Housing.expand())"),
            City.Options(city, maxSteps: 1000),
            "006 verify M7 endless expand");

        outcome.ShouldFail(ScriptErrorKind.Runtime, line: null, messageContains: ["step limit"]);
        Assert.NotEmpty(outcome.Printed);
        Assert.All(outcome.Printed, line => Assert.Equal("true", line));

        // Every expand() that returned was printed; one more may have run just before the limit stopped the print.
        Assert.InRange(city.Housing.BuildingCount, outcome.Printed.Count, outcome.Printed.Count + 1);

        // Every house that stayed was paid for (spec 017 B1).
        Assert.Equal(money - 500.0 * city.Housing.BuildingCount, city.Economy.Budget, 3);
    }

    [Fact]
    public void M7_the_step_limit_during_class_set_up_keeps_the_buildings_set_up_added()
    {
        // Spec 017: far more money than 100 steps can spend.
        var city = City.Make(city => city.Economy.Budget = 1_000_000_000);
        var grower = Project.File("Grower.ai", Script.Listing(
            "import Housing",
            "class Grower:",
            "    var a = this.grow()",
            "    function grow():",
            "        while true:",
            "            Housing.expand()"));

        var outcome = Project.Run([grower, MainAi(Script.Joined("import Grower", "print(\"never\")"))],
            City.Options(city, maxSteps: 100), "006 verify M7 step limit in set-up");

        outcome.ShouldFail(ScriptErrorKind.Runtime, line: null, messageContains: ["step limit"], prints: [], file: "Grower.ai");
        Assert.True(city.Housing.BuildingCount > 0, $"Expected the buildings added during set-up to stay, but BuildingCount is {city.Housing.BuildingCount}.");
    }
}
