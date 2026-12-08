using ProjectH.Scripting.API;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 043 "On the grid" (E1): AC-22, AC-23 and the placement half of AC-30, on the public contract <see cref="CityGrid"/>
/// (and the city's own grid, <see cref="CityState.Grid"/>). The school, the high school and the university are three new
/// building types, in that order after the fire station; each takes the first free cell in fill order, inside or outside any
/// district, as police and fire stations do; remove_school(level) removes the most recently placed one of that type. With 20
/// houses on the first 20 cells of the fill order the next free cells are (1, 2), (-2, -2) and (2, -2).
/// </summary>
public class SchoolPlacementTests
{
    private static CityState Counts(int houses = 0, int schools = 0, int highSchools = 0, int universities = 0, int fireStations = 0) => City.Make(city =>
    {
        city.Housing.BuildingCount = houses;
        city.Education.BasicSchools = schools;
        city.Education.MiddleSchools = highSchools;
        city.Education.AdvancedSchools = universities;
        city.Emergency.BuildingCount = fireStations;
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

    // ---- AC-22 ----

    [Fact]
    public void AC22_with_20_houses_the_school_high_school_and_university_go_on_1_2_minus2_minus2_and_2_minus2()
    {
        var city = Counts(houses: 20, schools: 1, highSchools: 1, universities: 1);
        var grid = new CityGrid();

        Assert.True(grid.Sync(city), "Sync of 20 houses and three schools on a new grid reported no change.");

        ShouldStandOn(grid, Housing, "20 houses and three schools", CityGrid.FillOrder(41).Take(20).ToArray());
        ShouldStandOn(grid, School, "20 houses and three schools", new GridCell(1, 2));
        ShouldStandOn(grid, HighSchool, "20 houses and three schools", new GridCell(-2, -2));
        ShouldStandOn(grid, University, "20 houses and three schools", new GridCell(2, -2));
        Assert.Equal(0, grid.UnplacedCount(School) + grid.UnplacedCount(HighSchool) + grid.UnplacedCount(University));
    }

    [Fact]
    public void AC22_with_a_Housing_only_district_around_the_centre_the_school_goes_on_0_0()
    {
        var city = Counts(schools: 1);
        Assert.True(city.Administration.CreateDistrict("Homes", -1, -1, 1, 1, [ZoneType.Housing]), "Setup: CreateDistrict(\"Homes\") returned false.");
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, School, "District Homes (Housing only) on -1..1, 1 school", new GridCell(0, 0));
    }

    /// <summary>E1: "in that order after the fire station": in a sync, a fire station is placed first, then the three schools.</summary>
    [Fact]
    public void AC22_E1_schools_are_placed_after_the_fire_station_in_the_order_school_high_school_university()
    {
        var city = Counts(schools: 1, highSchools: 1, universities: 1, fireStations: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, FireStation, "1 fire station and three schools", new GridCell(0, 0));
        ShouldStandOn(grid, School, "1 fire station and three schools", new GridCell(0, -1));
        ShouldStandOn(grid, HighSchool, "1 fire station and three schools", new GridCell(-1, 0));
        ShouldStandOn(grid, University, "1 fire station and three schools", new GridCell(1, 0));
        Assert.Equal([FireStation, School, HighSchool, University], grid.Buildings.Select(building => building.Type).ToArray());
    }

    /// <summary>The city's own grid (spec 037 A1) places schools too.</summary>
    [Fact]
    public void AC22_the_citys_own_grid_places_the_schools()
    {
        var city = Counts(houses: 20, schools: 1, highSchools: 1, universities: 1);

        city.Grid.Sync(city);

        ShouldStandOn(city.Grid, School, "CityState.Grid, 20 houses", new GridCell(1, 2));
        ShouldStandOn(city.Grid, HighSchool, "CityState.Grid, 20 houses", new GridCell(-2, -2));
        ShouldStandOn(city.Grid, University, "CityState.Grid, 20 houses", new GridCell(2, -2));
    }

    /// <summary>E1: a placed school keeps its cell when houses come later (houses take the next free cells).</summary>
    [Fact]
    public void AC22_E1_a_placed_school_keeps_its_cell_when_houses_are_added()
    {
        var city = Counts(highSchools: 1);
        var grid = new CityGrid();
        grid.Sync(city);
        city.Housing.BuildingCount = 3;

        grid.Sync(city);

        ShouldStandOn(grid, HighSchool, "1 high school, then 3 houses", new GridCell(0, 0));
        ShouldStandOn(grid, Housing, "1 high school, then 3 houses", new GridCell(0, -1), new GridCell(-1, 0), new GridCell(1, 0));
    }

    // ---- AC-23 ----

    [Fact]
    public void AC23_with_one_school_less_the_one_placed_second_is_removed()
    {
        var city = Counts(schools: 2);
        var grid = new CityGrid();
        grid.Sync(city);
        var placed = CellsOf(grid, School);
        Assert.True(placed.SequenceEqual([new GridCell(0, 0), new GridCell(0, -1)]), $"Setup: 2 schools stand on {Show(placed)}, expected [(0, 0), (0, -1)].");

        city.Education.BasicSchools = 1;
        Assert.True(grid.Sync(city), "Sync with Education.BasicSchools 1 reported no change.");

        ShouldStandOn(grid, School, "2 schools, then 1", new GridCell(0, 0));
    }

    [Fact]
    public void AC23_with_one_university_less_the_one_placed_second_is_removed()
    {
        var city = Counts(universities: 2);
        var grid = new CityGrid();
        grid.Sync(city);
        var placed = CellsOf(grid, University);
        Assert.True(placed.SequenceEqual([new GridCell(0, 0), new GridCell(0, -1)]), $"Setup: 2 universities stand on {Show(placed)}, expected [(0, 0), (0, -1)].");

        city.Education.AdvancedSchools = 1;
        Assert.True(grid.Sync(city), "Sync with Education.AdvancedSchools 1 reported no change.");

        ShouldStandOn(grid, University, "2 universities, then 1", new GridCell(0, 0));
    }

    /// <summary>E1: "remove_school(level) removes the most recently placed one of that type": in a run, through the city's grid; the other types stay.</summary>
    [Fact]
    public void AC23_E1_remove_school_in_a_run_removes_the_most_recently_placed_of_that_type_only()
    {
        var city = Counts(houses: 20, schools: 2, highSchools: 1);
        city.Grid.Sync(city);
        Assert.True(CellsOf(city.Grid, School).SequenceEqual([new GridCell(1, 2), new GridCell(-2, -2)]),
            $"Setup: 2 schools stand on {Show(CellsOf(city.Grid, School))}, expected [(1, 2), (-2, -2)].");

        Script.Run(Script.Listing("import Education", "print(Education.remove_school(EducationLevel.BASIC))"), City.Options(city), "043 E1 remove_school")
            .ShouldSucceedPrinting("true");
        city.Grid.Sync(city);

        ShouldStandOn(city.Grid, School, "20 houses, 2 schools and a high school, after remove_school(BASIC)", new GridCell(1, 2));
        ShouldStandOn(city.Grid, HighSchool, "20 houses, 2 schools and a high school, after remove_school(BASIC)", new GridCell(2, -2));
    }

    /// <summary>A negative count (only a host can set one) places no school, like every other count; 1 then places one.</summary>
    [Fact]
    public void AC23_a_negative_count_places_no_school_and_1_then_places_one()
    {
        var city = Counts(schools: -3);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, School, "Education.BasicSchools -3");
        Assert.Equal(0, grid.UnplacedCount(School));

        city.Education.BasicSchools = 1;
        grid.Sync(city);

        ShouldStandOn(grid, School, "Education.BasicSchools -3, then 1", new GridCell(0, 0));
    }

    // ---- AC-30: where the school stands ----

    [Fact]
    public void AC30_with_81_houses_on_the_first_81_cells_the_school_stands_on_minus1_minus5_and_32_houses_are_within_5_cells()
    {
        var city = Counts(houses: 81, schools: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        var houses = CellsOf(grid, Housing);
        Assert.True(houses.ToHashSet().SetEquals(CityGrid.FillOrder(41).Where(cell => cell.X * cell.X + cell.Z * cell.Z <= 25)),
            "Setup: the 81 houses are not on the 81 cells with x² + z² ≤ 25.");
        ShouldStandOn(grid, School, "81 houses, 1 school", new GridCell(-1, -5));
        Assert.Equal(32, houses.Count(cell => (cell.X + 1) * (cell.X + 1) + (cell.Z + 5) * (cell.Z + 5) <= 25));
    }
}
