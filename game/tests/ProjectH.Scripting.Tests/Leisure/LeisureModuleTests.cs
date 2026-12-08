using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Leisure;

// Spec 046 - Leisure: parks, sports courts and plazas on the grid give the houses around them happiness.
// The Scripting criteria of "Module and enum" (AC-1 to AC-3), "Building and removing" (AC-4 to AC-11), the descriptions
// (AC-31) and the constants (AC-32) are here. Reach, coverage and expand (AC-12 to AC-19, AC-34, B4, B5, B7) are in
// LeisureCoverageTests.cs, the month step (AC-20 to AC-25, section C) in LeisureMonthStepTests.cs, the grid (A1 to A3,
// AC-6, the contract of BuildingType and CityGrid.Sync) in World/LeisureGridTests.cs, code assistance (AC-30) in
// CodeAssistance/LeisureCodeAssistTests.cs and the game (AC-26 to AC-29, AC-33, D1 to D4, B6, the models) in
// Game/LeisureGameTests.cs.
//
// As the spec says: "Script examples start with import Leisure (and the other modules they use) and run on a new
// CityState() unless said otherwise." Every run here starts with import Leisure and import Economy (LeisureScript.Run), so
// the first line of an example is line 3. "20 houses" means Housing.BuildingCount 20, set by the host. PARK, SPORTS_COURT
// and PLAZA stand for LeisureType.PARK, LeisureType.SPORTS_COURT and LeisureType.PLAZA. Message parts are compared
// ignoring case (spec 001).
//
// Earlier tests restated by this spec (a fifteenth module, a seventh enum, three building types, and happiness 10 points
// lower in a city without leisure, C2 / D-097):
// - spec 006/007: ModuleDescriptionTests (M1 gains Leisure; 122 variables, 63 methods);
// - spec 009: DescriptionsTests.TableD (the E4 rows), Assist.ModuleNames, SuggestionsTests' module and enum sets;
// - spec 020: BuiltinEnumsListTests (LeisureType seventh, its E4 texts);
// - spec 021: EnumCodeAssistTests (import-line sets, enum-name sets);
// - spec 035: UtilityPlantPlacementTests.E1 (BuildingType gains Park, SportsCourt and Plaza);
// - the module and enum lists of AdministrationModuleAndEnumTests, UtilitiesModuleAndEnumTests, TelecomModuleTests,
//   OfficesModuleTests, SecurityModuleTests, EmergencyModuleTests, EducationModuleTests, TransportModuleTests and
//   StreetsTests.AC15, and the import-line and enum-name sets of every module's code-assist tests;
// - happiness 10 lower: HealthQueueTests, PopulationGrowthTests, TelecomMonthStepTests (its C3 growth test gets a park on
//   (2, 2) in both cities), TransportMonthStepTests, SecurityMonthStepTests and EducatedSecurityTests (and the crime that
//   follows), EmergencyMonthStepTests and EmergencyClockHappinessTests;
// - the Godot checks listed in Game/LeisureGameTests.cs.
// Support/Utility.cs is not changed: no existing month-step test builds a leisure place, so the utility it orders is still
// the consumption (C4 adds nothing with no place).

/// <summary>Helpers shared by the spec 046 tests.</summary>
internal static class LeisureScript
{
    /// <summary>"Script examples start with import Leisure (and the other modules they use)": Leisure and Economy, always.</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Leisure", "import Economy", .. lines]), Tests.City.Options(city), $"046 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the two imports.</summary>
    public static int Line(int n) => n + 2;

    /// <summary>The variables of AC-1, in order.</summary>
    public static readonly string[] Variables = ["building_count", "covered_houses", "coverage", "happiness_bonus"];

    /// <summary>The methods of AC-1, in order, with their parameters.</summary>
    /// <summary>Restated by spec 056 (C1, AC-19): houses_in_range(type, x, z) follows the seven methods of spec 046.</summary>
    public static readonly string[] Methods =
        ["build(type, x, z)", "remove(x, z)", "expand(type)", "contract(type)", "count(type)", "cost(type)", "radius(type)", "houses_in_range(type, x, z)"];

    /// <summary>The names of the methods of AC-1, in order.</summary>
    public static string[] MethodNames => Methods.Select(method => method[..method.IndexOf('(')]).ToArray();

    /// <summary>B5: what a message about a wrong type lists.</summary>
    public const string TypeOptions = "LeisureType.PARK, LeisureType.SPORTS_COURT or LeisureType.PLAZA";

    /// <summary>Table F, written here from the spec so the tests do not read the values under test.</summary>
    public const double Cost = 1500;
    public const double Upkeep = 20;
    public const int Radius = 5;
    public const double UtilityPerPlace = 3;
    public const double MaxBonus = 20; // changed by spec 055 (table F, D-112): was 10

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

    /// <summary>Builds places by script, one build(type, x, z) call each, every call expected to return true. Types are written PARK, SPORTS_COURT or PLAZA.</summary>
    public static void Build(CityState city, params (string Type, int X, int Z)[] places)
        => Run(city, "setup: places", places.Select(place => $"print(Leisure.build(LeisureType.{place.Type}, {place.X}, {place.Z}))").ToArray())
            .ShouldSucceedPrinting(places.Select(_ => "true").ToArray());

    /// <summary>A value read through the contract, or the exception a stub throws, so a mismatch is listed rather than thrown.</summary>
    public static string Safe<T>(Func<T> read)
    {
        try
        {
            return Convert.ToString(read(), CultureInfo.InvariantCulture) ?? "null";
        }
        catch (Exception exception)
        {
            return $"<{exception.GetType().Name}>";
        }
    }

    /// <summary>What a script reads: CityModules.ReadText(city, "Leisure", name), or the exception.</summary>
    public static string Reads(CityState city, string name) => Safe(() => CityModules.ReadText(city, "Leisure", name));

