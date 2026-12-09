using ProjectH.Scripting.API;
using ProjectH.Scripting.Tests.Utilities;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 035 "Plants on the grid" (E1, amended by D-116) on the public contract <see cref="CityGrid"/> and the script
/// method build_plant(): the cell of AC-19 (the City stage's part is in Game/UtilitiesGameTests.cs), AC-28 and AC-29.
///
/// As the spec says: "Sync" is <c>CityGrid.Sync</c> on a new 41 x 41 grid; fill order is that of spec 026 (the starting
/// 20 houses take the first 20 cells, so the 21st cell, (1, 2), is free). A plant keeps a Chebyshev distance of at least
/// PlantHouseDistance (2) from every house: no house on the 8 cells around it; it may stand next to any other building.
/// Until spec 037, build_plant() decides on the layout a fresh CityGrid synced from the city would have.
/// </summary>
public class UtilityPlantPlacementTests
{
    private static CityState Counts(int houses, int shops = 0, int workshops = 0, int hospitals = 0, int plants = 0) => City.Make(city =>
    {
        city.Housing.BuildingCount = houses;
        city.Commercial.BuildingCount = shops;
        city.Industry.BuildingCount = workshops;
        city.Health.BuildingCount = hospitals;
        city.Utilities.PlantCount = plants;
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

    private static int Chebyshev(GridCell a, GridCell b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Z - b.Z));

    // ---- E1: the type ----

    /// <summary>Restated by spec 037 (Contract): BuildingType.TelecomTower comes after UtilityPlant. Restated by spec 039 (Contract): Office after TelecomTower. Restated by spec 040 (Contract): PoliceStation and Prison after Office. Restated by spec 041 (Contract): FireStation after Prison. Restated by spec 043 (Contract): School, HighSchool and University after FireStation. Restated by spec 046 (Contract): Park, SportsCourt and Plaza after University. Restated by spec 047 (Contract): CleaningStation after Plaza. Restated by spec 048 (Contract): Attraction and Hotel after CleaningStation.</summary>
    [Fact]
    public void E1_BuildingType_lists_the_utility_plant_after_Health()
        => Assert.Equal(["Housing", "Commercial", "Industry", "Health", "UtilityPlant", "UtilityStorage", "TelecomTower", "Office", "PoliceStation", "Prison", "FireStation", "School", "HighSchool", "University", "ResearchCentre", "Park", "SportsCourt", "Plaza", "CleaningStation", "Attraction", "Hotel", "IndustryIntermediate", "IndustryHighTech"], Enum.GetNames<BuildingType>()); // restated by spec 050 (Contract): the two upper-tier workshops are added last (their placing order is CityGrid's, G1); changed by spec 036 (Contract): UtilityStorage right after UtilityPlant; changed by spec 060 (C1): ResearchCentre right after University

    [Fact]
    public void E1_a_new_grid_has_no_plant_placed_or_unplaced()
    {
        var grid = new CityGrid();

        Assert.Equal(0, grid.PlacedCount(UtilityPlant));
        Assert.Equal(0, grid.UnplacedCount(UtilityPlant));
    }

    // ---- AC-19 (the cell) ----

    [Fact]
    public void AC19_with_the_starting_20_houses_the_plant_stands_on_cell_2_3()
    {
        var grid = new CityGrid();

        Assert.True(grid.Sync(Counts(houses: 20, plants: 1)));

        ShouldStandOn(grid, UtilityPlant, "20 houses and 1 plant", new GridCell(2, 3));
        ShouldStandOn(grid, Housing, "20 houses and 1 plant", CityGrid.FillOrder(41).Take(20).ToArray());
    }

    /// <summary>AC-19 as the stage gets it: the plant counted by build_plant() and then synced, on a grid that held the 20 houses first.</summary>
    [Fact]
    public void AC19_build_plant_on_the_starting_city_then_Sync_puts_the_plant_on_2_3_and_leaves_the_houses()
    {
        var city = Counts(houses: 20);
        city.Economy.Budget = 10000;
        var grid = new CityGrid();
        grid.Sync(city);
        var houses = CellsOf(grid, Housing);

        UtilitiesScript.Run(city, "AC-19 build_plant", "print(Utilities.build_plant())", "print(Economy.budget)")
            .ShouldSucceedPrinting("true", "8000");
        Assert.True(grid.Sync(city), "Sync after build_plant() changed nothing.");

        ShouldStandOn(grid, UtilityPlant, "After build_plant() on the starting city", new GridCell(2, 3));
        Assert.Equal(houses, CellsOf(grid, Housing));
    }

    // ---- AC-28 ----

    [Fact]
    public void AC28_raising_the_houses_to_40_leaves_every_cell_from_1_2_to_3_4_without_a_house()
    {
        var city = Counts(houses: 20, plants: 1);
        var grid = new CityGrid();
        grid.Sync(city);
        ShouldStandOn(grid, UtilityPlant, "Setup: 20 houses and 1 plant", new GridCell(2, 3));

        city.Housing.BuildingCount = 40;
        grid.Sync(city);

        Assert.Equal(40, grid.PlacedCount(Housing));
        var near = CellsOf(grid, Housing).Where(cell => cell.X is >= 1 and <= 3 && cell.Z is >= 2 and <= 4).ToArray();
        Assert.True(near.Length == 0, $"Houses stand next to the plant on (2, 3): {Show(near)}.");
        ShouldStandOn(grid, UtilityPlant, "After raising the houses to 40", new GridCell(2, 3));
    }

    /// <summary>D-116: houses placed by the fill order skip every free cell closer than 2 to a plant.</summary>
    [Fact]
    public void AC28_D116_houses_placed_after_a_plant_on_0_0_skip_its_8_neighbours()
    {
        var city = Counts(houses: 0, plants: 1);
        var grid = new CityGrid();
        grid.Sync(city);
        ShouldStandOn(grid, UtilityPlant, "Setup: 1 plant on an empty grid", new GridCell(0, 0));

        city.Housing.BuildingCount = 5;
        grid.Sync(city);

        ShouldStandOn(grid, Housing, "5 houses after a plant on (0, 0)",
            new GridCell(0, -2), new GridCell(-2, 0), new GridCell(2, 0), new GridCell(0, 2), new GridCell(-1, -2));
    }

    /// <summary>D-116 on a bigger city: no house is ever within 1 cell of any plant, whatever the order of the syncs.</summary>
    [Fact]
    public void AC28_D116_no_house_stands_within_1_cell_of_a_plant()
    {
        var city = Counts(houses: 20, plants: 3);
        var grid = new CityGrid();
        grid.Sync(city);
        city.Housing.BuildingCount = 300;
        grid.Sync(city);

        var plants = CellsOf(grid, UtilityPlant);
        Assert.Equal(3, plants.Length);
        var problems = CellsOf(grid, Housing)
            .SelectMany(house => plants.Where(plant => Chebyshev(house, plant) < 2).Select(plant => $"house ({house.X}, {house.Z}) next to plant ({plant.X}, {plant.Z})"))
            .ToArray();
        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    /// <summary>D-116 with districts: houses that go to a housing district skip the plant's 8 neighbours there too.</summary>
    [Fact]
    public void AC28_D116_houses_placed_in_a_district_skip_the_8_neighbours_of_a_plant()
    {
        var city = Counts(houses: 0, plants: 1);
        Assert.True(city.Administration.CreateDistrict("Homes", -3, -3, 3, 3, ZoneType.Housing));
        var grid = new CityGrid();
        grid.Sync(city);
        ShouldStandOn(grid, UtilityPlant, "Setup: 1 plant in a housing district", new GridCell(0, 0));

        city.Housing.BuildingCount = 5;
        grid.Sync(city);

        ShouldStandOn(grid, Housing, "5 houses in the district after a plant on (0, 0)",
            new GridCell(0, -2), new GridCell(-2, 0), new GridCell(2, 0), new GridCell(0, 2), new GridCell(-1, -2));
    }

    /// <summary>D-116 keeps a plant away from the houses that stand: once a plant is removed, houses may take its neighbours.</summary>
    [Fact]
    public void AC28_D116_after_a_plant_is_removed_houses_may_stand_next_to_where_it_was()
    {
        var city = Counts(houses: 0, plants: 1);
        var grid = new CityGrid();
        grid.Sync(city);
        ShouldStandOn(grid, UtilityPlant, "Setup: 1 plant on an empty grid", new GridCell(0, 0));

        city.Utilities.PlantCount = 0;
        grid.Sync(city);
        city.Housing.BuildingCount = 2;
        grid.Sync(city);

        ShouldStandOn(grid, Housing, "2 houses after the plant on (0, 0) was removed", new GridCell(0, 0), new GridCell(0, -1));
    }

    /// <summary>D-116 counts the houses that stand: once houses are removed, a plant may take their cells' neighbours.</summary>
    [Fact]
    public void AC19_D116_after_the_houses_are_removed_a_plant_takes_the_first_cell()
    {
        var city = Counts(houses: 20);
        var grid = new CityGrid();
        grid.Sync(city);

        city.Housing.BuildingCount = 0;
        grid.Sync(city);
        city.Utilities.PlantCount = 1;
        grid.Sync(city);

        ShouldStandOn(grid, UtilityPlant, "1 plant after the 20 houses were removed", new GridCell(0, 0));
    }

    // ---- AC-29 ----

    [Fact]
    public void AC29_with_1677_houses_build_plant_returns_false_and_changes_nothing()
    {
        var city = Counts(houses: 1677);
        city.Economy.Budget = 5000;

        UtilitiesScript.Run(city, "AC-29", "print(Utilities.build_plant())", "print(Utilities.plant_count, Economy.budget)")
            .ShouldSucceedPrinting("false", "0 5000");

        Assert.Equal(0, city.Utilities.PlantCount);
        Assert.Equal(5000, city.Economy.Budget);
        Assert.False(city.Utilities.SelfSupplied, "build_plant() that found no cell turned self_supplied true.");
    }

    /// <summary>Only meaningful with AC-29: with room left far from the houses (the grid's corners), build_plant() succeeds.</summary>
    [Fact]
    public void AC29_with_enough_money_and_a_free_cell_away_from_houses_build_plant_returns_true()
    {
        var city = Counts(houses: 1000);
        city.Economy.Budget = 5000;

        UtilitiesScript.Run(city, "AC-29 room", "print(Utilities.build_plant())").ShouldSucceedPrinting("true");
        Assert.Equal(1, city.Utilities.PlantCount);
    }

    [Fact]
    public void AC29_E1_a_plant_set_by_count_with_no_cell_that_fits_is_counted_but_not_drawn()
    {
        var grid = new CityGrid();
        grid.Sync(Counts(houses: 1677, plants: 1));

        Assert.Equal(1677, grid.PlacedCount(Housing));
        Assert.Equal(0, grid.PlacedCount(UtilityPlant));
        Assert.Equal(1, grid.UnplacedCount(UtilityPlant));
        Assert.DoesNotContain(grid.Buildings, building => building.Type == UtilityPlant);
    }

    // ---- E1: placing and removing ----

    /// <summary>E1 "inside or outside any district, as hospitals do".</summary>
    [Fact]
    public void E1_a_plant_ignores_districts()
    {
        var city = Counts(houses: 0, plants: 1);
        Assert.True(city.Administration.CreateDistrict("Homes", -1, -1, 1, 1, ZoneType.Housing));
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, UtilityPlant, "1 plant, a housing-only district on (-1, -1) to (1, 1)", new GridCell(0, 0));
    }

    /// <summary>Settled 2026-11-27: a plant keeps its distance from houses only; it may stand next to a shop, a hospital or another plant.</summary>
    [Fact]
    public void E1_a_plant_may_stand_next_to_shops_hospitals_and_other_plants()
    {
        var grid = new CityGrid();

        grid.Sync(Counts(houses: 0, shops: 1, hospitals: 1, plants: 2));

        ShouldStandOn(grid, Commercial, "1 shop, 1 hospital, 2 plants", new GridCell(0, 0));
        ShouldStandOn(grid, Health, "1 shop, 1 hospital, 2 plants", new GridCell(0, -1));
        ShouldStandOn(grid, UtilityPlant, "1 shop, 1 hospital, 2 plants", new GridCell(-1, 0), new GridCell(1, 0));
    }

    [Fact]
    public void E1_removing_a_plant_takes_the_most_recently_placed_one()
    {
        var city = Counts(houses: 0, plants: 2);
        var grid = new CityGrid();
        grid.Sync(city);
        ShouldStandOn(grid, UtilityPlant, "Setup: 2 plants", new GridCell(0, 0), new GridCell(0, -1));

        city.Utilities.PlantCount = 1;
        Assert.True(grid.Sync(city), "Sync after the plant count dropped changed nothing.");

        ShouldStandOn(grid, UtilityPlant, "After the plant count dropped to 1", new GridCell(0, 0));
    }

    [Fact]
    public void E1_Sync_follows_plant_count_and_says_when_it_changed_something()
    {
        var city = Counts(houses: 0);
        var grid = new CityGrid();
        grid.Sync(city);

        city.Utilities.PlantCount = 1;
        Assert.True(grid.Sync(city), "Sync after the plant count rose changed nothing.");
        Assert.False(grid.Sync(city), "A second Sync with the same counts changed something.");
        Assert.Equal(1, grid.PlacedCount(UtilityPlant));
    }

    /// <summary>E1 "placed after hospitals": in one Sync, every other type is placed first.</summary>
    [Fact]
    public void E1_in_one_Sync_the_plant_is_placed_after_the_hospital()
    {
        var grid = new CityGrid();

        grid.Sync(Counts(houses: 0, hospitals: 1, plants: 1));

        Assert.Equal([Health, UtilityPlant], grid.Buildings.Select(building => building.Type).ToArray());
        ShouldStandOn(grid, Health, "1 hospital, 1 plant", new GridCell(0, 0));
        ShouldStandOn(grid, UtilityPlant, "1 hospital, 1 plant", new GridCell(0, -1));
    }
}
