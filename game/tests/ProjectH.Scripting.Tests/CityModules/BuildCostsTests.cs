using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Game;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 017 (build costs: expand() spends the budget), the [xUnit] criteria AC-1 to AC-10 and what a file search can see
/// of AC-13 [Review]. Every criterion runs main.ai with <see cref="AiScript.Run"/> on a given <see cref="CityState"/>
/// (every value not named is 0); money is compared within 0.001.
///
/// AC-11 [Scriptable] is Game/BuildCostsGameTests.cs (game/tests/godot/spec017_build_costs.gd). AC-12 [Build] is spec
/// 011 AC-1's tests plus `dotnet build` and the headless `--build-solutions`.
///
/// The build costs are written here as the spec's numbers (B2), not read from <see cref="Tuning"/>: AC-10 checks that
/// Tuning holds the same numbers, by name, so these tests compile before the constants exist.
/// </summary>
public class BuildCostsTests
{
    /// <summary>"Money is compared within 0.001."</summary>
    private const double Tolerance = 0.001;

    private static RunOutcome RunWith(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(lines), City.Options(city), label);

    /// <summary>The snapshot of the city, after the run, holds these values within 0.001 and every other property is unchanged.</summary>
    private static void ShouldBeAfterwards(RunOutcome outcome, IReadOnlyDictionary<string, double> before, CityState city, params (string Property, double Value)[] changed)
    {
        var problems = new List<string>();
        var now = City.Snapshot(city);
        var expected = new Dictionary<string, double>(before, StringComparer.Ordinal);
        foreach (var (property, value) in changed)
        {
            if (!expected.ContainsKey(property))
            {
                throw new ArgumentException($"\"{property}\" is not a property of the city snapshot.", nameof(changed));
            }

            expected[property] = value;
        }

        foreach (var (property, value) in expected)
        {
            var actual = now[property];
            var same = actual.Equals(value) || Math.Abs(actual - value) <= Tolerance;
            if (!same)
            {
                var wasChanged = changed.Any(change => change.Property == property);
                problems.Add(wasChanged
                    ? $"Afterwards: expected city.{property} == {Show(value)} (within {Tolerance}), but it is {Show(actual)}."
                    : $"Afterwards: expected city.{property} unchanged at {Show(value)}, but it is {Show(actual)}.");
            }
        }

        outcome.Verify(problems);
    }

