using ProjectH.Scripting.API;
using ProjectH.Scripting.Tests.Administration;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 033 AC-13 to AC-20 ("Where new buildings go", rules C1 to C4) on the public contract <see cref="CityGrid"/>.
///
/// As the spec says: "Sync" is <c>CityGrid.Sync</c> on a new 41 x 41 grid after the districts are made; fill order is
/// that of spec 026 (0, 0); (0, -1), (-1, 0), (1, 0), (0, 1); (-1, -1), (1, -1), (-1, 1), (1, 1); (0, -2) ...
/// Districts are made through the contract, <c>CityState.Administration.CreateDistrict</c> and <c>SetZones</c> ("same
/// rules and results as the script methods"); AC-17's set_zones is also run as a script, as the criterion writes it.
/// Building counts are set on the same CityState between syncs, as the view does.
/// </summary>
public class DistrictPlacementTests
{
    private static CityState Counts(int housing, int commercial, int industry, int health) => City.Make(city => Set(city, housing, commercial, industry, health));

    private static void Set(CityState city, int housing, int commercial, int industry, int health)
    {
        city.Housing.BuildingCount = housing;
        city.Commercial.BuildingCount = commercial;
        city.Industry.BuildingCount = industry;
        city.Health.BuildingCount = health;
    }

    private static void Create(CityState city, string name, int x1, int z1, int x2, int z2, params ZoneType[] zones)
        => Assert.True(city.Administration.CreateDistrict(name, x1, z1, x2, z2, zones), $"Setup: CreateDistrict(\"{name}\", {x1}, {z1}, {x2}, {z2}) returned false.");

    /// <summary>The cells the grid's buildings of that type stand on, oldest placing first.</summary>
    private static GridCell[] CellsOf(CityGrid grid, BuildingType type)
        => grid.Buildings.Where(building => building.Type == type).Select(building => building.Cell).ToArray();

    private static string Show(IEnumerable<GridCell> cells) => "[" + string.Join(", ", cells.Select(cell => $"({cell.X}, {cell.Z})")) + "]";

    private static void ShouldStandOn(CityGrid grid, BuildingType type, string what, params GridCell[] cells)
    {
        var actual = CellsOf(grid, type);
        Assert.True(actual.SequenceEqual(cells), $"{what}: the {type} buildings stand on {Show(actual)}, expected {Show(cells)}.");
        Assert.Equal(cells.Length, grid.PlacedCount(type));
    }

    // ---- AC-13 ----

    /// <summary>
    /// C3 "A city with no districts places every building exactly as before": spec 026's tests in CityGridTests run on
    /// cities with no districts and pass unchanged; this one says so of a city whose Administration is read first.
    /// </summary>
    [Fact]
    public void AC13_with_no_districts_20_houses_take_the_first_20_cells_in_fill_order()
    {
        var city = Counts(20, 0, 0, 0);
        Assert.Empty(city.Administration.Districts);
        var grid = new CityGrid();

        Assert.True(grid.Sync(city));

        ShouldStandOn(grid, Housing, "20 houses, no districts", CityGrid.FillOrder(41).Take(20).ToArray());
    }

    /// <summary>C3 with every type: no districts, 2 / 2 / 2 / 2 buildings fill the first 8 cells in module order.</summary>
    [Fact]
    public void AC13_C3_with_no_districts_every_type_fills_the_first_cells_in_module_order()
    {
        var city = Counts(2, 2, 2, 2);
        Assert.Empty(city.Administration.Districts);
        var grid = new CityGrid();

        grid.Sync(city);

        var order = CityGrid.FillOrder(41);
        ShouldStandOn(grid, Housing, "2/2/2/2", order[0], order[1]);
        ShouldStandOn(grid, Commercial, "2/2/2/2", order[2], order[3]);
        ShouldStandOn(grid, Industry, "2/2/2/2", order[4], order[5]);
        ShouldStandOn(grid, Health, "2/2/2/2", order[6], order[7]);
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_the_workshop_goes_to_Fabricas_and_the_house_to_the_centre()
    {
        var city = Counts(1, 0, 1, 0);
        Create(city, "Fabricas", 10, 0, 11, 0, ZoneType.Industry);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Industry, "AC-14", new GridCell(10, 0));
        ShouldStandOn(grid, Housing, "AC-14", new GridCell(0, 0));
    }