    /// <summary>The places as the criteria write them: "[(Plaza, (3, 4)), (Park, (-3, -4))]", through the contract.</summary>
    public static string Items(CityState city)
        => Safe(() => "[" + string.Join(", ", city.Leisure.Items.Select(item => $"({item.Type}, ({item.Cell.X}, {item.Cell.Z}))")) + "]");

    /// <summary>
    /// Everything a Leisure method may change, in one line, so "changes nothing" compares the whole: the places in build
    /// order, building_count, covered_houses, coverage and the budget.
    /// </summary>
    public static string Values(CityState city)
        => string.Create(CultureInfo.InvariantCulture,
            $"items {Items(city)} building_count {Safe(() => city.Leisure.BuildingCount)} covered_houses {Safe(() => city.Leisure.CoveredHouses)} coverage {Safe(() => city.Leisure.Coverage)} budget {city.Economy.Budget}");

    /// <summary>What a script prints for these Leisure expressions on the city, in one line ("1 0"), or the error.</summary>
    public static string Calls(CityState city, params string[] expressions)
    {
        var outcome = Script.Run(
            Script.Listing("import Leisure", "print(" + string.Join(", ", expressions.Select(expression => "Leisure." + expression)) + ")"),
            Tests.City.Options(city));
        return outcome.Result is { Success: true } && outcome.Printed.Count == 1
            ? outcome.Printed[0]
            : $"<{outcome.Result?.Error?.Kind}: {outcome.Result?.Error?.Message}>";
    }
}

/// <summary>Spec 046 AC-1 to AC-3: the module, the enum and the variables.</summary>
public class LeisureModuleTests
{
    // ---- AC-1 ----

    [Fact]
    public void AC1_CityModules_All_lists_the_fourteen_modules_as_before_then_Leisure()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 047 (A1): Environment sixteenth; restated by spec 048 (A1): Tourism seventeenth; restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    [Fact]
    public void AC1_Leisure_has_the_four_variables_in_order()
    {
        var leisure = CityModules.All.SingleOrDefault(module => module.Name == "Leisure");
        Assert.True(leisure is not null, "CityModules.All has no module Leisure.");

        // Changed by spec 055 (AC-5): its variables as before, followed by needed.
        Assert.Equal([.. LeisureScript.Variables, "needed"], leisure.Variables.ToArray());
    }

    [Fact]
    public void AC1_Leisure_has_the_eight_methods_in_order_with_their_parameters()
    {
        var leisure = CityModules.All.SingleOrDefault(module => module.Name == "Leisure");
        Assert.True(leisure is not null, "CityModules.All has no module Leisure.");

        Assert.Equal(
            LeisureScript.Methods,
            leisure.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());
    }

    /// <summary>B1 / spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_B1_NameNewFile_refuses_Leisure_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("leisure", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"leisure\") accepted the name of the built-in module Leisure.");
        Assert.Contains("Leisure", result.Problem ?? "", StringComparison.Ordinal);
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_BuiltinEnums_All_lists_the_enums_as_before_then_LeisureType_with_PARK_SPORTS_COURT_PLAZA()
    {
        var all = BuiltinEnums.All;

        Assert.Equal(["TaxType", "ServiceType", "ZoneType", "SurplusMode", "EducationLevel", "TransportMode", "LeisureType", "IndustryTier", "WorldEconomy"], all.Select(info => info.Name).ToArray()); // restated by spec 050 (A1, Contract): IndustryTier last;; restated by spec 051 (A2): and WorldEconomy
        Assert.Equal(["PARK", "SPORTS_COURT", "PLAZA"], all[6].Members.ToArray());
    }

    [Fact]
    public void AC2_print_LeisureType_SPORTS_COURT_without_any_import_prints_LeisureType_SPORTS_COURT()
        => Script.Run(Script.Listing("print(LeisureType.SPORTS_COURT)"), label: "046 AC-2 print")
            .ShouldSucceedPrinting("LeisureType.SPORTS_COURT");

    /// <summary>B2 "equals only itself": not another member, not another enum's member, not a number, not its own text.</summary>
    [Fact]
    public void AC2_B2_a_LeisureType_value_equals_only_itself()
        => Script.Run(Script.Listing(
                    "print(LeisureType.PARK == LeisureType.PARK)",
                    "print(LeisureType.PARK == LeisureType.PLAZA)",
                    "print(LeisureType.PARK == ZoneType.HOUSING)",
                    "print(LeisureType.PARK == 0)",
                    "print(LeisureType.PLAZA == \"LeisureType.PLAZA\")",
                    "print(LeisureType.SPORTS_COURT != LeisureType.PLAZA)"),
                label: "046 B2 equality")
            .ShouldSucceedPrinting("true", "false", "false", "false", "false", "true");

    /// <summary>B2 "There are no string forms": "park" and "PARK" are not LeisureType.PARK.</summary>
    [Fact]
    public void AC2_B2_the_texts_park_and_PARK_are_not_LeisureType_PARK()
        => Script.Run(Script.Listing("print(LeisureType.PARK == \"park\", LeisureType.PARK == \"PARK\", \"LeisureType.PARK\" == LeisureType.PARK)"), label: "046 B2 no string form")
            .ShouldSucceedPrinting("false false false");

    /// <summary>B2 "usable in every file without import", "prints as written": the three members, in a class file.</summary>
    [Fact]
    public void AC2_B2_the_three_members_print_as_written_in_a_class_file_too()
        => Project.Run(
                [
                    Project.MainFile(Script.Listing("import Plan", "Plan.show()")),
                    Project.File("Plan.ai", Script.Listing(
                        "class Plan:",
                        "    function show():",
                        "        print(LeisureType.PARK, LeisureType.SPORTS_COURT, LeisureType.PLAZA)")),
                ],
                City.Options(City.Make()),
                "046 B2 class file")
            .ShouldSucceedPrinting("LeisureType.PARK LeisureType.SPORTS_COURT LeisureType.PLAZA");

