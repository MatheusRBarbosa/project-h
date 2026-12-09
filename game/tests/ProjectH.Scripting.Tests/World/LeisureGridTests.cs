using ProjectH.Scripting.API;
using ProjectH.Scripting.Tests.Leisure;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 046 section A (leisure places on the grid: A1 to A4, AC-6), the contract (BuildingType.Park, SportsCourt and Plaza;
/// CityGrid.Sync places Leisure.Items on their cells with the towers) and the Scripting part of D1 and AC-33 (a place's 2 x 2
/// block counts as built, so streets frame it), on <see cref="CityState.Grid"/>, <see cref="CityGrid"/> and
/// <see cref="CityStreets"/>. Places are built by script (<see cref="LeisureScript"/>); "a sync" is
/// <c>city.Grid.Sync(city)</c>, as the view does.
/// </summary>
public class LeisureGridTests
{
    private static GridCell[] CellsOf(CityGrid grid, BuildingType type)
        => grid.Buildings.Where(building => building.Type == type).Select(building => building.Cell).ToArray();

    // ---- Contract ----

    /// <summary>
    /// Contract: three new building types after the last existing value, in this order. Restated by spec 047 (Contract):
    /// CleaningStation comes after them, so they are no longer the last three. Restated by spec 048 (Contract): Attraction and
    /// Hotel come after CleaningStation.
    /// </summary>
    [Fact]
    public void Contract_BuildingType_ends_with_Park_SportsCourt_and_Plaza()
    {
        var names = Enum.GetNames<BuildingType>();

        // Restated by spec 050 (Contract): IndustryIntermediate and IndustryHighTech come last.
        Assert.Equal(["Park", "SportsCourt", "Plaza", "CleaningStation", "Attraction", "Hotel", "IndustryIntermediate", "IndustryHighTech"], names[^8..]);
        Assert.Equal("ResearchCentre", names[^9]); // changed by spec 060 (C1): ResearchCentre right after University, before Park
        Assert.Equal("University", names[^10]);
    }

    /// <summary>A1, contract: Sync places each place on its cell, with the building type of its LeisureType.</summary>
    [Fact]
    public void A1_Sync_places_each_place_on_its_cell_with_the_building_type_of_its_type()
    {
        var city = LeisureScript.City(budget: 5000);
        LeisureScript.Build(city, ("PARK", 3, 4), ("SPORTS_COURT", -7, 2), ("PLAZA", 0, -9));
        city.Grid.Sync(city);

        Assert.Equal([new GridCell(3, 4)], CellsOf(city.Grid, Park));
        Assert.Equal([new GridCell(-7, 2)], CellsOf(city.Grid, SportsCourt));
        Assert.Equal([new GridCell(0, -9)], CellsOf(city.Grid, Plaza));
        Assert.Equal(1, city.Grid.PlacedCount(Park));
        Assert.Equal(1, city.Grid.PlacedCount(SportsCourt));
        Assert.Equal(1, city.Grid.PlacedCount(Plaza));
        Assert.Equal(0, city.Grid.UnplacedCount(Park));
    }

    // ---- A2 and AC-6 ----

    [Fact]
    public void AC6_a_plaza_on_1_2_keeps_its_cell_and_the_21st_house_goes_to_minus2_minus2()
    {
        var city = LeisureScript.City(houses: 20, budget: 1500);
        city.Grid.Sync(city);
        LeisureScript.Run(city, "AC-6", "print(Leisure.build(LeisureType.PLAZA, 1, 2))").ShouldSucceedPrinting("true");

        city.Housing.BuildingCount = 21;
        city.Grid.Sync(city);

        Assert.Equal([.. LeisureScript.TwentyHouses, new GridCell(-2, -2)], CellsOf(city.Grid, Housing));
        Assert.Equal([new GridCell(1, 2)], CellsOf(city.Grid, Plaza));
    }

    [Fact]
    public void AC6_after_remove_1_2_the_22nd_house_takes_its_cell()
    {
        var city = LeisureScript.City(houses: 20, budget: 1500);
        city.Grid.Sync(city);
        LeisureScript.Run(city, "AC-6", "print(Leisure.build(LeisureType.PLAZA, 1, 2))").ShouldSucceedPrinting("true");
        city.Housing.BuildingCount = 21;
        city.Grid.Sync(city);

        LeisureScript.Run(city, "AC-6 remove", "print(Leisure.remove(1, 2))").ShouldSucceedPrinting("true");
        city.Housing.BuildingCount = 22;
        city.Grid.Sync(city);

        Assert.Empty(CellsOf(city.Grid, Plaza));
        Assert.Equal([.. LeisureScript.TwentyHouses, new GridCell(-2, -2), new GridCell(1, 2)], CellsOf(city.Grid, Housing));
    }

    /// <summary>A2: no fill-order building of any module takes a leisure cell (a house, a shop and a hospital here).</summary>
    [Fact]
    public void A2_no_fill_order_building_ever_takes_a_leisure_cell()
    {
        var city = LeisureScript.City(budget: 3000);
        LeisureScript.Build(city, ("PARK", 0, 0), ("PLAZA", -1, 0));
        city.Housing.BuildingCount = 1;
        city.Commercial.BuildingCount = 1;
        city.Health.BuildingCount = 1;
        city.Grid.Sync(city);

        Assert.Equal([new GridCell(0, 0)], CellsOf(city.Grid, Park));
        Assert.Equal([new GridCell(-1, 0)], CellsOf(city.Grid, Plaza));
        Assert.Equal([new GridCell(0, -1)], CellsOf(city.Grid, Housing));
        Assert.Equal([new GridCell(1, 0)], CellsOf(city.Grid, Commercial));
        Assert.Equal([new GridCell(0, 1)], CellsOf(city.Grid, Health));
    }

    /// <summary>A1 "placed buildings never move": a place built among placed houses moves none.</summary>
    [Fact]
    public void A2_a_place_built_among_placed_houses_moves_none()
    {
        var city = LeisureScript.City(houses: 20, budget: 1500);
        city.Grid.Sync(city);

        LeisureScript.Build(city, ("SPORTS_COURT", 1, 2));
        city.Grid.Sync(city);

        Assert.Equal(LeisureScript.TwentyHouses, CellsOf(city.Grid, Housing));
        Assert.Equal([new GridCell(1, 2)], CellsOf(city.Grid, SportsCourt));
    }

    /// <summary>
    /// A2: a cell holding a leisure place is taken for every rule that looks for a free cell: Telecom.expand() does not put a
    /// tower there. One house on (0, 0); a plaza on (0, -1), the cell expand() would pick, sends the tower to (-1, 0).
    /// </summary>
    [Fact]
    public void A2_Telecom_expand_does_not_put_a_tower_on_a_leisure_cell()
    {
        var city = LeisureScript.City(houses: 1, budget: 2300);
        LeisureScript.Build(city, ("PLAZA", 0, -1));

        Script.Run(Script.Listing("import Telecom", "print(Telecom.expand())"), City.Options(city), "046 A2 Telecom.expand")
            .ShouldSucceedPrinting("true");

        Assert.Equal([new GridCell(-1, 0)], city.Telecom.Towers.ToArray());
    }

    /// <summary>
    /// A2 with spec 037 A4 (added at VERIFY): towers and leisure places share the "chosen cells" of the grid, but removing
    /// one never takes the other off its cell. A tower on (5, 5) and a plaza on (6, 6); the plaza goes, the tower stays;
    /// then the tower goes and a park built meanwhile on (7, 7) stays, and the freed cells are free again.
    /// </summary>
    [Fact]
    public void A2_removing_a_place_leaves_the_tower_and_removing_the_tower_leaves_the_places()
    {
        var city = LeisureScript.City(budget: 10000);
        Script.Run(Script.Listing("import Telecom", "print(Telecom.build_tower(5, 5))"), City.Options(city), "046 A2 tower")
            .ShouldSucceedPrinting("true");
        LeisureScript.Build(city, ("PLAZA", 6, 6));
        city.Grid.Sync(city);

        LeisureScript.Run(city, "046 A2 remove plaza", "print(Leisure.remove(6, 6))").ShouldSucceedPrinting("true");
        city.Grid.Sync(city);
        Assert.Equal([new GridCell(5, 5)], CellsOf(city.Grid, TelecomTower));
        Assert.Empty(CellsOf(city.Grid, Plaza));

        LeisureScript.Build(city, ("PARK", 7, 7));
        Script.Run(Script.Listing("import Telecom", "print(Telecom.remove_tower(5, 5))"), City.Options(city), "046 A2 remove tower")
            .ShouldSucceedPrinting("true");
        city.Grid.Sync(city);
        Assert.Empty(CellsOf(city.Grid, TelecomTower));
        Assert.Equal([new GridCell(7, 7)], CellsOf(city.Grid, Park));
        Assert.Equal(0, city.Grid.UnplacedCount(Park));
        Assert.Equal(0, city.Grid.UnplacedCount(TelecomTower));

        LeisureScript.Run(city, "046 A2 rebuild", "print(Leisure.build(LeisureType.SPORTS_COURT, 5, 5), Leisure.build(LeisureType.PLAZA, 6, 6))")
            .ShouldSucceedPrinting("true true");
        city.Grid.Sync(city);
        Assert.Equal([new GridCell(5, 5)], CellsOf(city.Grid, SportsCourt));
        Assert.Equal([new GridCell(6, 6)], CellsOf(city.Grid, Plaza));
    }

    /// <summary>A2: the first-free-cell placement of the services of specs 039 to 043 skips leisure cells (a fire station here).</summary>
    [Fact]
    public void A2_a_fire_station_placed_on_the_first_free_cell_skips_a_leisure_cell()
    {
        var city = LeisureScript.City(budget: 1500);
        LeisureScript.Build(city, ("PARK", 0, 0));
        city.Emergency.BuildingCount = 1;
        city.Grid.Sync(city);

        Assert.Equal([new GridCell(0, -1)], CellsOf(city.Grid, FireStation));
        Assert.Equal([new GridCell(0, 0)], CellsOf(city.Grid, Park));
    }

    /// <summary>A3: leisure places ignore districts; a house zoned to a district never takes a place's cell there either.</summary>
    [Fact]
    public void A3_a_place_inside_a_housing_district_keeps_its_cell()
    {
        var city = LeisureScript.City(budget: 1500);
        Assert.True(city.Administration.CreateDistrict("Homes", 5, 5, 6, 5, ZoneType.Housing));
        LeisureScript.Build(city, ("PARK", 5, 5));
        city.Housing.BuildingCount = 2;
        city.Grid.Sync(city);

        Assert.Equal([new GridCell(5, 5)], CellsOf(city.Grid, Park));
        Assert.Contains(new GridCell(6, 5), CellsOf(city.Grid, Housing));
        Assert.DoesNotContain(new GridCell(5, 5), CellsOf(city.Grid, Housing));
    }

    // ---- A4: synced at the start of every Leisure method ----

    [Theory]
    [InlineData("print(Leisure.build(LeisureType.PARK, 9, 9))", "true")]
    [InlineData("print(Leisure.remove(9, 9))", "false")]
    [InlineData("print(Leisure.expand(LeisureType.PARK))", "true")]
    [InlineData("print(Leisure.contract(LeisureType.PARK))", "false")]
    [InlineData("print(Leisure.count(LeisureType.PARK))", "0")]
    [InlineData("print(Leisure.cost(LeisureType.PARK))", "1500")]
    [InlineData("print(Leisure.radius(LeisureType.PARK))", "5")]
    public void A4_every_Leisure_method_syncs_the_city_grid_first(string line, string printed)
    {
        var city = LeisureScript.City(houses: 3, budget: 1500);
        Assert.Empty(city.Grid.Buildings);

        LeisureScript.Run(city, $"A4 {line}", line).ShouldSucceedPrinting(printed);

        Assert.Equal([new GridCell(0, 0), new GridCell(0, -1), new GridCell(-1, 0)], CellsOf(city.Grid, Housing));
    }

    // ---- D1, AC-33: a place's block gets streets ----

    /// <summary>
    /// D1 / spec 053: a place's 2 x 2 block counts as built from the frame it is placed. A park on (4, -3) is in block (2, -2)
    /// (cells (4, -4) to (5, -3)): 8 segments on lines x = 4, x = 6, z = -4, z = -2 and a crossing on each corner.
    /// </summary>
    [Fact]
    public void AC33_D1_a_places_block_is_built_and_framed_by_its_8_segments_and_4_crossings()
    {
        var city = LeisureScript.City(houses: 20, budget: 1500);
        city.Grid.Sync(city);
        var houses = CellsOf(city.Grid, Housing);
        var segmentsBefore = CityStreets.Segments(houses).ToHashSet();
        var crossingsBefore = CityStreets.Crossings(houses).ToHashSet();

        LeisureScript.Build(city, ("PARK", 4, -3));
        city.Grid.Sync(city);

        var added = CityStreets.Segments(city.Grid).Where(segment => !segmentsBefore.Contains(segment)).ToHashSet();
        StreetSegment[] expected =
        [
            new(new GridCorner(4, -4), new GridCorner(4, -3)), new(new GridCorner(4, -3), new GridCorner(4, -2)),
            new(new GridCorner(6, -4), new GridCorner(6, -3)), new(new GridCorner(6, -3), new GridCorner(6, -2)),
            new(new GridCorner(4, -4), new GridCorner(5, -4)), new(new GridCorner(5, -4), new GridCorner(6, -4)),
            new(new GridCorner(4, -2), new GridCorner(5, -2)), new(new GridCorner(5, -2), new GridCorner(6, -2)),
        ];
        Assert.Equal(expected.ToHashSet(), added);
        Assert.Equal(segmentsBefore.Count + 8, CityStreets.Segments(city.Grid).Count);

        // A crossing on each corner of the block; (4, -2) is already a corner of the starting city's block (1, -1).
        var crossings = CityStreets.Crossings(city.Grid).ToHashSet();
        Assert.Superset(new HashSet<GridCorner> { new(4, -4), new(6, -4), new(4, -2), new(6, -2) }, crossings);
        var addedCrossings = crossings.Where(corner => !crossingsBefore.Contains(corner)).ToHashSet();
        Assert.Equal(new HashSet<GridCorner> { new(4, -4), new(6, -4), new(6, -2) }, addedCrossings);
    }

    /// <summary>AC-33: the streets go when the block empties again.</summary>
    [Fact]
    public void AC33_after_the_place_is_removed_the_streets_are_those_of_the_houses_again()
    {
        var city = LeisureScript.City(houses: 20, budget: 1500);
        city.Grid.Sync(city);
        var before = CityStreets.Segments(city.Grid).ToHashSet();

        LeisureScript.Build(city, ("PARK", 4, -3));
        LeisureScript.Run(city, "AC-33 remove", "print(Leisure.remove(4, -3))").ShouldSucceedPrinting("true");
        city.Grid.Sync(city);

        Assert.Equal(before, CityStreets.Segments(city.Grid).ToHashSet());
    }
}
