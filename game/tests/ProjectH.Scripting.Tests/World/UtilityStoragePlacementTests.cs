using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Utilities;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 036 C1 (and the Contract "CityGrid.Sync reads state.Utilities.StorageCount"): a utility storage building is a
/// building type of its own, placed in fill order right after utility plants (before offices), one cell each, ignoring
/// districts, with no distance from houses. On a chosen cell (spec 056) it is in StorageModuleTests (AC-4, AC-21).
/// "Sync" is <see cref="CityGrid.Sync"/> on a new grid of the default size; counts are set by the host.
/// </summary>
public class UtilityStoragePlacementTests
{
    private static CityState Counts(int houses = 0, int plants = 0, int storages = 0, int offices = 0, int hospitals = 0, int fireStations = 0)
        => City.Make(city =>
        {
            city.Housing.BuildingCount = houses;
            city.Utilities.PlantCount = plants;
            city.Utilities.StorageCount = storages;
            city.Offices.BuildingCount = offices;
            city.Health.BuildingCount = hospitals;
            city.Emergency.BuildingCount = fireStations;
        });

    private static GridCell[] CellsOf(CityGrid grid, BuildingType type)
        => grid.Buildings.Where(building => building.Type == type).Select(building => building.Cell).ToArray();

    private static IReadOnlyList<GridCell> Order => CityGrid.FillOrder(CityGrid.DefaultSize);

    [Fact]
    public void C1_Sync_places_one_storage_per_StorageCount_on_cells_of_its_own()
    {
        var city = Counts(storages: 3);
        var grid = new CityGrid();

        Assert.True(grid.Sync(city), "Sync of 3 storages on a new grid reported no change.");

        Assert.Equal(Order.Take(3).ToArray(), CellsOf(grid, UtilityStorage));
        Assert.Equal(3, grid.PlacedCount(UtilityStorage));
        Assert.Equal(0, grid.UnplacedCount(UtilityStorage));
    }

