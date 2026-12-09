using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.EnvironmentModule;

// Spec 047 - Environment: air and water quality, cleaning stations, and pollution that makes more people ill.
// The Scripting criteria of "Module" (AC-1, AC-2), "Building and removing" (AC-3), the descriptions (AC-16) and the
// constants (AC-17) are here. The month step (AC-4 to AC-8, AC-10, AC-11, AC-18, section B) is in
// EnvironmentMonthStepTests.cs, the grid (C1, the contract of BuildingType) in World/CleaningStationPlacementTests.cs, code
// assistance (AC-15) in CodeAssistance/EnvironmentCodeAssistTests.cs and the game (AC-9, AC-12 to AC-14, the model) in
// Game/EnvironmentGameTests.cs.
//
// The folder and namespace are EnvironmentModule, not Environment, so System.Environment keeps its name in the other tests.
//
// As the spec says: "Script examples start with import Environment (and the other modules they use) and run on a new
// CityState() unless said otherwise." Every run here starts with import Environment and import Economy
// (EnvironmentScript.Run), so the first line of an example is line 3. Message parts are compared ignoring case (spec 001).
//
// Earlier tests restated by this spec (a sixteenth module, a new building type, and pollution in cities above about 125
// people or with workshops):
// - spec 006/007: ModuleDescriptionTests (M1 gains Environment; 132 variables, 65 methods);
// - spec 009: DescriptionsTests.TableD (the D4 rows), Assist.ModuleNames, SuggestionsTests' module sets;
// - spec 021: EnumCodeAssistTests (import-line sets);
// - spec 035: UtilityPlantPlacementTests.E1 and spec 046: LeisureGridTests.Contract_ (BuildingType gains CleaningStation);
// - the module lists of AdministrationModuleAndEnumTests, UtilitiesModuleTests, TelecomModuleTests, OfficesModuleTests,
//   SecurityModuleTests, EmergencyModuleTests, EducationModuleTests, TransportModuleTests, LeisureModuleTests and
//   StreetsTests.AC15, and the import-line sets of every module's code-assist tests;
// - the month-step tests whose cities now pollute (listed in EnvironmentMonthStepTests.cs);
// - the Godot checks listed in Game/EnvironmentGameTests.cs.

/// <summary>Helpers shared by the spec 047 tests.</summary>
internal static class EnvironmentScript
{
    /// <summary>"Script examples start with import Environment (and the other modules they use)": Environment and Economy, always.</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Environment", "import Economy", .. lines]), Tests.City.Options(city), $"047 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the two imports.</summary>
    public static int Line(int n) => n + 2;

    /// <summary>The variables of AC-1, in order.</summary>
    public static readonly string[] Variables =
        ["air_quality", "water_quality", "air_emissions", "water_emissions", "cleaning", "leisure_cleaning", "capacity", "sickness_bonus", "building_count", "build_cost"];

    /// <summary>Table E, written here from the spec so the tests do not read the values under test.</summary>
    public const double AirPerWorkshop = 5;
    public const double WaterPerWorkshop = 4;
    public const double WaterPerPerson = 0.04;
    public const double NatureCleaning = 5;
    public const double LeisureAirCleaning = 2;
    public const double CleaningPerStation = 15;
    public const double SicknessPerAirPoint = 0.02;
    public const double SicknessPerWaterPoint = 0.02;
    public const double CleaningStationCost = 2500;
    public const double CleaningStationUpkeep = 40;
    public const double UtilityPerCleaningStation = 6;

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

    /// <summary>What a script reads: CityModules.ReadText(city, "Environment", name), or the exception.</summary>
    public static string Reads(CityState city, string name) => Safe(() => CityModules.ReadText(city, "Environment", name));

    /// <summary>Everything an Environment method may change, in one line: the station count and the budget.</summary>
    public static string Values(CityState city)
        => string.Create(CultureInfo.InvariantCulture, $"building_count {city.Environment.BuildingCount} budget {city.Economy.Budget}");
}

/// <summary>Spec 047 AC-1 and AC-2: the module and its variables.</summary>
public class EnvironmentModuleTests
{
    // ---- AC-1 ----

    [Fact]
    public void AC1_CityModules_All_lists_the_fifteen_modules_as_before_then_Environment()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 048 (A1): Tourism seventeenth; restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    [Fact]
    public void AC1_Environment_has_the_ten_variables_in_order()
    {
        var environment = CityModules.All.SingleOrDefault(module => module.Name == "Environment");
        Assert.True(environment is not null, "CityModules.All has no module Environment.");

        Assert.Equal(EnvironmentScript.Variables, environment.Variables.ToArray());
    }

