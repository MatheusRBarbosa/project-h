using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.NaturalEvents;

// Spec 049 - Natural events, gap tests written at VERIFY. They check what the RED tests did not reach in the implementation:
// the grid after a collapse once it is synced again (B2 step 1: "So the next CityGrid.Sync neither rebuilds it on its cell
// nor drops another plant's entry"), and that a chosen cell freed by a collapse can be chosen again (B2 step 1: "its cell is
// free").

/// <summary>Spec 049 B2 step 1, AC-9, AC-10 and AC-A2: the grid after collapses, synced again.</summary>
public class NaturalEventsVerifyTests
{
    private static CityState OnTheGrid(int houses, Action<CityState>? more = null)
    {
        var city = City.Make(c =>
        {
            c.Population.Count = 0;
            c.Population.Growth = 0;
            c.Housing.BuildingCount = houses;
            c.Economy.Budget = 100000;
            more?.Invoke(c);
        });
        city.Grid.Sync(city);
        return city;
    }

    private static int Placed(CityState city, BuildingType type) => city.Grid.Buildings.Count(building => building.Type == type);

    private static string Kinds(CityState city) => string.Join(" ", city.Grid.Buildings.Select(building => $"{building.Type}@{building.Cell}"));

    /// <summary>
    /// B2 step 1: 20 houses, then 2 shops, 2 workshops and 1 plant placed by the fill order, Strike 3
    /// (round(25 x 9 / 100) = 2 collapses), the draws taking the first shop (21 of 25) then the first house (1 of 24). After
    /// the Step and a CityGrid.Sync, the grid holds exactly what the counts say, the two cells stay free, and every other
    /// building is on the cell it had.
    /// </summary>
    [Fact]
    public void B2_after_collapses_a_new_sync_keeps_every_other_building_on_its_cell_and_the_freed_cells_empty()
    {
        var city = OnTheGrid(20, c =>
        {
            c.Commercial.BuildingCount = 2;
            c.Industry.BuildingCount = 2;
            c.Utilities.PlantCount = 1;
        });
        var before = city.Grid.Buildings.ToList();
        Assert.Equal(25, before.Count);
        Assert.Equal(BuildingType.Commercial, before[20].Type);
        var firstShop = before[20];
        var firstHouse = before[0];

        CitySimulation.ScheduleEarthquake(city, 3);
        new CitySimulation(new Draws().Answer(1, 25, 21).Answer(1, 24, 1)).Step(city);
        Assert.Equal(2, city.NaturalEvents.BuildingsLost);

        city.Grid.Sync(city);

        Assert.Equal(19, Placed(city, BuildingType.Housing));
        Assert.Equal(1, Placed(city, BuildingType.Commercial));
        Assert.Equal(2, Placed(city, BuildingType.Industry));
        Assert.Equal(1, Placed(city, BuildingType.UtilityPlant));
        var expected = before.Where(building => building != firstShop && building != firstHouse).ToHashSet();
        Assert.True(expected.SetEquals(city.Grid.Buildings), $"After the Sync the grid moved a building: {Kinds(city)}.");
    }

    /// <summary>
    /// B2 step 1 with AC-A2: the plant on chosen cell A collapses; the code then builds a plant on A again. The build is
    /// accepted (A is free) and after CityGrid.Sync a plant stands on A and on B.
    /// </summary>
    [Fact]
    public void B2_ACA2_a_chosen_cell_freed_by_a_collapse_can_be_chosen_again()
    {
        var a = new GridCell(10, 10);
        var b = new GridCell(-10, -10);
        var city = OnTheGrid(20);
        Script.Run(
                Script.Listing("import Utilities", $"print(Utilities.build_plant({a.X}, {a.Z}), Utilities.build_plant({b.X}, {b.Z}))"),
                City.Options(city),
                "049 verify plants on A and B")
            .ShouldSucceedPrinting("true true");
        city.Grid.Sync(city);
        Assert.Equal(new PlacedBuilding(BuildingType.UtilityPlant, a), city.Grid.Buildings[20]);

        CitySimulation.ScheduleEarthquake(city, 1);
        new CitySimulation(new Draws().Answer(1, 22, 21)).Step(city);
        Assert.Equal(1, city.Utilities.PlantCount);

        Script.Run(
                Script.Listing("import Utilities", $"print(Utilities.build_plant({a.X}, {a.Z}))"),
                City.Options(city),
                "049 verify plant on A again")
            .ShouldSucceedPrinting("true");
        city.Grid.Sync(city);

        Assert.Equal(2, city.Utilities.PlantCount);
        Assert.Contains(new PlacedBuilding(BuildingType.UtilityPlant, a), city.Grid.Buildings);
        Assert.Contains(new PlacedBuilding(BuildingType.UtilityPlant, b), city.Grid.Buildings);
        Assert.Equal(2, Placed(city, BuildingType.UtilityPlant));
    }
}