    [Fact]
    public void AC2_LeisureType_POOL_gives_the_same_kind_of_error_as_TaxType_HOUSE_listing_the_three_members()
    {
        var tax = Script.Run(Script.Listing("print(TaxType.HOUSE)"), label: "046 AC-2 TaxType.HOUSE");
        Assert.False(tax.Result?.Success ?? true, "Setup: print(TaxType.HOUSE) succeeded.");

        // The error points at the member, which starts 4 columns later after "LeisureType." than after "TaxType.".
        var outcome = Script.Run(Script.Listing("print(LeisureType.POOL)"), label: "046 AC-2 LeisureType.POOL")
            .ShouldFail(tax.Result!.Error!.Kind, line: 1, column: tax.Result.Error.Column + ("LeisureType".Length - "TaxType".Length),
                ["LeisureType.PARK", "LeisureType.SPORTS_COURT", "LeisureType.PLAZA"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    [Fact]
    public void AC2_import_LeisureType_is_a_parse_error_like_import_TaxType()
    {
        var tax = Script.Run(Script.Listing("import TaxType"), label: "046 AC-2 import TaxType");
        Assert.Equal(ScriptErrorKind.Parse, tax.Result?.Error?.Kind);

        Script.Run(Script.Listing("import LeisureType"), label: "046 AC-2 import LeisureType")
            .ShouldFail(ScriptErrorKind.Parse, line: 1, column: tax.Result!.Error!.Column, ["LeisureType", "needs no import"], prints: []);
    }

    [Fact]
    public void AC2_var_LeisureType_gives_the_same_kind_of_error_as_var_TaxType()
    {
        var tax = Script.Run(Script.Listing("var TaxType = 1"), label: "046 AC-2 var TaxType");
        Assert.False(tax.Result?.Success ?? true, "Setup: var TaxType = 1 succeeded.");

        Script.Run(Script.Listing("var LeisureType = 1"), label: "046 AC-2 var LeisureType")
            .ShouldFail(tax.Result!.Error!.Kind, line: 1, column: tax.Result.Error.Column, ["LeisureType", "built-in"], prints: []);
    }

    /// <summary>B2 "the name is reserved, and a project file LeisureType.ai is never read", with spec 020 N5: no new file of that name.</summary>
    [Theory]
    [InlineData("LeisureType")]
    [InlineData("leisure type")]
    [InlineData("leisuretype.ai")]
    public void AC2_B2_NameNewFile_refuses_LeisureType_in_any_case_as_built_in(string typed)
    {
        var result = ProjectFiles.NameNewFile(typed, ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, $"NameNewFile(\"{typed}\") accepted the name of the built-in enum LeisureType.");
        Assert.Contains("LeisureType", result.Problem ?? "", StringComparison.Ordinal);
        Assert.Contains("built-in", result.Problem ?? "", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>B2 "a project file LeisureType.ai is never read": the built-in enum is used, not the class in that file.</summary>
    [Fact]
    public void AC2_B2_a_project_file_LeisureType_ai_is_never_read()
        => Project.Run(
                [
                    Project.MainFile(Script.Listing("print(LeisureType.PARK)")),
                    Project.File("LeisureType.ai", Script.Listing("class LeisureType:", "    var PARK = 1")),
                ],
                City.Options(City.Make()),
                "046 B2 LeisureType.ai")
            .ShouldSucceedPrinting("LeisureType.PARK");

    /// <summary>Contract: the C# enum the host uses has Park, SportsCourt then Plaza.</summary>
    [Fact]
    public void AC2_Contract_the_LeisureType_enum_has_Park_SportsCourt_and_Plaza()
        => Assert.Equal(["Park", "SportsCourt", "Plaza"], Enum.GetNames<LeisureType>());

    // ---- AC-3 ----

    [Fact]
    public void AC3_on_a_new_city_the_four_variables_print_0_0_0_0()
        => LeisureScript.Run(new CityState(), "AC-3",
                "print(Leisure.building_count, Leisure.covered_houses, Leisure.coverage, Leisure.happiness_bonus)")
            .ShouldSucceedPrinting("0 0 0 0");

    [Theory]
    [InlineData("cost", "1500 1500 1500")]
    [InlineData("radius", "5 5 5")]
    [InlineData("count", "0 0 0")]
    public void AC3_on_a_new_city_cost_radius_and_count_of_the_three_types(string method, string printed)
        => LeisureScript.Run(new CityState(), $"AC-3 {method}",
                $"print(Leisure.{method}(LeisureType.PARK), Leisure.{method}(LeisureType.SPORTS_COURT), Leisure.{method}(LeisureType.PLAZA))")
            .ShouldSucceedPrinting(printed);

    /// <summary>B3: "All are 0 in a new CityState", through ReadText as hosts read them.</summary>
    [Fact]
    public void AC3_B3_ReadText_of_every_variable_of_a_new_city_is_0()
    {
        var city = new CityState();
        var problems = LeisureScript.Variables
            .Select(name => (name, actual: LeisureScript.Reads(city, name)))
            .Where(row => row.actual != "0")
            .Select(row => $"ReadText(new CityState(), \"Leisure\", \"{row.name}\"): expected \"0\", got \"{row.actual}\".")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    /// <summary>Contract: a new CityState's LeisureState has no place and every value 0.</summary>
    [Fact]
    public void AC3_Contract_a_new_CityState_has_no_leisure_place_and_every_value_0()
    {
        var leisure = new CityState().Leisure;

        Assert.NotNull(leisure);
        Assert.Empty(leisure.Items);
        Assert.Equal(0, leisure.BuildingCount);
        Assert.Equal(0, leisure.Count(LeisureType.Park));
        Assert.Equal(0, leisure.Count(LeisureType.SportsCourt));
        Assert.Equal(0, leisure.Count(LeisureType.Plaza));
        Assert.Equal(0, leisure.CoveredHouses);
        Assert.Equal(0, leisure.Coverage);
        Assert.Equal(0, leisure.HappinessBonus);
    }

    [Theory]
    [InlineData("Leisure.coverage = 5", "coverage")]
    [InlineData("Leisure.building_count = 3", "building_count")]
    [InlineData("Leisure.covered_houses = 1", "covered_houses")]
    [InlineData("Leisure.happiness_bonus = 1", "happiness_bonus")]
    public void AC3_B3_assigning_a_variable_is_a_runtime_error_naming_it_read_only(string line, string name)
    {
        var city = LeisureScript.City(budget: 1500);
        var outcome = LeisureScript.Run(city, $"AC-3 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: LeisureScript.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("items [] building_count 0 covered_houses 0 coverage 0 budget 1500", LeisureScript.Values(city));
    }

    [Fact]
    public void AC3_without_import_Leisure_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "046 AC-3 Housing");
        var leisure = Script.Run(Script.Listing("print(Leisure.building_count)"), City.Options(City.Make()), "046 AC-3 Leisure");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(leisure.Result?.Success ?? true, "Leisure without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = leisure.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expected.Message.Replace("Housing", "Leisure", StringComparison.Ordinal), actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same kind of line reads the value.</summary>
    [Fact]
    public void AC3_with_import_Leisure_the_module_is_read()
        => Script.Run(Script.Listing("import Leisure", "print(Leisure.building_count)"), City.Options(City.Make()), "046 AC-3 with import")
            .ShouldSucceedPrinting("0");
}

/// <summary>Spec 046 AC-4 to AC-11: build, remove, contract, cells taken, districts, bad arguments and lifetime.</summary>
public class LeisureMethodsTests
{
    // ---- AC-4 ----

    [Fact]
    public void AC4_build_PLAZA_3_4_with_budget_5000_returns_true_one_plaza_budget_3500()
    {
        var city = LeisureScript.City(budget: 5000);
        LeisureScript.Run(city, "AC-4", "print(Leisure.build(LeisureType.PLAZA, 3, 4))", "print(Leisure.building_count, Leisure.count(LeisureType.PLAZA), Economy.budget)")
            .ShouldSucceedPrinting("true", "1 1 3500");

        Assert.Equal("[(Plaza, (3, 4))]", LeisureScript.Items(city));
        Assert.Equal(3500, city.Economy.Budget);
    }

    [Fact]
    public void AC4_a_second_build_on_the_same_cell_returns_false_and_changes_nothing()
    {
        var city = LeisureScript.City(budget: 5000);
        LeisureScript.Build(city, ("PLAZA", 3, 4));
        var before = LeisureScript.Values(city);

        LeisureScript.Run(city, "AC-4 again", "print(Leisure.build(LeisureType.PARK, 3, 4))").ShouldSucceedPrinting("false");

        Assert.Equal(before, LeisureScript.Values(city));
        Assert.Equal(3500, city.Economy.Budget);
    }

    [Fact]
    public void AC4_the_whole_example_park_then_court_then_a_court_the_budget_cannot_pay()
    {
        var city = LeisureScript.City(budget: 5000);
        LeisureScript.Run(city, "AC-4 whole",
                "print(Leisure.build(LeisureType.PLAZA, 3, 4))",
                "print(Leisure.build(LeisureType.PARK, 3, 4))",
                "print(Leisure.build(LeisureType.PARK, -3, -4))",
                "print(Economy.budget, Leisure.building_count, Leisure.count(LeisureType.PARK))",
                "print(Leisure.build(LeisureType.SPORTS_COURT, 0, 5))",
                "print(Economy.budget)",
                "print(Leisure.build(LeisureType.SPORTS_COURT, 0, 6))",
                "print(Economy.budget, Leisure.building_count, Leisure.count(LeisureType.SPORTS_COURT))")
            .ShouldSucceedPrinting("true", "false", "true", "2000 2 1", "true", "500", "false", "500 3 1");

        Assert.Equal("[(Plaza, (3, 4)), (Park, (-3, -4)), (SportsCourt, (0, 5))]", LeisureScript.Items(city));
    }

    /// <summary>B5: false only "when Economy.budget is below that type's cost", so exactly 1500 is enough and leaves 0.</summary>
    [Fact]
    public void AC4_B5_a_budget_of_exactly_1500_builds_a_place_and_leaves_0()
    {
        var city = LeisureScript.City(budget: 1500);
        LeisureScript.Run(city, "B5 1500", "print(Leisure.build(LeisureType.SPORTS_COURT, -20, 20), Leisure.build(LeisureType.PARK, 20, -20))")
            .ShouldSucceedPrinting("true false");

        Assert.Equal("[(SportsCourt, (-20, 20))]", LeisureScript.Items(city));
        Assert.Equal(0, city.Economy.Budget);
    }

    /// <summary>B5: with budget 1499, every type returns false and nothing changes.</summary>
    [Theory]
    [InlineData("PARK")]
    [InlineData("SPORTS_COURT")]
    [InlineData("PLAZA")]
    public void AC4_B5_with_budget_1499_build_returns_false_and_changes_nothing(string type)
    {
        var city = LeisureScript.City(budget: 1499);
        LeisureScript.Run(city, $"B5 1499 {type}", $"print(Leisure.build(LeisureType.{type}, 0, 0))").ShouldSucceedPrinting("false");

        Assert.Equal("items [] building_count 0 covered_houses 0 coverage 0 budget 1499", LeisureScript.Values(city));
    }

    // ---- AC-5 ----

    [Fact]
    public void AC5_a_house_set_by_the_host_takes_its_cell_before_any_view_has_synced()
    {
        var city = LeisureScript.City(houses: 1, budget: 1500);
        LeisureScript.Run(city, "AC-5", "print(Leisure.build(LeisureType.PLAZA, 0, 0))", "print(Leisure.build(LeisureType.PLAZA, 0, -1))")
            .ShouldSucceedPrinting("false", "true");

        Assert.Equal("[(Plaza, (0, -1))]", LeisureScript.Items(city));
        Assert.Equal(0, city.Economy.Budget);
    }

    [Fact]
    public void AC5_a_tower_takes_a_cell_from_leisure_and_leisure_takes_a_cell_from_towers()
    {
        var city = LeisureScript.City(budget: 5000);
        Script.Run(
                Script.Listing(
                    "import Leisure",
                    "import Telecom",
                    "print(Telecom.build_tower(5, 5))",
                    "print(Leisure.build(LeisureType.PLAZA, 5, 5))",
                    "print(Leisure.build(LeisureType.PLAZA, 6, 6))",
                    "print(Telecom.build_tower(6, 6))"),
                City.Options(city),
                "046 AC-5 towers")
            .ShouldSucceedPrinting("true", "false", "true", "false");

        Assert.Equal("[(Plaza, (6, 6))]", LeisureScript.Items(city));
        Assert.Equal([new GridCell(5, 5)], city.Telecom.Towers.ToArray());
        Assert.Equal(5000 - 800 - 1500, city.Economy.Budget);
    }

    /// <summary>B5 "When the cell holds a building of any kind": a shop, not only a house.</summary>
    [Fact]
    public void AC5_B5_a_cell_holding_a_shop_is_taken_too()
    {
        var city = LeisureScript.City(budget: 1500, more: city => city.Commercial.BuildingCount = 1);
        LeisureScript.Run(city, "B5 shop", "print(Leisure.build(LeisureType.PARK, 0, 0))").ShouldSucceedPrinting("false");

        Assert.Equal("items [] building_count 0 covered_houses 0 coverage 0 budget 1500", LeisureScript.Values(city));
    }

    /// <summary>A4: a house that Housing.expand() added earlier in the same run already stands on its cell.</summary>
    [Fact]
    public void AC5_A4_a_house_built_earlier_in_the_same_run_already_takes_its_cell()
    {
        var city = LeisureScript.City(budget: 10000);
        Script.Run(
                Script.Listing("import Leisure", "import Housing", "print(Housing.expand())", "print(Leisure.build(LeisureType.PARK, 0, 0))", "print(Leisure.build(LeisureType.PARK, 0, -1))"),
                City.Options(city),
                "046 A4 same run")
            .ShouldSucceedPrinting("true", "false", "true");

        Assert.Equal("[(Park, (0, -1))]", LeisureScript.Items(city));
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_leisure_ignores_districts()
    {
        var city = LeisureScript.City(budget: 2000);
        Assert.True(city.Administration.CreateDistrict("Homes", -1, -1, 1, 1, ZoneType.Housing));

        LeisureScript.Run(city, "AC-7", "print(Leisure.build(LeisureType.PARK, 1, 1))").ShouldSucceedPrinting("true");

        Assert.Equal("[(Park, (1, 1))]", LeisureScript.Items(city));
    }

    // ---- AC-8 ----

    public static TheoryData<string> BadTypeCalls() => new()
    {
        "build(\"park\", 0, 0)", "build(ZoneType.HOUSING, 0, 0)", "build(1, 0, 0)", "build(null, 0, 0)",
        "expand(\"PLAZA\")", "contract(5)", "count(null)", "cost(\"park\")", "radius(ZoneType.HOUSING)",
        // Left to right: the type is checked before the bad coordinate.
        "build(\"park\", 99, 0)",
        // B5: "another enum": TransportMode too; and true.
        "expand(TransportMode.BUS)", "count(true)",
    };

    [Theory]
    [MemberData(nameof(BadTypeCalls))]
    public void AC8_a_type_that_is_not_a_LeisureType_value_is_a_runtime_error_listing_the_three_and_changes_nothing(string call)
    {
        var city = LeisureScript.City(houses: 20, budget: 10000);
        LeisureScript.Build(city, ("PARK", 6, 0));
        var before = LeisureScript.Values(city);

        var outcome = LeisureScript.Run(city, $"AC-8 {call}", $"Leisure.{call}")
            .ShouldFail(ScriptErrorKind.Runtime, line: LeisureScript.Line(1), messageContains: [LeisureScript.TypeOptions], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(before, LeisureScript.Values(city));
    }

    public static TheoryData<string> BadCells() => new()
    {
        "21, 0", "0, -21", "2.5, 0", "\"3\", 0", "null, 0",
        // B5: "an x or z that is not a number, not whole, or outside -20 to 20", z too.
        "0, 21", "-21, 0", "0, 2.5", "0, \"3\"", "0, null", "true, 0",
    };

    [Theory]
    [MemberData(nameof(BadCells))]
    public void AC8_build_with_a_bad_cell_is_a_runtime_error_from_minus_20_to_20_and_changes_nothing(string cell)
    {
        var city = LeisureScript.City(budget: 5000);
        var outcome = LeisureScript.Run(city, $"AC-8 build(PLAZA, {cell})", $"Leisure.build(LeisureType.PLAZA, {cell})")
            .ShouldFail(ScriptErrorKind.Runtime, line: LeisureScript.Line(1), messageContains: ["from -20 to 20"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("items [] building_count 0 covered_houses 0 coverage 0 budget 5000", LeisureScript.Values(city));
    }

    [Theory]
    [MemberData(nameof(BadCells))]
    public void AC8_remove_with_a_bad_cell_is_a_runtime_error_from_minus_20_to_20_and_changes_nothing(string cell)
    {
        var city = LeisureScript.City(budget: 5000);
        LeisureScript.Build(city, ("PLAZA", 3, 4));
        var before = LeisureScript.Values(city);

        var outcome = LeisureScript.Run(city, $"AC-8 remove({cell})", $"Leisure.remove({cell})")
            .ShouldFail(ScriptErrorKind.Runtime, line: LeisureScript.Line(1), messageContains: ["from -20 to 20"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(before, LeisureScript.Values(city));
    }

    /// <summary>
    /// "the error any module method gives for a wrong number of arguments" (D-031): the same program shape with a method of
    /// an earlier module that has as many parameters, its names replaced.
    /// </summary>
    [Theory]
    [InlineData("Leisure.build(LeisureType.PLAZA, 1)", "Transport.add_stop(\"A\", 1)", "(name, x, z)", "(type, x, z)")]
    [InlineData("Leisure.remove()", "Telecom.remove_tower()", "(x, z)", "(x, z)")]
    [InlineData("Leisure.expand()", "Utilities.buy()", "(amount)", "(type)")]
    [InlineData("Leisure.contract()", "Utilities.buy()", "(amount)", "(type)")]
    [InlineData("Leisure.count()", "Utilities.buy()", "(amount)", "(type)")]
    [InlineData("Leisure.cost(LeisureType.PARK, 1)", "Utilities.buy(1, 2)", "(amount)", "(type)")]
    public void AC8_a_wrong_number_of_arguments_gives_the_error_any_module_method_gives_and_changes_nothing(
        string call, string earlierCall, string earlierParameters, string parameters)
    {
        var earlierModule = earlierCall[..earlierCall.IndexOf('.')];
        var earlier = Script.Run(
            Script.Listing($"import {earlierModule}", "import Economy", earlierCall),
            City.Options(City.Make(city => city.Economy.Budget = 5000)),
            $"046 AC-8 {earlierCall}");
        Assert.False(earlier.Result?.Success ?? true, $"Setup: {earlierCall} succeeded.");
        var expected = earlier.Result!.Error!;
        Assert.Equal(LeisureScript.Line(1), expected.Line);

        var earlierMethod = earlierCall[(earlierCall.IndexOf('.') + 1)..earlierCall.IndexOf('(')];
        var method = call[(call.IndexOf('.') + 1)..call.IndexOf('(')];
        var expectedMessage = expected.Message
            .Replace(earlierParameters, parameters, StringComparison.Ordinal)
            .Replace($"{earlierModule}.{earlierMethod}", $"Leisure.{method}", StringComparison.Ordinal)
            .Replace(earlierModule, "Leisure", StringComparison.Ordinal)
            .Replace($"'{earlierMethod}'", $"'{method}'", StringComparison.Ordinal);

        var city = LeisureScript.City(houses: 2, budget: 5000);
        LeisureScript.Build(city, ("PLAZA", 3, 4));
        var before = LeisureScript.Values(city);

        var outcome = LeisureScript.Run(city, $"AC-8 {call}", call).ShouldFail(expected.Kind, line: expected.Line, prints: []);
        var actual = outcome.Result!.Error!;
        Assert.Contains(method, actual.Message, StringComparison.Ordinal);
        Assert.Equal(expectedMessage, actual.Message);

        Assert.Equal(before, LeisureScript.Values(city));
    }

    // ---- AC-9 ----

    [Fact]
    public void AC9_after_AC4_remove_3_4_returns_true_then_false_and_no_money_comes_back()
    {
        var city = LeisureScript.City(budget: 5000);
        LeisureScript.Build(city, ("PLAZA", 3, 4), ("PARK", -3, -4), ("SPORTS_COURT", 0, 5));
        Assert.Equal(500, city.Economy.Budget);

        LeisureScript.Run(city, "AC-9",
                "print(Leisure.remove(3, 4))",
                "print(Leisure.building_count, Leisure.count(LeisureType.PLAZA), Economy.budget)",
                "print(Leisure.remove(3, 4))",
                "print(Leisure.remove(10, 10))")
            .ShouldSucceedPrinting("true", "2 0 500", "false", "false");

        Assert.Equal("[(Park, (-3, -4)), (SportsCourt, (0, 5))]", LeisureScript.Items(city));
    }

    [Fact]
    public void AC9_remove_on_a_house_returns_false_and_the_house_still_stands_on_0_0()
    {
        var city = LeisureScript.City(houses: 1, budget: 1500);
        LeisureScript.Run(city, "AC-9 house", "print(Leisure.remove(0, 0))").ShouldSucceedPrinting("false");

        Assert.Equal(1, city.Housing.BuildingCount);
        city.Grid.Sync(city);
        Assert.Equal([new PlacedBuilding(BuildingType.Housing, new GridCell(0, 0))], city.Grid.Buildings.ToArray());
        Assert.Equal("items [] building_count 0 covered_houses 0 coverage 0 budget 1500", LeisureScript.Values(city));
    }

    /// <summary>B5: remove on a tower returns false and the tower stays.</summary>
    [Fact]
    public void AC9_B5_remove_on_a_tower_returns_false_and_the_tower_stays()
    {
        var city = LeisureScript.City(budget: 800);
        Script.Run(Script.Listing("import Leisure", "import Telecom", "print(Telecom.build_tower(7, 7))", "print(Leisure.remove(7, 7))"),
                City.Options(city), "046 B5 remove a tower")
            .ShouldSucceedPrinting("true", "false");

        Assert.Equal([new GridCell(7, 7)], city.Telecom.Towers.ToArray());
    }

    /// <summary>B5: remove takes a place of any type.</summary>
    [Theory]
    [InlineData("PARK")]
    [InlineData("SPORTS_COURT")]
    [InlineData("PLAZA")]
    public void AC9_B5_remove_takes_a_place_of_any_type(string type)
    {
        var city = LeisureScript.City(budget: 1500);
        LeisureScript.Build(city, (type, -7, 8));

        LeisureScript.Run(city, $"B5 remove {type}", "print(Leisure.remove(-7, 8), Leisure.building_count)").ShouldSucceedPrinting("true 0");

        Assert.Equal("[]", LeisureScript.Items(city));
    }

    // ---- AC-10 ----

    [Fact]
    public void AC10_contract_removes_the_most_recent_place_of_that_type()
    {
        var city = LeisureScript.City(budget: 5000);
        LeisureScript.Build(city, ("PLAZA", 3, 4), ("PARK", -3, -4), ("PLAZA", 5, 5));

        LeisureScript.Run(city, "AC-10 first", "print(Leisure.contract(LeisureType.PLAZA))").ShouldSucceedPrinting("true");
        Assert.Equal("[(Plaza, (3, 4)), (Park, (-3, -4))]", LeisureScript.Items(city));

        LeisureScript.Run(city, "AC-10 then",
                "print(Leisure.contract(LeisureType.PLAZA))",
                "print(Leisure.contract(LeisureType.PLAZA))",
                "print(Leisure.contract(LeisureType.SPORTS_COURT))",
                "print(Leisure.count(LeisureType.PARK), Economy.budget)")
            .ShouldSucceedPrinting("true", "false", "false", "1 500");

        Assert.Equal("[(Park, (-3, -4))]", LeisureScript.Items(city));
        Assert.Equal(500, city.Economy.Budget);
    }

    /// <summary>B5: "the most recently built leisure place of that type still standing": one removed by remove is skipped.</summary>
    [Fact]
    public void AC10_B5_contract_skips_a_place_already_removed()
    {
        var city = LeisureScript.City(budget: 4500);
        LeisureScript.Build(city, ("PARK", 3, 4), ("PARK", -3, -4), ("PARK", 10, 10));

        LeisureScript.Run(city, "B5 contract", "print(Leisure.remove(10, 10))", "print(Leisure.contract(LeisureType.PARK))")
            .ShouldSucceedPrinting("true", "true");

        Assert.Equal("[(Park, (3, 4))]", LeisureScript.Items(city));
    }

    /// <summary>B5: build order counts places built by expand() too; Items keeps build order.</summary>
    [Fact]
    public void AC10_B5_a_place_built_by_expand_is_the_most_recent_for_contract()
    {
        var city = LeisureScript.City(houses: 1, budget: 3000);
        LeisureScript.Run(city, "B5 expand then contract", "print(Leisure.build(LeisureType.PARK, 10, 10))", "print(Leisure.expand(LeisureType.PARK))")
            .ShouldSucceedPrinting("true", "true");
        Assert.Equal("[(Park, (10, 10)), (Park, (0, -1))]", LeisureScript.Items(city));

        LeisureScript.Run(city, "B5 contract", "print(Leisure.contract(LeisureType.PARK))").ShouldSucceedPrinting("true");

        Assert.Equal("[(Park, (10, 10))]", LeisureScript.Items(city));
    }

    // ---- AC-11 ----

    [Fact]
    public void AC11_a_second_run_on_the_same_city_sees_the_plaza_of_the_first()
    {
        var city = LeisureScript.City(budget: 5000);
        LeisureScript.Run(city, "AC-11 first run", "Leisure.build(LeisureType.PLAZA, 3, 4)").ShouldSucceed();

        Script.Run(Script.Listing("import Leisure", "print(Leisure.building_count)", "print(Leisure.build(LeisureType.PLAZA, 3, 4))"),
                City.Options(city), "046 AC-11 second run")
            .ShouldSucceedPrinting("1", "false");

        Assert.Equal(3500, city.Economy.Budget);
    }

    /// <summary>B6 "every file ... sees them": a class file of the project builds and reads the same places.</summary>
    [Fact]
    public void AC11_B6_a_class_file_sees_the_same_places()
    {
        var city = LeisureScript.City(budget: 5000);
        Project.Run(
                [
                    Project.MainFile(Script.Listing("import Leisure", "import Parks", "Leisure.build(LeisureType.PLAZA, 3, 4)", "Parks.more()", "print(Leisure.building_count)")),
                    Project.File("Parks.ai", Script.Listing(
                        "import Leisure",
                        "class Parks:",
                        "    function more():",
                        "        print(Leisure.building_count)",
                        "        print(Leisure.build(LeisureType.PARK, 3, 4))",
                        "        Leisure.build(LeisureType.PARK, -3, 4)")),
                ],
                City.Options(city),
                "046 B6 class file")
            .ShouldSucceedPrinting("1", "false", "2");

        Assert.Equal("[(Plaza, (3, 4)), (Park, (-3, 4))]", LeisureScript.Items(city));
    }

    /// <summary>B6 "Each stage's city has its own": two CityState objects share no place.</summary>
    [Fact]
    public void AC11_B6_each_city_has_its_own_places()
    {
        var first = LeisureScript.City(budget: 1500);
        var second = LeisureScript.City(budget: 1500);
        LeisureScript.Build(first, ("PLAZA", 3, 4));

        Assert.Equal("[]", LeisureScript.Items(second));
        LeisureScript.Run(second, "B6 second city", "print(Leisure.build(LeisureType.PLAZA, 3, 4))").ShouldSucceedPrinting("true");
    }
}

/// <summary>Spec 046 AC-31: the descriptions of table E4.</summary>
public class LeisureDescriptionTests
{
    /// <summary>Table E4, the module's rows. Plain text.</summary>
    public static readonly (string Member, string Text)[] ModuleTexts =
    [
        ("", "The city's leisure: parks, sports courts and plazas. People in houses near one are happier."),
        ("building_count", "Number of parks, sports courts and plazas together."),
        ("covered_houses", "Houses within reach of at least one park, sports court or plaza."),
        ("coverage", "Percentage of the city's houses near a leisure place, from 0 to 100."),
        ("happiness_bonus", "Happiness points leisure added this month; below 0 when houses lack it. 0 until people expect leisure."), // changed by spec 055 (E4)
        ("needed", "True once people expect leisure: from 1200 inhabitants. Then houses near a park, sports court or plaza raise happiness."), // spec 055 (E4)
        ("build", "Builds a place of the type on grid cell (x, z), from -20 to 20. Returns false if the cell is taken or money is short."),
        ("remove", "Removes the park, sports court or plaza on the grid cell (x, z). Returns false if there is none there."),
        ("expand", "Builds a place of the type where it reaches the most houses with no leisure. Returns false if none or money is short."),
        ("contract", "Removes the most recently built place of the given type. Returns false if there is none."),
        ("count", "How many places of the given type the city has."),
        ("cost", "What one place of the given type costs to build."),
        ("radius", "How far a place of the given type reaches, in grid cells, in every direction."),
        // Restated by spec 056 (D2).
        ("houses_in_range", "How many houses without leisure a place of the given type on the grid cell (x, z) would reach. Builds nothing."),
    ];

    /// <summary>Table E4, the enum's rows.</summary>
    public static readonly (string Member, string Text)[] EnumTexts =
    [
        ("", "The kinds of leisure place. Use them with the Leisure methods."),
        ("PARK", "A green park. Every kind of place costs, reaches and gives the same; only its look differs."),
        ("SPORTS_COURT", "An open sports court. Every kind of place costs, reaches and gives the same; only its look differs."),
        ("PLAZA", "A small paved plaza. Every kind of place costs, reaches and gives the same; only its look differs."),
    ];

    public static TheoryData<string, string> ModuleRows()
    {
        var data = new TheoryData<string, string>();
        foreach (var (member, text) in ModuleTexts) data.Add(member, text);
        return data;
    }

    public static TheoryData<string, string> EnumRows()
    {
        var data = new TheoryData<string, string>();
        foreach (var (member, text) in EnumTexts) data.Add(member, text);
        return data;
    }

    [Theory]
    [MemberData(nameof(ModuleRows))]
    public void AC31_CityModules_Describe_returns_the_E4_text(string member, string text)
        => Assert.Equal(text, member == "" ? CityModules.Describe("Leisure") : CityModules.Describe("Leisure", member));

    [Theory]
    [MemberData(nameof(EnumRows))]
    public void AC31_BuiltinEnums_Describe_returns_the_E4_text(string member, string text)
        => Assert.Equal(text, member == "" ? BuiltinEnums.Describe("LeisureType") : BuiltinEnums.Describe("LeisureType", member));

    /// <summary>Every member of AC-1 has a row, and no row is missing a member.</summary>
    [Fact]
    public void AC31_table_E4_has_a_row_for_every_member_of_AC1()
        => Assert.Equal(
            LeisureScript.Variables.Append("needed").Concat(LeisureScript.MethodNames).Order(StringComparer.Ordinal), // changed by spec 055 (AC-5, E4): needed
            ModuleTexts.Where(row => row.Member != "").Select(row => row.Member).Order(StringComparer.Ordinal));

    /// <summary>Spec 009's limit, on the texts the implementation returns: one line, at most 120 characters.</summary>
    [Fact]
    public void AC31_every_E4_text_returned_is_one_line_of_at_most_120_characters()
    {
        var texts = ModuleTexts
            .Select(row => ($"Leisure.{row.Member}", row.Member == "" ? CityModules.Describe("Leisure") : CityModules.Describe("Leisure", row.Member)))
            .Concat(EnumTexts.Select(row => ($"LeisureType.{row.Member}", row.Member == "" ? BuiltinEnums.Describe("LeisureType") : BuiltinEnums.Describe("LeisureType", row.Member))));
        var problems = texts
            .Where(row => row.Item2.Length > 120 || row.Item2.Contains('\n') || row.Item2.Contains('\r'))
            .Select(row => $"{row.Item1}: {row.Item2.Length} characters")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC31_an_unknown_member_of_Leisure_or_LeisureType_throws_ArgumentException()
    {
        // Only meaningful once both exist: describing them must not throw.
        Assert.Equal(ModuleTexts[0].Text, CityModules.Describe("Leisure"));
        Assert.Equal(EnumTexts[0].Text, BuiltinEnums.Describe("LeisureType"));

        Assert.ThrowsAny<ArgumentException>(() => CityModules.Describe("Leisure", "parks"));
        Assert.ThrowsAny<ArgumentException>(() => CityModules.Describe("Leisure", "COVERAGE"));
        Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe("LeisureType", "POOL"));
    }
}

/// <summary>Spec 046 AC-32: Tuning has the constants of table F.</summary>
public class LeisureTuningTests
{
    public static TheoryData<string, double> TableF() => new()
    {
        { "ParkCost", 1500 },
        { "ParkUpkeep", 20 },
        { "SportsCourtCost", 1500 },
        { "SportsCourtUpkeep", 20 },
        { "PlazaCost", 1500 },
        { "PlazaUpkeep", 20 },
        { "ParkRadius", 5 },
        { "SportsCourtRadius", 5 },
        { "PlazaRadius", 5 },
        { "UtilityPerPark", 3 },
        { "UtilityPerSportsCourt", 3 },
        { "UtilityPerPlaza", 3 },
        { "LeisureMaxBonus", 20 }, // changed by spec 055 (table F, D-112): was 10
    };

    /// <summary>Read by name, so the test compiles before the constants exist and names the missing ones.</summary>
    [Theory]
    [MemberData(nameof(TableF))]
    public void AC32_Tuning_has_the_constant_with_the_value_of_table_F(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 046 table F: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 046 table F gives {value}.");
    }
}