    private static string Show(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    // ---- AC-1 Enough money ----

    [Fact]
    public void AC1_with_enough_money_expand_builds_one_house_and_takes_its_cost_from_the_budget()
    {
        var city = City.Make(city =>
        {
            city.Economy.Budget = 2000;
            city.Housing.BuildingCount = 1;
        });
        var before = City.Snapshot(city);

        var outcome = RunWith(city, "017 AC-1", "import Housing", "print(Housing.expand(), Housing.building_count)");

        outcome.ShouldSucceedPrinting("true 2");
        ShouldBeAfterwards(outcome, before, city, ("Economy.Budget", 1500), ("Housing.BuildingCount", 2));
    }

    /// <summary>B1: the budget drops at once (docs/modules.md principle 3), so the script sees it in the same run.</summary>
    [Fact]
    public void AC1_B1_the_script_reads_the_lower_budget_right_after_expand()
    {
        var city = City.Make(city => city.Economy.Budget = 2000);

        RunWith(city, "017 AC-1 budget read after expand", "import Housing", "import Economy", "Housing.expand()", "print(Economy.budget)")
            .ShouldSucceedPrinting("1500");
    }

    // ---- AC-2 Exactly enough ----

    [Fact]
    public void AC2_a_budget_equal_to_the_cost_is_enough_and_leaves_0()
    {
        var city = City.Make(city => city.Economy.Budget = 500);
        var before = City.Snapshot(city);

        var outcome = RunWith(city, "017 AC-2", "import Housing", "print(Housing.expand())");

        outcome.ShouldSucceedPrinting("true");
        ShouldBeAfterwards(outcome, before, city, ("Economy.Budget", 0), ("Housing.BuildingCount", 1));
    }

    // ---- AC-3 Not enough ----

    [Theory]
    [InlineData("Housing", 499.5)]
    [InlineData("Commercial", 999)]
    [InlineData("Industry", 1499)]
    [InlineData("Health", 2999.99)]
    [InlineData("Housing", 0)]
    [InlineData("Housing", -200)]
    public void AC3_without_enough_money_expand_returns_false_and_changes_nothing(string module, double budget)
    {
        // Each module starts with a building, so "unchanged" is not just "still 0".
        var city = City.Make(city =>
        {
            city.Economy.Budget = budget;
            city.Housing.BuildingCount = 1;
            city.Commercial.BuildingCount = 1;
            city.Industry.BuildingCount = 1;
            city.Health.BuildingCount = 1;
        });
        var before = City.Snapshot(city);

        var outcome = RunWith(city, $"017 AC-3 {module} with a budget of {Show(budget)}",
            $"import {module}", $"print({module}.expand(), {module}.building_count)");

        outcome.ShouldSucceedPrinting("false 1");
        outcome.Verify(City.AfterwardsProblems(before, city));
    }

    // ---- AC-4 Each module's cost ----

    [Fact]
    public void AC4_each_module_takes_its_own_build_cost()
    {
        var city = City.Make(city => city.Economy.Budget = 10000);
        var before = City.Snapshot(city);

        var outcome = RunWith(city, "017 AC-4",
            "import Housing",
            "import Commercial",
            "import Industry",
            "import Health",
            "print(Commercial.expand(), Industry.expand(), Health.expand(), Housing.expand())");

        outcome.ShouldSucceedPrinting("true true true true");
        ShouldBeAfterwards(outcome, before, city,
            ("Economy.Budget", 4000),
            ("Housing.BuildingCount", 1),
            ("Commercial.BuildingCount", 1),
            ("Industry.BuildingCount", 1),
            ("Health.BuildingCount", 1));
    }

    /// <summary>AC-4 one module at a time, so a wrong cost names its module: 10000 minus the module's B2 cost.</summary>
    [Theory]
    [InlineData("Housing", 9500)]
    [InlineData("Commercial", 9000)]
    [InlineData("Industry", 8500)]
    [InlineData("Health", 7000)]
    public void AC4_one_expand_leaves_the_budget_less_that_modules_cost(string module, double budgetAfter)
    {
        var city = City.Make(city => city.Economy.Budget = 10000);
        var before = City.Snapshot(city);

        var outcome = RunWith(city, $"017 AC-4 {module} alone", $"import {module}", $"print({module}.expand())");

        outcome.ShouldSucceedPrinting("true");
        ShouldBeAfterwards(outcome, before, city, ("Economy.Budget", budgetAfter), ($"{module}.BuildingCount", 1));
    }

    // ---- AC-5 A loop stops spending when the money ends ----

    [Fact]
    public void AC5_a_loop_of_expand_stops_spending_when_the_money_ends()
    {
        var city = City.Make(city => city.Economy.Budget = 1200);
        var before = City.Snapshot(city);

        var outcome = RunWith(city, "017 AC-5", "import Housing", "for i in range(5):", "    print(Housing.expand())");

        outcome.ShouldSucceedPrinting("true", "true", "false", "false", "false");
        ShouldBeAfterwards(outcome, before, city, ("Economy.Budget", 200), ("Housing.BuildingCount", 2));
    }

    // ---- AC-6 No money back ----

    [Fact]
    public void AC6_contract_gives_no_money_back()
    {
        var city = City.Make(city => city.Housing.BuildingCount = 2);
        var before = City.Snapshot(city);

        var outcome = RunWith(city, "017 AC-6", "import Housing", "print(Housing.contract())");

        outcome.ShouldSucceedPrinting("true");
        ShouldBeAfterwards(outcome, before, city, ("Economy.Budget", 0), ("Housing.BuildingCount", 1));
    }

    /// <summary>B4 for every module with buildings: contract() does not touch a budget that is not 0 either.</summary>
    [Theory]
    [InlineData("Housing")]
    [InlineData("Commercial")]
    [InlineData("Industry")]
    [InlineData("Health")]
    public void AC6_B4_contract_leaves_the_budget_as_it_is(string module)
    {
        var city = City.Make(city =>
        {
            city.Economy.Budget = 750;
            city.Housing.BuildingCount = 2;
            city.Commercial.BuildingCount = 2;
            city.Industry.BuildingCount = 2;
            city.Health.BuildingCount = 2;
        });
        var before = City.Snapshot(city);

        var outcome = RunWith(city, $"017 AC-6 {module}.contract()", $"import {module}", $"print({module}.contract())");

        outcome.ShouldSucceedPrinting("true");
        ShouldBeAfterwards(outcome, before, city, ($"{module}.BuildingCount", 1));
    }

    // ---- AC-7 build_cost ----

    [Fact]
    public void AC7_build_cost_of_each_module_is_its_B2_cost()
    {
        RunWith(City.Make(), "017 AC-7",
                "import Housing",
                "import Commercial",
                "import Industry",
                "import Health",
                "print(Housing.build_cost, Commercial.build_cost, Industry.build_cost, Health.build_cost)")
            .ShouldSucceedPrinting("500 1000 1500 3000");
    }

    /// <summary>B5: "always the module's build cost": the same in a city whose every value is set, and after an expand().</summary>
    [Fact]
    public void AC7_B5_build_cost_does_not_depend_on_the_city_or_on_what_was_built()
    {
        var city = City.Make(city =>
        {
            city.Economy.Budget = 100000;
            city.Economy.MaintenanceCost = 77;
            city.Housing.BuildingCount = 40;
            city.Commercial.BuildingCount = 7;
            city.Industry.BuildingCount = 3;
            city.Health.BuildingCount = 2;
            city.Population.Count = 200;
        });

        RunWith(city, "017 AC-7 B5",
                "import Housing",
                "import Commercial",
                "import Industry",
                "import Health",
                "Housing.expand()",
                "Commercial.expand()",
                "Industry.expand()",
                "Health.expand()",
                "print(Housing.build_cost, Commercial.build_cost, Industry.build_cost, Health.build_cost)")
            .ShouldSucceedPrinting("500 1000 1500 3000");
    }

    [Theory]
    [InlineData("Housing", 9)]
    [InlineData("Commercial", 12)]
    [InlineData("Industry", 10)]
    [InlineData("Health", 8)]
    public void AC7_assigning_build_cost_is_a_read_only_Runtime_error_and_changes_nothing(string module, int column)
    {
        var city = City.Make(city => city.Economy.Budget = 5000);
        var before = City.Snapshot(city);

        var outcome = RunWith(city, $"017 AC-7 {module}.build_cost = 1", $"import {module}", $"{module}.build_cost = 1");

        outcome.ShouldFail(ScriptErrorKind.Runtime, line: 2, column, messageContains: ["build_cost", "read-only"]);
        outcome.Verify(City.AfterwardsProblems(before, city));
    }

    /// <summary>B5: the module boxes and the Modules panel show a variable through ReadText; it shows build_cost as print does.</summary>
    [Theory]
    [InlineData("Housing", "500")]
    [InlineData("Commercial", "1000")]
    [InlineData("Industry", "1500")]
    [InlineData("Health", "3000")]
    public void AC7_ReadText_shows_build_cost_as_print_does(string module, string text)
    {
        var city = City.Make();
        var before = City.Snapshot(city);

        Assert.Equal(text, CityModules.ReadText(city, module, "build_cost"));
        var problems = City.AfterwardsProblems(before, city);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Theory]
    [InlineData("Population")]
    [InlineData("Economy")]
    public void AC7_B5_the_base_modules_have_no_build_cost(string module)
    {
        RunWith(City.Make(), $"017 AC-7 {module}.build_cost", $"import {module}", $"print({module}.build_cost)")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: ["build_cost"]);
    }

