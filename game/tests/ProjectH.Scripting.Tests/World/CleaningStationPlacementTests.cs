using ProjectH.Scripting.API;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 047 "On the City stage" (C1) and the Contract's BuildingType.CleaningStation, on the public contract
/// <see cref="CityGrid"/> (and the city's own grid, <see cref="CityState.Grid"/>). A cleaning station takes the first free
/// cell in fill order, inside or outside any district, as hospitals do; in the same sync as other fill-order buildings it
/// comes in module order, after universities; with no free cell it is counted but not drawn and takes a cell at a later
/// sync; contract() removes the most recently placed one. With 20 houses on the first 20 cells of the fill order the next
/// free cell is (1, 2), as AC-12 says.
/// </summary>
public class CleaningStationPlacementTests
{
    private static CityState Counts(int houses = 0, int stations = 0, int universities = 0, int hospitals = 0) => City.Make(city =>
    {
        city.Housing.BuildingCount = houses;
        city.Environment.BuildingCount = stations;
        city.Education.AdvancedSchools = universities;
        city.Health.BuildingCount = hospitals;
    });

    private static GridCell[] CellsOf(CityGrid grid, BuildingType type)
        => grid.Buildings.Where(building => building.Type == type).Select(building => building.Cell).ToArray();

    private static string Show(IEnumerable<GridCell> cells) => "[" + string.Join(", ", cells.Select(cell => $"({cell.X}, {cell.Z})")) + "]";

    private static void ShouldStandOn(CityGrid grid, string what, params GridCell[] cells)
    {
        var actual = CellsOf(grid, CleaningStation);
        Assert.True(actual.SequenceEqual(cells), $"{what}: the cleaning stations stand on {Show(actual)}, expected {Show(cells)}.");
        Assert.Equal(cells.Length, grid.PlacedCount(CleaningStation));
    }

    // ---- Contract ----

    /// <summary>Restated by spec 048 (Contract): Attraction and Hotel come after CleaningStation, so it is no longer the last.</summary>
    [Fact]
    public void Contract_BuildingType_CleaningStation_comes_after_Plaza_and_before_Attraction()
    {
        var names = Enum.GetNames<BuildingType>();

        Assert.Equal(["Plaza", "CleaningStation", "Attraction"], names[^6..^3]); // restated by spec 050 (Contract): IndustryIntermediate and IndustryHighTech come last
    }

    // ---- C1 / AC-12: the cell ----

    [Fact]
    public void C1_AC12_with_the_20_houses_of_the_starting_city_the_station_goes_on_1_2()
    {
        var city = Counts(houses: 20, stations: 1);
        var grid = new CityGrid();

        Assert.True(grid.Sync(city), "Sync of 20 houses and a cleaning station on a new grid reported no change.");

        Assert.Equal(CityGrid.FillOrder(41).Take(20).ToArray(), CellsOf(grid, Housing));
        ShouldStandOn(grid, "20 houses and 1 station", new GridCell(1, 2));
        Assert.Equal(0, grid.UnplacedCount(CleaningStation));
    }

    [Fact]
    public void C1_the_citys_own_grid_places_the_station()
    {
        var city = Counts(houses: 20, stations: 1);

        city.Grid.Sync(city);

        ShouldStandOn(city.Grid, "CityState.Grid, 20 houses", new GridCell(1, 2));
    }

