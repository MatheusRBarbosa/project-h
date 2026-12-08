using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.Placement;

// Spec 056 - Service buildings on chosen cells, one coverage rule, and a houses-in-range query.
// Part A, "Service and utility buildings on a chosen cell" (AC-1 to AC-9, AC-21 to AC-23 and the amendment's AC-A1 and
// AC-A2), on the public contract: scripts through AiScript.Run, CityState.Grid, CityGrid.Sync and CityState.Placements.
// The coverage rule (AC-11, AC-12) is in CoverageRuleTests.cs, the queries (AC-13 to AC-18) in HousesInRangeTests.cs, the
// editor (AC-19, AC-20) in CodeAssistance/ServicePlacementCodeAssistTests.cs and the City stage (AC-10) in
// Game/ServicePlacementGameTests.cs.
//
// As the spec says: script examples import the modules they use and run on a new CityState() unless said otherwise;
// "Sync" is CityGrid.Sync (here the city's own grid, CityState.Grid); "20 houses" is Housing.BuildingCount 20, which the
// grid places on the first 20 cells of the fill order; "20 houses synced" is that count followed by a Sync before the run.
// Message parts are compared ignoring case (spec 001); the exact messages of A3 are compared exactly.
//
// Earlier tests restated by this spec (lists of members and parameters, descriptions, the wrong-number errors of the A1
// methods): spec 006/007 ModuleDescriptionTests (AC1_ methods with x?, z? and houses_in_range, AC2_ 74 methods); spec
// 009 DescriptionsTests.TableD; spec 017 BuildCostsTests (Health expand); spec 033 AdministrationModuleAndEnumTests.AC1_,
// AC25_ and AdministrationCodeAssistTests.AC24_; spec 035 UtilitiesModuleTests (AC1_, AC4_ build_plant(1), AC24_) and
// UtilitiesCodeAssistTests.AC23_; spec 037 TelecomModuleTests (AC1_, AC29_) and TelecomCodeAssistTests.AC28_; spec 040
// SecurityModuleTests (AC1_, AC29_) and SecurityCodeAssistTests.AC29_; spec 041 EmergencyModuleTests (AC1_, AC27_) and
// EmergencyCodeAssistTests.AC27_; spec 043 EducationModuleTests (AC1_, AC4_ build_school(), AC28_) and
// EducationCodeAssistTests.AC27_; spec 045 TransportModuleTests (AC1_, AC31_) and TransportCodeAssistTests.AC30_; spec 046
// LeisureModuleTests (AC1_, AC31_) and LeisureCodeAssistTests.AC30_; spec 047 EnvironmentModuleTests (AC1_, AC3_
// expand(1, 2)) and EnvironmentCodeAssistTests.AC15_; spec 048 TourismModuleTests (AC1_, AC3_ expand(1, 2)) and
// TourismCodeAssistTests.AC16_; and the Godot checks listed in Game/ServicePlacementGameTests.cs.