    /// <summary>Restated by spec 056 (A1, AC-19): expand takes an optional cell, x? and z?.</summary>
    [Fact]
    public void AC1_Environment_has_the_methods_expand_with_the_optional_cell_and_contract_with_no_parameters()
    {
        var environment = CityModules.All.SingleOrDefault(module => module.Name == "Environment");
        Assert.True(environment is not null, "CityModules.All has no module Environment.");

        Assert.Equal(
            ["expand(x?, z?)", "contract()"],
            environment.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());
    }

    /// <summary>A1 / spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_A1_NameNewFile_refuses_Environment_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("environment", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"environment\") accepted the name of the built-in module Environment.");
        Assert.Contains("Environment", result.Problem ?? "", StringComparison.Ordinal);
    }

    /// <summary>
    /// A5: no staff, budget or ServiceType for Environment. Changed by spec 059 (A1): ServiceType has the four members of
    /// spec 059 and none for Environment.
    /// </summary>
    [Fact]
    public void AC1_A5_ServiceType_gains_no_member_for_Environment()
        => Assert.Equal(["HEALTH", "SECURITY", "EMERGENCY", "EDUCATION"], BuiltinEnums.All.Single(info => info.Name == "ServiceType").Members.ToArray());

    // ---- AC-2 ----

    [Fact]
    public void AC2_on_a_new_city_print_gives_100_100_0_0_2500()
        => Script.Run(
                Script.Listing(
                    "import Environment",
                    "print(Environment.air_quality, Environment.water_quality, Environment.sickness_bonus, Environment.building_count, Environment.build_cost)"),
                City.Options(City.Make()),
                "047 AC-2 print")
            .ShouldSucceedPrinting("100 100 0 0 2500");

    /// <summary>A3: "In a new CityState, air_quality and water_quality read 100 and every other variable 0" (build_cost is the constant).</summary>
    [Theory]
    [InlineData("air_quality", "100")]
    [InlineData("water_quality", "100")]
    [InlineData("air_emissions", "0")]
    [InlineData("water_emissions", "0")]
    [InlineData("cleaning", "0")]
    [InlineData("leisure_cleaning", "0")]
    [InlineData("capacity", "0")]
    [InlineData("sickness_bonus", "0")]
    [InlineData("building_count", "0")]
    [InlineData("build_cost", "2500")]
    public void AC2_A3_a_new_city_reads_each_variable_as_the_spec_gives(string name, string expected)
        => Assert.Equal(expected, EnvironmentScript.Reads(new CityState(), name));

    /// <summary>Contract, A2: a new CityState has no station and 0 pollution, so its qualities are 100.</summary>
    [Fact]
    public void AC2_A2_a_new_CityState_has_no_station_0_pollution_and_qualities_100()
    {
        var environment = new CityState().Environment;

        Assert.NotNull(environment);
        Assert.Equal(
            "stations 0 air pollution 0 water pollution 0 air quality 100 water quality 100 emissions 0 0 cleaning 0 0 capacity 0 bonus 0",
            $"stations {environment.BuildingCount} air pollution {environment.AirPollution} water pollution {environment.WaterPollution} "
                + $"air quality {EnvironmentScript.Safe(() => environment.AirQuality)} water quality {EnvironmentScript.Safe(() => environment.WaterQuality)} "
                + $"emissions {environment.AirEmissions} {environment.WaterEmissions} cleaning {environment.Cleaning} {environment.LeisureCleaning} "
                + $"capacity {environment.Capacity} bonus {environment.SicknessBonus}");
    }

    /// <summary>A2: the state keeps pollution and scripts read quality = 100 − pollution, each on its own.</summary>
    [Theory]
    [InlineData(30, 0, "70 100")]
    [InlineData(0, 45, "100 55")]
    [InlineData(100, 100, "0 0")]
    [InlineData(1, 99, "99 1")]
    public void AC2_A2_quality_is_100_minus_pollution_through_the_contract_and_the_script(int air, int water, string expected)
    {
        var city = City.Make(c =>
        {
            c.Environment.AirPollution = air;
            c.Environment.WaterPollution = water;
        });

        Assert.Equal(expected, $"{EnvironmentScript.Safe(() => city.Environment.AirQuality)} {EnvironmentScript.Safe(() => city.Environment.WaterQuality)}");
        Script.Run(Script.Listing("import Environment", "print(Environment.air_quality, Environment.water_quality)"), City.Options(city), "047 A2 qualities")
            .ShouldSucceedPrinting(expected);
    }

    [Theory]
    [InlineData("Environment.air_quality = 5", "air_quality")]
    [InlineData("Environment.water_quality = 5", "water_quality")]
    [InlineData("Environment.air_emissions = 1", "air_emissions")]
    [InlineData("Environment.water_emissions = 1", "water_emissions")]
    [InlineData("Environment.cleaning = 1", "cleaning")]
    [InlineData("Environment.leisure_cleaning = 1", "leisure_cleaning")]
    [InlineData("Environment.capacity = 50", "capacity")]
    [InlineData("Environment.sickness_bonus = 0", "sickness_bonus")]
    [InlineData("Environment.building_count = 3", "building_count")]
    [InlineData("Environment.build_cost = 1", "build_cost")]
    public void AC2_A3_assigning_a_variable_is_a_runtime_error_naming_it_read_only(string line, string name)
    {
        var city = City.Make(c => c.Economy.Budget = 2500);
        var outcome = EnvironmentScript.Run(city, $"AC-2 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: EnvironmentScript.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("building_count 0 budget 2500", EnvironmentScript.Values(city));
        Assert.Equal("100", EnvironmentScript.Reads(city, "air_quality"));
    }

    [Fact]
    public void AC2_without_import_Environment_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "047 AC-2 Housing");
        var environment = Script.Run(Script.Listing("print(Environment.building_count)"), City.Options(City.Make()), "047 AC-2 Environment");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(environment.Result?.Success ?? true, "Environment without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = environment.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expected.Message.Replace("Housing", "Environment", StringComparison.Ordinal), actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same kind of line reads the value.</summary>
    [Fact]
    public void AC2_with_import_Environment_the_module_is_read()
        => Script.Run(Script.Listing("import Environment", "print(Environment.building_count)"), City.Options(City.Make()), "047 AC-2 with import")
            .ShouldSucceedPrinting("0");

    /// <summary>A3 "Kind: set": building_count reads the stations the host set (the inspector's EnvironmentStationCount).</summary>
    [Fact]
    public void AC2_A3_building_count_reads_the_count_the_host_set()
        => Script.Run(Script.Listing("import Environment", "print(Environment.building_count)"), City.Options(City.Make(c => c.Environment.BuildingCount = 2)), "047 A3 set")
            .ShouldSucceedPrinting("2");

    // ---- AC-16 ----

    [Fact]
    public void AC16_Describe_returns_exactly_the_texts_of_table_D4()
    {
        var rows = DescriptionsTests.TableD.Where(row => row.Module == "Environment").ToArray();
        Assert.Equal(13, rows.Length);

        var problems = new List<string>();
        foreach (var (module, member, text) in rows)
        {
            var actual = EnvironmentScript.Safe(() => member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member));
            if (actual != text)
            {
                problems.Add($"Describe(\"Environment\"{(member == "" ? "" : $", \"{member}\"")}): expected \"{text}\", got \"{actual}\".");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    // ---- AC-17 ----

    public static TheoryData<string, double> TableE() => new()
    {
        { "AirPerWorkshop", EnvironmentScript.AirPerWorkshop },
        { "WaterPerWorkshop", EnvironmentScript.WaterPerWorkshop },
        { "WaterPerPerson", EnvironmentScript.WaterPerPerson },
        { "NatureCleaning", EnvironmentScript.NatureCleaning },
        { "LeisureAirCleaning", EnvironmentScript.LeisureAirCleaning },
        { "CleaningPerStation", EnvironmentScript.CleaningPerStation },
        { "SicknessPerAirPoint", EnvironmentScript.SicknessPerAirPoint },
        { "SicknessPerWaterPoint", EnvironmentScript.SicknessPerWaterPoint },
        { "CleaningStationCost", EnvironmentScript.CleaningStationCost },
        { "CleaningStationUpkeep", EnvironmentScript.CleaningStationUpkeep },
        { "UtilityPerCleaningStation", EnvironmentScript.UtilityPerCleaningStation },
    };

    [Theory]
    [MemberData(nameof(TableE))]
    public void AC17_Tuning_has_the_constant_of_table_E_with_its_value(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 047 table E: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 047 table E gives {value}.");
    }

    [Theory]
    [InlineData("AirPerPerson")]
    [InlineData("WaterPerHouse")]
    public void AC17_Tuning_has_no_constant_the_spec_removed(string name)
        => Assert.Null(typeof(Tuning).GetMember(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).FirstOrDefault());
}

