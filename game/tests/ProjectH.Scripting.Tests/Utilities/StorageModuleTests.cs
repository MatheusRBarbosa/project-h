using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Game;
using ProjectH.Scripting.Tests.Placement;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Utilities;

// Spec 036 - Utilities storage: a generic storage building keeps left-over utility for later. The Scripting criteria of
// "Storage buildings" (AC-1 to AC-4, AC-13, AC-21), the texts (AC-17's Describe part), the constants (AC-18), the
// numbers of the rule (AC-20) and the Contract. The month step (AC-5 to AC-12, AC-14, AC-19, AC-22) is in
// StorageMonthStepTests.cs, the grid (C1) in World/UtilityStoragePlacementTests.cs, code assistance (AC-17) in
// CodeAssistance/StorageCodeAssistTests.cs and the game (AC-15, AC-16, C2, D1, D2, AC-17's Modules panel) in
// Game/UtilitiesStorageGameTests.cs.
//
// As the spec says: "Scripts start with import Utilities and run on a new CityState() unless said otherwise"; the host may
// set Stored and StorageCount. Every run here starts with import Utilities and import Economy (StorageScript.Run), so the
// first line of an example is line 3. Every city has CityState.ChanceEventsOn false (D-171). Message parts are compared
// ignoring case (spec 001); the exact message of A2's wrong number of values is compared exactly.
//
// Earlier tests restated by this spec (each with a "Changed by spec 036" comment):
// - spec 035: UtilitiesModuleTests (AC1_ variables and methods, AC2_ SurplusMode members, AC2_B2_ SurplusMode.STORE no
//   longer an error, AC7_ the message list, AC24_ texts of surplus_mode, wasted and set_surplus, STORE now described),
//   UtilitiesCodeAssistTests (AC23_ members and SurplusMode members), World/UtilityPlantPlacementTests (BuildingType names);
// - spec 006/007: ModuleDescriptionTests (AC1_ Utilities members, AC2_ 187 variables and 84 methods);
// - spec 009: DescriptionsTests.TableD (the Utilities rows); spec 020: BuiltinEnumsTests (AC12_ members and texts);
// - spec 056: ServicePlacementCodeAssistTests.AC19_ (build_storage takes the optional cell);
// - the Godot checks listed in Game/UtilitiesStorageGameTests.cs.

/// <summary>Helpers shared by the spec 036 tests.</summary>
internal static class StorageScript
{
    /// <summary>"Scripts start with import Utilities": with import Economy too, so the budget can be printed.</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Utilities", "import Economy", .. lines]), City.Options(city), $"036 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the two imports.</summary>
    public static int Line(int n) => n + 2;

    /// <summary>A new CityState() with chance events off (D-171) and <paramref name="set"/> applied.</summary>
    public static CityState Make(Action<CityState>? set = null)
        => City.Make(city =>
        {
            city.ChanceEventsOn = false;
            set?.Invoke(city);
        });

    /// <summary>AC-1: the five variables after export_revenue, in order.</summary>
    public static readonly string[] NewVariables = ["storage_count", "storage_capacity", "stored", "drawn", "storage_cost"];

    /// <summary>Spec 035 AC-1 (as built) followed by AC-1's five.</summary>
    public static readonly string[] Variables =
    [
        "consumption", "production", "imported", "exported", "wasted", "shortage", "supply", "essential_supply", "self_supplied",
        "ordered", "plant_count", "plant_cost", "surplus_mode", "export_revenue", .. NewVariables,
    ];

    /// <summary>Spec 035's four methods (build_plant with spec 056's optional cell) followed by AC-1's two.</summary>
    public static readonly string[] Methods =
        ["build_plant [x?, z?]", "remove_plant []", "buy [amount]", "set_surplus [mode]", "build_storage [x?, z?]", "remove_storage []"];

    /// <summary>A4: the list of set_surplus's error.</summary>
    public const string SurplusList = "SurplusMode.WASTE, SurplusMode.SELL or SurplusMode.STORE";

    /// <summary>Spec 036 table E, written here from the spec so the tests do not read the values under test.</summary>
    public const double PerBuilding = 100;
    public const double Cost = 1500;
    public const double Upkeep = 15;

    /// <summary>The storage buildings on the city's grid after a Sync, sorted.</summary>
    public static GridCell[] StorageCells(CityState city)
    {
        city.Grid.Sync(city);
        return city.Grid.Buildings.Where(building => building.Type == BuildingType.UtilityStorage).Select(building => building.Cell)
            .OrderBy(cell => cell.Z).ThenBy(cell => cell.X).ToArray();
    }

    public static string Show(IEnumerable<GridCell> cells) => "[" + string.Join(", ", cells.Select(cell => $"({cell.X}, {cell.Z})")) + "]";
}

/// <summary>Spec 036 AC-1 to AC-4 and the Contract: the module, the enum, the values of a new city and build_storage.</summary>
public class StorageModuleTests
{
    private static ModuleInfo Utilities()
    {
        var utilities = CityModules.All.SingleOrDefault(module => module.Name == "Utilities");
        Assert.True(utilities is not null, "CityModules.All has no module Utilities.");
        return utilities!;
    }

    // ---- AC-1 ----

    [Fact]
    public void AC1_Utilities_variables_end_with_the_five_storage_variables_after_export_revenue()
    {
        var variables = Utilities().Variables.ToArray();

        Assert.Equal(StorageScript.Variables, variables);
        Assert.Equal(["export_revenue", .. StorageScript.NewVariables], variables[^6..]);
    }

    [Fact]
    public void AC1_Utilities_methods_end_with_build_storage_x_z_and_remove_storage()
    {
        var methods = Utilities().Methods.Select(method => $"{method.Name} [{string.Join(", ", method.Parameters)}]").ToArray();

        Assert.Equal(StorageScript.Methods, methods);
        Assert.Equal(["build_storage [x?, z?]", "remove_storage []"], methods[^2..]);
    }