/// <summary>Helpers shared by the spec 056 tests.</summary>
internal static class Placing
{
    /// <summary>A run of <paramref name="lines"/> after one import line per module named, in the order given.</summary>
    public static RunOutcome Run(CityState city, string label, string[] modules, params string[] lines)
        => Script.Run(Script.Listing([.. modules.Select(module => $"import {module}"), .. lines]), Tests.City.Options(city), $"056 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after <paramref name="imports"/> import lines.</summary>
    public static int Line(int imports, int n) => imports + n;

    /// <summary>A new CityState() with that budget and that many houses, synced when <paramref name="synced"/> is true.</summary>
    public static CityState City(double budget = 0, int houses = 0, bool synced = true)
    {
        var city = Tests.City.Make(c =>
        {
            c.Economy.Budget = budget;
            c.Housing.BuildingCount = houses;
        });
        if (synced)
        {
            city.Grid.Sync(city);
        }

        return city;
    }

    /// <summary>The cells the buildings of <paramref name="type"/> stand on, sorted, after a Sync of the city's grid.</summary>
    public static GridCell[] CellsAfterSync(CityState city, BuildingType type)
    {
        city.Grid.Sync(city);
        return Sorted(city.Grid.Buildings.Where(building => building.Type == type).Select(building => building.Cell));
    }

    public static GridCell[] Sorted(IEnumerable<GridCell> cells) => cells.OrderBy(cell => cell.Z).ThenBy(cell => cell.X).ToArray();

    public static string Show(IEnumerable<GridCell> cells) => "[" + string.Join(", ", cells.Select(cell => $"({cell.X}, {cell.Z})")) + "]";

    public static string Show(IEnumerable<ServicePlacement> entries)
        => "[" + string.Join(", ", entries.Select(entry => entry.Cell is { } cell ? $"{entry.Type} ({cell.X}, {cell.Z})" : $"{entry.Type} no cell")) + "]";

    /// <summary>What a building is standing on, after a Sync, or null when nothing stands there.</summary>
    public static BuildingType? On(CityState city, GridCell cell)
    {
        city.Grid.Sync(city);
        foreach (var building in city.Grid.Buildings)
        {
            if (building.Cell == cell)
            {
                return building.Type;
            }
        }

        return null;
    }

    /// <summary>
    /// "Nothing changed": the budget, every building count of the A1 modules, the entries of Placements and every building
    /// on the grid after a Sync, as one text.
    /// </summary>
    public static string State(CityState city)
    {
        city.Grid.Sync(city);
        var buildings = city.Grid.Buildings.Select(building => $"{building.Type}({building.Cell.X},{building.Cell.Z})").Order(StringComparer.Ordinal);
        return string.Join(" ", new[]
        {
            $"budget {city.Economy.Budget.ToString("R", CultureInfo.InvariantCulture)}",
            $"hospitals {city.Health.BuildingCount}",
            $"plants {city.Utilities.PlantCount}",
            $"stations {city.Security.BuildingCount}",
            $"prisons {city.Security.PrisonCount}",
            $"fire {city.Emergency.BuildingCount}",
            $"schools {city.Education.BasicSchools}/{city.Education.MiddleSchools}/{city.Education.AdvancedSchools}",
            $"cleaning {city.Environment.BuildingCount}",
            $"attractions {city.Tourism.BuildingCount}",
            $"hotels {city.Tourism.HotelCount}",
            $"towers {city.Telecom.TowerCount}",
            $"placements {Show(city.Placements)}",
            $"grid {string.Join(",", buildings)}",
        });
    }

    /// <summary>The 21st cell of the fill order: the first free cell with 20 houses (spec 053's list).</summary>
    public static readonly GridCell AfterTwentyHouses = new(1, 2);
}

/// <summary>Spec 056 A1 to A5: service and utility buildings on a chosen cell.</summary>
public class ChosenCellTests
{
    // ---- AC-1 ----

    [Fact]
    public void AC1_with_budget_5000_Health_expand_3_4_returns_true_one_hospital_budget_2000_and_it_stands_on_3_4()
    {
        var city = Placing.City(budget: 5000);

        Placing.Run(city, "AC-1", ["Health", "Economy"], "print(Health.expand(3, 4))", "print(Health.building_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 2000");

        Assert.Equal(1, city.Health.BuildingCount);
        Assert.Equal(2000, city.Economy.Budget);
        Assert.Equal([new GridCell(3, 4)], Placing.CellsAfterSync(city, Health));
    }

    // ---- AC-2 ----

    /// <summary>AC-2: each of the eight other A1 methods, one after the other, each on its own cell; 30000 − 19000 = 11000.</summary>
    [Fact]
    public void AC2_the_eight_other_build_methods_each_return_true_and_their_buildings_stand_on_the_cells_given()
    {
        var city = Placing.City(budget: 30000);

        Placing.Run(city, "AC-2", ["Utilities", "Security", "Emergency", "Education", "Environment", "Tourism"],
                "print(Utilities.build_plant(5, 5))",
                "print(Security.expand(6, 6))",
                "print(Security.build_prison(7, 7))",
                "print(Emergency.expand(8, 8))",
                "print(Education.build_school(EducationLevel.BASIC, 9, 9))",
                "print(Environment.expand(10, 10))",
                "print(Tourism.expand(11, 11))",
                "print(Tourism.build_hotel(12, 12))")
            .ShouldSucceedPrinting("true", "true", "true", "true", "true", "true", "true", "true");

        Assert.Equal(11000, city.Economy.Budget);
        var expected = new (BuildingType Type, GridCell Cell)[]
        {
            (UtilityPlant, new(5, 5)), (PoliceStation, new(6, 6)), (Prison, new(7, 7)), (FireStation, new(8, 8)),
            (School, new(9, 9)), (CleaningStation, new(10, 10)), (Attraction, new(11, 11)), (Hotel, new(12, 12)),
        };
        foreach (var (type, cell) in expected)
        {
            var cells = Placing.CellsAfterSync(city, type);
            Assert.True(cells.SequenceEqual([cell]), $"After Sync the {type} buildings stand on {Placing.Show(cells)}, expected [({cell.X}, {cell.Z})].");
        }
    }

