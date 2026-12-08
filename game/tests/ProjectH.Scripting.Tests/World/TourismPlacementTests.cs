using ProjectH.Scripting.API;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 048 "On the City stage" (C1) and the Contract's BuildingType.Attraction and BuildingType.Hotel, on the public
/// contract <see cref="CityGrid"/> (and the city's own grid, <see cref="CityState.Grid"/>). Attractions and hotels take the
/// first free cell in fill order, inside or outside any district, as hospitals and cleaning stations do; in the same sync
/// as other fill-order buildings they come in module order, attractions then hotels, after cleaning stations; with no free
/// cell they are counted but not drawn and take a cell at a later sync; contract() removes the most recently placed
/// attraction and remove_hotel() the most recently placed hotel. With 20 houses on the first 20 cells of the fill order the
/// next free cells are (1, 2) and (-2, -2), as AC-12 says.
/// </summary>
public class TourismPlacementTests
{
    private static CityState Counts(int houses = 0, int attractions = 0, int hotels = 0, int stations = 0, int hospitals = 0) => City.Make(city =>
    {
        city.Housing.BuildingCount = houses;
        city.Tourism.BuildingCount = attractions;
        city.Tourism.HotelCount = hotels;
        city.Environment.BuildingCount = stations;
        city.Health.BuildingCount = hospitals;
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

    // ---- Contract ----

    [Fact]
    public void Contract_BuildingType_Attraction_and_Hotel_come_after_the_last_existing_value_in_this_order()
    {
        var names = Enum.GetNames<BuildingType>();

        Assert.Equal(["CleaningStation", "Attraction", "Hotel"], names[^5..^2]); // restated by spec 050 (Contract): IndustryIntermediate and IndustryHighTech follow
    }

    // ---- C1 / AC-12: the cells ----

    [Fact]
    public void C1_AC12_with_the_20_houses_of_the_starting_city_the_attraction_goes_on_1_2_and_the_hotel_on_minus_2_minus_2()
    {
        var city = Counts(houses: 20, attractions: 1, hotels: 1);
        var grid = new CityGrid();

        Assert.True(grid.Sync(city), "Sync of 20 houses, an attraction and a hotel on a new grid reported no change.");

        Assert.Equal(CityGrid.FillOrder(41).Take(20).ToArray(), CellsOf(grid, Housing));
        ShouldStandOn(grid, Attraction, "20 houses, 1 attraction and 1 hotel", new GridCell(1, 2));
        ShouldStandOn(grid, Hotel, "20 houses, 1 attraction and 1 hotel", new GridCell(-2, -2));
        Assert.Equal(0, grid.UnplacedCount(Attraction));
        Assert.Equal(0, grid.UnplacedCount(Hotel));
    }

    /// <summary>AC-12: expand() then build_hotel() in one run, through the city's grid: the same cells, the budget 6500.</summary>
    [Fact]
    public void C1_AC12_expand_then_build_hotel_in_a_run_place_them_on_1_2_and_minus_2_minus_2()
    {
        var city = Counts(houses: 20);
        city.Economy.Budget = 10000;
        city.Grid.Sync(city);

        Script.Run(Script.Listing("import Tourism", "print(Tourism.expand(), Tourism.build_hotel())"), City.Options(city), "048 AC-12 run")
            .ShouldSucceedPrinting("true true");
        city.Grid.Sync(city);

        Assert.Equal(6500, city.Economy.Budget);
        ShouldStandOn(city.Grid, Attraction, "CityState.Grid, 20 houses, after expand()", new GridCell(1, 2));
        ShouldStandOn(city.Grid, Hotel, "CityState.Grid, 20 houses, after build_hotel()", new GridCell(-2, -2));
        Assert.Equal(20, city.Grid.PlacedCount(Housing));
    }

    [Fact]
    public void C1_with_a_Housing_only_district_around_the_centre_the_attraction_goes_on_0_0()
    {
        var city = Counts(attractions: 1, hotels: 1);
        Assert.True(city.Administration.CreateDistrict("Homes", -1, -1, 1, 1, [ZoneType.Housing]), "Setup: CreateDistrict(\"Homes\") returned false.");
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Attraction, "District Homes (Housing only) on -1..1, 1 attraction", new GridCell(0, 0));
        ShouldStandOn(grid, Hotel, "District Homes (Housing only) on -1..1, 1 hotel", new GridCell(0, -1));
    }

    /// <summary>C1: "attractions, then hotels, after cleaning stations" in the same sync (Building placement's module order).</summary>
    [Fact]
    public void C1_in_the_same_sync_attractions_then_hotels_are_placed_after_cleaning_stations()
    {
        var city = Counts(hotels: 1, attractions: 1, stations: 1, hospitals: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        Assert.Equal([Health, CleaningStation, Attraction, Hotel], grid.Buildings.Select(building => building.Type).ToArray());
        ShouldStandOn(grid, Attraction, "1 hospital, 1 station, 1 attraction and 1 hotel", new GridCell(-1, 0));
        ShouldStandOn(grid, Hotel, "1 hospital, 1 station, 1 attraction and 1 hotel", new GridCell(1, 0));
    }

    [Fact]
    public void C1_placed_attractions_and_hotels_keep_their_cells_when_houses_are_added()
    {
        var city = Counts(attractions: 1, hotels: 1);
        var grid = new CityGrid();
        grid.Sync(city);
        city.Housing.BuildingCount = 3;

        grid.Sync(city);

        ShouldStandOn(grid, Attraction, "1 attraction and 1 hotel, then 3 houses", new GridCell(0, 0));
        ShouldStandOn(grid, Hotel, "1 attraction and 1 hotel, then 3 houses", new GridCell(0, -1));
        Assert.Equal([new GridCell(-1, 0), new GridCell(1, 0), new GridCell(0, 1)], CellsOf(grid, Housing));
    }

    /// <summary>C1, D-074: with no free cell an attraction and a hotel are counted but not drawn, and take cells at a later sync.</summary>
    [Fact]
    public void C1_with_no_free_cell_they_wait_unplaced_and_take_cells_once_some_are_free()
    {
        var city = Counts(houses: 41 * 41, attractions: 1, hotels: 1);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Attraction, "1681 houses, 1 attraction and 1 hotel");
        ShouldStandOn(grid, Hotel, "1681 houses, 1 attraction and 1 hotel");
        Assert.Equal(1, grid.UnplacedCount(Attraction));
        Assert.Equal(1, grid.UnplacedCount(Hotel));

        var order = CityGrid.FillOrder(41);
        city.Housing.BuildingCount = 41 * 41 - 2;
        grid.Sync(city);

        ShouldStandOn(grid, Attraction, "1679 houses, 1 attraction and 1 hotel", order[^2]);
        ShouldStandOn(grid, Hotel, "1679 houses, 1 attraction and 1 hotel", order[^1]);
        Assert.Equal(0, grid.UnplacedCount(Attraction));
        Assert.Equal(0, grid.UnplacedCount(Hotel));
    }

    // ---- C1: contract() and remove_hotel() ----

    [Fact]
    public void C1_with_one_attraction_less_the_one_placed_second_is_removed()
    {
        var city = Counts(attractions: 2);
        var grid = new CityGrid();
        grid.Sync(city);
        Assert.True(CellsOf(grid, Attraction).SequenceEqual([new GridCell(0, 0), new GridCell(0, -1)]),
            $"Setup: 2 attractions stand on {Show(CellsOf(grid, Attraction))}, expected [(0, 0), (0, -1)].");

        city.Tourism.BuildingCount = 1;
        Assert.True(grid.Sync(city), "Sync with Tourism.BuildingCount 1 reported no change.");

        ShouldStandOn(grid, Attraction, "2 attractions, then 1", new GridCell(0, 0));
    }

    /// <summary>C1: contract() and remove_hotel() in a run remove the most recently placed attraction and hotel; the houses stay.</summary>
    [Fact]
    public void C1_contract_and_remove_hotel_in_a_run_remove_the_most_recently_placed_ones_only()
    {
        var city = Counts(houses: 20, attractions: 2, hotels: 2);
        city.Grid.Sync(city);
        Assert.True(CellsOf(city.Grid, Attraction).SequenceEqual([new GridCell(1, 2), new GridCell(-2, -2)]),
            $"Setup: 2 attractions stand on {Show(CellsOf(city.Grid, Attraction))}, expected [(1, 2), (-2, -2)].");
        Assert.True(CellsOf(city.Grid, Hotel).SequenceEqual([new GridCell(2, -2), new GridCell(-2, 2)]),
            $"Setup: 2 hotels stand on {Show(CellsOf(city.Grid, Hotel))}, expected [(2, -2), (-2, 2)].");

        Script.Run(Script.Listing("import Tourism", "print(Tourism.contract(), Tourism.remove_hotel())"), City.Options(city), "048 C1 contract")
            .ShouldSucceedPrinting("true true");
        city.Grid.Sync(city);

        ShouldStandOn(city.Grid, Attraction, "20 houses, 2 attractions and 2 hotels, after contract()", new GridCell(1, 2));
        ShouldStandOn(city.Grid, Hotel, "20 houses, 2 attractions and 2 hotels, after remove_hotel()", new GridCell(2, -2));
        Assert.Equal(20, city.Grid.PlacedCount(Housing));
    }

    /// <summary>A negative count (only a host can set one) places nothing, like every other count; 1 then places one.</summary>
    [Fact]
    public void C1_a_negative_count_places_nothing_and_1_then_places_one()
    {
        var city = Counts(attractions: -3, hotels: -1);
        var grid = new CityGrid();

        grid.Sync(city);

        ShouldStandOn(grid, Attraction, "Tourism.BuildingCount -3");
        ShouldStandOn(grid, Hotel, "Tourism.HotelCount -1");

        city.Tourism.BuildingCount = 1;
        city.Tourism.HotelCount = 1;
        grid.Sync(city);

        ShouldStandOn(grid, Attraction, "then 1 attraction", new GridCell(0, 0));
        ShouldStandOn(grid, Hotel, "then 1 hotel", new GridCell(0, -1));
    }
}