    [Fact]
    public void C1_with_a_Housing_only_district_around_the_centre_the_station_goes_on_0_0()
    {
        var city = Counts(stations: 1);
        Assert.True(city.Administration.CreateDistrict("Homes", -1, -1, 1, 1, [ZoneType.Housing]), "Setup: CreateDistrict(\"Homes\") returned false.");
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, "District Homes (Housing only) on -1..1, 1 station", new GridCell(0, 0));
    }

    /// <summary>C1: "cleaning stations come after universities" in the same sync (Building placement's module order).</summary>
    [Fact]
    public void C1_in_the_same_sync_stations_are_placed_after_universities()
    {
        var city = Counts(stations: 1, universities: 1, hospitals: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        Assert.Equal([Health, University, CleaningStation], grid.Buildings.Select(building => building.Type).ToArray());
        ShouldStandOn(grid, "1 hospital, 1 university and 1 station", new GridCell(-1, 0));
    }

    [Fact]
    public void C1_a_placed_station_keeps_its_cell_when_houses_are_added()
    {
        var city = Counts(stations: 1);
        var grid = new CityGrid();
        grid.Sync(city);
        city.Housing.BuildingCount = 3;

        grid.Sync(city);

        ShouldStandOn(grid, "1 station, then 3 houses", new GridCell(0, 0));
        Assert.Equal([new GridCell(0, -1), new GridCell(-1, 0), new GridCell(1, 0)], CellsOf(grid, Housing));
    }

    /// <summary>C1, D-074: with no free cell a station is counted but not drawn, and takes a cell at a later sync.</summary>
    [Fact]
    public void C1_with_no_free_cell_the_station_waits_unplaced_and_takes_a_cell_once_one_is_free()
    {
        var city = Counts(houses: 41 * 41, stations: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, "1681 houses and 1 station");
        Assert.Equal(1, grid.UnplacedCount(CleaningStation));

        var last = CityGrid.FillOrder(41)[^1];
        city.Housing.BuildingCount = 41 * 41 - 1;
        grid.Sync(city);

        ShouldStandOn(grid, "1680 houses and 1 station", last);
        Assert.Equal(0, grid.UnplacedCount(CleaningStation));
    }

    // ---- C1: contract() ----

    [Fact]
    public void C1_with_one_station_less_the_one_placed_second_is_removed()
    {
        var city = Counts(stations: 2);
        var grid = new CityGrid();
        grid.Sync(city);
        Assert.True(CellsOf(grid, CleaningStation).SequenceEqual([new GridCell(0, 0), new GridCell(0, -1)]),
            $"Setup: 2 stations stand on {Show(CellsOf(grid, CleaningStation))}, expected [(0, 0), (0, -1)].");

        city.Environment.BuildingCount = 1;
        Assert.True(grid.Sync(city), "Sync with Environment.BuildingCount 1 reported no change.");

        ShouldStandOn(grid, "2 stations, then 1", new GridCell(0, 0));
    }

    /// <summary>C1: Environment.contract() in a run removes the most recently placed station, through the city's grid; the houses stay.</summary>
    [Fact]
    public void C1_contract_in_a_run_removes_the_most_recently_placed_station_only()
    {
        var city = Counts(houses: 20, stations: 2);
        city.Grid.Sync(city);
        Assert.True(CellsOf(city.Grid, CleaningStation).SequenceEqual([new GridCell(1, 2), new GridCell(-2, -2)]),
            $"Setup: 2 stations stand on {Show(CellsOf(city.Grid, CleaningStation))}, expected [(1, 2), (-2, -2)].");

        Script.Run(Script.Listing("import Environment", "print(Environment.contract())"), City.Options(city), "047 C1 contract")
            .ShouldSucceedPrinting("true");
        city.Grid.Sync(city);

        ShouldStandOn(city.Grid, "20 houses and 2 stations, after contract()", new GridCell(1, 2));
        Assert.Equal(20, city.Grid.PlacedCount(Housing));
    }

    /// <summary>A negative count (only a host can set one) places no station, like every other count; 1 then places one.</summary>
    [Fact]
    public void C1_a_negative_count_places_no_station_and_1_then_places_one()
    {
        var city = Counts(stations: -3);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, "Environment.BuildingCount -3");
        Assert.Equal(0, grid.UnplacedCount(CleaningStation));

        city.Environment.BuildingCount = 1;
        grid.Sync(city);

        ShouldStandOn(grid, "Environment.BuildingCount -3, then 1", new GridCell(0, 0));
    }
}