    // ---- AC-8 The largest count ----

    [Fact]
    public void AC8_at_the_largest_count_expand_returns_false_and_spends_nothing()
    {
        var city = City.Make(city =>
        {
            city.Economy.Budget = 10000;
            city.Housing.BuildingCount = int.MaxValue;
        });
        var before = City.Snapshot(city);

        var outcome = RunWith(city, "017 AC-8", "import Housing", "print(Housing.expand())");

        outcome.ShouldSucceedPrinting("false");
        outcome.Verify(City.AfterwardsProblems(before, city));
    }

    /// <summary>B3 for every module with buildings.</summary>
    [Theory]
    [InlineData("Commercial")]
    [InlineData("Industry")]
    [InlineData("Health")]
    public void AC8_B3_every_module_at_the_largest_count_spends_nothing(string module)
    {
        var city = City.Make(city =>
        {
            city.Economy.Budget = 10000;
            city.Housing.BuildingCount = int.MaxValue;
            city.Commercial.BuildingCount = int.MaxValue;
            city.Industry.BuildingCount = int.MaxValue;
            city.Health.BuildingCount = int.MaxValue;
        });
        var before = City.Snapshot(city);

        var outcome = RunWith(city, $"017 AC-8 {module}", $"import {module}", $"print({module}.expand())");

        outcome.ShouldSucceedPrinting("false");
        outcome.Verify(City.AfterwardsProblems(before, city));
    }

