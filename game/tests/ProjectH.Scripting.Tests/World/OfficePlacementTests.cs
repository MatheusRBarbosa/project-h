using ProjectH.Scripting.API;
using ProjectH.Scripting.Tests.Administration;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 039 "On the grid" (F1): AC-14 to AC-18 on the public contract <see cref="CityGrid"/>, and the district colour of
/// AC-26 (spec 034 B3) on <see cref="DistrictLayout.TintColour"/>.
///
/// As the spec says: "Sync" is <c>CityGrid.Sync</c> on a new 41 x 41 grid after the districts are made; fill order is that
/// of spec 026 (0, 0); (0, -1), (-1, 0), (1, 0), (0, 1); (-1, -1), (1, -1), (-1, 1), (1, 1); (0, -2) ...; the 21st cell
/// is (1, 2). Districts are made through the contract (<c>CityState.Administration.CreateDistrict</c>), or by script where
/// the criterion writes the script call. Building counts are set on the same CityState between syncs, as the view does.
/// </summary>
public class OfficePlacementTests
{
    private static CityState Counts(int houses = 0, int offices = 0, int plants = 0) => City.Make(city =>
    {
        city.Housing.BuildingCount = houses;
        city.Offices.BuildingCount = offices;
        city.Utilities.PlantCount = plants;
    });

    private static void Create(CityState city, string name, int x1, int z1, int x2, int z2, params ZoneType[] zones)
        => Assert.True(city.Administration.CreateDistrict(name, x1, z1, x2, z2, zones), $"Setup: CreateDistrict(\"{name}\", {x1}, {z1}, {x2}, {z2}) returned false.");

    private static GridCell[] CellsOf(CityGrid grid, BuildingType type)
        => grid.Buildings.Where(building => building.Type == type).Select(building => building.Cell).ToArray();

    private static string Show(IEnumerable<GridCell> cells) => "[" + string.Join(", ", cells.Select(cell => $"({cell.X}, {cell.Z})")) + "]";

    private static void ShouldStandOn(CityGrid grid, BuildingType type, string what, params GridCell[] cells)
    {
        var actual = CellsOf(grid, type);
        Assert.True(actual.SequenceEqual(cells), $"{what}: the {type} buildings stand on {Show(actual)}, expected {Show(cells)}.");
        Assert.Equal(cells.Length, grid.PlacedCount(type));
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_with_no_districts_20_houses_take_the_first_20_cells_and_the_office_the_21st_1_2()
    {
        var city = Counts(houses: 20, offices: 1);
        var grid = new CityGrid();

        Assert.True(grid.Sync(city), "Sync of 20 houses and 1 office on a new grid reported no change.");

        ShouldStandOn(grid, Housing, "20 houses and 1 office, no districts", CityGrid.FillOrder(41).Take(20).ToArray());
        ShouldStandOn(grid, Office, "20 houses and 1 office, no districts", new GridCell(1, 2));
        Assert.Equal(new GridCell(1, 2), CityGrid.FillOrder(41)[20]);
        Assert.Equal(0, grid.UnplacedCount(Office));
    }

    /// <summary>F1: "Sync now reads state.Offices.BuildingCount": a second Sync after the host adds an office places it.</summary>
    [Fact]
    public void AC14_F1_an_office_added_between_syncs_is_placed_at_the_next_Sync()
    {
        var city = Counts(houses: 20);
        var grid = new CityGrid();
        grid.Sync(city);
        Assert.Equal(0, grid.PlacedCount(Office));

        city.Offices.BuildingCount = 1;
        Assert.True(grid.Sync(city), "Sync after the host set Offices.BuildingCount 1 reported no change.");

        ShouldStandOn(grid, Office, "after Offices.BuildingCount 1", new GridCell(1, 2));
    }

    /// <summary>F1: "Types are placed in module order, so offices come after utility plants".</summary>
    [Fact]
    public void AC14_F1_offices_are_placed_after_utility_plants()
    {
        var city = Counts(plants: 1, offices: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, UtilityPlant, "1 plant and 1 office, no houses", new GridCell(0, 0));
        ShouldStandOn(grid, Office, "1 plant and 1 office, no houses", new GridCell(0, -1));
    }

    /// <summary>F1: "else counted but not drawn until a cell is allowed": on a one-cell grid the office waits for the house's cell.</summary>
    [Fact]
    public void AC14_F1_with_no_free_cell_the_office_is_counted_unplaced_until_a_cell_frees()
    {
        var city = Counts(houses: 1, offices: 1);
        var grid = new CityGrid(1);

        grid.Sync(city);
        ShouldStandOn(grid, Housing, "1 house and 1 office on a 1 x 1 grid", new GridCell(0, 0));
        Assert.Equal(0, grid.PlacedCount(Office));
        Assert.Equal(1, grid.UnplacedCount(Office));

        city.Housing.BuildingCount = 0;
        grid.Sync(city);
        ShouldStandOn(grid, Office, "after the house is removed", new GridCell(0, 0));
        Assert.Equal(0, grid.UnplacedCount(Office));
    }

    /// <summary>Spec 037 A1: the grid owned by the city places offices too (CityState.Grid).</summary>
    [Fact]
    public void AC14_the_citys_own_grid_places_the_office_on_1_2()
    {
        var city = Counts(houses: 20, offices: 1);

        city.Grid.Sync(city);

        ShouldStandOn(city.Grid, Office, "CityState.Grid, 20 houses and 1 office", new GridCell(1, 2));
    }

    // ---- AC-15 ----

    [Fact]
    public void AC15_with_Negocios_allowing_offices_1_office_goes_on_10_0_and_1_house_on_0_0()
    {
        var city = Counts(houses: 1, offices: 1);
        Create(city, "Negocios", 10, 0, 11, 0, ZoneType.Office);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Office, "Negocios X 10..11 Z 0 (offices), 1 office and 1 house", new GridCell(10, 0));
        ShouldStandOn(grid, Housing, "Negocios X 10..11 Z 0 (offices), 1 office and 1 house", new GridCell(0, 0));
    }