/// <summary>Spec 047 AC-3 and A4: expand and contract.</summary>
public class EnvironmentMethodsTests
{
    // ---- AC-3 ----

    [Fact]
    public void AC3_with_budget_3000_expand_builds_one_station_then_fails_and_contract_removes_it_with_no_money_back()
    {
        var city = City.Make(c => c.Economy.Budget = 3000);

        EnvironmentScript.Run(city, "AC-3",
                "print(Environment.expand())",
                "print(Environment.building_count, Economy.budget)",
                "print(Environment.expand())",
                "print(Environment.building_count, Economy.budget)",
                "print(Environment.contract())",
                "print(Environment.building_count, Economy.budget)",
                "print(Environment.contract())",
                "print(Environment.building_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 500", "false", "1 500", "true", "0 500", "false", "0 500");

        Assert.Equal("building_count 0 budget 500", EnvironmentScript.Values(city));
    }

    /// <summary>A4 "for build_cost": a budget of exactly 2500 is enough; 2499.99 is not.</summary>
    [Theory]
    [InlineData(2500, "true", "building_count 1 budget 0")]
    [InlineData(2499.99, "false", "building_count 0 budget 2499.99")]
    public void AC3_A4_expand_needs_a_budget_of_at_least_build_cost(double budget, string printed, string after)
    {
        var city = City.Make(c => c.Economy.Budget = budget);

        EnvironmentScript.Run(city, $"A4 budget {budget}", "print(Environment.expand())").ShouldSucceedPrinting(printed);

        Assert.Equal(after, EnvironmentScript.Values(city));
    }

