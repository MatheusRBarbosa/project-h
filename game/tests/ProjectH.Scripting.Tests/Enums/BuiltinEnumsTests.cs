using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Tests.Game;

namespace ProjectH.Scripting.Tests;

// Spec 020 (built-in enums: TaxType and ServiceType). Every criterion runs through AiScript.Run / RunProject with the
// conventions of specs 001, 005 and 006 ("Prints", "Fails with K at line L, column C", "Message contains" ignoring
// case). Tests named AC<n>_N<k>_… check a sentence of rule N<k> that the criterion's own list does not spell out.

/// <summary>Helpers shared by the spec 020 tests.</summary>
internal static class Enums
{
    public const ScriptErrorKind Parse = ScriptErrorKind.Parse;
    public const ScriptErrorKind Runtime = ScriptErrorKind.Runtime;

    /// <summary>The message parts of every TaxType error (N4, N6). Restated by spec 039 (E1): TaxType.OFFICE is listed too.</summary>
    public static readonly string[] TaxTypeMembers = ["TaxType.HOUSING", "TaxType.COMMERCIAL", "TaxType.INDUSTRY", "TaxType.OFFICE"];

    /// <summary>
    /// The operator criteria (AC-4, rule N3) only mean something if the enum value itself exists: a run where
    /// TaxType is still an unknown name also fails with a Runtime error at line 1. This makes such a run fail the
    /// test for the right reason.
    /// </summary>
    public static void EnumValuesExist()
        => Script.Run(Script.Listing("print(TaxType.HOUSING)"), label: "020 precondition: TaxType.HOUSING is a value")
            .ShouldSucceedPrinting("TaxType.HOUSING");

    /// <summary>"City all zero": a new CityState() with nothing set.</summary>
    public static RunOutcome RunWithCity(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(lines), City.Options(city), label);
}

/// <summary>Spec 020 AC-1 to AC-4 and rules N1 to N3: enum values in the language.</summary>
public class EnumValuesTests
{
    // ---- AC-1 Printing ----

    [Fact]
    public void AC1_print_shows_each_member_as_Enum_dot_MEMBER()
    {
        Script.Run(Script.Listing("print(TaxType.HOUSING, TaxType.COMMERCIAL, TaxType.INDUSTRY, ServiceType.HEALTH)"), label: "020 AC-1")
            .ShouldSucceedPrinting("TaxType.HOUSING TaxType.COMMERCIAL TaxType.INDUSTRY ServiceType.HEALTH");
    }

    [Fact]
    public void AC1_plus_with_a_string_joins_the_same_text_on_either_side()
    {
        Script.Run(Script.Listing(
                "print(\"tax \" + TaxType.INDUSTRY)",
                "print(TaxType.HOUSING + \"!\")"), label: "020 AC-1 +")
            .ShouldSucceedPrinting("tax TaxType.INDUSTRY", "TaxType.HOUSING!");
    }

    // ---- AC-2 Comparing ----

    public static TheoryData<string, string> Comparisons => new()
    {
        { "TaxType.HOUSING == TaxType.HOUSING", "true" },
        { "TaxType.HOUSING == TaxType.INDUSTRY", "false" },
        { "TaxType.HOUSING != TaxType.INDUSTRY", "true" },
        { "TaxType.HOUSING == \"housing\"", "false" },
        { "TaxType.HOUSING == 0", "false" },
        { "TaxType.HOUSING == null", "false" },
        { "TaxType.HOUSING == ServiceType.HEALTH", "false" },
    };

    [Theory]
    [MemberData(nameof(Comparisons))]
    public void AC2_each_comparison_prints_its_result(string expression, string expected)
    {
        Script.Run(Script.Listing($"print({expression})"), label: $"020 AC-2 {expression}")
            .ShouldSucceedPrinting(expected);
    }

    /// <summary>N3: "never equal to a string, a number, a bool, null, or another member … != is its opposite."</summary>
    public static TheoryData<string, string> MoreComparisons => new()
    {
        { "TaxType.HOUSING == true", "false" },
        { "TaxType.HOUSING == false", "false" },
        { "TaxType.HOUSING == \"TaxType.HOUSING\"", "false" },
        { "\"TaxType.HOUSING\" == TaxType.HOUSING", "false" },
        { "0 == TaxType.HOUSING", "false" },
        { "null == TaxType.HOUSING", "false" },
        { "TaxType.HOUSING != \"housing\"", "true" },
        { "TaxType.HOUSING != null", "true" },
        { "TaxType.HOUSING != ServiceType.HEALTH", "true" },
        { "TaxType.HOUSING != TaxType.HOUSING", "false" },
        { "ServiceType.HEALTH == ServiceType.HEALTH", "true" },
        { "TaxType.COMMERCIAL == TaxType.COMMERCIAL", "true" },
        { "TaxType.INDUSTRY == TaxType.COMMERCIAL", "false" },
    };

    [Theory]
    [MemberData(nameof(MoreComparisons))]
    public void AC2_N3_an_enum_value_equals_only_the_same_member_of_the_same_enum(string expression, string expected)
    {
        Script.Run(Script.Listing($"print({expression})"), label: $"020 N3 {expression}")
            .ShouldSucceedPrinting(expected);
    }

    [Fact]
    public void AC2_an_enum_value_is_truthy()
    {
        Script.Run(Script.Listing("if TaxType.HOUSING:", "    print(1)"), label: "020 AC-2 truthy")
            .ShouldSucceedPrinting("1");
    }

    [Fact]
    public void AC2_N3_every_member_is_truthy_including_the_first()
    {
        Script.Run(Script.Listing(
                "if TaxType.HOUSING and TaxType.COMMERCIAL and TaxType.INDUSTRY and ServiceType.HEALTH:",
                "    print(\"all\")",
                "print(not TaxType.HOUSING)"), label: "020 N3 truthy")
            .ShouldSucceedPrinting("all", "false");
    }

