using ProjectH.Scripting.API;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 040 "On the grid" (G1): AC-24, AC-25, AC-33, AC-37's grid and AC-38 on the public contract <see cref="CityGrid"/>
/// (and the city's own grid, <see cref="CityState.Grid"/>).
///
/// As the spec says: "Sync" is <c>CityGrid.Sync</c> on a new 41 x 41 grid; fill order is that of spec 026, so with 20
/// houses on the first 20 cells the 21st cell is (1, 2), and the first free cell in fill order next to (1, 2) is (2, 2).
/// A prison takes the first free cell in fill order among the 8 cells around any police station, diagonals included
/// (D-116); stations are placed before prisons; both ignore districts. Counts are set on the same CityState between syncs,
/// as the view does.
/// </summary>
public class SecurityPlacementTests
{
    private static CityState Counts(int houses = 0, int stations = 0, int prisons = 0) => City.Make(city =>
    {
        city.Housing.BuildingCount = houses;
        city.Security.BuildingCount = stations;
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

    private static bool Around(GridCell a, GridCell b) => (a.X, a.Z) != (b.X, b.Z) && Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Z - b.Z)) == 1;

    // ---- AC-24 ----

    [Fact]
    public void AC24_with_20_houses_the_station_goes_on_1_2_and_the_prison_on_2_2()
    {
        var city = Counts(houses: 20, stations: 1, prisons: 1);
        var grid = new CityGrid();

        Assert.True(grid.Sync(city), "Sync of 20 houses, 1 station and 1 prison on a new grid reported no change.");

        ShouldStandOn(grid, Housing, "20 houses, 1 station, 1 prison", CityGrid.FillOrder(41).Take(20).ToArray());
        ShouldStandOn(grid, PoliceStation, "20 houses, 1 station, 1 prison", new GridCell(1, 2));
        ShouldStandOn(grid, Prison, "20 houses, 1 station, 1 prison", new GridCell(2, 2));
        Assert.Equal(0, grid.UnplacedCount(PoliceStation));
        Assert.Equal(0, grid.UnplacedCount(Prison));
    }