    /// <summary>A1, AC-2: the counts each method raises, one each.</summary>
    [Fact]
    public void AC2_each_build_with_a_cell_raises_its_count_by_one()
    {
        var city = Placing.City(budget: 30000);

        Placing.Run(city, "AC-2 counts", ["Utilities", "Security", "Emergency", "Education", "Environment", "Tourism"],
                "Utilities.build_plant(5, 5)", "Security.expand(6, 6)", "Security.build_prison(7, 7)", "Emergency.expand(8, 8)",
                "Education.build_school(EducationLevel.BASIC, 9, 9)", "Environment.expand(10, 10)", "Tourism.expand(11, 11)",
                "Tourism.build_hotel(12, 12)")
            .ShouldSucceed();

        Assert.Equal(
            "plants 1 stations 1 prisons 1 fire 1 basic 1 cleaning 1 attractions 1 hotels 1",
            $"plants {city.Utilities.PlantCount} stations {city.Security.BuildingCount} prisons {city.Security.PrisonCount} " +
            $"fire {city.Emergency.BuildingCount} basic {city.Education.BasicSchools} cleaning {city.Environment.BuildingCount} " +
            $"attractions {city.Tourism.BuildingCount} hotels {city.Tourism.HotelCount}");
    }

    /// <summary>A1: build_school takes the cell after the level, for every taught level.</summary>
    [Theory]
    [InlineData("MIDDLE", HighSchool)]
    [InlineData("ADVANCED", University)]
    public void A1_build_school_of_every_level_stands_on_the_cell_given(string level, BuildingType type)
    {
        var city = Placing.City(budget: 10000);

        Placing.Run(city, $"A1 build_school {level}", ["Education"], $"print(Education.build_school(EducationLevel.{level}, -4, 7))")
            .ShouldSucceedPrinting("true");

        Assert.Equal([new GridCell(-4, 7)], Placing.CellsAfterSync(city, type));
    }

    // ---- AC-3 / A2 ----

    [Fact]
    public void AC3_without_a_cell_20_houses_and_budget_5000_Health_expand_puts_the_hospital_on_1_2_as_today()
    {
        var city = Placing.City(budget: 5000, houses: 20);

        Placing.Run(city, "AC-3", ["Health"], "print(Health.expand())").ShouldSucceedPrinting("true");

        Assert.Equal([Placing.AfterTwentyHouses], Placing.CellsAfterSync(city, Health));
        Assert.Equal(2000, city.Economy.Budget);
    }