    // ---- AC-3 As a value ----

    [Fact]
    public void AC3_an_enum_value_is_stored_passed_returned_and_still_equal()
    {
        Script.Run(Script.Listing(
                "var t = TaxType.COMMERCIAL",
                "function same(x):",
                "    return x",
                "print(same(t) == TaxType.COMMERCIAL)"), label: "020 AC-3")
            .ShouldSucceedPrinting("true");
    }

    [Fact]
    public void AC3_a_class_attribute_holds_an_enum_value_without_importing_the_enum()
    {
        Project.Run(
                Project.File("Bank.ai", Script.Listing("class Bank:", "    var kind = TaxType.INDUSTRY")),
                Project.MainFile(Script.Listing("import Bank", "print(Bank.kind)")))
            .ShouldSucceedPrinting("TaxType.INDUSTRY");
    }

    /// <summary>N2: usable "in methods" of class files, and N3: "returned", without an import line.</summary>
    [Fact]
    public void AC3_N2_a_class_method_uses_and_returns_an_enum_value_without_importing_it()
    {
        Project.Run(
                Project.File("Bank.ai", Script.Listing(
                    "class Bank:",
                    "    var kind = ServiceType.HEALTH",
                    "    function pick(x):",
                    "        if x == TaxType.HOUSING:",
                    "            return TaxType.COMMERCIAL",
                    "        return this.kind")),
                Project.MainFile(Script.Listing(
                    "import Bank",
                    "print(Bank.pick(TaxType.HOUSING), Bank.pick(1))",
                    "Bank.kind = TaxType.INDUSTRY",
                    "print(Bank.kind == TaxType.INDUSTRY)")))
            .ShouldSucceedPrinting("TaxType.COMMERCIAL ServiceType.HEALTH", "true");
    }

    /// <summary>N1: "Both are case-sensitive": a lower-case name is an ordinary name, free for a variable.</summary>
    [Fact]
    public void AC3_N1_a_variable_named_taxtype_in_lower_case_is_not_the_enum()
    {
        Script.Run(Script.Listing(
                "var taxtype = 1",
                "print(taxtype, TaxType.HOUSING)"), label: "020 N1 taxtype")
            .ShouldSucceedPrinting("1 TaxType.HOUSING");
    }

    // ---- AC-4 Operators that fail ----

    public static TheoryData<string> FailingOperators => new()
    {
        "print(TaxType.HOUSING < TaxType.INDUSTRY)",
        "print(TaxType.HOUSING - 1)",
        "print(TaxType.HOUSING + 1)",
        "print(-TaxType.HOUSING)",
    };

    [Theory]
    [MemberData(nameof(FailingOperators))]
    public void AC4_each_operator_is_a_runtime_error_at_line_1(string line)
    {
        Enums.EnumValuesExist();

        Script.Run(Script.Listing(line), label: $"020 AC-4 {line}")
            .ShouldFail(Enums.Runtime, line: 1);
    }

    /// <summary>N3: "&lt;, &lt;=, &gt;, &gt;=, -, *, /, %, unary -, and + with anything but a string are Runtime errors".</summary>
    public static TheoryData<string> MoreFailingOperators => new()
    {
        "print(TaxType.HOUSING <= TaxType.HOUSING)",
        "print(TaxType.HOUSING > 1)",
        "print(1 >= TaxType.HOUSING)",
        "print(TaxType.HOUSING * 2)",
        "print(TaxType.HOUSING / 2)",
        "print(TaxType.HOUSING % 2)",
        "print(1 + TaxType.HOUSING)",
        "print(TaxType.HOUSING + TaxType.HOUSING)",
        "print(TaxType.HOUSING + true)",
        "print(TaxType.HOUSING + null)",
        "print(ServiceType.HEALTH - ServiceType.HEALTH)",
    };

    [Theory]
    [MemberData(nameof(MoreFailingOperators))]
    public void AC4_N3_every_other_listed_operator_is_a_runtime_error_at_line_1(string line)
    {
        Enums.EnumValuesExist();

        Script.Run(Script.Listing(line), label: $"020 N3 {line}")
            .ShouldFail(Enums.Runtime, line: 1);
    }
}

/// <summary>Spec 020 AC-5 to AC-8 and rule N6: Economy.set_tax_rate and Economy.set_budget with the enums.</summary>
public class EnumMethodArgumentsTests
{
    private static (string Name, string Text) MainAi(string text) => Project.MainFile(text);

    // ---- AC-5 ----

