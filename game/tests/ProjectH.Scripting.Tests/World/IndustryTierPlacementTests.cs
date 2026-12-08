using ProjectH.Scripting.API;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 050 G1 (and F: "ZoneType.INDUSTRY allows every tier"), on the public contract <see cref="CityGrid"/>: "A new workshop
/// is placed like today's, in a district that allows ZoneType.INDUSTRY, else on the first free cell outside every district
/// ... In the grid's placing order the upper tiers come right after the basic workshops and before hospitals: one sync that
/// places workshops of several tiers places the basic ones first, then the intermediate, then the high-tech. That order is
/// also their order in Grid.Buildings ... contract(tier) removes the most recently placed workshop of that tier and leaves
/// no ruin (spec 065 R3). The buildings follow the three counts."
///
/// "Placed like today's" is checked against today's workshops: the cells the upper tiers take are those basic workshops take
/// in the same city. Fill order is that of spec 026: (0, 0); (0, -1), (-1, 0), (1, 0), (0, 1); ...
/// </summary>
public class IndustryTierPlacementTests
{
    private static CityState Counts(int houses = 0, int shops = 0, int basic = 0, int intermediate = 0, int highTech = 0, int hospitals = 0)
        => City.Make(city =>
        {
            city.Housing.BuildingCount = houses;
            city.Commercial.BuildingCount = shops;
            city.Industry.BuildingCount = basic;
            city.Industry.IntermediateBuildingCount = intermediate;
            city.Industry.HighTechBuildingCount = highTech;
            city.Health.BuildingCount = hospitals;
        });

    private static string Show(IEnumerable<PlacedBuilding> buildings)
        => "[" + string.Join(", ", buildings.Select(building => $"{building.Type} ({building.Cell.X}, {building.Cell.Z})")) + "]";

    private static GridCell[] CellsOf(CityGrid grid, BuildingType type)
        => grid.Buildings.Where(building => building.Type == type).Select(building => building.Cell).ToArray();

    private static void Create(CityState city, string name, int x1, int z1, int x2, int z2, params ZoneType[] zones)
        => Assert.True(city.Administration.CreateDistrict(name, x1, z1, x2, z2, zones), $"Setup: CreateDistrict(\"{name}\") returned false.");

    // ---- The placing order ----

    [Fact]
    public void G1_one_sync_places_shops_then_basic_intermediate_and_high_tech_workshops_then_hospitals_on_the_first_free_cells()
    {
        var city = Counts(shops: 1, basic: 1, intermediate: 1, highTech: 1, hospitals: 1);

        Assert.True(city.Grid.Sync(city), "Sync of a shop, three workshops and a hospital reported no change.");

        var order = CityGrid.FillOrder(41);
        PlacedBuilding[] expected =
        [
            new(Commercial, order[0]), new(Industry, order[1]), new(IndustryIntermediate, order[2]), new(IndustryHighTech, order[3]),
            new(Health, order[4]),
        ];
        Assert.True(city.Grid.Buildings.SequenceEqual(expected), $"Grid.Buildings is {Show(city.Grid.Buildings)}, expected {Show(expected)}.");
    }

    /// <summary>G1: "places the basic ones first, then the intermediate, then the high-tech", whatever the counts.</summary>
    [Fact]
    public void G1_two_high_tech_two_intermediate_and_one_basic_in_one_sync_are_placed_B_I_I_H_H()
    {
        var city = Counts(basic: 1, intermediate: 2, highTech: 2);

        city.Grid.Sync(city);

        Assert.Equal([Industry, IndustryIntermediate, IndustryIntermediate, IndustryHighTech, IndustryHighTech], city.Grid.Buildings.Select(b => b.Type).ToArray());
        Assert.Equal(2, city.Grid.PlacedCount(IndustryIntermediate));
        Assert.Equal(2, city.Grid.PlacedCount(IndustryHighTech));
        Assert.Equal(1, city.Grid.PlacedCount(Industry));
    }

    /// <summary>G1 "The buildings follow the three counts": a workshop added between syncs is placed at the next Sync, after the others.</summary>
    [Fact]
    public void G1_an_upper_tier_workshop_added_between_syncs_takes_the_next_free_cell()
    {
        var city = Counts(houses: 20);
        city.Grid.Sync(city);

        city.Industry.HighTechBuildingCount = 1;
        Assert.True(city.Grid.Sync(city), "Sync after HighTechBuildingCount 1 reported no change.");

        Assert.Equal(21, city.Grid.Buildings.Count);
        Assert.Equal(new PlacedBuilding(IndustryHighTech, new GridCell(1, 2)), city.Grid.Buildings[20]);
    }

