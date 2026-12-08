using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Telecom;

// Spec 037 - Telecom: towers with a circular range give the houses they reach signal and a little happiness.
// The Scripting criteria of "Module and methods" (AC-1 to AC-9), the descriptions (AC-29) and the constants (AC-30) are
// here. Reach and coverage (AC-10 to AC-13) and expand() (AC-14 to AC-17) are in TelecomCoverageTests.cs, the month step
// (AC-18 to AC-22) in TelecomMonthStepTests.cs, the grid owned by the city (A1, A2, A4, A5 / AC-32, D7, D8) in
// World/TelecomGridTests.cs, code assistance (AC-28) in CodeAssistance/TelecomCodeAssistTests.cs and the game (AC-23 to
// AC-27, AC-31, D1 to D8) in Game/TelecomGameTests.cs.
//
// As the spec says: "Script examples start with import Telecom (and the other modules they use) and run on a new
// CityState() unless said otherwise." Every run here starts with import Telecom and import Economy (TelecomScript.Run), so
// the first line of an example is line 3. "20 houses" means Housing.BuildingCount 20, set by the host. Message parts are
// compared ignoring case (spec 001).
//
// Earlier tests restated by this spec (a ninth module, and happiness 5 points lower in a city without a tower, D-088):
// - spec 006/007: ModuleDescriptionTests (M1 gains Telecom; 66 variables, 22 methods);
// - spec 009: DescriptionsTests.TableD (the E4 rows), Assist.ModuleNames, SuggestionsTests' module sets;
// - spec 021: EnumCodeAssistTests' module sets on import lines;
// - spec 033: AdministrationModuleAndEnumTests.AC1 and AdministrationCodeAssistTests' import-line set;
// - spec 035: UtilitiesModuleAndEnumTests.AC1 and UtilitiesCodeAssistTests' import-line set;
// - spec 053: StreetsTests.AC15 (CityModules.All lists nine modules);
// - spec 018: HealthQueueTests (every happiness 5 lower unless clamped at 0);
// - spec 019: PopulationGrowthTests (AC-1, AC-6, AC-7 happiness 95 and the growth that follows; the two halves of M10
//   kept by two new Rule037_ tests);
// - the Godot checks listed in Game/TelecomGameTests.cs.

/// <summary>Helpers shared by the spec 037 tests.</summary>
internal static class TelecomScript
{
    /// <summary>"Script examples start with import Telecom (and the other modules they use)": Telecom and Economy, always.</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Telecom", "import Economy", .. lines]), Tests.City.Options(city), $"037 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the two imports.</summary>
    public static int Line(int n) => n + 2;

    /// <summary>The variables of AC-1, in order.</summary>
    public static readonly string[] Variables = ["tower_count", "tower_cost", "tower_radius", "covered_houses", "coverage", "happiness_bonus"];

    /// <summary>The methods of AC-1, in order, with their parameters.</summary>
    /// <summary>Restated by spec 056 (C1, AC-19): houses_in_range(x, z) follows the four methods of spec 037.</summary>
    public static readonly string[] Methods = ["expand()", "contract()", "build_tower(x, z)", "remove_tower(x, z)", "houses_in_range(x, z)"];

    /// <summary>Table F, written here from the spec so the tests do not read the values under test.</summary>
    public const double TowerCost = 800;
    public const double TowerUpkeep = 10;
    public const int Radius = 5;
    public const double MaxBonus = 10; // changed by spec 055 (table F, D-112): was 5
    public const double UtilityPerTower = 2;

    /// <summary>"20 houses ... which the grid places on the first 20 cells of the fill order", as the criteria list them.</summary>
    public static readonly GridCell[] TwentyHouses =
    [
        new(0, 0),
        new(0, -1), new(-1, 0), new(1, 0), new(0, 1),
        new(-1, -1), new(1, -1), new(-1, 1), new(1, 1),
        new(0, -2), new(-2, 0), new(2, 0), new(0, 2),
        new(-1, -2), new(1, -2), new(-2, -1), new(2, -1), new(-2, 1), new(2, 1), new(-1, 2),
    ];

    /// <summary>A new CityState() with <paramref name="houses"/> houses and <paramref name="budget"/>, set by the host.</summary>
    public static CityState City(int houses = 0, double budget = 0, Action<CityState>? more = null)
        => Tests.City.Make(city =>
        {
            city.Housing.BuildingCount = houses;
            city.Economy.Budget = budget;
            more?.Invoke(city);
        });