    [Fact]
    public void AC5_set_tax_rate_takes_each_TaxType_member_directly_or_from_a_variable()
    {
        var city = City.Make();
        var before = City.Snapshot(city);

        var outcome = Enums.RunWithCity(city, "020 AC-5",
            "import Economy",
            "print(Economy.set_tax_rate(TaxType.HOUSING, 8))",
            "Economy.set_tax_rate(TaxType.COMMERCIAL, 12.5)",
            "var t = TaxType.INDUSTRY",
            "Economy.set_tax_rate(t, 3)",
            "print(Economy.housing_tax_rate, Economy.commercial_tax_rate, Economy.industry_tax_rate)");

        outcome.ShouldSucceedPrinting("true", "8 12.5 3");
        outcome.Verify(City.AfterwardsProblems(before, city,
            ("Economy.HousingTaxRate", 8),
            ("Economy.CommercialTaxRate", 12.5),
            ("Economy.IndustryTaxRate", 3)));
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_set_budget_takes_ServiceType_HEALTH()
    {
        var city = City.Make();
        var before = City.Snapshot(city);

        var outcome = Enums.RunWithCity(city, "020 AC-6",
            "import Economy",
            "import Health",
            "print(Economy.set_budget(ServiceType.HEALTH, 250))",
            "print(Health.budget)");

        outcome.ShouldSucceedPrinting("true", "250");

        // As in spec 006 AC-11: nothing else changes, except OperationalCost, which follows Budget (0 + 0 * 0 + 250).
        outcome.Verify(City.AfterwardsProblems(before, city,
            ("Health.Budget", 250),
            ("Health.OperationalCost", 250)));
    }

    // ---- AC-7 Old strings still work ----

    [Fact]
    public void AC7_the_old_strings_industry_and_health_still_set_the_same_values()
    {
        var city = City.Make();

        var outcome = Enums.RunWithCity(city, "020 AC-7",
            "import Economy",
            "import Health",
            "print(Economy.set_tax_rate(\"industry\", 8), Economy.set_budget(\"health\", 5))",
            "print(Economy.industry_tax_rate, Health.budget)");

        outcome.ShouldSucceedPrinting("true true", "8 5");
        Assert.Equal(8, city.Economy.IndustryTaxRate);
        Assert.Equal(5, city.Health.Budget);
    }

    /// <summary>AC-7 and N6: the string and the enum member of the same name set the same rate.</summary>
    [Fact]
    public void AC7_N6_each_old_string_means_the_same_as_its_enum_member()
    {
        var outcome = Enums.RunWithCity(City.Make(), "020 AC-7 strings and enums",
            "import Economy",
            "import Health",
            "Economy.set_tax_rate(\"housing\", 1)",
            "Economy.set_tax_rate(\"commercial\", 2)",
            "Economy.set_tax_rate(\"industry\", 3)",
            "print(Economy.housing_tax_rate, Economy.commercial_tax_rate, Economy.industry_tax_rate)",
            "Economy.set_tax_rate(TaxType.HOUSING, 4)",
            "Economy.set_tax_rate(TaxType.COMMERCIAL, 5)",
            "Economy.set_tax_rate(TaxType.INDUSTRY, 6)",
            "print(Economy.housing_tax_rate, Economy.commercial_tax_rate, Economy.industry_tax_rate)",
            "Economy.set_budget(\"health\", 7)",
            "print(Health.budget)",
            "Economy.set_budget(ServiceType.HEALTH, 9)",
            "print(Health.budget)");

        outcome.ShouldSucceedPrinting("1 2 3", "4 5 6", "7", "9");
    }

    // ---- AC-8 Wrong options ----

    public static TheoryData<string, string[]> WrongOptions => new()
    {
        { "Economy.set_tax_rate(ServiceType.HEALTH, 5)", Enums.TaxTypeMembers },
        { "Economy.set_tax_rate(\"HOUSING\", 5)", Enums.TaxTypeMembers },
        { "Economy.set_tax_rate(1, 5)", Enums.TaxTypeMembers },
        { "Economy.set_budget(TaxType.HOUSING, 5)", ["ServiceType.HEALTH"] },
        { "Economy.set_budget(\"Health\", 5)", ["ServiceType.HEALTH"] },
        { "Economy.set_tax_rate(TaxType.HOUSING, 101)", ["0 to 100"] },
    };

    [Theory]
    [MemberData(nameof(WrongOptions))]
    public void AC8_each_wrong_option_is_a_runtime_error_at_the_method_name_and_changes_nothing(string line2, string[] message)
    {
        Check(line2, message, "020 AC-8");
    }

    /// <summary>
    /// N6: "Anything else (including ServiceType.HEALTH) is the M5 error" and "module checked before the number":
    /// more wrong modules, including the old string of the other method and a wrong module with a wrong number.
    /// </summary>
    public static TheoryData<string, string[]> MoreWrongOptions => new()
    {
        { "Economy.set_tax_rate(\"health\", 5)", Enums.TaxTypeMembers },
        { "Economy.set_tax_rate(null, 5)", Enums.TaxTypeMembers },
        { "Economy.set_tax_rate(true, 5)", Enums.TaxTypeMembers },
        { "Economy.set_tax_rate(\"TaxType.HOUSING\", 5)", Enums.TaxTypeMembers },
        { "Economy.set_tax_rate(ServiceType.HEALTH, 101)", Enums.TaxTypeMembers },
        { "Economy.set_budget(\"housing\", 5)", ["ServiceType.HEALTH"] },
        { "Economy.set_budget(TaxType.INDUSTRY, -1)", ["ServiceType.HEALTH"] },
        { "Economy.set_budget(\"health care\", 5)", ["ServiceType.HEALTH"] },
        { "Economy.set_budget(ServiceType.HEALTH, -1)", ["0 or more"] },
        { "Economy.set_tax_rate(TaxType.INDUSTRY, -0.5)", ["0 to 100"] },
    };

    [Theory]
    [MemberData(nameof(MoreWrongOptions))]
    public void AC8_N6_other_wrong_modules_and_numbers_are_the_M5_error_and_change_nothing(string line2, string[] message)
    {
        Check(line2, message, "020 N6");
    }

    private static void Check(string line2, string[] message, string id)
    {
        var program = new CityFailingProgram($"{id} {line2}", [MainAi(Script.Joined("import Economy", line2))])
        {
            Kind = Enums.Runtime,
            Line = 2,
            Column = 9,
            MessageContains = message,
            City = _ => { },
            Afterwards = [],
        };

        var outcome = program.RunAndCheck();
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }
}

/// <summary>Spec 020 AC-9 to AC-11 and rules N4, N5: errors, clashing names and files.</summary>
public class EnumErrorsTests
{
    // ---- AC-9 Enum errors ----

    public static TheoryData<string, int, string[]> RuntimeErrors => new()
    {
        { "print(TaxType.HOUSE)", 15, Enums.TaxTypeMembers },
        { "print(TaxType.housing)", 15, Enums.TaxTypeMembers },
        { "print(ServiceType.FIRE)", 19, ["ServiceType.HEALTH"] },
        { "print(TaxType)", 7, ["TaxType.HOUSING"] },
        { "TaxType.HOUSING = 1", 9, ["cannot be changed"] },
        { "TaxType.HOUSING()", 9, ["cannot be called"] },
    };