    // ---- AC-9 Listed and described ----

    [Theory]
    [InlineData("Housing")]
    [InlineData("Commercial")]
    [InlineData("Industry")]
    [InlineData("Health")]
    public void AC9_All_lists_build_cost_last_among_the_variables(string module)
    {
        var info = CityModules.All.Single(candidate => candidate.Name == module);

        // Changed by spec 055 (AC-5): Health's needed and happiness_bonus follow build_cost; build_cost is last of the others.
        var variables = info.Variables.Where(name => !(module == "Health" && name is "needed" or "happiness_bonus")).ToArray();
        Assert.True(
            variables.Length > 0 && variables[^1] == "build_cost",
            $"{module}.Variables: expected build_cost last, got [{string.Join(", ", info.Variables)}].");
        Assert.True(info.Variables.Count(variable => variable == "build_cost") == 1, $"{module}.Variables lists build_cost more than once.");
    }

    [Theory]
    [InlineData("Population")]
    [InlineData("Economy")]
    public void AC9_the_base_modules_do_not_list_build_cost(string module)
    {
        var info = CityModules.All.Single(candidate => candidate.Name == module);

        Assert.DoesNotContain("build_cost", info.Variables);
    }

    /// <summary>Table D1 (new descriptions) and table D2 (changed descriptions) of spec 017.</summary>
    public static TheoryData<string, string, string> D1AndD2() => new()
    {
        // D1
        { "Housing", "build_cost", "What one more house costs. Housing.expand() needs at least this much in Economy.budget." },
        { "Commercial", "build_cost", "What one more commercial building costs. Commercial.expand() needs at least this much in Economy.budget." },
        { "Industry", "build_cost", "What one more industry building costs. Industry.expand() needs at least this much in Economy.budget." },
        { "Health", "build_cost", "What one more hospital costs. Health.expand() needs at least this much in Economy.budget." },
        // D2
        { "Housing", "expand", "Builds one more house for its build_cost. Gives back false when the budget is too small." },
        { "Commercial", "expand", "Builds one more commercial building for its build_cost. Gives back false when the budget is too small." },
        { "Industry", "expand", "Builds one more workshop of the given kind (basic if you give none). Returns false if the city cannot pay its cost." }, // restated by spec 050 (G4)
        { "Health", "expand", "Builds one hospital, on grid cell (x, z) if given. Returns false if the cell is taken or money is short." }, // restated by spec 056 (D2)
    };

    [Theory]
    [MemberData(nameof(D1AndD2))]
    public void AC9_Describe_gives_the_text_of_tables_D1_and_D2(string module, string member, string text)
    {
        Assert.Equal(text, CityModules.Describe(module, member));
    }

    [Fact]
    public void AC9_after_Housing_dot_suggestions_offer_build_cost()
        => Suggests("Attribute: demand capacity building_count availability build_cost; Method: expand contract", "import Housing\nHousing.|"); // spec 019 adds availability

    [Fact]
    public void AC9_after_Commercial_dot_suggestions_offer_build_cost()
        => Suggests("Attribute: demand capacity building_count jobs revenue stock build_cost; Method: expand contract stock_of sold", "import Commercial\nCommercial.|"); // restated by spec 050 (AC-1)

    [Fact]
    public void AC9_after_Industry_dot_suggestions_offer_build_cost()
        => Suggests("Attribute: demand capacity building_count production jobs revenue build_cost; Method: expand contract buildings workers output exported tier_demand cost", "import Industry\nIndustry.|"); // restated by spec 050 (AC-1)

    [Fact]
    public void AC9_after_Health_dot_suggestions_offer_build_cost()
        => Suggests(
            // Spec 018 AC-12: rooms and treatment_rate come before build_cost. Changed by spec 055 (AC-18): needed and happiness_bonus.
            // Changed by spec 059 (D1): budget_bonus right after budget.
            "Attribute: demand capacity building_count staff_count waiting_time unattended_patients budget budget_bonus operational_cost rooms treatment_rate build_cost needed happiness_bonus; Method: expand contract hire_staff fire_staff",
            "import Health\nHealth.|");

