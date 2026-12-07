using ProjectH.Scripting.API;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 041 "On the grid" (G1): AC-21 and AC-22 on the public contract <see cref="CityGrid"/> (and the city's own grid,
/// <see cref="CityState.Grid"/>). A fire station is a new building type after the prison; it takes the first free cell in
/// fill order, inside or outside any district, as police stations do; contract() removes the most recently placed one.
/// With 20 houses on the first 20 cells of the fill order the 21st cell is (1, 2); with a police station there and its
/// prison on (2, 2) (D-116), the next free cell is (-2, -2).
/// </summary>
public class FireStationPlacementTests
{
    private static CityState Counts(int houses = 0, int fireStations = 0, int policeStations = 0, int prisons = 0) => City.Make(city =>
    {
        city.Housing.BuildingCount = houses;
        city.Emergency.BuildingCount = fireStations;
        city.Security.BuildingCount = policeStations;
        city.Security.PrisonCount = prisons;
    });

    private static GridCell[] CellsOf(CityGrid grid, BuildingType type)
        => grid.Buildings.Where(building => building.Type == type).Select(building => building.Cell).ToArray();

    private static string Show(IEnumerable<GridCell> cells) => "[" + string.Join(", ", cells.Select(cell => $"({cell.X}, {cell.Z})")) + "]";

    private static void ShouldStandOn(CityGrid grid, BuildingType type, string what, params GridCell[] cells)
    {
        var actual = CellsOf(grid, type);
        Assert.True(actual.SequenceEqual(cells), $"{what}: the {type} buildings stand on {Show(actual)}, expected {Show(cells)}.");
        Assert.Equal(cells.Length, grid.PlacedCount(type));
    }

    // ---- AC-21 ----

    [Fact]
    public void AC21_with_20_houses_the_fire_station_goes_on_1_2()
    {
        var city = Counts(houses: 20, fireStations: 1);
        var grid = new CityGrid();

        Assert.True(grid.Sync(city), "Sync of 20 houses and 1 fire station on a new grid reported no change.");

        ShouldStandOn(grid, Housing, "20 houses, 1 fire station", CityGrid.FillOrder(41).Take(20).ToArray());
        ShouldStandOn(grid, FireStation, "20 houses, 1 fire station", new GridCell(1, 2));
        Assert.Equal(0, grid.UnplacedCount(FireStation));
    }

    [Fact]
    public void AC21_with_a_police_station_and_a_prison_the_fire_station_goes_on_minus2_minus2()
    {
        var city = Counts(houses: 20, fireStations: 1, policeStations: 1, prisons: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, PoliceStation, "20 houses, 1 police station, 1 prison, 1 fire station", new GridCell(1, 2));
        ShouldStandOn(grid, Prison, "20 houses, 1 police station, 1 prison, 1 fire station", new GridCell(2, 2));
        ShouldStandOn(grid, FireStation, "20 houses, 1 police station, 1 prison, 1 fire station", new GridCell(-2, -2));
    }

    [Fact]
    public void AC21_with_a_Housing_only_district_around_the_centre_the_fire_station_goes_on_0_0()
    {
        var city = Counts(fireStations: 1);
        Assert.True(city.Administration.CreateDistrict("Homes", -1, -1, 1, 1, [ZoneType.Housing]), "Setup: CreateDistrict(\"Homes\") returned false.");
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, FireStation, "District Homes (Housing only) on -1..1, 1 fire station", new GridCell(0, 0));
    }

    /// <summary>G1: "after the prison": in a sync, fire stations are placed after police stations and prisons (the type order).</summary>
    [Fact]
    public void AC21_G1_the_fire_station_is_placed_after_the_police_station_and_the_prison()
    {
        var city = Counts(fireStations: 1, policeStations: 1, prisons: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, PoliceStation, "1 police station, 1 prison, 1 fire station", new GridCell(0, 0));
        ShouldStandOn(grid, Prison, "1 police station, 1 prison, 1 fire station", new GridCell(0, -1));
        ShouldStandOn(grid, FireStation, "1 police station, 1 prison, 1 fire station", new GridCell(-1, 0));
        Assert.Equal([PoliceStation, Prison, FireStation], grid.Buildings.Select(building => building.Type).ToArray());
    }

    /// <summary>The city's own grid (spec 037 A1) places fire stations too.</summary>
    [Fact]
    public void AC21_the_citys_own_grid_places_the_fire_station()
    {
        var city = Counts(houses: 20, fireStations: 1);

        city.Grid.Sync(city);

        ShouldStandOn(city.Grid, FireStation, "CityState.Grid, 20 houses", new GridCell(1, 2));
    }

    /// <summary>G1: a fire station placed first keeps its cell when houses come later (houses take the next free cells).</summary>
    [Fact]
    public void AC21_G1_a_placed_fire_station_keeps_its_cell_when_houses_are_added()
    {
        var city = Counts(fireStations: 1);
        var grid = new CityGrid();
        grid.Sync(city);
        city.Housing.BuildingCount = 3;

        grid.Sync(city);

        ShouldStandOn(grid, FireStation, "1 fire station, then 3 houses", new GridCell(0, 0));
        ShouldStandOn(grid, Housing, "1 fire station, then 3 houses", new GridCell(0, -1), new GridCell(-1, 0), new GridCell(1, 0));
    }

    // ---- AC-22 ----

    [Fact]
    public void AC22_with_one_fire_station_less_the_one_placed_second_is_removed()
    {
        var city = Counts(fireStations: 2);
        var grid = new CityGrid();
        grid.Sync(city);
        var placed = CellsOf(grid, FireStation);
        Assert.True(placed.SequenceEqual([new GridCell(0, 0), new GridCell(0, -1)]), $"Setup: 2 fire stations stand on {Show(placed)}, expected [(0, 0), (0, -1)].");

        city.Emergency.BuildingCount = 1;
        Assert.True(grid.Sync(city), "Sync with Emergency.BuildingCount 1 reported no change.");

        ShouldStandOn(grid, FireStation, "2 fire stations, then 1", new GridCell(0, 0));
    }

    /// <summary>G1: "contract() removes the most recently placed one": in a run, through the city's grid.</summary>
    [Fact]
    public void AC22_G1_contract_in_a_run_removes_the_most_recently_placed_fire_station()
    {
        var city = Counts(houses: 20, fireStations: 2);
        city.Economy.Budget = 100;
        city.Grid.Sync(city);
        Assert.True(CellsOf(city.Grid, FireStation).SequenceEqual([new GridCell(1, 2), new GridCell(-2, -2)]),
            $"Setup: 2 fire stations stand on {Show(CellsOf(city.Grid, FireStation))}, expected [(1, 2), (-2, -2)].");

        Script.Run(Script.Listing("import Emergency", "print(Emergency.contract())"), City.Options(city), "041 G1 contract")
            .ShouldSucceedPrinting("true");
        city.Grid.Sync(city);

        ShouldStandOn(city.Grid, FireStation, "20 houses, 2 fire stations, after Emergency.contract()", new GridCell(1, 2));
    }

    /// <summary>A negative count (only a host can set one) places no fire station, like every other count; 1 then places one.</summary>
    [Fact]
    public void AC22_a_negative_count_places_no_fire_station_and_1_then_places_one()
    {
        var city = Counts(fireStations: -3);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, FireStation, "Emergency.BuildingCount -3");
        Assert.Equal(0, grid.UnplacedCount(FireStation));

        city.Emergency.BuildingCount = 1;
        grid.Sync(city);

        ShouldStandOn(grid, FireStation, "Emergency.BuildingCount -3, then 1", new GridCell(0, 0));
    }
}