    [Theory]
    [MemberData(nameof(RuntimeErrors))]
    public void AC9_each_enum_error_is_a_runtime_error_at_its_position(string line, int column, string[] message)
    {
        var outcome = Script.Run(Script.Listing(line), label: $"020 AC-9 {line}")
            .ShouldFail(Enums.Runtime, line: 1, column, message, prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    /// <summary>
    /// N4's table rows the criterion does not list: "var t = TaxType", ServiceType on its own, a member of ServiceType
    /// assigned or called, and an unknown member inside a longer expression. Positions follow N4: "at the member" or
    /// "at TaxType".
    /// </summary>
    public static TheoryData<string, int, int, string[]> MoreRuntimeErrors => new()
    {
        { "var t = TaxType", 1, 9, ["TaxType.HOUSING"] },
        { "print(ServiceType)", 1, 7, ["ServiceType.HEALTH"] },
        { "ServiceType.HEALTH = 1", 1, 13, ["cannot be changed"] },
        { "ServiceType.HEALTH(1)", 1, 13, ["cannot be called"] },
        { "print(\"x\" + TaxType.Housing)", 1, 21, Enums.TaxTypeMembers },
        { "print(1)\nprint(ServiceType.health)", 2, 19, ["ServiceType.HEALTH"] },
    };

    [Theory]
    [MemberData(nameof(MoreRuntimeErrors))]
    public void AC9_N4_other_enum_errors_are_runtime_errors_at_their_position(string source, int line, int column, string[] message)
    {
        var outcome = Script.Run(source + "\n", label: $"020 N4 {source}")
            .ShouldFail(Enums.Runtime, line, column, message);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    /// <summary>N4 "Runtime": what ran before the error still printed.</summary>
    [Fact]
    public void AC9_N4_an_unknown_member_is_found_when_the_line_runs_not_before()
    {
        Script.Run(Script.Listing("print(TaxType.HOUSING)", "print(TaxType.FARM)"), label: "020 N4 runtime")
            .ShouldFail(Enums.Runtime, line: 2, column: 15, Enums.TaxTypeMembers, prints: ["TaxType.HOUSING"]);
    }

    /// <summary>
    /// AC-9, N4 rows added with Decisions 8 and 9: a dot after an enum value is the existing Parse error for a second
    /// dot, and a lower-case taxtype is the existing unknown-name Runtime error. Kind and position only.
    /// </summary>
    public static TheoryData<string, ScriptErrorKind, int> ExistingErrorsAroundEnums => new()
    {
        { "print(TaxType.HOUSING.name)", ScriptErrorKind.Parse, 22 },
        { "TaxType.HOUSING.x = 1", ScriptErrorKind.Parse, 16 },
        { "print(taxtype.HOUSING)", ScriptErrorKind.Runtime, 7 },
    };

    [Theory]
    [MemberData(nameof(ExistingErrorsAroundEnums))]
    public void AC9_a_second_dot_and_a_lower_case_enum_name_give_the_existing_errors(string line, ScriptErrorKind kind, int column)
    {
        var outcome = Script.Run(Script.Listing(line), label: $"020 AC-9 {line}")
            .ShouldFail(kind, line: 1, column);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    // ---- AC-10 Names that clash ----

    /// <summary>AC-10, Decision 7: assigning to an enum name without var is a Parse error at the name.</summary>
    public static TheoryData<string, int, int, string> AssignmentsToAnEnumName => new()
    {
        { "TaxType = 1", 1, 1, "TaxType" },
        { "ServiceType = TaxType.HOUSING", 1, 1, "ServiceType" },
        { "if true:\n    TaxType = 1", 2, 5, "TaxType" },
    };

    [Theory]
    [MemberData(nameof(AssignmentsToAnEnumName))]
    public void AC10_assigning_to_an_enum_name_is_a_parse_error_at_the_name(string source, int line, int column, string name)
    {
        var outcome = Script.Run(source + "\n", label: $"020 AC-10 {source}")
            .ShouldFail(Enums.Parse, line, column, [name, "built-in"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    public static TheoryData<string, int, string> ClashingNamesInMain => new()
    {
        { "var TaxType = 1", 5, "TaxType" },
        { "function ServiceType():\n    return 1", 10, "ServiceType" },
        { "function f(TaxType):\n    return 1", 12, "TaxType" },
        { "for TaxType in range(3):\n    print(1)", 5, "TaxType" },
    };

    [Theory]
    [MemberData(nameof(ClashingNamesInMain))]
    public void AC10_a_name_that_clashes_with_an_enum_is_a_parse_error_at_the_name(string source, int column, string name)
    {
        var outcome = Script.Run(source, label: $"020 AC-10 {source}")
            .ShouldFail(Enums.Parse, line: 1, column, [name, "built-in"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    /// <summary>N4: the same names with the other enum, which the criterion's table does not pair.</summary>
    public static TheoryData<string, int, string> MoreClashingNamesInMain => new()
    {
        { "var ServiceType = 1", 5, "ServiceType" },
        { "function TaxType():\n    return 1", 10, "TaxType" },
        { "function f(a, ServiceType):\n    return 1", 15, "ServiceType" },
        { "for ServiceType in range(3):\n    print(1)", 5, "ServiceType" },
        { "print(1)\nvar TaxType = 1", 5, "TaxType" },
    };

    [Theory]
    [MemberData(nameof(MoreClashingNamesInMain))]
    public void AC10_N4_the_other_enum_name_clashes_the_same_way(string source, int column, string name)
    {
        var line = source.StartsWith("print(1)", StringComparison.Ordinal) ? 2 : 1;
        var outcome = Script.Run(source, label: $"020 N4 {source}")
            .ShouldFail(Enums.Parse, line, column, [name, "built-in"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    public static TheoryData<string, int, string> ClashingNamesInAClass => new()
    {
        { "class Bank:\n    var TaxType = 1\n", 9, "TaxType" },
        { "class Bank:\n    function ServiceType():\n        return 1\n", 14, "ServiceType" },
        // N4 rows the criterion does not list: the other enum, and a method parameter.
        { "class Bank:\n    var ServiceType = 1\n", 9, "ServiceType" },
        { "class Bank:\n    function TaxType():\n        return 1\n", 14, "TaxType" },
        { "class Bank:\n    function pay(TaxType):\n        return 1\n", 18, "TaxType" },
    };

    [Theory]
    [MemberData(nameof(ClashingNamesInAClass))]
    public void AC10_a_class_attribute_or_method_named_after_an_enum_is_a_parse_error_at_line_2(string bank, int column, string name)
    {
        var outcome = Project.Run(
                Project.File("Bank.ai", bank),
                Project.MainFile(Script.Listing("import Bank", "print(1)")))
            .ShouldFail(Enums.Parse, line: 2, column, [name, "built-in"], prints: [], file: "Bank.ai");
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    [Theory]
    [InlineData("TaxType")]
    [InlineData("ServiceType")]
    public void AC10_import_of_an_enum_is_a_parse_error_needs_no_import(string name)
    {
        var outcome = Script.Run(Script.Listing($"import {name}", "print(1)"), label: $"020 AC-10 import {name}")
            .ShouldFail(Enums.Parse, line: 1, column: 8, ["needs no import"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    /// <summary>N4 "import TaxType … Parse, at the name", in a class file too (N2: enums work in every file).</summary>
    [Fact]
    public void AC10_N4_import_of_an_enum_in_a_class_file_is_the_same_parse_error()
    {
        var outcome = Project.Run(
                Project.File("Bank.ai", Script.Listing("import TaxType", "class Bank:", "    var kind = 1")),
                Project.MainFile(Script.Listing("import Bank", "print(1)")))
            .ShouldFail(Enums.Parse, line: 1, column: 8, ["needs no import"], prints: [], file: "Bank.ai");
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    /// <summary>N4 also lists the import with a project run (RunProject), main.ai only.</summary>
    [Fact]
    public void AC10_N4_import_of_an_enum_in_a_project_main_is_the_same_parse_error()
    {
        Project.Run(Project.MainFile(Script.Listing("import ServiceType")))
            .ShouldFail(Enums.Parse, line: 1, column: 8, ["needs no import"], prints: [], file: "main.ai");
    }

    // ---- AC-11 Files with an enum's name ----

    [Fact]
    public void AC11_a_TaxType_ai_file_is_never_read()
    {
        Project.Run(
                Project.MainFile(Script.Listing("print(TaxType.HOUSING)")),
                Project.File("TaxType.ai", Script.Listing("not @ code")))
            .ShouldSucceedPrinting("TaxType.HOUSING");
    }

    [Fact]
    public void AC11_N5_a_ServiceType_ai_file_is_never_read_even_when_it_holds_a_class_of_that_name()
    {
        Project.Run(
                Project.MainFile(Script.Listing("print(ServiceType.HEALTH)")),
                Project.File("ServiceType.ai", Script.Listing("class ServiceType:", "    var HEALTH = 1")),
                Project.File("TaxType.ai", Script.Listing("class TaxType:", "    var HOUSING = 2")))
            .ShouldSucceedPrinting("ServiceType.HEALTH");
    }

    [Theory]
    [InlineData("tax type", "TaxType")]
    [InlineData("ServiceType", "ServiceType")]
    [InlineData("TAXTYPE", "TaxType")]
    [InlineData("servicetype", "ServiceType")]
    public void AC11_NameNewFile_refuses_an_enum_name_naming_it_and_built_in(string typed, string name)
    {
        ShouldBeRefused(ProjectFiles.NameNewFile(typed, ["main.ai"]), typed, name);
    }

    /// <summary>
    /// AC-11: SavedProject.Load keeps a class file only when NameNewFile accepts its name, so every spelling of an
    /// enum name is an ignored file (spec 010 rule 4), with NameNewFile's problem as the reason.
    /// </summary>
    [Fact]
    public void AC11_SavedProject_Load_ignores_every_spelling_of_an_enum_file_as_built_in()
    {
        string[] enumFiles = ["TaxType.ai", "ServiceType.ai", "taxtype.ai", "TAXTYPE.ai"];
        var found = new[] { new FoundFile("main.ai", System.Text.Encoding.UTF8.GetBytes("print(1)\n")) }
            .Concat(enumFiles.Select(name => new FoundFile(name, System.Text.Encoding.UTF8.GetBytes("class TaxType:\n"))))
            .ToArray();

        var loaded = SavedProject.Load(found);

        Assert.Equal(["main.ai"], loaded.Files.Keys.ToArray());
        Assert.Equal(enumFiles.Order(StringComparer.Ordinal).ToArray(), loaded.Ignored.Select(file => file.Name).Order(StringComparer.Ordinal).ToArray());
        var withoutBuiltIn = loaded.Ignored
            .Where(file => !file.Reason.Contains("built-in", StringComparison.OrdinalIgnoreCase))
            .Select(file => $"{file.Name}: \"{file.Reason}\"")
            .ToArray();
        Assert.True(withoutBuiltIn.Length == 0, "Each ignored enum file's reason should contain \"built-in\":\n  " + string.Join("\n  ", withoutBuiltIn));
    }

    /// <summary>N5: "as it refuses module names (spec 008 F7)", which is in any case.</summary>
    [Theory]
    [InlineData("taxtype", "TaxType")]
    [InlineData("TAX_TYPE", "TaxType")]
    [InlineData("TaxType.ai", "TaxType")]
    [InlineData("service type", "ServiceType")]
    [InlineData("SERVICETYPE", "ServiceType")]
    public void AC11_N5_NameNewFile_refuses_an_enum_name_in_any_case(string typed, string name)
    {
        ShouldBeRefused(ProjectFiles.NameNewFile(typed, ["main.ai"]), typed, name);
    }

    private static void ShouldBeRefused(NewFileName? result, string typed, string name)
    {
        var call = $"NameNewFile(\"{typed}\", [\"main.ai\"])";
        Assert.NotNull(result);
        var problems = new List<string>();
        if (result.IsValid)
        {
            problems.Add("expected IsValid == false, but it is true");
        }

        if (result.ClassName is not null || result.FileName is not null)
        {
            problems.Add($"expected ClassName and FileName null, but they are \"{result.ClassName}\" and \"{result.FileName}\"");
        }

        if (result.Problem is null || !result.Problem.Contains(name, StringComparison.Ordinal))
        {
            problems.Add($"expected Problem to contain \"{name}\" exactly as written, but it is \"{result.Problem}\"");
        }

        if (result.Problem is null || !result.Problem.Contains("built-in", StringComparison.OrdinalIgnoreCase))
        {
            problems.Add($"expected Problem to contain \"built-in\" (ignoring case), but it is \"{result.Problem}\"");
        }

        Assert.True(problems.Count == 0, $"{call}: " + string.Join("; ", problems));
    }
}

/// <summary>Spec 020 AC-12 and AC-14: BuiltinEnums and the descriptions of N7.</summary>
public class BuiltinEnumsListTests
{
    /// <summary>N7 "New". Member "" is the enum itself.</summary>
    public static readonly (string Enum, string Member, string Text)[] NewTexts =
    [
        // Restated by spec 039 (G5): TaxType's text gains offices.
        ("TaxType", "", "The kinds of building that pay tax: houses, commercial, industry and offices. Use one with Economy.set_tax_rate."),
        ("TaxType", "HOUSING", "The tax on houses, paid from the salaries of the people who have a job."),
        ("TaxType", "COMMERCIAL", "The tax on commercial buildings, paid from what the shops sell."),
        ("TaxType", "INDUSTRY", "The tax on industry, paid from what industry makes."),
        // Spec 039 G5: TaxType.OFFICE, fourth (E1).
        ("TaxType", "OFFICE", "The tax on offices."),
        ("ServiceType", "", "The city services that can get extra money. Use one with Economy.set_budget."),
        ("ServiceType", "HEALTH", "Health care: hospitals and the staff who treat sick people."),
        // Changed by spec 059 (A1, D2): ServiceType gains SECURITY, EMERGENCY and EDUCATION after HEALTH.
        ("ServiceType", "SECURITY", "The police: stations, patrol cars and the officers who crew them."),
        ("ServiceType", "EMERGENCY", "The fire service: fire stations, fire trucks and the firefighters who crew them."),
        ("ServiceType", "EDUCATION", "The schools of every level and their teachers."),
        // Spec 033 D4: the third built-in enum, ZoneType (B1).
        ("ZoneType", "", "The kinds of building a district can allow. Use them with Administration.create_district and Administration.set_zones."),
        ("ZoneType", "HOUSING", "Houses, where people live."),
        ("ZoneType", "COMMERCIAL", "Commercial buildings: the shops."),
        ("ZoneType", "INDUSTRY", "Industry buildings: workshops that make goods."),
        // Spec 039 G5: ZoneType.OFFICE, fourth (E2).
        ("ZoneType", "OFFICE", "Office buildings, where people who finished university work."), // restated by spec 044 (table C)
        // Spec 035 F5: the fourth built-in enum, SurplusMode (B1).
        ("SurplusMode", "", "What happens to utility left over each month. Use one with Utilities.set_surplus."),
        ("SurplusMode", "WASTE", "Left-over utility is not used and is lost."),
        ("SurplusMode", "SELL", "Left-over utility is sold at Economy.utility_export_price."),
        ("SurplusMode", "STORE", "Left-over utility is kept in storage as far as it fits; the rest is lost. It is used when the city runs short."), // spec 036 (A4, D3)
        // Spec 043 E5: the fifth built-in enum, EducationLevel (A1).
        ("EducationLevel", "", "The levels of education, from none to advanced."),
        ("EducationLevel", "NONE", "No education: where the founding people start, and half of all newcomers. No school teaches it."),
        ("EducationLevel", "BASIC", "Basic education, taught at schools."),
        ("EducationLevel", "MIDDLE", "Middle education, taught at high schools. Needs basic first."),
        ("EducationLevel", "ADVANCED", "Advanced education, taught at universities. Needs middle first."),
        // Spec 045 E4: the sixth built-in enum, TransportMode (B2).
        ("TransportMode", "", "The kinds of transport line. Use them with Transport.create_line."),
        ("TransportMode", "BUS", "Buses: cheap stops that reach the houses close by."),
        ("TransportMode", "METRO", "The metro: costly underground stations that reach much farther."),
        // Spec 046 E4: the seventh built-in enum, LeisureType (B2).
        ("LeisureType", "", "The kinds of leisure place. Use them with the Leisure methods."),
        ("LeisureType", "PARK", "A green park. Every kind of place costs, reaches and gives the same; only its look differs."),
        ("LeisureType", "SPORTS_COURT", "An open sports court. Every kind of place costs, reaches and gives the same; only its look differs."),
        ("LeisureType", "PLAZA", "A small paved plaza. Every kind of place costs, reaches and gives the same; only its look differs."),
        // Spec 050 G4: the eighth built-in enum, IndustryTier (A1).
        ("IndustryTier", "", "The three kinds of industry. Each one needs the goods of the one below."),
        ("IndustryTier", "BASIC", "Basic industry: raw goods such as grain, ore and wood. Anyone can work there."),
        ("IndustryTier", "INTERMEDIATE", "Processing industry: turns basic goods into processed goods. Needs workers who finished at least high school."),
        ("IndustryTier", "HIGH_TECH", "High-tech industry: turns processed goods into high-value products. Needs workers who finished university."),
        // Spec 051 C5: the ninth built-in enum, WorldEconomy (A2).
        ("WorldEconomy", "", "The three states of the world economy."),
        ("WorldEconomy", "BOOM", "Other countries are doing well: prices abroad are 30 % higher, more tourists come and fewer people move in."),
        ("WorldEconomy", "NORMAL", "The usual prices, newcomers and tourists."),
        ("WorldEconomy", "RECESSION", "Other countries are doing badly: prices abroad are 30 % lower, fewer tourists come and more people move in."),
    ];

    /// <summary>N7 "Changed" (CityModules.Describe). The same texts are in DescriptionsTests.TableD.</summary>
    public static readonly (string Module, string Member, string Text)[] ChangedTexts =
    [
        ("Economy", "set_tax_rate", "Sets a tax rate, 0 to 100, for one TaxType. Example: Economy.set_tax_rate(TaxType.HOUSING, 8)"),
        ("Economy", "set_budget", "Puts extra money, 0 or more, into a service. Example: Economy.set_budget(ServiceType.HEALTH, 250)"),
        ("Economy", "housing_tax_rate", "Tax on houses, 0 to 100 percent. Set it with Economy.set_tax_rate(TaxType.HOUSING, rate)."),
        ("Economy", "commercial_tax_rate", "Tax on commercial buildings, 0 to 100 percent. Set it with Economy.set_tax_rate(TaxType.COMMERCIAL, rate)."),
        ("Economy", "industry_tax_rate", "Tax on industry, 0 to 100 percent. Set it with Economy.set_tax_rate(TaxType.INDUSTRY, rate)."),
        ("Health", "budget", "Extra money put into health care. Set it with Economy.set_budget(ServiceType.HEALTH, amount)."),
    ];

    public static TheoryData<string, string, string> NewTextRows()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var (name, member, text) in NewTexts)
        {
            data.Add(name, member, text);
        }

        return data;
    }

    public static TheoryData<string, string, string> ChangedTextRows()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var (module, member, text) in ChangedTexts)
        {
            data.Add(module, member, text);
        }

        return data;
    }

    /// <summary>Restated by spec 033 (B1, AC-2): ZoneType comes third.</summary>
    [Fact]
    public void AC12_All_is_TaxType_then_ServiceType_then_ZoneType_with_members_in_order()
    {
        var all = BuiltinEnums.All;

        Assert.NotNull(all);
        // Restated by spec 035 (B1): SurplusMode comes fourth. Restated by spec 043 (A1): EducationLevel fifth.
        Assert.Equal(["TaxType", "ServiceType", "ZoneType", "SurplusMode", "EducationLevel", "TransportMode", "LeisureType", "IndustryTier", "WorldEconomy"], all.Select(info => info.Name).ToArray()); // restated by spec 050 (A1, Contract): IndustryTier last; // restated by spec 045 (B2): TransportMode sixth; restated by spec 046 (B2): LeisureType seventh; restated by spec 051 (A2): and WorldEconomy
        // Restated by spec 039 (E1, E2): TaxType and ZoneType end with OFFICE.
        Assert.Equal(["HOUSING", "COMMERCIAL", "INDUSTRY", "OFFICE"], all[0].Members.ToArray());
        Assert.Equal(["HEALTH", "SECURITY", "EMERGENCY", "EDUCATION"], all[1].Members.ToArray()); // changed by spec 059 (A1)
        Assert.Equal(["HOUSING", "COMMERCIAL", "INDUSTRY", "OFFICE"], all[2].Members.ToArray());
        Assert.Equal(["WASTE", "SELL", "STORE"], all[3].Members.ToArray()); // changed by spec 036 (A4)
        Assert.Equal(["NONE", "BASIC", "MIDDLE", "ADVANCED"], all[4].Members.ToArray());
        Assert.Equal(["BUS", "METRO"], all[5].Members.ToArray()); // spec 045 (B2)
        Assert.Equal(["PARK", "SPORTS_COURT", "PLAZA"], all[6].Members.ToArray()); // spec 046 (B2)
        Assert.Equal(["BASIC", "INTERMEDIATE", "HIGH_TECH"], all[7].Members.ToArray()); // spec 050 (A1)
        Assert.Equal(["BOOM", "NORMAL", "RECESSION"], all[8].Members.ToArray()); // spec 051 (A2)
    }

    [Fact]
    public void AC12_All_and_its_member_lists_are_read_only()
    {
        var all = BuiltinEnums.All;

        if (all is ICollection<EnumInfo> list)
        {
            Assert.True(list.IsReadOnly, "BuiltinEnums.All can be changed through ICollection<EnumInfo>.");
        }

        foreach (var info in all)
        {
            if (info.Members is ICollection<string> members)
            {
                Assert.True(members.IsReadOnly, $"The members of {info.Name} can be changed through ICollection<string>.");
            }
        }
    }

    [Theory]
    [MemberData(nameof(NewTextRows))]
    public void AC12_Describe_returns_the_N7_text(string name, string member, string text)
    {
        var actual = member == "" ? BuiltinEnums.Describe(name) : BuiltinEnums.Describe(name, member);

        Assert.Equal(text, actual);
    }

    [Fact]
    public void AC12_every_enum_and_member_of_All_has_a_description()
    {
        var described = BuiltinEnums.All
            .SelectMany(info => new[] { $"{info.Name}." }.Concat(info.Members.Select(member => $"{info.Name}.{member}")))
            .ToArray();
        var table = NewTexts.Select(row => $"{row.Enum}.{row.Member}").ToArray();

        Assert.Equal(table, described);
    }

    [Fact]
    public void AC12_unknown_names_throw_ArgumentException()
    {
        Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe("taxtype"));
        Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe("TaxType", "housing"));
        Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe("TaxType", "HEALTH"));
        Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe("ServiceType", "HOUSING"));
        Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe("Economy"));
        Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe(""));
        Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe("taxtype", "HOUSING"));
    }

    [Fact]
    public void AC12_unknown_names_throw_ArgumentException_itself_not_ArgumentNullException()
    {
        Assert.IsNotType<ArgumentNullException>(Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe("taxtype")));
        Assert.IsNotType<ArgumentNullException>(Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe("TaxType", "housing")));
    }

    [Fact]
    public void AC12_null_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => BuiltinEnums.Describe(null!));
        Assert.Throws<ArgumentNullException>(() => BuiltinEnums.Describe(null!, "HOUSING"));
        Assert.Throws<ArgumentNullException>(() => BuiltinEnums.Describe("TaxType", null!));
    }

    [Theory]
    [MemberData(nameof(ChangedTextRows))]
    public void AC12_CityModules_Describe_gives_the_changed_N7_text(string module, string member, string text)
    {
        Assert.Equal(text, CityModules.Describe(module, member));
    }

    [Fact]
    public void AC12_every_N7_text_is_at_most_120_characters_on_one_line()
    {
        var problems = NewTexts.Select(row => ($"{row.Enum}.{row.Member}", row.Text))
            .Concat(ChangedTexts.Select(row => ($"{row.Module}.{row.Member}", row.Text)))
            .Where(row => row.Text.Length > 120 || row.Text.Contains('\n') || row.Text.Contains('\r'))
            .Select(row => $"{row.Item1}: {row.Text.Length} characters")
            .ToList();

        // The texts the implementation returns, not only the ones written here.
        foreach (var info in BuiltinEnums.All)
        {
            foreach (var text in new[] { BuiltinEnums.Describe(info.Name) }.Concat(info.Members.Select(member => BuiltinEnums.Describe(info.Name, member))))
            {
                if (text.Length > 120 || text.Contains('\n') || text.Contains('\r'))
                {
                    problems.Add($"{info.Name}: returned text of {text.Length} characters or with a line break: {text}");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>
    /// AC-14 [Review], the part a file search can guard: "The enums, their members and their descriptions are defined
    /// once in game/Scripting/API/." Each N7 "New" text is written exactly once in the game's own files (tests, tools,
    /// Godot's cache and build output left out), in a file under game/Scripting/API/.
    /// </summary>
    [Fact]
    public void AC14_each_new_N7_text_is_written_once_under_Scripting_API()
    {
        string[] skipped = ["tests/", "tools/", ".godot/"];
        var files = GameFiles.FilesUnder(".")
            .Select(file => file.StartsWith("./", StringComparison.Ordinal) ? file[2..] : file)
            .Where(file => !skipped.Any(prefix => file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .Where(file => !file.Contains("/bin/", StringComparison.OrdinalIgnoreCase) && !file.Contains("/obj/", StringComparison.OrdinalIgnoreCase))
            .Where(file => Path.GetExtension(file).ToLowerInvariant() is ".cs" or ".tscn" or ".tres" or ".gd")
            .ToArray();

        var problems = new List<string>();
        foreach (var (name, member, text) in NewTexts)
        {
            var found = files
                .SelectMany(file => File.ReadAllLines(GameFiles.PathOf(file))
                    .Select((line, index) => (line, index))
                    .Where(pair => !pair.line.TrimStart().StartsWith("//", StringComparison.Ordinal) && pair.line.Contains(text, StringComparison.Ordinal))
                    .Select(pair => $"game/{file}:{pair.index + 1}"))
                .ToArray();
            if (found.Length != 1 || !found[0].StartsWith("game/Scripting/API/", StringComparison.Ordinal))
            {
                problems.Add($"{name}.{member}: found {(found.Length == 0 ? "nowhere" : string.Join(", ", found))}");
            }
        }

        Assert.True(problems.Count == 0, "Each N7 text must be written exactly once, in a file under game/Scripting/API/:\n  " + string.Join("\n  ", problems));
    }

    /// <summary>
    /// AC-14 [Review], the part a file search can guard: "Nothing in game/UI/ lists them." The member names, written
    /// in upper case as whole words, and the openings of the N7 texts must not appear under game/UI/ outside comments.
    /// It holds before the implementation and guards against a copy being added.
    /// </summary>
    [Fact]
    public void AC14_no_copy_of_the_enum_members_or_their_descriptions_under_UI()
    {
        var pattern = new Regex(@"\b(HOUSING|COMMERCIAL|INDUSTRY)\b|The kinds of building that pay tax|The city services that can get extra money|paid from the salaries");
        var found = new List<string>();
        foreach (var file in GameFiles.FilesUnder("UI")
                     .Where(file => Path.GetExtension(file).ToLowerInvariant() is ".cs" or ".tscn" or ".tres" or ".gd"))
        {
            var lines = File.ReadAllLines(GameFiles.PathOf(file));
            for (var index = 0; index < lines.Length; index++)
            {
                var text = lines[index].TrimStart();
                if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('#') || text.StartsWith('*'))
                {
                    continue;
                }

                var match = pattern.Match(lines[index]);
                if (match.Success)
                {
                    found.Add($"game/{file}:{index + 1}: {match.Value}");
                }
            }
        }

        Assert.True(found.Count == 0,
            "The built-in enums are written out under game/UI/; they must come from BuiltinEnums (spec 020 AC-14):\n"
            + string.Concat(found.Select(line => $"  {line}\n")));
    }
}