    /// <summary>A2: every A1 method without a cell still takes the first free cell in fill order, as today.</summary>
    [Theory]
    [InlineData("Emergency", "Emergency.expand()", FireStation)]
    [InlineData("Security", "Security.expand()", PoliceStation)]
    [InlineData("Environment", "Environment.expand()", CleaningStation)]
    [InlineData("Tourism", "Tourism.expand()", Attraction)]
    [InlineData("Tourism", "Tourism.build_hotel()", Hotel)]
    [InlineData("Education", "Education.build_school(EducationLevel.BASIC)", School)]
    public void A2_without_a_cell_each_building_takes_the_first_free_cell_after_20_houses(string module, string call, BuildingType type)
    {
        var city = Placing.City(budget: 10000, houses: 20);

        Placing.Run(city, $"A2 {call}", [module], $"print({call})").ShouldSucceedPrinting("true");

        Assert.Equal([Placing.AfterTwentyHouses], Placing.CellsAfterSync(city, type));
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_a_cell_holding_a_house_gives_false_and_the_budget_stays_10000()
    {
        var city = Placing.City(budget: 10000, houses: 20);
        var before = Placing.State(city);

        Placing.Run(city, "AC-4 house", ["Health"], "print(Health.expand(0, 0))").ShouldSucceedPrinting("false");

        Assert.Equal(10000, city.Economy.Budget);
        Assert.Equal(before, Placing.State(city));
    }

    [Fact]
    public void AC4_a_cell_holding_a_tower_gives_false()
    {
        var city = Placing.City(budget: 10000, houses: 20);

        Placing.Run(city, "AC-4 tower", ["Health", "Telecom", "Economy"],
                "print(Telecom.build_tower(5, 5))", "print(Health.expand(5, 5))", "print(Health.building_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "false", "0 9200");

        Assert.Equal(TelecomTower, Placing.On(city, new GridCell(5, 5)));
    }

    [Fact]
    public void AC4_a_cell_holding_a_hospital_built_on_it_gives_false_to_Emergency_expand()
    {
        var city = Placing.City(budget: 10000, houses: 20);

        Placing.Run(city, "AC-4 hospital", ["Health", "Emergency", "Economy"],
                "print(Health.expand(6, 6))", "print(Emergency.expand(6, 6))", "print(Emergency.building_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "false", "0 7000");

        Assert.Equal(Health, Placing.On(city, new GridCell(6, 6)));
    }

    /// <summary>A3: "the cell already holds anything placed on the grid (... a leisure place)".</summary>
    [Fact]
    public void A3_a_cell_holding_a_leisure_place_gives_false_and_changes_nothing()
    {
        var city = Placing.City(budget: 10000, houses: 20);
        Placing.Run(city, "A3 park", ["Leisure"], "print(Leisure.build(LeisureType.PARK, 7, -7))").ShouldSucceedPrinting("true");
        var before = Placing.State(city);

        Placing.Run(city, "A3 park then a school", ["Education"], "print(Education.build_school(EducationLevel.BASIC, 7, -7))")
            .ShouldSucceedPrinting("false");

        Assert.Equal(before, Placing.State(city));
    }

    /// <summary>A3: a cell holding a building of any kind, here a shop and a service building placed in fill order.</summary>
    [Fact]
    public void A3_a_cell_holding_a_shop_or_a_fill_order_hotel_gives_false()
    {
        var city = Placing.City(budget: 20000);
        city.Commercial.BuildingCount = 1;
        city.Tourism.HotelCount = 1;
        city.Grid.Sync(city); // the shop on (0, 0), the hotel on (0, -1)
        var before = Placing.State(city);

        Placing.Run(city, "A3 shop and hotel", ["Security", "Environment"], "print(Security.expand(0, 0), Environment.expand(0, -1))")
            .ShouldSucceedPrinting("false false");

        Assert.Equal(before, Placing.State(city));
    }

    // ---- AC-5 / A4 ----

    [Fact]
    public void AC5_a_chosen_cell_is_reserved_before_the_fill_order_the_21st_house_goes_on_minus2_minus2()
    {
        var city = Placing.City(budget: 5000, houses: 20);

        Placing.Run(city, "AC-5", ["Health"], "print(Health.expand(1, 2))").ShouldSucceedPrinting("true");
        city.Housing.BuildingCount = 21;
        city.Grid.Sync(city);

        Assert.Equal(Housing, Placing.On(city, new GridCell(-2, -2)));
        Assert.Equal([new GridCell(1, 2)], Placing.CellsAfterSync(city, Health));
        Assert.Equal(21, city.Grid.PlacedCount(Housing));
    }

    /// <summary>A4: on a new grid that has never seen the city, the chosen cell is still taken first (D-105, deterministic).</summary>
    [Fact]
    public void A4_a_new_grid_synced_with_the_city_places_the_chosen_cell_before_every_house()
    {
        var city = Placing.City(budget: 5000, houses: 20);
        Placing.Run(city, "A4", ["Health"], "print(Health.expand(0, -1))").ShouldSucceedPrinting("false");
        Placing.Run(city, "A4 free cell", ["Health"], "print(Health.expand(1, 2))").ShouldSucceedPrinting("true");
        city.Housing.BuildingCount = 40;

        var grid = new CityGrid();
        grid.Sync(city);

        Assert.Equal(Health, grid.Buildings.Single(building => building.Cell == new GridCell(1, 2)).Type);
        Assert.Equal(40, grid.PlacedCount(Housing));
        Assert.Equal(CityGrid.FillOrder(41).Where(cell => cell != new GridCell(1, 2)).Take(40).ToArray(),
            grid.Buildings.Where(building => building.Type == Housing).Select(building => building.Cell).ToArray());
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_districts_are_ignored_a_fire_station_stands_on_0_0_inside_a_Housing_only_district()
    {
        var city = Placing.City(budget: 5000);
        Assert.True(city.Administration.CreateDistrict("Homes", -1, -1, 1, 1, [ZoneType.Housing]), "Setup: CreateDistrict(\"Homes\") returned false.");

        Placing.Run(city, "AC-6", ["Emergency"], "print(Emergency.expand(0, 0))").ShouldSucceedPrinting("true");

        Assert.Equal([new GridCell(0, 0)], Placing.CellsAfterSync(city, FireStation));
    }

    // ---- AC-7 / AC-22 / A3: errors ----

    public static TheoryData<string> BadCells() => new()
    {
        "21, 0",
        "0, -21",
        "2.5, 0",
        "\"3\", 0",
    };

    [Theory]
    [MemberData(nameof(BadCells))]
    public void AC7_Health_expand_with_a_bad_cell_is_a_runtime_error_from_minus_20_to_20_and_changes_nothing(string cell)
    {
        var city = Placing.City(budget: 10000, houses: 20);
        var before = Placing.State(city);

        Placing.Run(city, $"AC-7 expand({cell})", ["Health"], $"Health.expand({cell})")
            .ShouldFail(ScriptErrorKind.Runtime, line: Placing.Line(1, 1), messageContains: ["from -20 to 20"], prints: []);

        Assert.Equal(before, Placing.State(city));
    }

    /// <summary>A3 applies to every A1 method: a cell outside -20 to 20 is the same error, and nothing changes.</summary>
    [Theory]
    [InlineData("Utilities", "Utilities.build_plant(0, 21)")]
    [InlineData("Security", "Security.expand(-21, 0)")]
    [InlineData("Security", "Security.build_prison(0, 1.5)")]
    [InlineData("Emergency", "Emergency.expand(21, 21)")]
    [InlineData("Education", "Education.build_school(EducationLevel.MIDDLE, 30, 0)")]
    [InlineData("Environment", "Environment.expand(true, 0)")]
    [InlineData("Tourism", "Tourism.expand(0, null)")]
    [InlineData("Tourism", "Tourism.build_hotel(-20.5, 0)")]
    public void A3_every_build_method_with_a_bad_cell_is_a_runtime_error_from_minus_20_to_20_and_changes_nothing(string module, string call)
    {
        var city = Placing.City(budget: 30000, houses: 20);
        city.Security.BuildingCount = 1;
        var before = Placing.State(city);

        Placing.Run(city, $"A3 {call}", [module], call)
            .ShouldFail(ScriptErrorKind.Runtime, line: Placing.Line(1, 1), messageContains: ["from -20 to 20"], prints: []);

        Assert.Equal(before, Placing.State(city));
    }

    [Fact]
    public void AC7_Health_expand_with_one_value_gives_exactly_the_wrong_number_message()
    {
        var city = Placing.City(budget: 10000);
        var before = Placing.State(city);

        var outcome = Placing.Run(city, "AC-7 expand(3)", ["Health"], "Health.expand(3)")
            .ShouldFail(ScriptErrorKind.Runtime, line: Placing.Line(1, 1), prints: []);

        Assert.Equal("'expand' takes 0 or 2 values (x?, z?), but it was given 1.", outcome.Result!.Error!.Message);
        Assert.Equal(before, Placing.State(city));
    }

    [Fact]
    public void AC7_build_school_with_a_level_and_one_value_gives_exactly_the_wrong_number_message()
    {
        var city = Placing.City(budget: 10000);
        var before = Placing.State(city);

        var outcome = Placing.Run(city, "AC-7 build_school(BASIC, 3)", ["Education"], "Education.build_school(EducationLevel.BASIC, 3)")
            .ShouldFail(ScriptErrorKind.Runtime, line: Placing.Line(1, 1), prints: []);

        Assert.Equal("'build_school' takes 1 or 3 values (level, x?, z?), but it was given 2.", outcome.Result!.Error!.Message);
        Assert.Equal(before, Placing.State(city));
    }

    /// <summary>A3: "Giving x without z, or too many values": the message names the method, "0 or 2" and (x?, z?).</summary>
    [Theory]
    [InlineData("Health", "Health.expand(1, 2, 3)", "expand", 3)]
    [InlineData("Utilities", "Utilities.build_plant(4)", "build_plant", 1)]
    [InlineData("Security", "Security.expand(1, 2, 3)", "expand", 3)]
    [InlineData("Security", "Security.build_prison(5)", "build_prison", 1)]
    [InlineData("Emergency", "Emergency.expand(5)", "expand", 1)]
    [InlineData("Environment", "Environment.expand(1, 2, 3, 4)", "expand", 4)]
    [InlineData("Tourism", "Tourism.expand(5)", "expand", 1)]
    [InlineData("Tourism", "Tourism.build_hotel(1, 2, 3)", "build_hotel", 3)]
    public void A3_every_build_method_with_a_wrong_number_of_values_names_0_or_2_and_the_optional_cell(string module, string call, string method, int given)
    {
        var city = Placing.City(budget: 30000, houses: 20);
        city.Security.BuildingCount = 1;
        var before = Placing.State(city);

        var outcome = Placing.Run(city, $"A3 {call}", [module], call).ShouldFail(ScriptErrorKind.Runtime, line: Placing.Line(1, 1), prints: []);

        Assert.Equal($"'{method}' takes 0 or 2 values (x?, z?), but it was given {given}.", outcome.Result!.Error!.Message);
        Assert.Equal(before, Placing.State(city));
    }

    [Fact]
    public void AC7_with_budget_2999_Health_expand_3_4_returns_false_and_changes_nothing()
    {
        var city = Placing.City(budget: 2999);
        var before = Placing.State(city);

        Placing.Run(city, "AC-7 2999", ["Health"], "print(Health.expand(3, 4))").ShouldSucceedPrinting("false");

        Assert.Equal(before, Placing.State(city));
        Assert.Empty(Placing.CellsAfterSync(city, Health));
    }

    [Theory]
    [InlineData("Health.expand(21, 0)", "from -20 to 20")]
    [InlineData("Health.expand(3)", "takes 0 or 2 values")]
    public void AC22_with_budget_0_a_bad_cell_or_a_wrong_number_is_still_a_runtime_error_not_false(string call, string part)
    {
        var city = Placing.City(budget: 0);

        Placing.Run(city, $"AC-22 {call}", ["Health"], $"print({call})")
            .ShouldFail(ScriptErrorKind.Runtime, line: Placing.Line(1, 1), messageContains: [part], prints: []);

        Assert.Equal(0, city.Health.BuildingCount);
    }

    // ---- AC-8 / A5: removal ----

    [Fact]
    public void AC8_contract_removes_the_fill_order_hospital_built_last_then_the_one_on_the_chosen_cell_which_becomes_free()
    {
        var city = Placing.City(budget: 10000);
        Placing.Run(city, "AC-8 build", ["Health"], "print(Health.expand(3, 4), Health.expand())").ShouldSucceedPrinting("true true");
        Assert.Equal(Placing.Sorted([new GridCell(0, 0), new GridCell(3, 4)]), Placing.CellsAfterSync(city, Health));

        Placing.Run(city, "AC-8 first contract", ["Health"], "print(Health.contract())").ShouldSucceedPrinting("true");
        Assert.Equal([new GridCell(3, 4)], Placing.CellsAfterSync(city, Health));

        Placing.Run(city, "AC-8 second contract", ["Health"], "print(Health.contract())").ShouldSucceedPrinting("true");
        Assert.Empty(Placing.CellsAfterSync(city, Health));
        Assert.Null(Placing.On(city, new GridCell(3, 4)));
        Assert.Equal(0, city.Health.BuildingCount);
    }

    /// <summary>A5: every removal method of A1's buildings takes the most recently built one; a chosen cell it held is free.</summary>
    [Theory]
    [InlineData("Utilities", "Utilities.build_plant(-6, 9)", "Utilities.build_plant()", "Utilities.remove_plant()", UtilityPlant)]
    [InlineData("Security", "Security.expand(-6, 9)", "Security.expand()", "Security.contract()", PoliceStation)]
    [InlineData("Emergency", "Emergency.expand(-6, 9)", "Emergency.expand()", "Emergency.contract()", FireStation)]
    [InlineData("Education", "Education.build_school(EducationLevel.ADVANCED, -6, 9)", "Education.build_school(EducationLevel.ADVANCED)", "Education.remove_school(EducationLevel.ADVANCED)", University)]
    [InlineData("Environment", "Environment.expand(-6, 9)", "Environment.expand()", "Environment.contract()", CleaningStation)]
    [InlineData("Tourism", "Tourism.expand(-6, 9)", "Tourism.expand()", "Tourism.contract()", Attraction)]
    [InlineData("Tourism", "Tourism.build_hotel(-6, 9)", "Tourism.build_hotel()", "Tourism.remove_hotel()", Hotel)]
    public void A5_removal_takes_the_most_recently_built_first_then_the_chosen_cell_is_free(
        string module, string buildOnCell, string buildInFillOrder, string remove, BuildingType type)
    {
        var city = Placing.City(budget: 30000);

        Placing.Run(city, $"A5 {buildOnCell}", [module], $"print({buildInFillOrder}, {buildOnCell})").ShouldSucceedPrinting("true true");
        var both = Placing.CellsAfterSync(city, type);
        Assert.True(both.Length == 2 && both.Contains(new GridCell(-6, 9)), $"Setup: the {type} buildings stand on {Placing.Show(both)}.");
        var fillOrderCell = both.Single(cell => cell != new GridCell(-6, 9));

        Placing.Run(city, $"A5 {remove} once", [module], $"print({remove})").ShouldSucceedPrinting("true");
        Assert.Equal([fillOrderCell], Placing.CellsAfterSync(city, type));
        Assert.Null(Placing.On(city, new GridCell(-6, 9)));
    }

    /// <summary>A5, mirrored: the chosen cell built last goes first, the fill-order building stays where it was.</summary>
    [Fact]
    public void A5_when_the_chosen_cell_was_built_last_contract_frees_it_and_the_fill_order_hospital_stays()
    {
        var city = Placing.City(budget: 10000, houses: 20);

        Placing.Run(city, "A5 mirrored", ["Health"], "print(Health.expand(), Health.expand(8, -8), Health.contract())")
            .ShouldSucceedPrinting("true true true");

        Assert.Equal([Placing.AfterTwentyHouses], Placing.CellsAfterSync(city, Health));
        Assert.Null(Placing.On(city, new GridCell(8, -8)));
    }

    /// <summary>A5: a removal takes the last entry of that type from Placements.</summary>
    [Fact]
    public void A5_contract_takes_the_last_entry_of_its_type_from_Placements()
    {
        var city = Placing.City(budget: 20000);

        Placing.Run(city, "A5 Placements", ["Health", "Emergency"],
                "Health.expand(3, 4)", "Emergency.expand(-3, 4)", "Health.expand()", "Health.contract()")
            .ShouldSucceed();

        Assert.Equal(
            Placing.Show([new ServicePlacement(Health, new GridCell(3, 4)), new ServicePlacement(FireStation, new GridCell(-3, 4))]),
            Placing.Show(city.Placements));
    }

    // ---- AC-9 ----

    [Fact]
    public void AC9_hospitals_counted_by_the_host_come_first_and_contract_removes_the_one_the_code_built_on_3_4()
    {
        var city = Placing.City(budget: 5000);
        city.Health.BuildingCount = 2;

        Placing.Run(city, "AC-9 expand", ["Health"], "print(Health.expand(3, 4))").ShouldSucceedPrinting("true");
        Assert.Equal(Placing.Sorted([new GridCell(0, 0), new GridCell(0, -1), new GridCell(3, 4)]), Placing.CellsAfterSync(city, Health));

        Placing.Run(city, "AC-9 contract", ["Health"], "print(Health.contract())").ShouldSucceedPrinting("true");
        Assert.Equal(Placing.Sorted([new GridCell(0, 0), new GridCell(0, -1)]), Placing.CellsAfterSync(city, Health));
    }

    // ---- AC-21: sync first ----

    [Fact]
    public void AC21_houses_counted_but_never_synced_take_their_cells_first_0_0_is_taken_1_2_is_free()
    {
        var city = Placing.City(budget: 5000, houses: 20, synced: false);

        Placing.Run(city, "AC-21", ["Health", "Economy"], "print(Health.expand(0, 0), Economy.budget)", "print(Health.expand(1, 2))")
            .ShouldSucceedPrinting("false 5000", "true");

        Assert.Equal([new GridCell(1, 2)], Placing.CellsAfterSync(city, Health));
        Assert.Equal(Housing, Placing.On(city, new GridCell(0, 0)));
    }

    // ---- AC-23 / A5: Placements and the host ----

    [Fact]
    public void AC23_host_sets_2_Placements_keeps_both_entries_and_only_the_hospitals_on_3_4_and_5_5_stand()
    {
        var city = Placing.City(budget: 10000);
        city.Health.BuildingCount = 1;
        Placing.Run(city, "AC-23", ["Health"], "print(Health.expand(3, 4), Health.expand(5, 5))").ShouldSucceedPrinting("true true");

        city.Health.BuildingCount = 2;
        city.Grid.Sync(city);

        Assert.Equal(
            Placing.Show([new ServicePlacement(Health, new GridCell(3, 4)), new ServicePlacement(Health, new GridCell(5, 5))]),
            Placing.Show(city.Placements));
        Assert.Equal(Placing.Sorted([new GridCell(3, 4), new GridCell(5, 5)]), Placing.CellsAfterSync(city, Health));
    }

    [Fact]
    public void AC23_host_sets_1_Placements_keeps_only_3_4_and_5_5_is_free()
    {
        var city = Placing.City(budget: 10000);
        city.Health.BuildingCount = 1;
        Placing.Run(city, "AC-23", ["Health"], "print(Health.expand(3, 4), Health.expand(5, 5))").ShouldSucceedPrinting("true true");
        city.Health.BuildingCount = 2;
        city.Grid.Sync(city);

        city.Health.BuildingCount = 1;
        city.Grid.Sync(city);

        Assert.Equal(Placing.Show([new ServicePlacement(Health, new GridCell(3, 4))]), Placing.Show(city.Placements));
        Assert.Equal([new GridCell(3, 4)], Placing.CellsAfterSync(city, Health));
        Assert.Null(Placing.On(city, new GridCell(5, 5)));
    }

    [Fact]
    public void AC23_a_build_without_a_cell_adds_an_entry_whose_Cell_is_null()
    {
        var city = Placing.City(budget: 10000);

        Placing.Run(city, "AC-23 no cell", ["Health"], "print(Health.expand())").ShouldSucceedPrinting("true");

        var entry = Assert.Single(city.Placements);
        Assert.Equal(Health, entry.Type);
        Assert.Null(entry.Cell);
    }

    /// <summary>A5: "Every build by the code adds one entry ..., with its cell", in build order, whatever the module.</summary>
    [Fact]
    public void A5_every_build_by_the_code_adds_one_entry_in_build_order_with_its_type_and_cell()
    {
        var city = Placing.City(budget: 30000);

        Placing.Run(city, "A5 entries", ["Utilities", "Security", "Emergency", "Education", "Environment", "Tourism"],
                "Utilities.build_plant(5, 5)", "Security.expand(6, 6)", "Security.build_prison(7, 7)", "Emergency.expand()",
                "Education.build_school(EducationLevel.MIDDLE, 9, 9)", "Environment.expand(10, 10)", "Tourism.expand(11, 11)",
                "Tourism.build_hotel()")
            .ShouldSucceed();

        ServicePlacement[] expected =
        [
            new(UtilityPlant, new GridCell(5, 5)), new(PoliceStation, new GridCell(6, 6)), new(Prison, new GridCell(7, 7)),
            new(FireStation, null), new(HighSchool, new GridCell(9, 9)), new(CleaningStation, new GridCell(10, 10)),
            new(Attraction, new GridCell(11, 11)), new(Hotel, null),
        ];
        Assert.Equal(Placing.Show(expected), Placing.Show(city.Placements));
    }

    /// <summary>A5: a build that returns false, or is an error, adds no entry; a new city has none.</summary>
    [Fact]
    public void A5_a_new_city_has_no_entry_and_a_false_or_failed_build_adds_none()
    {
        var city = Placing.City(budget: 1000, houses: 20);
        Assert.Empty(city.Placements);

        Placing.Run(city, "A5 no entry", ["Health"], "print(Health.expand(), Health.expand(3, 4), Health.expand(0, 0))")
            .ShouldSucceedPrinting("false false false");
        Placing.Run(city, "A5 error", ["Health"], "Health.expand(30, 0)").ShouldFail(ScriptErrorKind.Runtime, line: Placing.Line(1, 1));

        Assert.Empty(city.Placements);
    }

    /// <summary>A5: "otherwise the host's change falls on the buildings without an entry".</summary>
    [Fact]
    public void A5_a_host_count_above_the_entries_falls_on_the_buildings_without_an_entry()
    {
        var city = Placing.City(budget: 10000);
        city.Health.BuildingCount = 2;
        Placing.Run(city, "A5 host", ["Health"], "print(Health.expand(3, 4))").ShouldSucceedPrinting("true");

        city.Health.BuildingCount = 2;
        city.Grid.Sync(city);

        Assert.Equal(Placing.Show([new ServicePlacement(Health, new GridCell(3, 4))]), Placing.Show(city.Placements));
        Assert.Equal(Placing.Sorted([new GridCell(0, 0), new GridCell(3, 4)]), Placing.CellsAfterSync(city, Health));
    }

    // ---- Amendment (D-116): plants and prisons keep their own rule on a chosen cell ----

    [Fact]
    public void ACA1_a_plant_next_to_a_house_gives_false_and_the_budget_is_unchanged_2_3_gives_true()
    {
        var city = Placing.City(budget: 10000, houses: 20);

        Placing.Run(city, "AC-A1", ["Utilities", "Economy"],
                "print(Utilities.build_plant(1, 2), Economy.budget)", "print(Utilities.build_plant(2, 3), Economy.budget)")
            .ShouldSucceedPrinting("false 10000", "true 8000");

        Assert.Equal([new GridCell(2, 3)], Placing.CellsAfterSync(city, UtilityPlant));
        Assert.Equal(1, city.Utilities.PlantCount);
    }

    /// <summary>AC-A1, D-116: a plant on a chosen cell keeps the houses placed after it 2 cells away, like any plant.</summary>
    [Fact]
    public void ACA1_houses_placed_after_a_plant_on_a_chosen_cell_keep_away_from_it()
    {
        var city = Placing.City(budget: 10000);

        Placing.Run(city, "AC-A1 plant first", ["Utilities"], "print(Utilities.build_plant(1, 0))").ShouldSucceedPrinting("true");
        city.Housing.BuildingCount = 30;
        city.Grid.Sync(city);

        var tooClose = city.Grid.Buildings
            .Where(building => building.Type == Housing && Math.Max(Math.Abs(building.Cell.X - 1), Math.Abs(building.Cell.Z)) < 2)
            .Select(building => building.Cell)
            .ToArray();
        Assert.True(tooClose.Length == 0, $"Houses stand next to the plant on (1, 0): {Placing.Show(tooClose)}.");
        Assert.Equal(30, city.Grid.PlacedCount(Housing));
    }

    [Fact]
    public void ACA2_a_prison_on_a_chosen_cell_needs_a_police_station_on_one_of_the_8_cells_around_it()
    {
        var city = Placing.City(budget: 20000);

        Placing.Run(city, "AC-A2", ["Security", "Economy"],
                "print(Security.expand(5, 5))",
                "print(Security.build_prison(6, 6), Economy.budget)",
                "print(Security.build_prison(8, 5), Economy.budget)")
            .ShouldSucceedPrinting("true", "true 13500", "false 13500");

        Assert.Equal([new GridCell(6, 6)], Placing.CellsAfterSync(city, Prison));
        Assert.Equal(1, city.Security.PrisonCount);
    }

    [Fact]
    public void ACA2_with_no_police_station_build_prison_6_6_returns_false_and_changes_nothing()
    {
        var city = Placing.City(budget: 20000);
        var before = Placing.State(city);

        Placing.Run(city, "AC-A2 no station", ["Security"], "print(Security.build_prison(6, 6))").ShouldSucceedPrinting("false");

        Assert.Equal(before, Placing.State(city));
    }
}