    /// <summary>
    /// AC-1: no other module gains or loses a member: the counts beside Utilities are those of before.
    /// Changed by spec 058 (A1): ForeignEvents adds energy_crisis and energy_crisis_forecast: 189 variables, methods unchanged.
    /// Changed by spec 059 (AC-2): Health adds budget_bonus, Security, Emergency and Education budget and budget_bonus, and
    /// Population off_work: 197 variables, methods unchanged. Renamed after 197.
    /// Changed by spec 060 (C2): Education adds three readings and two methods: 200 variables and 86 methods. Renamed after them.
    /// Changed by spec 061 (F1): Population adds children: 201 variables, methods unchanged. Renamed after 201.
    /// </summary>
    [Fact]
    public void AC1_CityModules_All_has_201_variables_and_86_methods_in_all()
    {
        Assert.Equal(201, CityModules.All.Sum(module => module.Variables.Count));
        Assert.Equal(86, CityModules.All.Sum(module => module.Methods.Count));
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_BuiltinEnums_All_has_SurplusMode_WASTE_SELL_STORE()
    {
        var surplus = BuiltinEnums.All.SingleOrDefault(info => info.Name == "SurplusMode");
        Assert.True(surplus is not null, "BuiltinEnums.All has no SurplusMode.");

        Assert.Equal(["WASTE", "SELL", "STORE"], surplus!.Members.ToArray());
    }

    [Fact]
    public void AC2_print_SurplusMode_STORE_prints_SurplusMode_STORE()
        => Script.Run(Script.Listing("print(SurplusMode.STORE)"), label: "036 AC-2 print")
            .ShouldSucceedPrinting("SurplusMode.STORE");

    /// <summary>B1 of spec 035 for the new member: it prints as written and equals only itself, in a class file too.</summary>
    [Fact]
    public void AC2_SurplusMode_STORE_equals_only_itself()
        => Script.Run(Script.Listing(
                    "print(SurplusMode.STORE == SurplusMode.STORE)",
                    "print(SurplusMode.STORE == SurplusMode.SELL)",
                    "print(SurplusMode.STORE == SurplusMode.WASTE)",
                    "print(SurplusMode.STORE == \"SurplusMode.STORE\")"),
                label: "036 AC-2 equality")
            .ShouldSucceedPrinting("true", "false", "false", "false");

    [Fact]
    public void AC2_set_surplus_STORE_returns_true_and_surplus_mode_prints_SurplusMode_STORE()
    {
        var city = StorageScript.Make();
        StorageScript.Run(city, "AC-2 set_surplus", "print(Utilities.set_surplus(SurplusMode.STORE))", "print(Utilities.surplus_mode)",
                "print(Utilities.surplus_mode == SurplusMode.STORE)")
            .ShouldSucceedPrinting("true", "SurplusMode.STORE", "true");

        Assert.Equal(SurplusMode.Store, city.Utilities.SurplusMode);
    }

    /// <summary>A4: STORE then SELL then WASTE: each one is set in turn.</summary>
    [Fact]
    public void AC2_A4_set_surplus_moves_between_the_three_modes()
    {
        var city = StorageScript.Make();
        StorageScript.Run(city, "A4 three modes",
                "Utilities.set_surplus(SurplusMode.STORE)",
                "print(Utilities.surplus_mode)",
                "Utilities.set_surplus(SurplusMode.SELL)",
                "print(Utilities.surplus_mode)",
                "Utilities.set_surplus(SurplusMode.STORE)",
                "Utilities.set_surplus(SurplusMode.WASTE)",
                "print(Utilities.surplus_mode)")
            .ShouldSucceedPrinting("SurplusMode.STORE", "SurplusMode.SELL", "SurplusMode.WASTE");

        Assert.Equal(SurplusMode.Waste, city.Utilities.SurplusMode);
    }

    [Fact]
    public void AC2_the_host_value_Store_reads_SurplusMode_STORE()
        => StorageScript.Run(StorageScript.Make(city => city.Utilities.SurplusMode = SurplusMode.Store), "AC-2 host Store",
                "print(Utilities.surplus_mode)")
            .ShouldSucceedPrinting("SurplusMode.STORE");

    [Theory]
    [InlineData("Utilities.set_surplus(\"store\")")]
    [InlineData("Utilities.set_surplus(\"sell\")")]
    [InlineData("Utilities.set_surplus(1)")]
    [InlineData("Utilities.set_surplus(null)")]
    public void AC2_any_other_argument_is_a_runtime_error_listing_the_three_members_and_changes_nothing(string call)
    {
        var city = StorageScript.Make(city => city.Utilities.SurplusMode = SurplusMode.Sell);
        var outcome = StorageScript.Run(city, $"AC-2 {call}", call)
            .ShouldFail(ScriptErrorKind.Runtime, line: StorageScript.Line(1), messageContains: [StorageScript.SurplusList], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(SurplusMode.Sell, city.Utilities.SurplusMode);
    }

    /// <summary>A4 extends the enum by one member only: a fourth name is still an error, now listing the three.</summary>
    [Fact]
    public void AC2_SurplusMode_KEEP_is_an_error_listing_the_three_members()
        => Script.Run(Script.Listing("print(SurplusMode.KEEP)"), label: "036 AC-2 KEEP")
            .ShouldFail(ScriptErrorKind.Runtime, line: 1, column: 19, ["SurplusMode.WASTE", "SurplusMode.SELL", "SurplusMode.STORE"], prints: []);

    // ---- AC-3 ----

    [Fact]
    public void AC3_on_a_new_city_the_five_values_print_0_0_0_0_1500()
        => StorageScript.Run(StorageScript.Make(), "AC-3",
                "print(Utilities.storage_count, Utilities.storage_capacity, Utilities.stored, Utilities.drawn, Utilities.storage_cost)")
            .ShouldSucceedPrinting("0 0 0 0 1500");

    [Fact]
    public void AC3_A1_ReadText_of_the_five_variables_of_a_new_city()
    {
        var city = new CityState();
        var problems = new List<string>();
        foreach (var (name, text) in new[] { ("storage_count", "0"), ("storage_capacity", "0"), ("stored", "0"), ("drawn", "0"), ("storage_cost", "1500") })
        {
            string actual;
            try
            {
                actual = CityModules.ReadText(city, "Utilities", name);
            }
            catch (Exception exception)
            {
                actual = $"{exception.GetType().Name}: {exception.Message}";
            }

            if (actual != text)
            {
                problems.Add($"ReadText(new CityState(), \"Utilities\", \"{name}\"): expected \"{text}\", got \"{actual}\".");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Theory]
    [InlineData("Utilities.stored = 5", "stored")]
    [InlineData("Utilities.storage_count = 2", "storage_count")]
    [InlineData("Utilities.storage_capacity = 100", "storage_capacity")]
    [InlineData("Utilities.drawn = 1", "drawn")]
    [InlineData("Utilities.storage_cost = 1", "storage_cost")]
    public void AC3_assigning_a_storage_variable_is_a_runtime_error_containing_read_only(string line, string name)
    {
        var city = StorageScript.Make(city => city.Utilities.Stored = 7);
        var outcome = StorageScript.Run(city, $"AC-3 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: StorageScript.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(7, city.Utilities.Stored);
        Assert.Equal(0, city.Utilities.StorageCount);
    }

    /// <summary>A1 and the AC preamble ("the host may set Stored and StorageCount"): scripts read what the host set.</summary>
    [Fact]
    public void AC3_A1_scripts_read_the_storage_values_the_host_set()
        => StorageScript.Run(StorageScript.Make(city =>
                {
                    city.Utilities.StorageCount = 3;
                    city.Utilities.Stored = 12.5;
                    city.Utilities.Drawn = 4.25;
                }), "A1 host values",
                "print(Utilities.storage_count, Utilities.storage_capacity, Utilities.stored, Utilities.drawn, Utilities.storage_cost)")
            .ShouldSucceedPrinting("3 300 12.5 4.25 1500");

    /// <summary>A1: storage_capacity is read live: storage_count x StoragePerBuilding, whatever set the count.</summary>
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 100)]
    [InlineData(2, 200)]
    [InlineData(7, 700)]
    public void AC3_A1_StorageCapacity_is_StorageCount_times_100(int count, double capacity)
    {
        var city = StorageScript.Make(city => city.Utilities.StorageCount = count);

        Assert.Equal(capacity, city.Utilities.StorageCapacity);
        Assert.Equal(capacity.ToString(CultureInfo.InvariantCulture), CityModules.ReadText(city, "Utilities", "storage_capacity"));
    }

    /// <summary>A1: storage_cost is the constant StorageCost, never a value of the city.</summary>
    [Fact]
    public void AC3_A1_storage_cost_reads_the_constant_whatever_the_city()
        => Assert.Equal("1500", CityModules.ReadText(StorageScript.Make(city =>
        {
            city.Utilities.StorageCount = 9;
            city.Economy.Budget = 1;
        }), "Utilities", "storage_cost"));

    // ---- AC-4 ----

    [Fact]
    public void AC4_with_budget_5000_build_storage_returns_true_storage_count_1_capacity_100_budget_3500()
    {
        var city = StorageScript.Make(city => city.Economy.Budget = 5000);
        StorageScript.Run(city, "AC-4", "print(Utilities.build_storage())",
                "print(Utilities.storage_count, Utilities.storage_capacity, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 100 3500");

        Assert.Equal(1, city.Utilities.StorageCount);
        Assert.Equal(100, city.Utilities.StorageCapacity);
        Assert.Equal(3500, city.Economy.Budget);
    }

    [Fact]
    public void AC4_with_budget_1499_build_storage_returns_false_and_nothing_changes()
    {
        var city = StorageScript.Make(city => city.Economy.Budget = 1499);
        var before = Placing.State(city);
        StorageScript.Run(city, "AC-4 1499", "print(Utilities.build_storage())",
                "print(Utilities.storage_count, Utilities.storage_capacity, Economy.budget)")
            .ShouldSucceedPrinting("false", "0 0 1499");

        Assert.Equal(0, city.Utilities.StorageCount);
        Assert.Equal(1499, city.Economy.Budget);
        Assert.Equal(before, Placing.State(city));
        Assert.Empty(StorageScript.StorageCells(city));
    }

    /// <summary>A2 "for storage_cost": exactly the cost is enough, and then the budget is 0.</summary>
    [Fact]
    public void AC4_A2_a_budget_of_exactly_1500_builds_one_storage_and_leaves_0()
    {
        var city = StorageScript.Make(city => city.Economy.Budget = 1500);
        StorageScript.Run(city, "A2 1500", "print(Utilities.build_storage(), Utilities.build_storage())").ShouldSucceedPrinting("true false");

        Assert.Equal(1, city.Utilities.StorageCount);
        Assert.Equal(0, city.Economy.Budget);
    }

    /// <summary>A2: building a storage does not make the city self-supplied (only a plant does, D-122).</summary>
    [Fact]
    public void AC4_A2_build_storage_leaves_self_supplied_false_and_the_plants_alone()
    {
        var city = StorageScript.Make(city => city.Economy.Budget = 5000);
        StorageScript.Run(city, "A2 self_supplied", "print(Utilities.build_storage(), Utilities.self_supplied, Utilities.plant_count)")
            .ShouldSucceedPrinting("true false 0");

        Assert.False(city.Utilities.SelfSupplied);
        Assert.Equal(0, city.Utilities.PlantCount);
    }

    [Fact]
    public void AC4_with_20_houses_build_storage_0_0_on_a_house_returns_false_and_the_budget_stays_5000()
    {
        var city = Placing.City(budget: 5000, houses: 20);
        var before = Placing.State(city);
        StorageScript.Run(city, "AC-4 (0, 0)", "print(Utilities.build_storage(0, 0))", "print(Utilities.storage_count, Economy.budget)")
            .ShouldSucceedPrinting("false", "0 5000");

        Assert.Equal(before, Placing.State(city));
    }

    /// <summary>AC-4 and C1: (1, 2) is next to the house on (0, 2); build_plant(1, 2) fails there, build_storage(1, 2) does not.</summary>
    [Fact]
    public void AC4_C1_with_20_houses_build_storage_1_2_returns_true_and_the_storage_stands_on_1_2_at_once_next_to_a_house()
    {
        var city = Placing.City(budget: 5000, houses: 20);
        Assert.Equal(BuildingType.Housing, Placing.On(city, new GridCell(0, 2)));

        StorageScript.Run(city, "AC-4 (1, 2)", "print(Utilities.build_storage(1, 2))", "print(Utilities.storage_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 3500");

        Assert.Equal(BuildingType.UtilityStorage, Placing.On(city, new GridCell(1, 2)));
        Assert.Equal([new GridCell(1, 2)], StorageScript.StorageCells(city));
        Assert.Equal(0, city.Grid.UnplacedCount(BuildingType.UtilityStorage));
    }

    /// <summary>Setup of the C1 claim of AC-4: on the same city a plant may not stand on (1, 2) (D-116).</summary>
    [Fact]
    public void AC4_C1_on_the_same_city_build_plant_1_2_returns_false()
        => StorageScript.Run(Placing.City(budget: 5000, houses: 20), "AC-4 plant (1, 2)", "print(Utilities.build_plant(1, 2))")
            .ShouldSucceedPrinting("false");

    [Fact]
    public void AC4_A2_without_a_cell_build_storage_takes_the_first_free_cell_1_2_after_20_houses()
    {
        var city = Placing.City(budget: 5000, houses: 20);
        StorageScript.Run(city, "A2 first free", "print(Utilities.build_storage())").ShouldSucceedPrinting("true");

        Assert.Equal([Placing.AfterTwentyHouses], StorageScript.StorageCells(city));
    }

    /// <summary>A2: "the building stands there" on any free chosen cell, inside the grid, far from the houses too.</summary>
    [Theory]
    [InlineData(-20, -20)]
    [InlineData(20, 20)]
    [InlineData(7, -3)]
    public void AC4_A2_build_storage_on_a_free_chosen_cell_stands_there(int x, int z)
    {
        var city = Placing.City(budget: 5000, houses: 20);
        StorageScript.Run(city, $"A2 ({x}, {z})", $"print(Utilities.build_storage({x}, {z}))").ShouldSucceedPrinting("true");

        Assert.Equal([new GridCell(x, z)], StorageScript.StorageCells(city));
    }

    /// <summary>A2: a cell taken by another storage is taken too.</summary>
    [Fact]
    public void AC4_A2_a_second_storage_on_the_same_cell_returns_false_without_spending()
    {
        var city = Placing.City(budget: 5000, houses: 20);
        StorageScript.Run(city, "A2 same cell", "print(Utilities.build_storage(5, 5), Utilities.build_storage(5, 5))", "print(Economy.budget)")
            .ShouldSucceedPrinting("true false", "3500");

        Assert.Equal(1, city.Utilities.StorageCount);
    }

    [Theory]
    [InlineData("Utilities.build_storage(1)", 1)]
    [InlineData("Utilities.build_storage(1, 2, 3)", 3)]
    public void AC4_build_storage_with_one_value_or_three_is_the_error_of_spec_056_and_changes_nothing(string call, int given)
    {
        foreach (var budget in new double[] { 5000, 0 })
        {
            var city = Placing.City(budget: budget, houses: 20);
            var before = Placing.State(city);
            var outcome = StorageScript.Run(city, $"AC-4 {call} budget {budget}", call)
                .ShouldFail(ScriptErrorKind.Runtime, line: StorageScript.Line(1), prints: []);
            Assert.Equal($"'build_storage' takes 0 or 2 values (x?, z?), but it was given {given}.", outcome.Result!.Error!.Message);

            Assert.Equal(before, Placing.State(city));
            Assert.Equal(0, city.Utilities.StorageCount);
        }
    }

    [Theory]
    [InlineData("Utilities.build_storage(21, 0)")]
    [InlineData("Utilities.build_storage(0, -21)")]
    [InlineData("Utilities.build_storage(1.5, 2)")]
    [InlineData("Utilities.build_storage(\"1\", 2)")]
    public void AC4_a_bad_cell_is_a_runtime_error_containing_from_minus_20_to_20_and_changes_nothing(string call)
    {
        foreach (var budget in new double[] { 5000, 0 })
        {
            var city = Placing.City(budget: budget, houses: 20);
            var before = Placing.State(city);
            var outcome = StorageScript.Run(city, $"AC-4 {call} budget {budget}", call)
                .ShouldFail(ScriptErrorKind.Runtime, line: StorageScript.Line(1), messageContains: ["from -20 to 20"], prints: []);
            outcome.Verify(Project.ErrorFieldProblems(outcome));

            Assert.Equal(before, Placing.State(city));
            Assert.Equal(0, city.Utilities.StorageCount);
        }
    }

    /// <summary>A2: "remove_storage given a value gives the error any module method gives", as remove_plant("x") does.</summary>
    [Fact]
    public void AC4_A2_remove_storage_given_a_value_gives_the_error_remove_plant_gives_and_changes_nothing()
    {
        var plant = StorageScript.Run(StorageScript.Make(city => city.Utilities.PlantCount = 2), "A2 remove_plant(\"x\")", "Utilities.remove_plant(\"x\")");
        Assert.False(plant.Result?.Success ?? true, "Setup: remove_plant(\"x\") succeeded.");
        var expected = plant.Result!.Error!;

        var city = StorageScript.Make(city =>
        {
            city.Utilities.StorageCount = 2;
            city.Utilities.Stored = 150;
        });
        var outcome = StorageScript.Run(city, "A2 remove_storage(\"x\")", "Utilities.remove_storage(\"x\")")
            .ShouldFail(expected.Kind, line: expected.Line, prints: []);
        Assert.Equal(expected.Message.Replace("remove_plant", "remove_storage", StringComparison.Ordinal), outcome.Result!.Error!.Message);

        Assert.Equal(2, city.Utilities.StorageCount);
        Assert.Equal(150, city.Utilities.Stored);
    }

    /// <summary>A3: "Capacity counts from the moment it is built" — in the same run.</summary>
    [Fact]
    public void AC4_A3_capacity_counts_at_once_after_build_storage()
        => StorageScript.Run(StorageScript.Make(city => city.Economy.Budget = 3000), "A3 at once",
                "print(Utilities.storage_capacity)", "Utilities.build_storage()", "print(Utilities.storage_capacity)",
                "Utilities.build_storage()", "print(Utilities.storage_count, Utilities.storage_capacity)")
            .ShouldSucceedPrinting("0", "100", "2 200");

    /// <summary>A2: a second run on the same city sees the storage of the first (like spec 035 AC-8).</summary>
    [Fact]
    public void AC4_a_second_run_on_the_same_city_sees_the_storage_of_the_first()
    {
        var city = StorageScript.Make(city => city.Economy.Budget = 5000);
        StorageScript.Run(city, "second run 1", "Utilities.build_storage()").ShouldSucceed();

        StorageScript.Run(city, "second run 2", "print(Utilities.storage_count, Utilities.storage_capacity, Economy.budget)")
            .ShouldSucceedPrinting("1 100 3500");
    }

    // ---- Contract ----

    [Fact]
    public void Contract_SurplusMode_Store_comes_after_Sell()
        => Assert.Equal(["Waste", "Sell", "Store"], Enum.GetNames<SurplusMode>());

    [Fact]
    public void Contract_BuildingType_UtilityStorage_comes_right_after_UtilityPlant()
    {
        var names = Enum.GetNames<BuildingType>();
        var plant = Array.IndexOf(names, "UtilityPlant");

        Assert.True(plant >= 0 && plant + 1 < names.Length && names[plant + 1] == "UtilityStorage",
            $"BuildingType is [{string.Join(", ", names)}]: UtilityStorage does not come right after UtilityPlant.");
    }

    /// <summary>Contract: the four UtilitiesState members, their types, and only StorageCapacity without a setter.</summary>
    [Theory]
    [InlineData("StorageCount", typeof(int), true)]
    [InlineData("Stored", typeof(double), true)]
    [InlineData("Drawn", typeof(double), true)]
    [InlineData("StorageCapacity", typeof(double), false)]
    public void Contract_UtilitiesState_has_the_storage_properties(string name, Type type, bool settable)
    {
        var property = typeof(UtilitiesState).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        Assert.True(property is not null, $"UtilitiesState has no public property {name}.");
        Assert.Equal(type, property!.PropertyType);
        Assert.True(property.GetMethod is { IsPublic: true }, $"UtilitiesState.{name} has no public getter.");
        Assert.Equal(settable, property.SetMethod is { IsPublic: true });
    }

    /// <summary>Contract: "plain properties that never throw": a new CityState reads 0 for each, and the setters keep what is set.</summary>
    [Fact]
    public void Contract_the_storage_properties_never_throw_and_a_new_CityState_has_them_0()
    {
        var utilities = new CityState().Utilities;

        Assert.Equal(0, utilities.StorageCount);
        Assert.Equal(0, utilities.Stored);
        Assert.Equal(0, utilities.Drawn);
        Assert.Equal(0, utilities.StorageCapacity);

        utilities.StorageCount = 4;
        utilities.Stored = -3.5;
        utilities.Drawn = 1e9;
        Assert.Equal(4, utilities.StorageCount);
        Assert.Equal(-3.5, utilities.Stored);
        Assert.Equal(1e9, utilities.Drawn);
    }

    /// <summary>A2: "Only remove_storage() trims stored": the setters are plain, a count lowered by the host leaves stored.</summary>
    [Fact]
    public void AC22_A2_a_StorageCount_lowered_by_the_host_leaves_Stored_as_it_is()
    {
        var city = StorageScript.Make(city =>
        {
            city.Utilities.StorageCount = 2;
            city.Utilities.Stored = 150;
        });

        city.Utilities.StorageCount = 1;

        Assert.Equal(150, city.Utilities.Stored);
        Assert.Equal(100, city.Utilities.StorageCapacity);
        StorageScript.Run(city, "AC-22 read", "print(Utilities.stored, Utilities.storage_capacity)").ShouldSucceedPrinting("150 100");
    }
}

/// <summary>Spec 036 AC-13 and A2's remove_storage().</summary>
public class StorageRemovalTests
{
    [Fact]
    public void AC13_with_2_storages_stored_150_and_budget_100_remove_storage_returns_true_count_1_stored_100_budget_100()
    {
        var city = StorageScript.Make(city =>
        {
            city.Utilities.StorageCount = 2;
            city.Utilities.Stored = 150;
            city.Economy.Budget = 100;
        });
        StorageScript.Run(city, "AC-13", "print(Utilities.remove_storage())",
                "print(Utilities.storage_count, Utilities.storage_capacity, Utilities.stored, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 100 100 100");

        Assert.Equal(1, city.Utilities.StorageCount);
        Assert.Equal(100, city.Utilities.Stored);
        Assert.Equal(100, city.Economy.Budget);
    }

    [Fact]
    public void AC13_with_0_storages_remove_storage_returns_false()
    {
        var city = StorageScript.Make(city =>
        {
            city.Economy.Budget = 100;
            city.Utilities.Stored = 30;
        });
        StorageScript.Run(city, "AC-13 at 0", "print(Utilities.remove_storage())", "print(Utilities.storage_count, Utilities.stored, Economy.budget)")
            .ShouldSucceedPrinting("false", "0 30 100");

        Assert.Equal(0, city.Utilities.StorageCount);
        Assert.Equal(30, city.Utilities.Stored);
    }

    /// <summary>A2: "stored becomes min(stored, storage_capacity)": what still fits is kept as it is.</summary>
    [Fact]
    public void AC13_A2_what_still_fits_is_kept()
    {
        var city = StorageScript.Make(city =>
        {
            city.Utilities.StorageCount = 3;
            city.Utilities.Stored = 120;
        });
        StorageScript.Run(city, "A2 fits", "print(Utilities.remove_storage(), Utilities.stored)").ShouldSucceedPrinting("true 120");

        Assert.Equal(120, city.Utilities.Stored);
    }

    /// <summary>A2: removing the last storage loses everything stored.</summary>
    [Fact]
    public void AC13_A2_removing_the_last_storage_leaves_stored_0()
    {
        var city = StorageScript.Make(city =>
        {
            city.Utilities.StorageCount = 1;
            city.Utilities.Stored = 60;
        });
        StorageScript.Run(city, "A2 last", "print(Utilities.remove_storage(), Utilities.storage_count, Utilities.stored)")
            .ShouldSucceedPrinting("true 0 0");
    }

    /// <summary>A2: the trim happens at each removal: two removals from 250 in three storages leave 100.</summary>
    [Fact]
    public void AC13_A2_each_removal_trims()
        => StorageScript.Run(StorageScript.Make(city =>
                {
                    city.Utilities.StorageCount = 3;
                    city.Utilities.Stored = 250;
                }), "A2 twice",
                "Utilities.remove_storage()", "print(Utilities.stored)", "Utilities.remove_storage()", "print(Utilities.stored)")
            .ShouldSucceedPrinting("200", "100");

    /// <summary>A2: "removes the most recently built one ... frees its cell".</summary>
    [Fact]
    public void AC13_A2_remove_storage_removes_the_most_recently_built_one_and_frees_its_cell()
    {
        var city = Placing.City(budget: 5000, houses: 20);
        StorageScript.Run(city, "A2 most recent", "Utilities.build_storage(5, 5)", "Utilities.build_storage(-6, 7)").ShouldSucceed();
        Assert.Equal([new GridCell(5, 5), new GridCell(-6, 7)], StorageScript.StorageCells(city));

        StorageScript.Run(city, "A2 remove", "print(Utilities.remove_storage())").ShouldSucceedPrinting("true");

        Assert.Equal([new GridCell(5, 5)], StorageScript.StorageCells(city));
        Assert.Null(Placing.On(city, new GridCell(-6, 7)));
    }

    /// <summary>A2: "no money back".</summary>
    [Fact]
    public void AC13_A2_build_then_remove_gives_no_money_back()
        => StorageScript.Run(StorageScript.Make(city => city.Economy.Budget = 2000), "A2 no money back",
                "Utilities.build_storage()", "Utilities.remove_storage()", "print(Utilities.storage_count, Economy.budget)")
            .ShouldSucceedPrinting("0 500");
}

/// <summary>Spec 036 AC-21: with no free cell, build_storage() is built, paid and counted and waits unplaced.</summary>
public class StorageNoFreeCellTests
{
    private static CityState FullGrid() => Placing.City(budget: 5000, houses: CityGrid.DefaultSize * CityGrid.DefaultSize);

    [Fact]
    public void AC21_with_1681_houses_build_storage_returns_true_budget_3500_count_1_capacity_100()
    {
        var city = FullGrid();
        StorageScript.Run(city, "AC-21", "print(Utilities.build_storage())",
                "print(Economy.budget, Utilities.storage_count, Utilities.storage_capacity)")
            .ShouldSucceedPrinting("true", "3500 1 100");

        Assert.Equal(1, city.Utilities.StorageCount);
        Assert.Equal(3500, city.Economy.Budget);
    }

    [Fact]
    public void AC21_after_Sync_no_storage_stands_and_one_is_unplaced()
    {
        var city = FullGrid();
        StorageScript.Run(city, "AC-21 sync", "print(Utilities.build_storage())").ShouldSucceedPrinting("true");

        Assert.Empty(StorageScript.StorageCells(city));
        Assert.Equal(1, city.Grid.UnplacedCount(BuildingType.UtilityStorage));
    }

    [Fact]
    public void AC21_on_the_same_grid_build_storage_3_4_returns_false_and_the_budget_stays_3500()
    {
        var city = FullGrid();
        StorageScript.Run(city, "AC-21 first", "print(Utilities.build_storage())").ShouldSucceedPrinting("true");

        StorageScript.Run(city, "AC-21 (3, 4)", "print(Utilities.build_storage(3, 4))", "print(Economy.budget, Utilities.storage_count)")
            .ShouldSucceedPrinting("false", "3500 1");
    }

    /// <summary>C1 with spec 033 C1.3: the unplaced storage takes the first cell that frees.</summary>
    [Fact]
    public void AC21_the_unplaced_storage_takes_a_cell_once_one_is_free()
    {
        var city = FullGrid();
        StorageScript.Run(city, "AC-21 later", "Utilities.build_storage()").ShouldSucceed();
        city.Grid.Sync(city);

        var last = CityGrid.FillOrder(CityGrid.DefaultSize)[^1];
        city.Housing.BuildingCount -= 1;

        Assert.Equal([last], StorageScript.StorageCells(city));
        Assert.Equal(0, city.Grid.UnplacedCount(BuildingType.UtilityStorage));
    }
}

/// <summary>Spec 036 AC-17 (the Describe part): table D3, the set_surplus text, and spec 009's limit.</summary>
public class StorageDescriptionTests
{
    /// <summary>Table D3 and the set_surplus text under it, exactly as the spec gives them.</summary>
    public static readonly (string Module, string Member, string Text)[] ModuleTexts =
    [
        ("Utilities", "storage_count", "Number of utility storage buildings."),
        ("Utilities", "storage_capacity", "How many units of utility the storage buildings can hold together."),
        ("Utilities", "stored", "Units of utility held in storage now."),
        ("Utilities", "drawn", "Units of utility taken from storage this month because the city was short."),
        ("Utilities", "storage_cost", "What one storage building costs to build."),
        ("Utilities", "build_storage", "Builds a utility storage building, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."),
        ("Utilities", "remove_storage", "Removes the most recent storage building. Utility that no longer fits is lost. Returns false if there is none."),
        ("Utilities", "surplus_mode", "What happens to utility left over: SurplusMode.WASTE, SurplusMode.SELL or SurplusMode.STORE."),
        ("Utilities", "wasted", "Utility left over this month that was neither used, sold nor stored, in units."),
        ("Utilities", "set_surplus", "Chooses what happens to utility left over: SurplusMode.SELL sells it, STORE keeps it in storage, WASTE lets it go."),
    ];

    public static readonly (string Enum, string Member, string Text)[] EnumTexts =
    [
        ("SurplusMode", "STORE", "Left-over utility is kept in storage as far as it fits; the rest is lost. It is used when the city runs short."),
    ];

    public static TheoryData<string, string, string> ModuleRows()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var (module, member, text) in ModuleTexts)
        {
            data.Add(module, member, text);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ModuleRows))]
    public void AC17_CityModules_Describe_returns_the_D3_text(string module, string member, string text)
        => Assert.Equal(text, CityModules.Describe(module, member));