    [Fact]
    public void C1_with_the_20_houses_of_the_starting_city_the_storage_goes_on_1_2_the_21st_cell()
    {
        var city = Counts(houses: 20, storages: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        Assert.Equal(Order.Take(20).ToArray(), CellsOf(grid, Housing));
        Assert.Equal([new GridCell(1, 2)], CellsOf(grid, UtilityStorage));
        Assert.Equal(Order[20], new GridCell(1, 2));
    }

    /// <summary>C1: "right after utility plants": in the same sync the plant takes the first cell, the storage the next.</summary>
    [Fact]
    public void C1_in_the_same_sync_storage_is_placed_after_plants()
    {
        var city = Counts(plants: 1, storages: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        Assert.Equal([UtilityPlant, UtilityStorage], grid.Buildings.Select(building => building.Type).ToArray());
        Assert.Equal([Order[0]], CellsOf(grid, UtilityPlant));
        Assert.Equal([Order[1]], CellsOf(grid, UtilityStorage));
    }

    /// <summary>C1: "(before offices)": in the same sync the storage takes the first cell, the office the next.</summary>
    [Fact]
    public void C1_in_the_same_sync_storage_is_placed_before_offices()
    {
        var city = Counts(offices: 1, storages: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        Assert.Equal([UtilityStorage, Office], grid.Buildings.Select(building => building.Type).ToArray());
        Assert.Equal([Order[0]], CellsOf(grid, UtilityStorage));
        Assert.Equal([Order[1]], CellsOf(grid, Office));
    }

    /// <summary>C1: in module order hospitals come before plants, so before storage; fire stations come after offices.</summary>
    [Fact]
    public void C1_in_the_same_sync_hospital_plant_storage_office_fire_station()
    {
        var city = Counts(hospitals: 1, plants: 1, storages: 1, offices: 1, fireStations: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        Assert.Equal([Health, UtilityPlant, UtilityStorage, Office, FireStation], grid.Buildings.Select(building => building.Type).ToArray());
    }

    /// <summary>C1: "The distance from houses that utility plants keep (D-116) does not apply to it", either way round.</summary>
    [Fact]
    public void C1_storage_keeps_no_distance_from_houses_and_houses_keep_none_from_storage()
    {
        var city = Counts(storages: 1);
        var grid = new CityGrid();
        grid.Sync(city);
        Assert.Equal([Order[0]], CellsOf(grid, UtilityStorage));

        city.Housing.BuildingCount = 3;
        grid.Sync(city);

        Assert.Equal(Order.Skip(1).Take(3).ToArray(), CellsOf(grid, Housing));
    }

    /// <summary>C1: "ignoring districts": a Housing-only district around the centre does not keep the storage out.</summary>
    [Fact]
    public void C1_with_a_Housing_only_district_around_the_centre_the_storage_goes_on_0_0()
    {
        var city = Counts(storages: 1);
        Assert.True(city.Administration.CreateDistrict("Homes", -1, -1, 1, 1, [ZoneType.Housing]), "Setup: CreateDistrict(\"Homes\") returned false.");
        var grid = new CityGrid();

        grid.Sync(city);

        Assert.Equal([new GridCell(0, 0)], CellsOf(grid, UtilityStorage));
    }

    /// <summary>C1, A2: one storage fewer removes the one placed last and frees its cell.</summary>
    [Fact]
    public void C1_with_one_storage_fewer_the_one_placed_last_goes()
    {
        var city = Counts(storages: 2);
        var grid = new CityGrid();
        grid.Sync(city);
        Assert.Equal([Order[0], Order[1]], CellsOf(grid, UtilityStorage));

        city.Utilities.StorageCount = 1;
        grid.Sync(city);

        Assert.Equal([Order[0]], CellsOf(grid, UtilityStorage));
        Assert.DoesNotContain(grid.Buildings, building => building.Cell == Order[1]);
    }

    /// <summary>A storage is no plant: it does not keep later houses two cells away, and a plant still keeps its distance.</summary>
    [Fact]
    public void C1_a_storage_is_not_counted_as_a_plant()
    {
        var city = Counts(houses: 20, storages: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        Assert.Equal(0, grid.PlacedCount(UtilityPlant));
        Assert.Equal(1, grid.PlacedCount(UtilityStorage));
        Assert.True(grid.HasCellForPlant(), "With 20 houses and a storage the grid reports no cell for a plant.");
    }

    /// <summary>Picks the last candidate of every draw: with strength 3 every house and plant here collapses.</summary>
    private sealed class UpperLimit : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => maxInclusive;
    }

    /// <summary>
    /// C2 and "Today" (spec 049, D-118): earthquakes collapse houses, shops, workshops, offices and utility plants, never
    /// storage, so a storage leaves no ruin and keeps its cell and its count.
    /// </summary>
    [Fact]
    public void C2_an_earthquake_collapses_no_storage()
    {
        var city = StorageScript.Make(city =>
        {
            city.Housing.BuildingCount = 3;
            city.Utilities.PlantCount = 1;
            city.Utilities.StorageCount = 2;
        });
        city.Grid.Sync(city);
        var before = CellsOf(city.Grid, UtilityStorage);
        Assert.Equal(2, before.Length);

        CitySimulation.ScheduleEarthquake(city, Tuning.EarthquakeStrengthMax);
        new CitySimulation(new UpperLimit()).Step(city);
        city.Grid.Sync(city);

        Assert.True(city.NaturalEvents.Earthquake, "Setup: no earthquake happened at the Step.");
        Assert.True(city.NaturalEvents.BuildingsLost > 0, "Setup: the earthquake collapsed nothing.");
        Assert.Equal(2, city.Utilities.StorageCount);
        Assert.Equal(before, CellsOf(city.Grid, UtilityStorage));
        Assert.DoesNotContain(city.Grid.Ruins, ruin => before.Contains(ruin.Cell));
    }
}