    // ---- AC-15 ----

    [Fact]
    public void AC15_a_shop_goes_to_the_first_cell_outside_Homes()
    {
        var city = Counts(0, 1, 0, 0);
        Create(city, "Homes", -1, -1, 1, 1, ZoneType.Housing);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Commercial, "AC-15 shop", new GridCell(0, -2));
    }

    [Fact]
    public void AC15_a_house_goes_to_the_centre_inside_Homes()
    {
        var city = Counts(1, 0, 0, 0);
        Create(city, "Homes", -1, -1, 1, 1, ZoneType.Housing);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Housing, "AC-15 house", new GridCell(0, 0));
    }

    /// <summary>C1.1 "among the cells of every district that allows T": two districts, the first free cell of both in fill order.</summary>
    [Fact]
    public void AC15_C1_the_cells_of_every_allowing_district_are_taken_together_in_fill_order()
    {
        var city = Counts(0, 3, 0, 0);
        Create(city, "Far", 15, 15, 15, 15, ZoneType.Commercial);          // created first, but further out
        Create(city, "Near", 5, 0, 5, 1, ZoneType.Commercial, ZoneType.Housing);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Commercial, "C1 two districts", new GridCell(5, 0), new GridCell(5, 1), new GridCell(15, 15));
    }

    /// <summary>C1.2 "outside every district": a district that does not allow T is skipped, even far from the centre.</summary>
    [Fact]
    public void AC15_C1_a_building_never_goes_into_a_district_that_does_not_allow_it()
    {
        var city = Counts(3, 0, 0, 0);
        Create(city, "Ind", -1, -1, 1, 1, ZoneType.Industry);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Housing, "C1 outside", new GridCell(0, -2), new GridCell(-2, 0), new GridCell(2, 0));
    }

    // ---- AC-16 ----

    [Fact]
    public void AC16_when_the_allowed_districts_are_full_the_next_goes_outside_every_district()
    {
        var city = Counts(0, 0, 3, 0);
        Create(city, "Fabricas", 10, 0, 11, 0, ZoneType.Industry);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Industry, "AC-16", new GridCell(10, 0), new GridCell(11, 0), new GridCell(0, 0));
    }

    // ---- AC-17 ----

    [Fact]
    public void AC17_with_nowhere_allowed_the_shop_is_counted_but_not_placed()
    {
        var city = Counts(2, 1, 0, 0);
        Create(city, "All", -20, -20, 20, 20, ZoneType.Housing);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Housing, "AC-17", new GridCell(0, 0), new GridCell(0, -1));
        Assert.Equal(0, grid.PlacedCount(Commercial));
        Assert.Equal(1, grid.UnplacedCount(Commercial));
    }

    [Fact]
    public void AC17_after_set_zones_allows_Commercial_the_next_Sync_places_the_shop_and_returns_true()
    {
        var city = Counts(2, 1, 0, 0);
        Create(city, "All", -20, -20, 20, 20, ZoneType.Housing);
        var grid = new CityGrid();
        grid.Sync(city);
        Assert.Equal(1, grid.UnplacedCount(Commercial));

        Districts.Run(city, "AC-17 set_zones", "print(Administration.set_zones(\"All\", ZoneType.HOUSING, ZoneType.COMMERCIAL))")
            .ShouldSucceedPrinting("true");

        Assert.True(grid.Sync(city), "The Sync after set_zones placed nothing (it returned false).");
        ShouldStandOn(grid, Commercial, "AC-17 after set_zones", new GridCell(-1, 0));
        Assert.Equal(0, grid.UnplacedCount(Commercial));
        ShouldStandOn(grid, Housing, "AC-17 after set_zones", new GridCell(0, 0), new GridCell(0, -1));
    }

    /// <summary>C1.3 "its zones change": an unplaced shop takes the first cell, in fill order, of the district that now allows it.</summary>
    [Fact]
    public void AC17_C1_an_unplaced_building_is_placed_in_the_first_cell_of_a_district_whose_zones_now_allow_it()
    {
        var city = Counts(0, 1, 0, 0);
        Create(city, "West", -20, -20, 0, 20, ZoneType.Housing);
        Create(city, "East", 1, -20, 20, 20, ZoneType.Industry);
        var grid = new CityGrid();
        grid.Sync(city);
        Assert.Equal(1, grid.UnplacedCount(Commercial));

        Assert.True(city.Administration.SetZones("East", ZoneType.Industry, ZoneType.Commercial));

        Assert.True(grid.Sync(city), "The Sync after SetZones placed nothing (it returned false).");
        ShouldStandOn(grid, Commercial, "C1 East now allows shops", new GridCell(1, 0));
    }

    /// <summary>
    /// C1.3 "a cell frees up": on a 3 x 3 grid with district Shops on the row Z = 1, 5 houses and 5 shops leave one shop
    /// unplaced; one house fewer frees (-1, -1), outside every district, and the shop takes it at the same Sync.
    /// </summary>
    [Fact]
    public void AC17_C1_an_unplaced_building_takes_a_cell_that_frees_up_where_it_is_allowed()
    {
        var city = Counts(5, 5, 0, 0);
        Create(city, "Shops", -1, 1, 1, 1, ZoneType.Commercial);
        var grid = new CityGrid(3);
        grid.Sync(city);
        ShouldStandOn(grid, Housing, "C1 3 x 3 before", new GridCell(0, 0), new GridCell(0, -1), new GridCell(-1, 0), new GridCell(1, 0), new GridCell(-1, -1));
        ShouldStandOn(grid, Commercial, "C1 3 x 3 before", new GridCell(0, 1), new GridCell(-1, 1), new GridCell(1, 1), new GridCell(1, -1));
        Assert.Equal(1, grid.UnplacedCount(Commercial));

        Set(city, 4, 5, 0, 0);
        Assert.True(grid.Sync(city));

        ShouldStandOn(grid, Housing, "C1 3 x 3 after", new GridCell(0, 0), new GridCell(0, -1), new GridCell(-1, 0), new GridCell(1, 0));
        ShouldStandOn(grid, Commercial, "C1 3 x 3 after", new GridCell(0, 1), new GridCell(-1, 1), new GridCell(1, 1), new GridCell(1, -1), new GridCell(-1, -1));
        Assert.Equal(0, grid.UnplacedCount(Commercial));
    }

    // ---- AC-18 ----

    [Fact]
    public void AC18_a_hospital_ignores_districts_and_takes_the_centre()
    {
        var city = Counts(0, 0, 0, 1);
        Create(city, "Homes", -1, -1, 1, 1, ZoneType.Housing);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Health, "AC-18", new GridCell(0, 0));
    }

    /// <summary>C2: hospitals take the first free cell anywhere, inside districts of any zones or outside them.</summary>
    [Fact]
    public void AC18_C2_hospitals_take_the_first_free_cells_inside_or_outside_any_district()
    {
        var city = Counts(1, 0, 0, 3);
        Create(city, "Homes", 0, -1, 0, 0, ZoneType.Housing);
        Create(city, "Ind", -1, 0, -1, 0, ZoneType.Industry);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Housing, "C2", new GridCell(0, 0));
        ShouldStandOn(grid, Health, "C2", new GridCell(0, -1), new GridCell(-1, 0), new GridCell(1, 0));
    }

    // ---- AC-19 ----

    [Fact]
    public void AC19_standing_buildings_stay_when_a_district_is_created_over_them()
    {
        var city = Counts(5, 0, 0, 0);
        var grid = new CityGrid();
        grid.Sync(city);
        GridCell[] firstFive = [new(0, 0), new(0, -1), new(-1, 0), new(1, 0), new(0, 1)];
        ShouldStandOn(grid, Housing, "AC-19 before", firstFive);

        Create(city, "Ind", -1, -1, 1, 1, ZoneType.Industry);
        Set(city, 6, 0, 1, 0);
        grid.Sync(city);

        ShouldStandOn(grid, Housing, "AC-19 after", [.. firstFive, new(0, -2)]);
        ShouldStandOn(grid, Industry, "AC-19 after", new GridCell(-1, -1));
    }

    /// <summary>C3: "placed buildings never move ... when ... its zones change, even if it does not allow their type".</summary>
    [Fact]
    public void AC19_C3_standing_buildings_stay_when_their_districts_zones_change()
    {
        var city = Counts(3, 0, 0, 0);
        Create(city, "Homes", -1, -1, 1, 1, ZoneType.Housing);
        var grid = new CityGrid();
        grid.Sync(city);
        ShouldStandOn(grid, Housing, "C3 before", new GridCell(0, 0), new GridCell(0, -1), new GridCell(-1, 0));

        Assert.True(city.Administration.SetZones("Homes", ZoneType.Industry));
        Assert.False(grid.Sync(city), "A Sync with the same counts after set_zones changed something.");

        ShouldStandOn(grid, Housing, "C3 after set_zones", new GridCell(0, 0), new GridCell(0, -1), new GridCell(-1, 0));
    }

    /// <summary>C3: "a removed building is the most recently placed of its type, unplaced ones first", with districts.</summary>
    [Fact]
    public void AC19_C3_removing_takes_the_most_recently_placed_whatever_district_it_is_in()
    {
        var city = Counts(0, 0, 3, 0);
        Create(city, "Fabricas", 10, 0, 11, 0, ZoneType.Industry);
        var grid = new CityGrid();
        grid.Sync(city);
        ShouldStandOn(grid, Industry, "C3 before", new GridCell(10, 0), new GridCell(11, 0), new GridCell(0, 0));

        Set(city, 0, 0, 2, 0);
        grid.Sync(city);

        ShouldStandOn(grid, Industry, "C3 after one fewer", new GridCell(10, 0), new GridCell(11, 0));
    }

    // ---- AC-20 ----

    [Fact]
    public void AC20_a_freed_cell_keeps_its_districts_rule()
    {
        var city = Counts(1, 0, 0, 0);
        Create(city, "One", 0, 0, 0, 0, ZoneType.Housing);
        var grid = new CityGrid();
        grid.Sync(city);
        ShouldStandOn(grid, Housing, "AC-20 house", new GridCell(0, 0));

        Set(city, 0, 1, 0, 0);
        grid.Sync(city);
        ShouldStandOn(grid, Housing, "AC-20 houses gone");
        ShouldStandOn(grid, Commercial, "AC-20 shop", new GridCell(0, -1));

        Set(city, 0, 1, 0, 1);
        grid.Sync(city);
        ShouldStandOn(grid, Health, "AC-20 hospital", new GridCell(0, 0));
        ShouldStandOn(grid, Commercial, "AC-20 shop stays", new GridCell(0, -1));
    }

    // ---- C4 ----

    /// <summary>C4 "Districts change only which cell the view gives a new building": Sync changes neither the districts nor the counts.</summary>
    [Fact]
    public void AC20_C4_Sync_changes_neither_the_districts_nor_the_city()
    {
        var city = Counts(2, 1, 3, 1);
        Create(city, "Fabricas", 10, 0, 11, 0, ZoneType.Industry);
        Create(city, "All", -9, -9, 9, 9, ZoneType.Housing);
        var districts = Districts.Shown(city);
        var before = City.Snapshot(city);

        new CityGrid().Sync(city);

        Assert.Equal(districts, Districts.Shown(city));
        var problems = City.AfterwardsProblems(before, city);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }
}