    // ---- Placed like today's workshops (districts) ----

    public static TheoryData<string> Layouts() => new() { "none", "Fabricas allows INDUSTRY", "Casas allows HOUSING", "Mixed allows HOUSING and INDUSTRY" };

    private static void Lay(CityState city, string layout)
    {
        switch (layout)
        {
            case "Fabricas allows INDUSTRY":
                Create(city, "Fabricas", 10, 0, 11, 0, ZoneType.Industry);
                break;
            case "Casas allows HOUSING":
                Create(city, "Casas", -2, -2, 2, 2, ZoneType.Housing);
                break;
            case "Mixed allows HOUSING and INDUSTRY":
                Create(city, "Mixed", 3, 3, 4, 4, ZoneType.Housing, ZoneType.Industry);
                break;
        }
    }

    /// <summary>
    /// G1, F: 2 houses and 1 workshop of each tier take the cells 2 houses and 3 basic workshops take in the same city:
    /// inside a district allowing INDUSTRY first, else outside every district.
    /// </summary>
    [Theory]
    [MemberData(nameof(Layouts))]
    public void G1_upper_tier_workshops_take_the_cells_basic_workshops_would_take(string layout)
    {
        var basic = Counts(houses: 2, basic: 3);
        Lay(basic, layout);
        basic.Grid.Sync(basic);
        var cells = CellsOf(basic.Grid, Industry);
        Assert.True(cells.Length == 3, $"Setup ({layout}): 3 basic workshops placed on {cells.Length} cells.");

        var tiers = Counts(houses: 2, basic: 1, intermediate: 1, highTech: 1);
        Lay(tiers, layout);
        tiers.Grid.Sync(tiers);

        var actual = new[] { CellsOf(tiers.Grid, Industry), CellsOf(tiers.Grid, IndustryIntermediate), CellsOf(tiers.Grid, IndustryHighTech) }
            .Select(found => found.Length == 1 ? $"({found[0].X}, {found[0].Z})" : $"{found.Length} cells")
            .ToArray();
        Assert.Equal(cells.Select(cell => $"({cell.X}, {cell.Z})").ToArray(), actual);
    }

    // ---- contract(tier): the most recent of that tier, no ruin ----

    [Fact]
    public void G1_lowering_a_tiers_count_removes_its_most_recently_placed_workshop_and_leaves_no_ruin()
    {
        var city = Counts(intermediate: 1);
        city.Grid.Sync(city);
        var first = CellsOf(city.Grid, IndustryIntermediate).Single();
        city.Industry.BuildingCount = 1;
        city.Industry.HighTechBuildingCount = 1;
        city.Grid.Sync(city);
        city.Industry.IntermediateBuildingCount = 2;
        city.Grid.Sync(city);
        var cells = CellsOf(city.Grid, IndustryIntermediate);
        Assert.True(cells.Length == 2 && cells[0] == first, $"Setup: the intermediate workshops stand on {string.Join(" ", cells)}.");
        var second = cells[1];
        var basic = CellsOf(city.Grid, Industry).Single();
        var highTech = CellsOf(city.Grid, IndustryHighTech).Single();

        city.Industry.IntermediateBuildingCount = 1;
        Assert.True(city.Grid.Sync(city), "Sync after IntermediateBuildingCount 2 -> 1 reported no change.");

        Assert.Equal([first], CellsOf(city.Grid, IndustryIntermediate));
        Assert.Equal([basic], CellsOf(city.Grid, Industry));
        Assert.Equal([highTech], CellsOf(city.Grid, IndustryHighTech));
        Assert.False(city.Grid.Buildings.Any(building => building.Cell == second), $"Something still stands on ({second.X}, {second.Z}).");
        Assert.Empty(city.Grid.Ruins);
    }

    /// <summary>G1 with spec 065 R3: removing a workshop of one tier does not touch another tier's, and its cell is taken again first.</summary>
    [Fact]
    public void G1_a_high_tech_workshop_removed_frees_its_cell_for_the_next_workshop()
    {
        var city = Counts(houses: 5, basic: 1, highTech: 1);
        city.Grid.Sync(city);
        var cell = CellsOf(city.Grid, IndustryHighTech).Single();

        city.Industry.HighTechBuildingCount = 0;
        city.Grid.Sync(city);
        Assert.Empty(CellsOf(city.Grid, IndustryHighTech));
        Assert.Empty(city.Grid.Ruins);

        city.Industry.IntermediateBuildingCount = 1;
        city.Grid.Sync(city);
        Assert.Equal([cell], CellsOf(city.Grid, IndustryIntermediate));
    }
}