    [Theory]
    [InlineData("Housing")]
    [InlineData("Commercial")]
    [InlineData("Industry")]
    [InlineData("Health")]
    public void AC9_the_build_cost_suggestion_carries_its_D1_description(string module)
    {
        var suggestion = Suggest($"import {module}\n{module}.|").SingleOrDefault(candidate => candidate.Name == "build_cost");

        Assert.True(suggestion is not null, $"No suggestion named build_cost after {module}.");
        Assert.Equal(CityModules.Describe(module, "build_cost"), suggestion!.Description);
    }

    [Theory]
    [InlineData("Housing")]
    [InlineData("Health")]
    public void AC9_the_expand_suggestion_carries_its_D2_description(string module)
    {
        var suggestion = Suggest($"import {module}\n{module}.|").SingleOrDefault(candidate => candidate.Name == "expand");

        Assert.True(suggestion is not null, $"No suggestion named expand after {module}.");
        Assert.Equal(CityModules.Describe(module, "expand"), suggestion!.Description);
    }

    // ---- AC-10 Tuning ----

    [Theory]
    [InlineData("HouseCost", 500)]
    [InlineData("CommercialCost", 1000)]
    [InlineData("IndustryCost", 1500)]
    [InlineData("HospitalCost", 3000)]
    public void AC10_Tuning_has_the_build_cost_with_the_value_of_section_8(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 017 B2, docs/modules.md section 8: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        Assert.True(field.FieldType == typeof(double), $"Tuning.{name} is a {field.FieldType.Name}; the Contract declares it double.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 017 B2 gives {value}.");
    }

    // ---- AC-13 [Review]: what a file search can see ----

    /// <summary>B5, Contract "No change to CityState": build_cost is not a value of the city.</summary>
    [Fact]
    public void AC13_CityState_holds_no_build_cost()
    {
        var found = City.Snapshot(City.Make()).Keys
            .Where(property => property.Contains("Cost", StringComparison.Ordinal)
                && property is not "Economy.MaintenanceCost" and not "Health.OperationalCost" and not "Health.BaseCost")
            .ToArray();

        Assert.True(found.Length == 0, $"CityState has properties that look like a build cost: {string.Join(", ", found)}.");
    }

    /// <summary>
    /// "The costs come from Tuning": the Scripting code (Tuning.cs aside) names each cost constant, and the module code
    /// (CityModules.cs, where the members of spec 006 live) writes none of the B2 numbers itself. The rest is the reviewer's.
    /// </summary>
    [Fact]
    public void AC13_the_costs_are_read_from_Tuning()
    {
        var files = GameFiles.FilesUnder("Scripting")
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                && !file.Contains("/bin/", StringComparison.Ordinal) && !file.Contains("/obj/", StringComparison.Ordinal)
                && file != "Scripting/Simulation/Tuning.cs")
            .ToArray();
        var code = string.Join("\n", files.Select(file => string.Join("\n", File.ReadAllLines(GameFiles.PathOf(file)).Select(WithoutComment))));

        var problems = new List<string>();
        foreach (var name in new[] { "HouseCost", "CommercialCost", "IndustryCost", "HospitalCost" })
        {
            if (!Regex.IsMatch(code, $@"\b{name}\b"))
            {
                problems.Add($"No Scripting code outside Tuning.cs reads Tuning.{name}.");
            }
        }

        var modules = GameFiles.PathOf("Scripting/API/CityModules.cs");
        Assert.True(File.Exists(modules), "game/Scripting/API/CityModules.cs does not exist.");
        // Changed by spec 055 (E4): the texts of Transport.needed and of the other needs name their thresholds ("from 500
        // inhabitants"), so string literals are left out: the check is about numbers the code writes.
        var moduleCode = Regex.Replace(string.Join("\n", File.ReadAllLines(modules).Select(WithoutComment)), "\"(?:[^\"\\\\]|\\\\.)*\"", "\"\"");
        foreach (Match match in Regex.Matches(moduleCode, @"(?<![\w.])(500|1000|1500|3000)(\.0+)?[dDmMfF]?(?![\w.])"))
        {
            problems.Add($"CityModules.cs writes the build cost {match.Value} itself instead of through Tuning.");
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    private static string WithoutComment(string line)
    {
        var text = line.TrimStart();
        if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal))
        {
            return "";
        }

        var comment = line.IndexOf("//", StringComparison.Ordinal);
        return comment >= 0 ? line[..comment] : line;
    }
}