    [Fact]
    public void AC17_BuiltinEnums_Describe_SurplusMode_STORE_returns_the_D3_text()
        => Assert.Equal(EnumTexts[0].Text, BuiltinEnums.Describe("SurplusMode", "STORE"));

    /// <summary>D3: "Every other text of Utilities and SurplusMode is unchanged."</summary>
    [Theory]
    [InlineData("SurplusMode", "", "What happens to utility left over each month. Use one with Utilities.set_surplus.")]
    [InlineData("SurplusMode", "WASTE", "Left-over utility is not used and is lost.")]
    [InlineData("SurplusMode", "SELL", "Left-over utility is sold at Economy.utility_export_price.")]
    public void AC17_the_other_SurplusMode_texts_are_unchanged(string name, string member, string text)
        => Assert.Equal(text, member == "" ? BuiltinEnums.Describe(name) : BuiltinEnums.Describe(name, member));

    [Fact]
    public void AC17_every_D3_text_is_one_line_of_at_most_120_characters()
    {
        var problems = ModuleTexts.Select(row => (What: $"{row.Module}.{row.Member}", Text: CityModules.Describe(row.Module, row.Member)))
            .Append((What: "SurplusMode.STORE", Text: BuiltinEnums.Describe("SurplusMode", "STORE")))
            .Where(row => row.Text.Length > 120 || row.Text.Contains('\n') || row.Text.Contains('\r'))
            .Select(row => $"{row.What}: {row.Text.Length} characters")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC17_the_D3_texts_of_the_spec_are_at_most_120_characters()
        => Assert.All(ModuleTexts.Select(row => row.Text).Concat(EnumTexts.Select(row => row.Text)),
            text => Assert.True(text.Length <= 120, $"{text.Length}: {text}"));

    /// <summary>
    /// AC-17: "written once, under game/Scripting/API/": each text of D3 appears in exactly one .cs file of game/Scripting/,
    /// and that file is under game/Scripting/API/, and only once in it.
    /// </summary>
    [Fact]
    public void AC17_each_D3_text_is_written_once_under_game_Scripting_API()
    {
        var files = GameFiles.FilesUnder("Scripting")
            .Where(path => path.EndsWith(".cs", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal) && !path.Contains("/bin/", StringComparison.Ordinal))
            .Select(path => (Path: path, Text: File.ReadAllText(GameFiles.PathOf(path))))
            .ToArray();
        var problems = new List<string>();
        foreach (var text in ModuleTexts.Select(row => row.Text).Concat(EnumTexts.Select(row => row.Text)))
        {
            var holders = files.Select(file => (file.Path, Count: Regex.Matches(file.Text, Regex.Escape(text)).Count)).Where(file => file.Count > 0).ToArray();
            if (holders.Length != 1 || holders[0].Count != 1 || !holders[0].Path.StartsWith("Scripting/API/", StringComparison.Ordinal))
            {
                problems.Add($"\"{text}\" is written in: [{string.Join(", ", holders.Select(holder => $"{holder.Path} x{holder.Count}"))}]; expected once, in a file under game/Scripting/API/.");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Theory]
    [InlineData("Utilities", "storage")]
    [InlineData("Utilities", "STORED")]
    [InlineData("Utilities", "release")]
    public void AC17_an_unknown_member_of_Utilities_throws_ArgumentException(string module, string member)
    {
        // Only meaningful once the storage members exist.
        Assert.Equal(ModuleTexts[2].Text, CityModules.Describe("Utilities", "stored"));
        Assert.ThrowsAny<ArgumentException>(() => CityModules.Describe(module, member));
    }

    [Fact]
    public void AC17_SurplusMode_store_in_lower_case_throws_ArgumentException()
    {
        Assert.Equal(EnumTexts[0].Text, BuiltinEnums.Describe("SurplusMode", "STORE"));
        Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe("SurplusMode", "store"));
    }
}

/// <summary>Spec 036 AC-18: Tuning has the constants of table E with those values; AC-20: the numbers are read from them.</summary>
public class StorageTuningTests
{
    public static TheoryData<string, double> TableE() => new()
    {
        { "StoragePerBuilding", StorageScript.PerBuilding },
        { "StorageCost", StorageScript.Cost },
        { "StorageUpkeep", StorageScript.Upkeep },
    };

    /// <summary>Read by name, so the test compiles before the constants exist and names the missing ones. Contract: const double.</summary>
    [Theory]
    [MemberData(nameof(TableE))]
    public void AC18_Tuning_has_the_constant_with_the_value_of_table_E(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 036 table E: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        Assert.Equal(typeof(double), field.FieldType);
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 036 table E gives {value}.");
    }

    // ---- AC-20 ----

    /// <summary>1500 and 15 as numeric literals, in any digit grouping, with any suffix.</summary>
    private static readonly Regex Banned = new(@"(?<![\w.])(1_?5_?0_?0|1_?5)(\.0*)?([eE][+-]?\d+)?[dDmMfFlLuU]*(?![\w.])");

    /// <summary>
    /// AC-20 names game/Scripting/Simulation/CitySimulation.cs and game/Scripting/API/Utilities.cs. The Utilities module is
    /// built in game/Scripting/API/CityModules.cs (there is no Utilities.cs today), so that file is held to the rule too, and
    /// so is any file under game/Scripting/ named Utilities*.cs.
    /// </summary>
    public static TheoryData<string> RuleFiles()
    {
        var data = new TheoryData<string> { "Scripting/Simulation/CitySimulation.cs", "Scripting/API/CityModules.cs" };
        foreach (var file in GameFiles.FilesUnder("Scripting")
                     .Where(path => Regex.IsMatch(Path.GetFileName(path), @"^Utilities.*\.cs$") && !path.Contains("/obj/", StringComparison.Ordinal) && !path.Contains("/bin/", StringComparison.Ordinal)))
        {
            data.Add(file);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(RuleFiles))]
    public void AC20_the_simulation_and_the_Utilities_module_write_neither_1500_nor_15(string file)
    {
        Assert.True(File.Exists(GameFiles.PathOf(file)), $"{file} does not exist.");
        var found = SourceCode.Lines(file)
            .Where(line => Banned.IsMatch(line.Code))
            .Select(line => $"  line {line.Number}: {line.Code.Trim()}")
            .ToArray();

        Assert.True(found.Length == 0, $"{file} writes 1500 or 15 instead of reading Tuning.StorageCost and Tuning.StorageUpkeep:\n" + string.Join("\n", found));
    }

    /// <summary>Only meaningful once storage is built: the rule's files name the three constants they read.</summary>
    [Fact]
    public void AC20_the_rule_reads_the_three_constants_from_Tuning()
    {
        var code = string.Join("\n", new[] { "Scripting/Simulation/CitySimulation.cs", "Scripting/API/CityModules.cs", "Scripting/API/UtilitiesState.cs" }
            .Where(file => File.Exists(GameFiles.PathOf(file)))
            .SelectMany(SourceCode.Lines)
            .Select(line => line.Code));
        foreach (var name in new[] { "StoragePerBuilding", "StorageCost", "StorageUpkeep" })
        {
            Assert.True(Regex.IsMatch(code, $@"\b{name}\b"), $"No file of the rule (CitySimulation.cs, CityModules.cs, UtilitiesState.cs) reads Tuning.{name}.");
        }
    }

    [Fact]
    public void AC20_the_Godot_side_names_no_constant_of_table_E()
    {
        var names = new Regex(@"\b(StoragePerBuilding|StorageCost|StorageUpkeep)\b");
        var found = new[] { "UI", "Entities", "Stages" }
            .SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal))
            .Where(file => names.IsMatch(File.ReadAllText(GameFiles.PathOf(file))))
            .ToArray();

        Assert.True(found.Length == 0, "These files name a constant of spec 036 table E: " + string.Join(", ", found));
    }
}

/// <summary>The lines of a file under game/ that are code: comment lines left out, line-end comments cut off, string and char literals blanked.</summary>
internal static class SourceCode
{
    public static IEnumerable<(int Number, string Code)> Lines(string relative)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(relative));
        var inBlock = false;
        for (var index = 0; index < lines.Length; index++)
        {
            var text = lines[index].TrimStart();
            if (inBlock)
            {
                if (text.Contains("*/", StringComparison.Ordinal))
                {
                    inBlock = false;
                }

                continue;
            }

            if (text.StartsWith("/*", StringComparison.Ordinal))
            {
                inBlock = !text.Contains("*/", StringComparison.Ordinal);
                continue;
            }

            if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith('#'))
            {
                continue;
            }

            var code = Regex.Replace(lines[index], "\\$?@?\"(?:[^\"\\\\]|\\\\.)*\"", "\"\"");
            code = Regex.Replace(code, "'(?:[^'\\\\]|\\\\.)'", "''");
            var comment = code.IndexOf("//", StringComparison.Ordinal);
            if (comment >= 0)
            {
                code = code[..comment];
            }

            yield return (index + 1, code);
        }
    }
}