    /// <summary>G1: "in a sync, stations are placed before prisons", and both after the office (the type order).</summary>
    [Fact]
    public void AC24_G1_the_station_is_placed_before_the_prison_and_after_the_office()
    {
        var city = Counts(stations: 1, prisons: 1);
        city.Offices.BuildingCount = 1;
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Office, "1 office, 1 station, 1 prison", new GridCell(0, 0));
        ShouldStandOn(grid, PoliceStation, "1 office, 1 station, 1 prison", new GridCell(0, -1));
        // The 8 cells around (0, -1) in fill order: (-1, 0) and (1, 0) at distance 1 come first after (0, 0), which is taken.
        ShouldStandOn(grid, Prison, "1 office, 1 station, 1 prison", new GridCell(-1, 0));
        Assert.Equal([Office, PoliceStation, Prison], grid.Buildings.Select(building => building.Type).ToArray());
    }

    [Fact]
    public void AC24_with_a_Housing_only_district_around_the_centre_the_station_goes_on_0_0()
    {
        var city = Counts(stations: 1);
        Assert.True(city.Administration.CreateDistrict("Homes", -1, -1, 1, 1, [ZoneType.Housing]), "Setup: CreateDistrict(\"Homes\") returned false.");
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, PoliceStation, "District Homes (Housing only) on -1..1, 1 station", new GridCell(0, 0));
    }

    /// <summary>G1: "Both ignore districts": a prison goes next to its station inside a Housing-only district too.</summary>
    [Fact]
    public void AC24_G1_a_prison_ignores_districts_too()
    {
        var city = Counts(stations: 1, prisons: 1);
        Assert.True(city.Administration.CreateDistrict("Homes", -1, -1, 1, 1, [ZoneType.Housing]), "Setup: CreateDistrict(\"Homes\") returned false.");
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, PoliceStation, "District Homes, 1 station, 1 prison", new GridCell(0, 0));
        ShouldStandOn(grid, Prison, "District Homes, 1 station, 1 prison", new GridCell(0, -1));
    }

    /// <summary>The city's own grid (spec 037 A1) places stations and prisons too.</summary>
    [Fact]
    public void AC24_the_citys_own_grid_places_the_station_and_the_prison()
    {
        var city = Counts(houses: 20, stations: 1, prisons: 1);

        city.Grid.Sync(city);

        ShouldStandOn(city.Grid, PoliceStation, "CityState.Grid, 20 houses", new GridCell(1, 2));
        ShouldStandOn(city.Grid, Prison, "CityState.Grid, 20 houses", new GridCell(2, 2));
    }

    /// <summary>G1: every prison stands on one of the 8 cells around some police station, whatever the counts.</summary>
    [Fact]
    public void AC24_G1_every_prison_stands_next_to_a_station()
    {
        var city = Counts(houses: 30, stations: 2, prisons: 5);
        var grid = new CityGrid();

        grid.Sync(city);

        var stations = CellsOf(grid, PoliceStation);
        var prisons = CellsOf(grid, Prison);
        Assert.Equal(2, stations.Length);
        Assert.Equal(5, prisons.Length);
        foreach (var prison in prisons)
        {
            Assert.True(stations.Any(station => Around(prison, station)),
                $"The prison on ({prison.X}, {prison.Z}) is not on one of the 8 cells around a station {Show(stations)}.");
        }
    }

    // ---- AC-25 ----

    [Fact]
    public void AC25_with_2_stations_then_1_the_station_placed_second_is_removed()
    {
        var city = Counts(stations: 2);
        var grid = new CityGrid();
        grid.Sync(city);
        ShouldStandOn(grid, PoliceStation, "Setup: 2 stations", new GridCell(0, 0), new GridCell(0, -1));

        city.Security.BuildingCount = 1;
        Assert.True(grid.Sync(city), "Sync after Security.BuildingCount 1 reported no change.");

        ShouldStandOn(grid, PoliceStation, "after Security.BuildingCount 1", new GridCell(0, 0));
    }

    [Fact]
    public void AC25_with_2_prisons_then_1_the_prison_placed_second_is_removed()
    {
        var city = Counts(stations: 1, prisons: 2);
        var grid = new CityGrid();
        grid.Sync(city);
        ShouldStandOn(grid, PoliceStation, "Setup: 1 station", new GridCell(0, 0));
        ShouldStandOn(grid, Prison, "Setup: 2 prisons next to it", new GridCell(0, -1), new GridCell(-1, 0));

        city.Security.PrisonCount = 1;
        Assert.True(grid.Sync(city), "Sync after Security.PrisonCount 1 reported no change.");

        ShouldStandOn(grid, Prison, "after Security.PrisonCount 1", new GridCell(0, -1));
        ShouldStandOn(grid, PoliceStation, "after Security.PrisonCount 1", new GridCell(0, 0));
    }

    // ---- AC-33 ----

    [Fact]
    public void AC33_contract_removes_the_station_and_the_prison_stays_on_its_cell()
    {
        var city = Counts(stations: 1, prisons: 1);
        city.Grid.Sync(city);
        ShouldStandOn(city.Grid, PoliceStation, "Setup", new GridCell(0, 0));
        ShouldStandOn(city.Grid, Prison, "Setup", new GridCell(0, -1));

        Script.Run(Script.Listing("import Security", "print(Security.contract())"), City.Options(city), "040 AC-33")
            .ShouldSucceedPrinting("true");
        city.Grid.Sync(city);

        Assert.Equal(0, city.Security.BuildingCount);
        ShouldStandOn(city.Grid, PoliceStation, "after Security.contract()");
        ShouldStandOn(city.Grid, Prison, "after Security.contract()", new GridCell(0, -1));
        Assert.Equal(0, city.Grid.UnplacedCount(Prison));
    }

    /// <summary>G1: "removing a station leaves its prisons where they are", on a separate grid synced by the host too.</summary>
    [Fact]
    public void AC33_G1_a_prison_whose_station_the_host_removed_stays_on_its_cell()
    {
        var city = Counts(houses: 20, stations: 1, prisons: 1);
        var grid = new CityGrid();
        grid.Sync(city);

        city.Security.BuildingCount = 0;
        grid.Sync(city);
        grid.Sync(city);

        ShouldStandOn(grid, PoliceStation, "after Security.BuildingCount 0");
        ShouldStandOn(grid, Prison, "after Security.BuildingCount 0", new GridCell(2, 2));
    }

    // ---- AC-37 (the grid; the run is in SecurityPrisonNextToStationTests) ----

    [Fact]
    public void AC37_build_prison_places_its_prison_on_the_citys_grid_at_once()
    {
        var city = Counts(houses: 20, stations: 1);
        city.Economy.Budget = 10000;

        Script.Run(Script.Listing("import Security", "print(Security.build_prison())"), City.Options(city), "040 AC-37 build_prison")
            .ShouldSucceedPrinting("true");

        ShouldStandOn(city.Grid, PoliceStation, "right after build_prison(), no other Sync", new GridCell(1, 2));
        ShouldStandOn(city.Grid, Prison, "right after build_prison(), no other Sync", new GridCell(2, 2));
    }

    // ---- AC-38 ----

    [Fact]
    public void AC38_a_prison_with_no_station_is_counted_but_not_drawn_and_goes_next_to_the_first_station()
    {
        var city = Counts(houses: 20, prisons: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Housing, "20 houses, 1 prison, no station", CityGrid.FillOrder(41).Take(20).ToArray());
        ShouldStandOn(grid, Prison, "20 houses, 1 prison, no station");
        Assert.Equal(1, grid.UnplacedCount(Prison));

        city.Security.BuildingCount = 1;
        Assert.True(grid.Sync(city), "Sync after Security.BuildingCount 1 reported no change.");

        ShouldStandOn(grid, PoliceStation, "after Security.BuildingCount 1", new GridCell(1, 2));
        ShouldStandOn(grid, Prison, "after Security.BuildingCount 1", new GridCell(2, 2));
        Assert.Equal(0, grid.UnplacedCount(Prison));
    }

    /// <summary>G1: "or no free cell next to one": on a 3 x 3 grid, 8 houses round the station leave the prison waiting.</summary>
    [Fact]
    public void AC38_G1_a_prison_with_no_free_cell_next_to_a_station_waits()
    {
        var city = Counts(stations: 1);
        var grid = new CityGrid(3);
        grid.Sync(city);
        ShouldStandOn(grid, PoliceStation, "Setup: 1 station on a 3 x 3 grid", new GridCell(0, 0));
        city.Housing.BuildingCount = 8;
        grid.Sync(city);

        city.Security.PrisonCount = 1;
        grid.Sync(city);

        ShouldStandOn(grid, Prison, "every cell around the station taken");
        Assert.Equal(1, grid.UnplacedCount(Prison));

        city.Housing.BuildingCount = 7;
        grid.Sync(city);

        Assert.Single(CellsOf(grid, Prison));
        Assert.True(Around(CellsOf(grid, Prison)[0], new GridCell(0, 0)), $"The prison stands on {Show(CellsOf(grid, Prison))}, not next to (0, 0).");
        Assert.Equal(0, grid.UnplacedCount(Prison));
    }
}