    /// <summary>
    /// "expand(1) gives the error any module method gives for a wrong number of arguments" (D-031): the same program with
    /// Health's expand, which takes the same parameters (none, or x? and z? since spec 056), its module name replaced.
    /// </summary>
    // Restated by spec 056 (A3): Health.expand(1, 2) builds a hospital on cell (1, 2) now, so the row with two values
    // has three, a wrong number for both modules ("takes 0 or 2 values").
    [Theory]
    [InlineData("expand(1)")]
    [InlineData("contract(1)")]
    [InlineData("expand(1, 2, 3)")]
    public void AC3_a_wrong_number_of_arguments_gives_the_error_any_module_method_gives_and_changes_nothing(string call)
    {
        var earlier = Script.Run(
            Script.Listing("import Health", "import Economy", $"Health.{call}"),
            City.Options(City.Make(c =>
            {
                c.Economy.Budget = 9000;
                c.Health.BuildingCount = 1;
            })),
            $"047 AC-3 Health.{call}");
        Assert.False(earlier.Result?.Success ?? true, $"Setup: Health.{call} succeeded.");
        var expected = earlier.Result!.Error!;

        var city = City.Make(c =>
        {
            c.Economy.Budget = 9000;
            c.Environment.BuildingCount = 1;
        });
        // The same line with "Environment" for "Health": a column after the module name moves by the names' difference.
        var column = expected.Column + ("Environment".Length - "Health".Length);
        var outcome = EnvironmentScript.Run(city, $"AC-3 {call}", $"Environment.{call}").ShouldFail(expected.Kind, line: expected.Line, column: column, prints: []);

        Assert.Equal(expected.Message.Replace("Health", "Environment", StringComparison.Ordinal), outcome.Result!.Error!.Message);
        Assert.Equal("building_count 1 budget 9000", EnvironmentScript.Values(city));
    }

    /// <summary>
    /// A4, C1: expand() never returns false for want of a grid cell: with every one of the 1681 cells taken by a house, a
    /// station is still built, paid and counted (it waits unplaced; see CleaningStationPlacementTests).
    /// </summary>
    [Fact]
    public void AC3_A4_C1_expand_succeeds_on_a_full_grid()
    {
        var city = City.Make(c =>
        {
            c.Housing.BuildingCount = 41 * 41;
            c.Economy.Budget = 2500;
        });
        city.Grid.Sync(city);
        Assert.False(city.Grid.Buildings.Count < 41 * 41, "Setup: the 1681 houses do not fill the grid.");

        EnvironmentScript.Run(city, "A4 full grid", "print(Environment.expand())", "print(Environment.building_count)")
            .ShouldSucceedPrinting("true", "1");

        Assert.Equal("building_count 1 budget 0", EnvironmentScript.Values(city));
    }

    /// <summary>A4: "A station's effect shows at the next month step": expand changes no computed value at once.</summary>
    [Fact]
    public void AC3_A4_a_new_station_changes_no_computed_value_until_the_next_step()
    {
        var city = City.Make(c =>
        {
            c.Economy.Budget = 2500;
            c.Environment.AirPollution = 40;
            c.Environment.WaterPollution = 30;
        });

        EnvironmentScript.Run(city, "A4 effect at the next step",
                "print(Environment.expand())",
                "print(Environment.cleaning, Environment.capacity, Environment.air_quality, Environment.water_quality, Environment.sickness_bonus)")
            .ShouldSucceedPrinting("true", "0 0 60 70 0");
    }
}