    /// <summary>Builds towers on these cells by script, one call each, each expected to return true.</summary>
    public static void BuildTowers(CityState city, params GridCell[] cells)
        => Run(city, "setup: towers", cells.Select(cell => $"print(Telecom.build_tower({cell.X}, {cell.Z}))").ToArray())
            .ShouldSucceedPrinting(cells.Select(_ => "true").ToArray());

    /// <summary>
    /// Everything a Telecom method may change, in one line, so "changes nothing" compares the whole: the towers in build
    /// order, tower_count, covered_houses, coverage and the budget.
    /// </summary>
    public static string Values(CityState city)
    {
        var telecom = city.Telecom;
        var towers = string.Join(" ", telecom.Towers.Select(cell => $"({cell.X}, {cell.Z})"));
        return string.Create(CultureInfo.InvariantCulture,
            $"towers [{towers}] tower_count {telecom.TowerCount} covered_houses {telecom.CoveredHouses} coverage {telecom.Coverage} budget {city.Economy.Budget}");
    }

    public static GridCell[] Towers(CityState city) => city.Telecom.Towers.ToArray();
}

/// <summary>Spec 037 AC-1 and AC-2: the module.</summary>
public class TelecomModuleTests
{
    // ---- AC-1 ----

    /// <summary>Restated by spec 039 (A1): Offices comes tenth, after Telecom. Restated by spec 040 (A1): Security eleventh. Restated by spec 041 (A1): Emergency twelfth. Restated by spec 043 (B1): Education thirteenth.</summary>
    [Fact]
    public void AC1_CityModules_All_lists_the_eight_modules_as_before_then_Telecom()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 045 (B1): Transport fourteenth; restated by spec 046 (B1): Leisure fifteenth; restated by spec 047 (A1): Environment sixteenth; restated by spec 048 (A1): Tourism seventeenth; restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    [Fact]
    public void AC1_Telecom_has_the_six_variables_in_order()
    {
        var telecom = CityModules.All.SingleOrDefault(module => module.Name == "Telecom");
        Assert.True(telecom is not null, "CityModules.All has no module Telecom.");

        // Changed by spec 055 (AC-5): its variables as before, followed by needed.
        Assert.Equal([.. TelecomScript.Variables, "needed"], telecom.Variables.ToArray());
    }

    [Fact]
    public void AC1_Telecom_has_the_five_methods_with_their_parameters()
    {
        var telecom = CityModules.All.SingleOrDefault(module => module.Name == "Telecom");
        Assert.True(telecom is not null, "CityModules.All has no module Telecom.");

        Assert.Equal(
            TelecomScript.Methods,
            telecom.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());
    }

    /// <summary>B1 / spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_B1_NameNewFile_refuses_Telecom_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("telecom", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"telecom\") accepted the name of the built-in module Telecom.");
        Assert.Contains("Telecom", result.Problem ?? "", StringComparison.Ordinal);
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_on_a_new_city_the_six_values_print_0_800_5_0_0_0()
        => TelecomScript.Run(new CityState(), "AC-2",
                "print(Telecom.tower_count, Telecom.tower_cost, Telecom.tower_radius, Telecom.covered_houses, Telecom.coverage, Telecom.happiness_bonus)")
            .ShouldSucceedPrinting("0 800 5 0 0 0");