    [Fact]
    public void AC15_with_Negocios_3_offices_and_no_house_go_on_10_0_11_0_then_0_0()
    {
        var city = Counts(offices: 3);
        Create(city, "Negocios", 10, 0, 11, 0, ZoneType.Office);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Office, "Negocios X 10..11 Z 0 (offices), 3 offices, no house", new GridCell(10, 0), new GridCell(11, 0), new GridCell(0, 0));
    }

    // ---- AC-16 ----

    [Fact]
    public void AC16_with_Homes_allowing_housing_only_1_office_goes_on_0_minus2()
    {
        var city = Counts(offices: 1);
        Create(city, "Homes", -1, -1, 1, 1, ZoneType.Housing);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Office, "Homes X -1..1 Z -1..1 (housing only), 1 office", new GridCell(0, -2));
    }

    [Fact]
    public void AC16_after_set_zones_Homes_HOUSING_OFFICE_1_office_goes_on_0_0_on_a_fresh_grid()
    {
        var city = Counts(offices: 1);
        Create(city, "Homes", -1, -1, 1, 1, ZoneType.Housing);
        Districts.Run(city, "039 AC-16 set_zones", "print(Administration.set_zones(\"Homes\", ZoneType.HOUSING, ZoneType.OFFICE))")
            .ShouldSucceedPrinting("true");
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Office, "Homes allowing HOUSING and OFFICE, 1 office, fresh grid", new GridCell(0, 0));
    }

    // ---- AC-17 ----

    [Fact]
    public void AC17_create_district_with_office_as_a_string_is_a_runtime_error_listing_the_four_zones()
    {
        var city = City.Make();
        var outcome = Districts.Run(city, "039 AC-17", "Administration.create_district(\"X\", 0, 0, 1, 1, \"office\")")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        const string zones = "ZoneType.HOUSING, ZoneType.COMMERCIAL, ZoneType.INDUSTRY or ZoneType.OFFICE";
        var message = outcome.Result!.Error!.Message;
        Assert.True(message.Contains(zones, StringComparison.Ordinal), $"The message is \"{message}\"; it does not contain \"{zones}\".");
        Assert.Empty(city.Administration.Districts);
        Assert.Equal("0", CityModules.ReadText(city, "Administration", "district_count"));
    }

    /// <summary>E2: set_zones' zone message lists the four zones too.</summary>
    [Fact]
    public void AC17_E2_set_zones_with_a_wrong_zone_lists_the_four_zones()
    {
        var city = Districts.AfterAc4();
        var outcome = Districts.Run(city, "039 E2 set_zones", "Administration.set_zones(\"Centro\", \"office\")")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, prints: []);

        const string zones = "ZoneType.HOUSING, ZoneType.COMMERCIAL, ZoneType.INDUSTRY or ZoneType.OFFICE";
        var message = outcome.Result!.Error!.Message;
        Assert.True(message.Contains(zones, StringComparison.Ordinal), $"The message is \"{message}\"; it does not contain \"{zones}\".");
        Assert.Equal([ZoneType.Housing], Districts.Named(city, "Centro").Zones.ToArray());
    }

    // ---- AC-18 ----

    [Fact]
    public void AC18_with_2_offices_then_1_the_office_placed_second_is_removed_and_the_first_stays()
    {
        var city = Counts(offices: 2);
        var grid = new CityGrid();
        grid.Sync(city);
        ShouldStandOn(grid, Office, "Setup: 2 offices", new GridCell(0, 0), new GridCell(0, -1));

        city.Offices.BuildingCount = 1;
        Assert.True(grid.Sync(city), "Sync after Offices.BuildingCount 1 reported no change.");

        ShouldStandOn(grid, Office, "after Offices.BuildingCount 1", new GridCell(0, 0));
    }

    // ---- AC-26 (spec 034 B3) ----

    [Fact]
    public void AC26_TintColour_is_teal_3FB6A8_for_offices_alone_and_the_mixed_pink_for_office_and_housing()
    {
        var city = City.Make();
        Create(city, "Negocios", 6, -2, 9, 2, ZoneType.Office);
        Create(city, "Misto", -9, -9, -8, -8, ZoneType.Office, ZoneType.Housing);

        var offices = Districts.Named(city, "Negocios");
        var mixed = Districts.Named(city, "Misto");

        Assert.True(string.Equals(DistrictLayout.TintColour(offices), "#3FB6A8", StringComparison.OrdinalIgnoreCase),
            $"TintColour of {Districts.Show(offices)} is {DistrictLayout.TintColour(offices)}, expected #3FB6A8.");
        Assert.True(string.Equals(DistrictLayout.TintColour(mixed), "#E68FAC", StringComparison.OrdinalIgnoreCase),
            $"TintColour of {Districts.Show(mixed)} is {DistrictLayout.TintColour(mixed)}, expected #E68FAC (mixed).");
    }
}
