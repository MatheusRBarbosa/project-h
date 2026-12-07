using ProjectH.Scripting.API;
using ProjectH.Scripting.Tests.Telecom;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 037 section A (the grid becomes part of the city: A1, A2, A4, A5 and AC-32), D7 (a tower's block gets streets) and
/// D8 (the radius comes from Scripting), on the public contract <see cref="CityState.Grid"/>, <see cref="CityGrid"/>,
/// <see cref="CityStreets"/> and <see cref="TelecomState"/>. Towers are built by script (<see cref="TelecomScript"/>);
/// "a sync" is <c>city.Grid.Sync(city)</c>, as the view does.
/// </summary>
public class TelecomGridTests
{
    private static GridCell[] CellsOf(CityGrid grid, BuildingType type)
        => grid.Buildings.Where(building => building.Type == type).Select(building => building.Cell).ToArray();

    // ---- A1: the grid is owned by the city ----

    [Fact]
    public void A1_CityState_Grid_is_a_41_by_41_grid_and_the_same_object_at_every_read()
    {
        var city = new CityState();

        Assert.NotNull(city.Grid);
        Assert.Equal(CityGrid.DefaultSize, city.Grid.Size);
        Assert.Same(city.Grid, city.Grid);
    }

    [Fact]
    public void A1_B5_each_city_has_its_own_grid()
    {
        var first = TelecomScript.City(houses: 3);
        var second = new CityState();
        first.Grid.Sync(first);

        Assert.NotSame(first.Grid, second.Grid);
        Assert.Empty(second.Grid.Buildings);
        Assert.Equal(3, first.Grid.PlacedCount(Housing));
    }

    /// <summary>A1: "every rule it has today": the city's grid places the starting 20 houses on the first 20 cells.</summary>
    [Fact]
    public void A1_the_city_grid_places_twenty_houses_on_the_first_twenty_cells_of_the_fill_order()
    {
        var city = TelecomScript.City(houses: 20);
        city.Grid.Sync(city);

        Assert.Equal(TelecomScript.TwentyHouses, CellsOf(city.Grid, Housing));
    }

    // ---- A2: synced at the start of every Telecom method ----

    [Theory]
    [InlineData("print(Telecom.build_tower(9, 9))", "true")]
    [InlineData("print(Telecom.remove_tower(9, 9))", "false")]
    [InlineData("print(Telecom.expand())", "true")]
    [InlineData("print(Telecom.contract())", "false")]
    public void A2_every_Telecom_method_syncs_the_city_grid_first(string line, string printed)
    {
        var city = TelecomScript.City(houses: 3, budget: 1000);
        Assert.Empty(city.Grid.Buildings);

        TelecomScript.Run(city, $"A2 {line}", line).ShouldSucceedPrinting(printed);

        Assert.Equal([new GridCell(0, 0), new GridCell(0, -1), new GridCell(-1, 0)], CellsOf(city.Grid, Housing));
    }

    // ---- A4: towers on their cells, before fill-order buildings ----

    [Fact]
    public void A4_Sync_places_the_towers_on_their_cells()
    {
        var city = TelecomScript.City(budget: 2000);
        TelecomScript.BuildTowers(city, new GridCell(3, 4), new GridCell(-7, 2));
        city.Grid.Sync(city);

        Assert.Equal([new GridCell(3, 4), new GridCell(-7, 2)], CellsOf(city.Grid, TelecomTower));
        Assert.Equal(2, city.Grid.PlacedCount(TelecomTower));
        Assert.Equal(0, city.Grid.UnplacedCount(TelecomTower));
    }

    [Fact]
    public void A4_no_fill_order_building_ever_takes_a_towers_cell()
    {
        var city = TelecomScript.City(budget: 1000);
        TelecomScript.BuildTowers(city, new GridCell(0, 0));
        city.Housing.BuildingCount = 1;
        city.Commercial.BuildingCount = 1;
        city.Grid.Sync(city);

        Assert.Equal([new GridCell(0, 0)], CellsOf(city.Grid, TelecomTower));
        Assert.Equal([new GridCell(0, -1)], CellsOf(city.Grid, Housing));
        Assert.Equal([new GridCell(-1, 0)], CellsOf(city.Grid, Commercial));
    }

    /// <summary>A4 "a removed tower frees its cell for the next new building".</summary>
    [Fact]
    public void A4_a_removed_tower_frees_its_cell_for_the_next_new_building()
    {
        var city = TelecomScript.City(budget: 1000);
        TelecomScript.BuildTowers(city, new GridCell(0, 0));
        TelecomScript.Run(city, "A4 remove", "print(Telecom.remove_tower(0, 0))").ShouldSucceedPrinting("true");
        city.Housing.BuildingCount = 1;
        city.Grid.Sync(city);

        Assert.Empty(CellsOf(city.Grid, TelecomTower));
        Assert.Equal([new GridCell(0, 0)], CellsOf(city.Grid, Housing));
    }

    /// <summary>A1 "placed buildings never move": building a tower moves no house already placed.</summary>
    [Fact]
    public void A4_A1_a_tower_built_among_placed_houses_moves_none()
    {
        var city = TelecomScript.City(houses: 20, budget: 1000);
        city.Grid.Sync(city);

        TelecomScript.BuildTowers(city, new GridCell(1, 2));
        city.Grid.Sync(city);

        Assert.Equal(TelecomScript.TwentyHouses, CellsOf(city.Grid, Housing));
        Assert.Equal([new GridCell(1, 2)], CellsOf(city.Grid, TelecomTower));
    }

    /// <summary>A4: towers ignore districts; a house zoned to a district never takes a tower's cell there either.</summary>
    [Fact]
    public void A4_a_tower_inside_a_housing_district_keeps_its_cell()
    {
        var city = TelecomScript.City(budget: 1000);
        Assert.True(city.Administration.CreateDistrict("Homes", 5, 5, 6, 5, ZoneType.Housing));
        TelecomScript.BuildTowers(city, new GridCell(5, 5));
        city.Housing.BuildingCount = 2;
        city.Grid.Sync(city);

        Assert.Equal([new GridCell(5, 5)], CellsOf(city.Grid, TelecomTower));
        Assert.Contains(new GridCell(6, 5), CellsOf(city.Grid, Housing));
        Assert.DoesNotContain(new GridCell(5, 5), CellsOf(city.Grid, Housing));
    }

    // ---- A5 and AC-32: build_plant asks the city's grid ----

    [Fact]
    public void AC32_build_plant_asks_the_city_grid_and_a_tower_sends_the_plant_to_the_next_cell_that_fits()
    {
        var city = TelecomScript.City(houses: 20, budget: 10000);
        Script.Run(
                Script.Listing("import Telecom", "import Utilities", "print(Telecom.build_tower(2, 3))", "print(Utilities.build_plant())"),
                City.Options(city),
                "037 AC-32")
            .ShouldSucceedPrinting("true", "true");

        city.Grid.Sync(city);

        Assert.Equal([new GridCell(2, 3)], CellsOf(city.Grid, TelecomTower));
        Assert.Equal([new GridCell(0, -4)], CellsOf(city.Grid, UtilityPlant));
        Assert.Equal(10000 - 800 - 2000, city.Economy.Budget);
    }

    /// <summary>Contract: CityGrid.HasCellForPlant() says whether a plant finds a free cell with no house on the 8 cells around it.</summary>
    [Fact]
    public void A5_HasCellForPlant_is_true_with_the_starting_houses_and_false_on_a_full_grid()
    {
        var starting = TelecomScript.City(houses: 20);
        starting.Grid.Sync(starting);
        var full = TelecomScript.City(houses: 41 * 41);
        full.Grid.Sync(full);

        Assert.True(starting.Grid.HasCellForPlant());
        Assert.False(full.Grid.HasCellForPlant());
    }

    /// <summary>A5: without a cell build_plant() still returns false without spending (here every cell holds a house).</summary>
    [Fact]
    public void A5_build_plant_on_a_full_city_grid_returns_false_without_spending()
    {
        var city = TelecomScript.City(houses: 41 * 41, budget: 5000);
        city.Grid.Sync(city);

        Script.Run(Script.Listing("import Utilities", "print(Utilities.build_plant())"), City.Options(city), "037 A5 full")
            .ShouldSucceedPrinting("false");

        Assert.Equal(5000, city.Economy.Budget);
        Assert.Equal(0, city.Utilities.PlantCount);
    }

    // ---- D7: a tower's block gets streets ----

    [Fact]
    public void D7_a_towers_block_is_built_and_framed_by_its_8_segments_and_4_crossings()
    {
        var city = TelecomScript.City(houses: 20, budget: 1000);
        city.Grid.Sync(city);
        var houses = CellsOf(city.Grid, Housing);
        var segmentsBefore = CityStreets.Segments(houses).ToHashSet();
        var crossingsBefore = CityStreets.Crossings(houses).ToHashSet();

        TelecomScript.BuildTowers(city, new GridCell(6, 0));
        city.Grid.Sync(city);

        var added = CityStreets.Segments(city.Grid).Where(segment => !segmentsBefore.Contains(segment)).ToHashSet();
        StreetSegment[] expected =
        [
            new(new GridCorner(6, 0), new GridCorner(6, 1)), new(new GridCorner(6, 1), new GridCorner(6, 2)),
            new(new GridCorner(8, 0), new GridCorner(8, 1)), new(new GridCorner(8, 1), new GridCorner(8, 2)),
            new(new GridCorner(6, 0), new GridCorner(7, 0)), new(new GridCorner(7, 0), new GridCorner(8, 0)),
            new(new GridCorner(6, 2), new GridCorner(7, 2)), new(new GridCorner(7, 2), new GridCorner(8, 2)),
        ];
        Assert.Equal(expected.ToHashSet(), added);
        Assert.Equal(segmentsBefore.Count + 8, CityStreets.Segments(city.Grid).Count);

        var addedCrossings = CityStreets.Crossings(city.Grid).Where(corner => !crossingsBefore.Contains(corner)).ToHashSet();
        Assert.Equal(new HashSet<GridCorner> { new(6, 0), new(8, 0), new(6, 2), new(8, 2) }, addedCrossings);
    }

    // ---- D8: the radius comes from Scripting ----

    [Fact]
    public void D8_RadiusMetres_is_TelecomRadius_times_the_cell_size_100()
    {
        Assert.Equal(100, new CityState().Telecom.RadiusMetres);
        Assert.Equal(TelecomScript.Radius * CityLayout.CellSize, new CityState().Telecom.RadiusMetres);
    }

    /// <summary>
    /// D8: "the houses that get a marker are the Housing buildings in CityState.Grid.Buildings whose cell has Covers false,
    /// while Towers is not empty": with a tower on (6, 0) and the 20 houses, that is 16 houses (AC-24).
    /// </summary>
    [Fact]
    public void D8_the_houses_without_signal_read_from_the_grid_and_Covers_are_the_16_of_AC24()
    {
        var city = TelecomScript.City(houses: 20, budget: 1000);
        TelecomScript.BuildTowers(city, new GridCell(6, 0));
        city.Grid.Sync(city);

        var withoutSignal = city.Grid.Buildings
            .Where(building => building.Type == Housing && !city.Telecom.Covers(building.Cell.X, building.Cell.Z))
            .Select(building => building.Cell)
            .ToHashSet();

        GridCell[] covered = [new(1, 0), new(2, -1), new(2, 0), new(2, 1)];
        Assert.Equal(TelecomScript.TwentyHouses.Except(covered).ToHashSet(), withoutSignal);
    }
}