    /// <summary>B2: "All are 0 in a new CityState except the two constants", through ReadText as hosts read them.</summary>
    [Fact]
    public void AC2_B2_ReadText_of_every_variable_of_a_new_city()
    {
        var city = new CityState();
        var problems = new List<string>();
        foreach (var name in TelecomScript.Variables)
        {
            var expected = name switch
            {
                "tower_cost" => "800",
                "tower_radius" => "5",
                _ => "0",
            };

            string actual;
            try
            {
                actual = CityModules.ReadText(city, "Telecom", name);
            }
            catch (Exception exception)
            {
                actual = $"{exception.GetType().Name}: {exception.Message}";
            }

            if (actual != expected)
            {
                problems.Add($"ReadText(new CityState(), \"Telecom\", \"{name}\"): expected \"{expected}\", got \"{actual}\".");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>Contract: a new CityState's TelecomState has no tower and every value 0.</summary>
    [Fact]
    public void AC2_B2_a_new_CityState_has_no_tower_and_every_Telecom_value_0()
    {
        var telecom = new CityState().Telecom;

        Assert.NotNull(telecom);
        Assert.Empty(telecom.Towers);
        Assert.Equal(0, telecom.TowerCount);
        Assert.Equal(0, telecom.CoveredHouses);
        Assert.Equal(0, telecom.Coverage);
        Assert.Equal(0, telecom.HappinessBonus);
    }

    [Theory]
    [InlineData("Telecom.coverage = 5", "coverage")]
    [InlineData("Telecom.tower_count = 3", "tower_count")]
    [InlineData("Telecom.tower_radius = 9", "tower_radius")]
    [InlineData("Telecom.happiness_bonus = 1", "happiness_bonus")]
    public void AC2_assigning_a_variable_is_a_runtime_error_naming_it_read_only(string line, string name)
    {
        var city = TelecomScript.City(budget: 1000);
        var outcome = TelecomScript.Run(city, $"AC-2 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: TelecomScript.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("towers [] tower_count 0 covered_houses 0 coverage 0 budget 1000", TelecomScript.Values(city));
    }

    [Fact]
    public void AC2_without_import_Telecom_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "037 AC-2 Housing");
        var telecom = Script.Run(Script.Listing("print(Telecom.building_count)"), City.Options(City.Make()), "037 AC-2 Telecom");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(telecom.Result?.Success ?? true, "Telecom without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = telecom.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expected.Message.Replace("Housing", "Telecom", StringComparison.Ordinal), actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same kind of line reads the value.</summary>
    [Fact]
    public void AC2_with_import_Telecom_the_module_is_read()
        => Script.Run(Script.Listing("import Telecom", "print(Telecom.tower_count)"), City.Options(City.Make()), "037 AC-2 with import")
            .ShouldSucceedPrinting("0");

    /// <summary>B2: tower_cost and tower_radius are constants, never values of the city.</summary>
    [Fact]
    public void AC2_B2_tower_cost_and_tower_radius_read_the_constants_whatever_the_city()
    {
        var city = TelecomScript.City(houses: 7, budget: 1, more: city => city.Utilities.Supply = 3);

        Assert.Equal("800", CityModules.ReadText(city, "Telecom", "tower_cost"));
        Assert.Equal("5", CityModules.ReadText(city, "Telecom", "tower_radius"));
    }
}

/// <summary>Spec 037 AC-3 to AC-9: build_tower, remove_tower, contract, districts and lifetime.</summary>
public class TelecomMethodsTests
{
    // ---- AC-3 ----

    [Fact]
    public void AC3_with_budget_1000_build_tower_3_4_returns_true_one_tower_budget_200()
    {
        var city = TelecomScript.City(budget: 1000);
        TelecomScript.Run(city, "AC-3", "print(Telecom.build_tower(3, 4))", "print(Telecom.tower_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 200");

        Assert.Equal([new GridCell(3, 4)], TelecomScript.Towers(city));
        Assert.Equal(1, city.Telecom.TowerCount);
        Assert.Equal(200, city.Economy.Budget);
    }

    [Fact]
    public void AC3_a_second_build_tower_on_the_same_cell_returns_false_and_changes_nothing()
    {
        var city = TelecomScript.City(budget: 1000);
        TelecomScript.BuildTowers(city, new GridCell(3, 4));
        city.Economy.Budget = 1000;
        var before = TelecomScript.Values(city);

        TelecomScript.Run(city, "AC-3 again", "print(Telecom.build_tower(3, 4))").ShouldSucceedPrinting("false");

        Assert.Equal(before, TelecomScript.Values(city));
        Assert.Equal(1000, city.Economy.Budget);
    }

    [Fact]
    public void AC3_with_budget_799_build_tower_returns_false_and_changes_nothing()
    {
        var city = TelecomScript.City(budget: 799);
        TelecomScript.Run(city, "AC-3 799", "print(Telecom.build_tower(0, 0))", "print(Telecom.tower_count, Economy.budget)")
            .ShouldSucceedPrinting("false", "0 799");

        Assert.Equal("towers [] tower_count 0 covered_houses 0 coverage 0 budget 799", TelecomScript.Values(city));
    }

    /// <summary>B4: false only "when Economy.budget is below tower_cost", so exactly 800 is enough and leaves 0.</summary>
    [Fact]
    public void AC3_B4_a_budget_of_exactly_800_builds_a_tower_and_leaves_0()
    {
        var city = TelecomScript.City(budget: 800);
        TelecomScript.Run(city, "B4 800", "print(Telecom.build_tower(-20, 20), Telecom.build_tower(20, -20))").ShouldSucceedPrinting("true false");

        Assert.Equal([new GridCell(-20, 20)], TelecomScript.Towers(city));
        Assert.Equal(0, city.Economy.Budget);
    }

    /// <summary>B4: the corners of the grid are cells like any other (whole numbers from -20 to 20).</summary>
    [Fact]
    public void AC3_B4_the_four_corner_cells_of_the_grid_take_a_tower()
    {
        var city = TelecomScript.City(budget: 4000);
        TelecomScript.BuildTowers(city, new GridCell(-20, -20), new GridCell(20, -20), new GridCell(-20, 20), new GridCell(20, 20));

        Assert.Equal(4, city.Telecom.TowerCount);
        Assert.Equal(800, city.Economy.Budget);
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_a_house_set_by_the_host_takes_its_cell_before_any_view_has_synced()
    {
        var city = TelecomScript.City(houses: 1, budget: 1000);
        TelecomScript.Run(city, "AC-4", "print(Telecom.build_tower(0, 0))", "print(Telecom.build_tower(0, -1))")
            .ShouldSucceedPrinting("false", "true");

        Assert.Equal([new GridCell(0, -1)], TelecomScript.Towers(city));
        Assert.Equal(200, city.Economy.Budget);
    }

    /// <summary>B4 "when the cell holds a building": any building, not only a house (here a shop on (0, 0)).</summary>
    [Fact]
    public void AC4_B4_a_cell_holding_a_shop_is_taken_too()
    {
        var city = TelecomScript.City(budget: 1000, more: city => city.Commercial.BuildingCount = 1);
        TelecomScript.Run(city, "B4 shop", "print(Telecom.build_tower(0, 0))").ShouldSucceedPrinting("false");

        Assert.Equal("towers [] tower_count 0 covered_houses 0 coverage 0 budget 1000", TelecomScript.Values(city));
    }

    /// <summary>A2: a house that Housing.expand() added earlier in the same run already stands on its cell.</summary>
    [Fact]
    public void AC4_A2_a_house_built_earlier_in_the_same_run_already_takes_its_cell()
    {
        var city = TelecomScript.City(budget: 10000);
        Script.Run(
                Script.Listing("import Telecom", "import Housing", "print(Housing.expand())", "print(Telecom.build_tower(0, 0))", "print(Telecom.build_tower(0, -1))"),
                City.Options(city),
                "037 A2 same run")
            .ShouldSucceedPrinting("true", "false", "true");

        Assert.Equal([new GridCell(0, -1)], TelecomScript.Towers(city));
    }

    // ---- AC-5 ----

    public static TheoryData<string> BadCells() => new()
    {
        "21, 0", "0, -21", "2.5, 0", "\"3\", 0", "null, 0",
        // B4: "anything else" for z too.
        "0, 21", "-21, 0", "0, 2.5", "0, \"3\"", "0, null", "true, 0",
    };

    [Theory]
    [MemberData(nameof(BadCells))]
    public void AC5_build_tower_with_a_bad_cell_is_a_runtime_error_from_minus_20_to_20_and_changes_nothing(string arguments)
    {
        var city = TelecomScript.City(budget: 1000);
        var outcome = TelecomScript.Run(city, $"AC-5 build_tower({arguments})", $"Telecom.build_tower({arguments})")
            .ShouldFail(ScriptErrorKind.Runtime, line: TelecomScript.Line(1), messageContains: ["from -20 to 20"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("towers [] tower_count 0 covered_houses 0 coverage 0 budget 1000", TelecomScript.Values(city));
    }

    [Theory]
    [MemberData(nameof(BadCells))]
    public void AC5_remove_tower_with_a_bad_cell_is_a_runtime_error_from_minus_20_to_20_and_changes_nothing(string arguments)
    {
        var city = TelecomScript.City(budget: 1800);
        TelecomScript.BuildTowers(city, new GridCell(3, 4));
        var before = TelecomScript.Values(city);

        var outcome = TelecomScript.Run(city, $"AC-5 remove_tower({arguments})", $"Telecom.remove_tower({arguments})")
            .ShouldFail(ScriptErrorKind.Runtime, line: TelecomScript.Line(1), messageContains: ["from -20 to 20"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(before, TelecomScript.Values(city));
    }

    /// <summary>
    /// "the error any module method gives for a wrong number of arguments" (D-031): the same program shape with a method
    /// of an earlier module that has as many parameters, its names replaced.
    /// </summary>
    [Theory]
    [InlineData("Telecom.build_tower(1)", "Economy.set_tax_rate(1)")]
    [InlineData("Telecom.remove_tower()", "Economy.set_tax_rate()")]
    [InlineData("Telecom.build_tower(1, 2, 3)", "Economy.set_tax_rate(1, 2, 3)")]
    [InlineData("Telecom.expand(1)", "Housing.expand(1)")]
    [InlineData("Telecom.contract(1)", "Housing.contract(1)")]
    public void AC5_a_wrong_number_of_arguments_gives_the_error_any_module_method_gives_and_changes_nothing(string call, string earlierCall)
    {
        var earlier = Script.Run(
            Script.Listing("import Housing", "import Economy", earlierCall),
            City.Options(City.Make(city => { city.Economy.Budget = 5000; city.Housing.BuildingCount = 2; })),
            $"037 AC-5 {earlierCall}");
        Assert.False(earlier.Result?.Success ?? true, $"Setup: {earlierCall} succeeded.");
        var expected = earlier.Result!.Error!;
        Assert.Equal(TelecomScript.Line(1), expected.Line);

        var earlierModule = earlierCall[..earlierCall.IndexOf('.')];
        var earlierMethod = earlierCall[(earlierCall.IndexOf('.') + 1)..earlierCall.IndexOf('(')];
        var method = call[(call.IndexOf('.') + 1)..call.IndexOf('(')];
        var expectedMessage = expected.Message
            .Replace(earlierModule, "Telecom", StringComparison.Ordinal)
            .Replace(earlierMethod, method, StringComparison.Ordinal)
            .Replace("(module, rate)", "(x, z)", StringComparison.Ordinal);

        var city = TelecomScript.City(houses: 2, budget: 5000);
        TelecomScript.BuildTowers(city, new GridCell(3, 4));
        var before = TelecomScript.Values(city);

        var outcome = TelecomScript.Run(city, $"AC-5 {call}", call).ShouldFail(expected.Kind, line: expected.Line, prints: []);
        var actual = outcome.Result!.Error!;
        Assert.Contains(method, actual.Message, StringComparison.Ordinal);
        Assert.Equal(expectedMessage, actual.Message);

        Assert.Equal(before, TelecomScript.Values(city));
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_after_AC3_remove_tower_3_4_returns_true_no_tower_budget_unchanged_then_false()
    {
        var city = TelecomScript.City(budget: 1000);
        TelecomScript.BuildTowers(city, new GridCell(3, 4));

        TelecomScript.Run(city, "AC-6", "print(Telecom.remove_tower(3, 4))", "print(Telecom.tower_count, Economy.budget)", "print(Telecom.remove_tower(3, 4))")
            .ShouldSucceedPrinting("true", "0 200", "false");

        Assert.Empty(city.Telecom.Towers);
        Assert.Equal(0, city.Telecom.TowerCount);
        Assert.Equal(200, city.Economy.Budget);
    }

    [Fact]
    public void AC6_remove_tower_on_a_house_returns_false_and_the_house_still_stands_on_0_0()
    {
        var city = TelecomScript.City(houses: 1, budget: 1000);
        TelecomScript.Run(city, "AC-6 house", "print(Telecom.remove_tower(0, 0))").ShouldSucceedPrinting("false");

        Assert.Equal(1, city.Housing.BuildingCount);
        city.Grid.Sync(city);
        Assert.Equal([new PlacedBuilding(BuildingType.Housing, new GridCell(0, 0))], city.Grid.Buildings.ToArray());
        Assert.Equal("towers [] tower_count 0 covered_houses 0 coverage 0 budget 1000", TelecomScript.Values(city));
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_contract_removes_the_most_recently_built_tower_then_the_next_then_returns_false()
    {
        var city = TelecomScript.City(budget: 2000);
        TelecomScript.BuildTowers(city, new GridCell(3, 4), new GridCell(-3, -4));
        Assert.Equal(400, city.Economy.Budget);

        TelecomScript.Run(city, "AC-7 first", "print(Telecom.contract())").ShouldSucceedPrinting("true");
        Assert.Equal([new GridCell(3, 4)], TelecomScript.Towers(city));

        TelecomScript.Run(city, "AC-7 second and third", "print(Telecom.contract())", "print(Telecom.contract())", "print(Telecom.tower_count)")
            .ShouldSucceedPrinting("true", "false", "0");

        Assert.Empty(city.Telecom.Towers);
        Assert.Equal(400, city.Economy.Budget);
    }

    /// <summary>B4: "the most recently built tower still standing": a tower removed by remove_tower is skipped.</summary>
    [Fact]
    public void AC7_B4_contract_skips_a_tower_already_removed()
    {
        var city = TelecomScript.City(budget: 3000);
        TelecomScript.BuildTowers(city, new GridCell(3, 4), new GridCell(-3, -4), new GridCell(10, 10));

        TelecomScript.Run(city, "B4 contract", "print(Telecom.remove_tower(10, 10))", "print(Telecom.contract())")
            .ShouldSucceedPrinting("true", "true");

        Assert.Equal([new GridCell(3, 4)], TelecomScript.Towers(city));
    }

    /// <summary>B4: build order counts towers built by expand() too; Towers keeps build order.</summary>
    [Fact]
    public void AC7_B4_a_tower_built_by_expand_is_the_most_recent_for_contract()
    {
        var city = TelecomScript.City(houses: 1, budget: 2000);
        TelecomScript.Run(city, "B4 expand then contract", "print(Telecom.build_tower(10, 10))", "print(Telecom.expand())")
            .ShouldSucceedPrinting("true", "true");
        Assert.Equal([new GridCell(10, 10), new GridCell(0, -1)], TelecomScript.Towers(city));

        TelecomScript.Run(city, "B4 contract", "print(Telecom.contract())").ShouldSucceedPrinting("true");

        Assert.Equal([new GridCell(10, 10)], TelecomScript.Towers(city));
    }

    // ---- AC-8 ----

    [Fact]
    public void AC8_towers_ignore_districts()
    {
        var city = TelecomScript.City(budget: 1000);
        Assert.True(city.Administration.CreateDistrict("Homes", -1, -1, 1, 1, ZoneType.Housing));

        TelecomScript.Run(city, "AC-8", "print(Telecom.build_tower(1, 1))").ShouldSucceedPrinting("true");

        Assert.Equal([new GridCell(1, 1)], TelecomScript.Towers(city));
    }

    // ---- AC-9 ----

    [Fact]
    public void AC9_a_second_run_on_the_same_city_sees_the_tower_of_the_first()
    {
        var city = TelecomScript.City(budget: 2000);
        TelecomScript.Run(city, "AC-9 first run", "Telecom.build_tower(3, 4)").ShouldSucceed();

        TelecomScript.Run(city, "AC-9 second run", "print(Telecom.tower_count)", "print(Telecom.build_tower(3, 4))")
            .ShouldSucceedPrinting("1", "false");

        Assert.Equal(1200, city.Economy.Budget);
    }

    /// <summary>B5 "every file ... sees them": a class file of the project builds and reads the same towers.</summary>
    [Fact]
    public void AC9_B5_a_class_file_sees_the_same_towers()
    {
        var city = TelecomScript.City(budget: 5000);
        Project.Run(
                [
                    Project.MainFile(Script.Listing("import Telecom", "import Masts", "Telecom.build_tower(3, 4)", "Masts.more()", "print(Telecom.tower_count)")),
                    Project.File("Masts.ai", Script.Listing(
                        "import Telecom",
                        "class Masts:",
                        "    function more():",
                        "        print(Telecom.tower_count)",
                        "        print(Telecom.build_tower(3, 4))",
                        "        Telecom.build_tower(-3, 4)")),
                ],
                City.Options(city),
                "037 B5 class file")
            .ShouldSucceedPrinting("1", "false", "2");

        Assert.Equal([new GridCell(3, 4), new GridCell(-3, 4)], TelecomScript.Towers(city));
    }

    /// <summary>B5 "Each stage's city has its own": two CityState objects share no tower.</summary>
    [Fact]
    public void AC9_B5_each_city_has_its_own_towers()
    {
        var first = TelecomScript.City(budget: 1000);
        var second = TelecomScript.City(budget: 1000);
        TelecomScript.BuildTowers(first, new GridCell(3, 4));

        Assert.Empty(second.Telecom.Towers);
        TelecomScript.Run(second, "B5 second city", "print(Telecom.build_tower(3, 4))").ShouldSucceedPrinting("true");
    }
}

/// <summary>Spec 037 AC-29: the descriptions of table E4.</summary>
public class TelecomDescriptionTests
{
    /// <summary>Table E4 (shortened on 2026-11-27). Plain text.</summary>
    public static readonly (string Member, string Text)[] TableE4 =
    [
        ("", "The city's communications: towers bring signal, like the internet, to nearby houses, making people a little happier."),
        ("tower_count", "Number of telecom towers."),
        ("tower_cost", "What one telecom tower costs to build."),
        ("tower_radius", "How far a tower's signal reaches, in grid cells, in every direction."),
        ("covered_houses", "Houses within reach of at least one tower."),
        ("coverage", "Percentage of the city's houses that have signal, from 0 to 100."),
        ("happiness_bonus", "Happiness points signal added this month; below 0 when houses lack it. 0 until people expect signal."), // changed by spec 055 (E4)
        ("needed", "True once people expect signal: from 800 inhabitants. Then houses with signal raise happiness, the others lower it."), // spec 055 (E4)
        ("expand", "Builds a tower where it reaches the most houses without signal. Returns false if none is in reach or money is short."),
        ("contract", "Removes the most recently built tower. Returns false if there is none."),
        ("build_tower", "Builds a tower on grid cell (x, z), each from -20 to 20. Returns false if the cell is taken or money is short."),
        ("remove_tower", "Removes the tower on the grid cell (x, z). Returns false if there is no tower there."),
        // Restated by spec 056 (D2).
        ("houses_in_range", "How many houses without signal a tower on the grid cell (x, z) would reach. Builds nothing."),
    ];

    public static TheoryData<string, string> Rows()
    {
        var data = new TheoryData<string, string>();
        foreach (var (member, text) in TableE4)
        {
            data.Add(member, text);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Rows))]
    public void AC29_CityModules_Describe_returns_the_E4_text(string member, string text)
        => Assert.Equal(text, member == "" ? CityModules.Describe("Telecom") : CityModules.Describe("Telecom", member));

    /// <summary>Every member of AC-1 has a row, and no row is missing a member.</summary>
    [Fact]
    public void AC29_table_E4_has_a_row_for_every_member_of_AC1()
        => Assert.Equal(
            TelecomScript.Variables.Append("needed") // changed by spec 055 (AC-5, E4): needed
                .Concat(TelecomScript.Methods.Select(method => method[..method.IndexOf('(')])).Order(StringComparer.Ordinal),
            TableE4.Where(row => row.Member != "").Select(row => row.Member).Order(StringComparer.Ordinal));

    /// <summary>Spec 009's limit, on the texts the implementation returns: one line, at most 120 characters.</summary>
    [Fact]
    public void AC29_every_E4_text_returned_is_one_line_of_at_most_120_characters()
    {
        var problems = TableE4
            .Select(row => (row.Member, Text: row.Member == "" ? CityModules.Describe("Telecom") : CityModules.Describe("Telecom", row.Member)))
            .Where(row => row.Text.Length > 120 || row.Text.Contains('\n') || row.Text.Contains('\r'))
            .Select(row => $"Telecom.{row.Member}: {row.Text.Length} characters")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    [Theory]
    [InlineData("towers")]
    [InlineData("COVERAGE")]
    [InlineData("build_cost")]
    public void AC29_an_unknown_member_of_Telecom_throws_ArgumentException(string member)
    {
        // Only meaningful once Telecom exists: CityModules.Describe("Telecom") must not throw.
        Assert.Equal(TableE4[0].Text, CityModules.Describe("Telecom"));
        Assert.ThrowsAny<ArgumentException>(() => CityModules.Describe("Telecom", member));
    }
}

/// <summary>Spec 037 AC-30: Tuning has the constants of table F.</summary>
public class TelecomTuningTests
{
    public static TheoryData<string, double> TableF() => new()
    {
        { "TelecomTowerCost", 800 },
        { "TelecomTowerUpkeep", 10 },
        { "TelecomRadius", 5 },
        { "TelecomMaxBonus", 10 }, // changed by spec 055 (table F, D-112): was 5
        { "UtilityPerTower", 2 },
    };

    /// <summary>Read by name, so the test compiles before the constants exist and names the missing ones.</summary>
    [Theory]
    [MemberData(nameof(TableF))]
    public void AC30_Tuning_has_the_constant_with_the_value_of_table_F(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 037 table F: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 037 table F gives {value}.");
    }
}
