using ProjectH.Scripting.API;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.World.BuildingType;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 026 (the city's building grid): AC-1 to AC-16 on the public contract <see cref="CityGrid"/>,
/// <see cref="BuildingType"/>, <see cref="GridCell"/> and <see cref="PlacedBuilding"/>.
///
/// As the spec says: "Counts h / c / i / s" is a new CityState() with Housing, Commercial, Industry and
/// Health.BuildingCount set to those values; "index n" is the n-th cell of the fill order, from 0.
/// The expected cells come from <see cref="Reference"/>, an independent ranking of the cells written from G2
/// (X² + Z², then Z, then X), so a wrong <see cref="CityGrid.FillOrder"/> cannot hide a wrong placement.
/// Tests named AC&lt;n&gt;_G&lt;k&gt;_… check a sentence of rule G&lt;k&gt; with numbers the criterion does not use.
/// </summary>
public class CityGridTests
{
    private static readonly BuildingType[] Types = [Housing, Commercial, Industry, Health];

    /// <summary>G2's first 13 cells, as listed in the spec.</summary>
    private static readonly GridCell[] G2Start =
    [
        new(0, 0),
        new(0, -1), new(-1, 0), new(1, 0), new(0, 1),
        new(-1, -1), new(1, -1), new(-1, 1), new(1, 1),
        new(0, -2), new(-2, 0), new(2, 0), new(0, 2),
    ];

    private static readonly GridCell[] Order41 = Reference(41);

    private static readonly GridCell[] Order3 = Reference(3);

    /// <summary>Every cell of a size x size grid ranked by G2: X² + Z², then Z, then X, smallest first.</summary>
    private static GridCell[] Reference(int size)
    {
        var half = (size - 1) / 2;
        var cells = new List<GridCell>();
        for (var z = -half; z <= half; z++)
        {
            for (var x = -half; x <= half; x++)
            {
                cells.Add(new GridCell(x, z));
            }
        }

        return cells
            .OrderBy(cell => cell.X * cell.X + cell.Z * cell.Z)
            .ThenBy(cell => cell.Z)
            .ThenBy(cell => cell.X)
            .ToArray();
    }

    /// <summary>True when <paramref name="a"/> comes strictly before <paramref name="b"/> in G2's order.</summary>
    private static bool Before(GridCell a, GridCell b)
    {
        var da = a.X * a.X + a.Z * a.Z;
        var db = b.X * b.X + b.Z * b.Z;
        if (da != db)
        {
            return da < db;
        }

        return a.Z != b.Z ? a.Z < b.Z : a.X < b.X;
    }

    private static CityState Counts(int housing, int commercial, int industry, int health) => City.Make(city =>
    {
        city.Housing.BuildingCount = housing;
        city.Commercial.BuildingCount = commercial;
        city.Industry.BuildingCount = industry;
        city.Health.BuildingCount = health;
    });

    private static bool Sync(CityGrid grid, int housing, int commercial, int industry, int health)
        => grid.Sync(Counts(housing, commercial, industry, health));

    /// <summary>A building of that type on index n of the default grid's fill order.</summary>
    private static PlacedBuilding At(BuildingType type, int index) => new(type, Order41[index]);

    /// <summary>A building of that type on index n of the 3 x 3 grid's fill order.</summary>
    private static PlacedBuilding At3(BuildingType type, int index) => new(type, Order3[index]);

    private static PlacedBuilding[] Houses(int from, int to, Func<BuildingType, int, PlacedBuilding> at)
        => Enumerable.Range(from, to - from + 1).Select(index => at(Housing, index)).ToArray();

    private static void ShouldHold(CityGrid grid, params PlacedBuilding[] expected)
    {
        var actual = grid.Buildings.ToArray();
        Assert.True(expected.SequenceEqual(actual),
            $"Buildings: expected [{Show(expected)}], got [{Show(actual)}].");
    }

    private static string Show(IEnumerable<PlacedBuilding> buildings)
        => string.Join(", ", buildings.Select(b => $"{b.Type} ({b.Cell.X}, {b.Cell.Z})"));

    /// <summary>PlacedCount and UnplacedCount of the four types, in module order.</summary>
    private static void ShouldCount(CityGrid grid, int[] placed, int[] unplaced)
    {
        var actualPlaced = Types.Select(grid.PlacedCount).ToArray();
        var actualUnplaced = Types.Select(grid.UnplacedCount).ToArray();
        Assert.True(placed.SequenceEqual(actualPlaced),
            $"PlacedCount (Housing, Commercial, Industry, Health): expected {string.Join(" / ", placed)}, got {string.Join(" / ", actualPlaced)}.");
        Assert.True(unplaced.SequenceEqual(actualUnplaced),
            $"UnplacedCount (Housing, Commercial, Industry, Health): expected {string.Join(" / ", unplaced)}, got {string.Join(" / ", actualUnplaced)}.");
    }

    // ---- AC-1 An empty grid ----

    [Fact]
    public void AC1_a_new_grid_has_size_41_no_buildings_and_every_count_0()
    {
        var grid = new CityGrid();

        Assert.Equal(41, grid.Size);
        Assert.Empty(grid.Buildings);
        ShouldCount(grid, [0, 0, 0, 0], [0, 0, 0, 0]);
    }

    [Fact]
    public void AC1_sync_with_counts_0_returns_false_and_leaves_the_grid_empty()
    {
        var grid = new CityGrid();

        Assert.False(Sync(grid, 0, 0, 0, 0));

        Assert.Empty(grid.Buildings);
        ShouldCount(grid, [0, 0, 0, 0], [0, 0, 0, 0]);
    }

    // ---- AC-2 Size ----

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(41)]
    public void AC2_an_odd_size_of_at_least_1_is_the_grid_size(int size)
    {
        Assert.Equal(size, new CityGrid(size).Size);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(40)]
    public void AC2_a_size_that_is_even_or_below_1_throws_ArgumentOutOfRangeException(int size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CityGrid(size));
    }

    [Fact]
    public void AC2_DefaultSize_is_41_and_is_the_size_of_a_grid_made_without_one()
    {
        Assert.Equal(41, CityGrid.DefaultSize);
        Assert.Equal(CityGrid.DefaultSize, new CityGrid().Size);
    }

    // ---- AC-3 Fill order, the start ----

    [Fact]
    public void AC3_fill_order_41_starts_with_the_13_cells_listed_in_G2()
    {
        var order = CityGrid.FillOrder(41);

        Assert.Equal(G2Start, order.Take(13).ToArray());
    }

    [Fact]
    public void AC3_fill_order_1_is_only_the_centre()
    {
        Assert.Equal([new GridCell(0, 0)], CityGrid.FillOrder(1).ToArray());
    }

    [Fact]
    public void AC3_fill_order_3_is_the_first_9_cells_of_G2()
    {
        Assert.Equal(G2Start.Take(9).ToArray(), CityGrid.FillOrder(3).ToArray());
    }

    // ---- AC-4 Fill order, the whole grid ----

    [Fact]
    public void AC4_fill_order_41_has_1681_different_cells_all_inside_the_grid()
    {
        var order = CityGrid.FillOrder(41);

        Assert.Equal(1681, order.Count);
        Assert.Equal(1681, order.Distinct().Count());
        Assert.All(order, cell =>
        {
            Assert.InRange(cell.X, -20, 20);
            Assert.InRange(cell.Z, -20, 20);
        });
    }

    [Fact]
    public void AC4_every_pair_of_neighbours_in_fill_order_41_is_in_G2_order()
    {
        var order = CityGrid.FillOrder(41);

        var wrong = order.Zip(order.Skip(1))
            .Select((pair, index) => (pair.First, pair.Second, index))
            .Where(item => !Before(item.First, item.Second))
            .Select(item => $"index {item.index} ({item.First.X}, {item.First.Z}) before index {item.index + 1} ({item.Second.X}, {item.Second.Z})")
            .Take(5)
            .ToArray();
        Assert.True(order.Count > 1, "FillOrder(41) should have more than one cell.");
        Assert.True(wrong.Length == 0, "Out of G2 order: " + string.Join("; ", wrong));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(41)]
    public void AC4_G2_fill_order_is_every_cell_ranked_by_distance_then_Z_then_X(int size)
    {
        Assert.Equal(Reference(size), CityGrid.FillOrder(size).ToArray());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(40)]
    public void AC4_fill_order_throws_ArgumentOutOfRangeException_for_the_sizes_the_constructor_rejects(int size)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CityGrid.FillOrder(size));
    }

    // ---- AC-5 The starting city ----

    [Fact]
    public void AC5_twenty_houses_take_indexes_0_to_19_in_order()
    {
        var grid = new CityGrid();

        Assert.True(Sync(grid, 20, 0, 0, 0));

        ShouldHold(grid, Houses(0, 19, At));
        ShouldCount(grid, [20, 0, 0, 0], [0, 0, 0, 0]);
    }

    // ---- AC-6 Module order ----

    [Fact]
    public void AC6_several_types_in_one_sync_are_placed_in_module_order()
    {
        var grid = new CityGrid();

        Assert.True(Sync(grid, 2, 1, 1, 1));

        ShouldHold(grid, At(Housing, 0), At(Housing, 1), At(Commercial, 2), At(Industry, 3), At(Health, 4));
        ShouldCount(grid, [2, 1, 1, 1], [0, 0, 0, 0]);
    }

    // ---- AC-7 Expand ----

    [Fact]
    public void AC7_one_more_industry_takes_index_20_at_the_end_and_the_houses_stay()
    {
        var grid = new CityGrid();
        Assert.True(Sync(grid, 20, 0, 0, 0));

        Assert.True(Sync(grid, 20, 0, 1, 0));

        ShouldHold(grid, [.. Houses(0, 19, At), At(Industry, 20)]);
        ShouldCount(grid, [20, 0, 1, 0], [0, 0, 0, 0]);
    }

    // ---- AC-8 Contract removes the most recent of that type ----

    /// <summary>AC-8's setup and contract: Buildings [H0, H1, C3], house on index 2 gone.</summary>
    private static CityGrid AfterAc8()
    {
        var grid = new CityGrid();
        Assert.True(Sync(grid, 3, 0, 0, 0));
        Assert.True(Sync(grid, 3, 1, 0, 0));
        ShouldHold(grid, At(Housing, 0), At(Housing, 1), At(Housing, 2), At(Commercial, 3));
        Assert.True(Sync(grid, 2, 1, 0, 0));
        return grid;
    }

    [Fact]
    public void AC8_one_house_fewer_removes_the_house_on_index_2_and_keeps_the_rest_in_order()
    {
        var grid = AfterAc8();

        ShouldHold(grid, At(Housing, 0), At(Housing, 1), At(Commercial, 3));
        ShouldCount(grid, [2, 1, 0, 0], [0, 0, 0, 0]);
    }

    // ---- AC-9 A hole is the first free cell, for any type ----

    [Fact]
    public void AC9_a_new_commercial_building_takes_the_hole_on_index_2_and_is_last()
    {
        var grid = AfterAc8();

        Assert.True(Sync(grid, 2, 2, 0, 0));

        ShouldHold(grid, At(Housing, 0), At(Housing, 1), At(Commercial, 3), At(Commercial, 2));
        ShouldCount(grid, [2, 2, 0, 0], [0, 0, 0, 0]);
    }

    [Fact]
    public void AC9_a_new_house_takes_the_hole_on_index_2_and_is_last()
    {
        var grid = AfterAc8();

        Assert.True(Sync(grid, 3, 1, 0, 0));

        ShouldHold(grid, At(Housing, 0), At(Housing, 1), At(Commercial, 3), At(Housing, 2));
        ShouldCount(grid, [3, 1, 0, 0], [0, 0, 0, 0]);
    }

    // ---- AC-10 Most recent means the latest placing ----

    [Fact]
    public void AC10_after_a_hole_is_refilled_the_latest_placed_house_is_the_one_removed()
    {
        var grid = new CityGrid();
        Assert.True(Sync(grid, 3, 0, 0, 0));
        ShouldHold(grid, At(Housing, 0), At(Housing, 1), At(Housing, 2));
        Assert.True(Sync(grid, 3, 1, 0, 0));
        ShouldHold(grid, At(Housing, 0), At(Housing, 1), At(Housing, 2), At(Commercial, 3));
        Assert.True(Sync(grid, 1, 1, 0, 0));
        ShouldHold(grid, At(Housing, 0), At(Commercial, 3));
        Assert.True(Sync(grid, 2, 1, 0, 0));
        ShouldHold(grid, At(Housing, 0), At(Commercial, 3), At(Housing, 1));

        Assert.True(Sync(grid, 1, 1, 0, 0));

        ShouldHold(grid, At(Housing, 0), At(Commercial, 3));
        ShouldCount(grid, [1, 1, 0, 0], [0, 0, 0, 0]);
    }

    /// <summary>
    /// G5 with a house placed last on a cell nearer the centre than an older house: the latest placing goes, not the
    /// house furthest out. H0, then C1, then H2; removing C1 leaves a hole on index 1, a new house takes it, and
    /// one house fewer must remove that one (index 1), not the older one on index 2.
    /// </summary>
    [Fact]
    public void AC10_G5_the_latest_placed_house_goes_even_when_an_older_house_stands_further_out()
    {
        var grid = new CityGrid();
        Assert.True(Sync(grid, 1, 0, 0, 0));
        Assert.True(Sync(grid, 1, 1, 0, 0));
        Assert.True(Sync(grid, 2, 1, 0, 0));
        ShouldHold(grid, At(Housing, 0), At(Commercial, 1), At(Housing, 2));
        Assert.True(Sync(grid, 2, 0, 0, 0));
        ShouldHold(grid, At(Housing, 0), At(Housing, 2));
        Assert.True(Sync(grid, 3, 0, 0, 0));
        ShouldHold(grid, At(Housing, 0), At(Housing, 2), At(Housing, 1));

        Assert.True(Sync(grid, 2, 0, 0, 0));

        ShouldHold(grid, At(Housing, 0), At(Housing, 2));
    }

    // ---- AC-11 Removals first in one Sync ----

    [Fact]
    public void AC11_one_sync_removes_the_house_on_index_2_and_places_the_shop_on_it()
    {
        var grid = new CityGrid();
        Assert.True(Sync(grid, 3, 0, 0, 0));

        Assert.True(Sync(grid, 2, 1, 0, 0));

        ShouldHold(grid, At(Housing, 0), At(Housing, 1), At(Commercial, 2));
        ShouldCount(grid, [2, 1, 0, 0], [0, 0, 0, 0]);
    }

    // ---- AC-12 Zero and below ----

    private static CityGrid AfterAc6()
    {
        var grid = new CityGrid();
        Assert.True(Sync(grid, 2, 1, 1, 1));
        return grid;
    }

    [Fact]
    public void AC12_a_housing_count_of_0_removes_both_houses_and_keeps_the_other_three()
    {
        var grid = AfterAc6();

        Assert.True(Sync(grid, 0, 1, 1, 1));

        ShouldHold(grid, At(Commercial, 2), At(Industry, 3), At(Health, 4));
        ShouldCount(grid, [0, 1, 1, 1], [0, 0, 0, 0]);
    }

    [Fact]
    public void AC12_a_count_below_0_after_0_returns_false_and_changes_nothing()
    {
        var grid = AfterAc6();
        Assert.True(Sync(grid, 0, 1, 1, 1));

        Assert.False(Sync(grid, -5, 1, 1, 1));

        ShouldHold(grid, At(Commercial, 2), At(Industry, 3), At(Health, 4));
        ShouldCount(grid, [0, 1, 1, 1], [0, 0, 0, 0]);
    }

    [Fact]
    public void AC12_negative_counts_on_a_new_grid_return_false_and_throw_nothing()
    {
        var grid = new CityGrid();

        Assert.False(Sync(grid, -1, -1, -1, -1));

        Assert.Empty(grid.Buildings);
        ShouldCount(grid, [0, 0, 0, 0], [0, 0, 0, 0]);
    }

    [Fact]
    public void AC12_G3_a_count_below_0_removes_like_a_count_of_0()
    {
        var grid = AfterAc6();

        Assert.True(Sync(grid, -3, 1, 1, 1));

        ShouldHold(grid, At(Commercial, 2), At(Industry, 3), At(Health, 4));
        ShouldCount(grid, [0, 1, 1, 1], [0, 0, 0, 0]);
    }

    // ---- AC-13 A full grid ----

    private static CityGrid FullSmallGrid()
    {
        var grid = new CityGrid(3);
        Assert.True(Sync(grid, 10, 0, 0, 0));
        return grid;
    }

    [Fact]
    public void AC13_ten_houses_on_a_3x3_grid_place_9_on_indexes_0_to_8_and_leave_1_unplaced()
    {
        var grid = FullSmallGrid();

        ShouldHold(grid, Houses(0, 8, At3));
        ShouldCount(grid, [9, 0, 0, 0], [1, 0, 0, 0]);
    }

    [Fact]
    public void AC13_a_shop_with_no_room_is_counted_unplaced_and_buildings_are_unchanged()
    {
        var grid = FullSmallGrid();

        Assert.True(Sync(grid, 10, 1, 0, 0));

        ShouldHold(grid, Houses(0, 8, At3));
        ShouldCount(grid, [9, 0, 0, 0], [1, 1, 0, 0]);
    }

    [Fact]
    public void AC13_one_house_fewer_drops_the_unplaced_house_first_and_frees_no_cell()
    {
        var grid = FullSmallGrid();
        Assert.True(Sync(grid, 10, 1, 0, 0));

        Assert.True(Sync(grid, 9, 1, 0, 0));

        ShouldHold(grid, Houses(0, 8, At3));
        ShouldCount(grid, [9, 0, 0, 0], [0, 1, 0, 0]);
    }

    [Fact]
    public void AC13_removing_the_latest_house_lets_the_waiting_shop_take_index_8()
    {
        var grid = FullSmallGrid();
        Assert.True(Sync(grid, 10, 1, 0, 0));
        Assert.True(Sync(grid, 9, 1, 0, 0));

        Assert.True(Sync(grid, 8, 1, 0, 0));

        ShouldHold(grid, [.. Houses(0, 7, At3), At3(Commercial, 8)]);
        ShouldCount(grid, [8, 1, 0, 0], [0, 0, 0, 0]);
    }

    [Fact]
    public void AC13_G4_housing_takes_every_cell_it_needs_before_commercial_gets_one()
    {
        var grid = new CityGrid(3);

        Assert.True(Sync(grid, 8, 3, 0, 0));

        ShouldHold(grid, [.. Houses(0, 7, At3), At3(Commercial, 8)]);
        ShouldCount(grid, [8, 1, 0, 0], [0, 2, 0, 0]);
    }

    [Fact]
    public void AC13_G4_when_a_cell_frees_up_the_waiting_types_take_it_in_module_order()
    {
        var grid = new CityGrid(1);
        var centre = new GridCell(0, 0);

        Assert.True(Sync(grid, 0, 1, 1, 1));
        ShouldHold(grid, new PlacedBuilding(Commercial, centre));
        ShouldCount(grid, [0, 1, 0, 0], [0, 0, 1, 1]);

        Assert.True(Sync(grid, 0, 0, 1, 1));

        ShouldHold(grid, new PlacedBuilding(Industry, centre));
        ShouldCount(grid, [0, 0, 1, 0], [0, 0, 0, 1]);
    }

    [Fact]
    public void AC13_G4_unplaced_buildings_are_dropped_before_placed_ones_then_the_latest_placed_go()
    {
        var grid = FullSmallGrid();

        Assert.True(Sync(grid, 7, 0, 0, 0));

        ShouldHold(grid, Houses(0, 6, At3));
        ShouldCount(grid, [7, 0, 0, 0], [0, 0, 0, 0]);
    }

    // ---- AC-14 The default grid filled ----

    [Fact]
    public void AC14_1681_houses_fill_every_cell_of_the_default_grid()
    {
        var grid = new CityGrid();

        Assert.True(Sync(grid, 1681, 0, 0, 0));

        ShouldHold(grid, Houses(0, 1680, At));
        ShouldCount(grid, [1681, 0, 0, 0], [0, 0, 0, 0]);
    }

    [Fact]
    public void AC14_one_house_beyond_a_full_default_grid_is_unplaced_and_then_dropped()
    {
        var grid = new CityGrid();
        Assert.True(Sync(grid, 1681, 0, 0, 0));
        var full = Houses(0, 1680, At);

        Assert.True(Sync(grid, 1682, 0, 0, 0));
        ShouldHold(grid, full);
        ShouldCount(grid, [1681, 0, 0, 0], [1, 0, 0, 0]);

        Assert.True(Sync(grid, 1681, 0, 0, 0));
        ShouldHold(grid, full);
        ShouldCount(grid, [1681, 0, 0, 0], [0, 0, 0, 0]);
    }

    // ---- AC-15 What Sync returns ----
    // Every Sync above asserts its return value; these repeat the last Sync of AC-5, AC-8, AC-12 and AC-13.

    [Fact]
    public void AC15_repeating_the_last_sync_of_AC5_returns_false_and_changes_nothing()
    {
        var grid = new CityGrid();
        Assert.True(Sync(grid, 20, 0, 0, 0));

        Assert.False(Sync(grid, 20, 0, 0, 0));

        ShouldHold(grid, Houses(0, 19, At));
        ShouldCount(grid, [20, 0, 0, 0], [0, 0, 0, 0]);
    }

    [Fact]
    public void AC15_repeating_the_last_sync_of_AC8_returns_false_and_changes_nothing()
    {
        var grid = AfterAc8();

        Assert.False(Sync(grid, 2, 1, 0, 0));

        ShouldHold(grid, At(Housing, 0), At(Housing, 1), At(Commercial, 3));
        ShouldCount(grid, [2, 1, 0, 0], [0, 0, 0, 0]);
    }

    [Fact]
    public void AC15_repeating_the_last_syncs_of_AC12_returns_false_and_changes_nothing()
    {
        var grid = AfterAc6();
        Assert.True(Sync(grid, 0, 1, 1, 1));
        Assert.False(Sync(grid, -5, 1, 1, 1));

        Assert.False(Sync(grid, -5, 1, 1, 1));

        ShouldHold(grid, At(Commercial, 2), At(Industry, 3), At(Health, 4));
        ShouldCount(grid, [0, 1, 1, 1], [0, 0, 0, 0]);

        var empty = new CityGrid();
        Assert.False(Sync(empty, -1, -1, -1, -1));
        Assert.False(Sync(empty, -1, -1, -1, -1));
        Assert.Empty(empty.Buildings);
        ShouldCount(empty, [0, 0, 0, 0], [0, 0, 0, 0]);
    }

    [Fact]
    public void AC15_repeating_the_last_sync_of_AC13_returns_false_and_changes_nothing()
    {
        var grid = FullSmallGrid();
        Assert.True(Sync(grid, 10, 1, 0, 0));
        Assert.True(Sync(grid, 9, 1, 0, 0));
        Assert.True(Sync(grid, 8, 1, 0, 0));

        Assert.False(Sync(grid, 8, 1, 0, 0));

        ShouldHold(grid, [.. Houses(0, 7, At3), At3(Commercial, 8)]);
        ShouldCount(grid, [8, 1, 0, 0], [0, 0, 0, 0]);
    }

    [Fact]
    public void AC15_repeating_a_sync_that_left_buildings_unplaced_returns_false_and_changes_nothing()
    {
        var grid = FullSmallGrid();
        Assert.True(Sync(grid, 10, 1, 0, 0));

        Assert.False(Sync(grid, 10, 1, 0, 0));

        ShouldHold(grid, Houses(0, 8, At3));
        ShouldCount(grid, [9, 0, 0, 0], [1, 1, 0, 0]);
    }

    // ---- AC-16 The city is untouched ----

    /// <summary>The Syncs of AC-1 to AC-15, by criterion: grid size, then the counts of each Sync in turn.</summary>
    public static TheoryData<string> Sequences => new(SequenceList.Keys);

    private static readonly Dictionary<string, (int Size, int[][] Syncs)> SequenceList = new()
    {
        ["AC-1"] = (41, [[0, 0, 0, 0]]),
        ["AC-5 / AC-7"] = (41, [[20, 0, 0, 0], [20, 0, 1, 0], [20, 0, 1, 0]]),
        ["AC-6 / AC-12"] = (41, [[2, 1, 1, 1], [0, 1, 1, 1], [-5, 1, 1, 1], [-5, 1, 1, 1]]),
        ["AC-8 / AC-9"] = (41, [[3, 0, 0, 0], [3, 1, 0, 0], [2, 1, 0, 0], [2, 2, 0, 0], [3, 2, 0, 0]]),
        ["AC-10"] = (41, [[3, 0, 0, 0], [3, 1, 0, 0], [1, 1, 0, 0], [2, 1, 0, 0], [1, 1, 0, 0]]),
        ["AC-11"] = (41, [[3, 0, 0, 0], [2, 1, 0, 0]]),
        ["AC-12 negative"] = (41, [[-1, -1, -1, -1]]),
        ["AC-13"] = (3, [[10, 0, 0, 0], [10, 1, 0, 0], [9, 1, 0, 0], [8, 1, 0, 0], [8, 1, 0, 0]]),
        ["AC-14"] = (41, [[1681, 0, 0, 0], [1682, 0, 0, 0], [1681, 0, 0, 0]]),
    };

    /// <summary>
    /// A city where every writable number of every module holds its own non-zero value, the four counts are the
    /// given ones, and Health has a patient waiting and one in a room, so "unchanged" means something.
    /// </summary>
    private static CityState FilledCity(int[] counts)
    {
        var city = new CityState();
        var value = 1;
        foreach (var module in City.Modules)
        {
            var moduleObject = City.Module(city, module);
            foreach (var property in City.PropertiesOf(moduleObject).Where(p => p.CanWrite))
            {
                if (property.PropertyType == typeof(int))
                {
                    property.SetValue(moduleObject, 1000 + value);
                }
                else if (property.PropertyType == typeof(double))
                {
                    property.SetValue(moduleObject, 1000.5 + value);
                }

                value++;
            }
        }

        city.Housing.BuildingCount = counts[0];
        city.Commercial.BuildingCount = counts[1];
        city.Industry.BuildingCount = counts[2];
        city.Health.BuildingCount = counts[3];
        city.Health.Queue.Add(new Patient(3, 2));
        city.Health.InRooms.Add(new Patient(5, 0));
        return city;
    }

    [Theory]
    [MemberData(nameof(Sequences))]
    public void AC16_no_sync_changes_any_value_of_the_city_it_is_given(string criterion)
    {
        var (size, syncs) = SequenceList[criterion];
        var grid = new CityGrid(size);

        foreach (var counts in syncs)
        {
            var city = FilledCity(counts);
            var before = City.Snapshot(city);
            var queue = city.Health.Queue.ToArray();
            var inRooms = city.Health.InRooms.ToArray();

            grid.Sync(city);

            var after = City.Snapshot(city);
            var changed = before.Keys
                .Where(key => !after.TryGetValue(key, out var now) || !now.Equals(before[key]))
                .Select(key => $"{key}: {before[key]} -> {(after.TryGetValue(key, out var now) ? now.ToString() : "missing")}")
                .ToArray();
            Assert.True(changed.Length == 0,
                $"{criterion}, Sync {string.Join(" / ", counts)} changed the city: {string.Join("; ", changed)}.");
            Assert.Equal(queue, city.Health.Queue.ToArray());
            Assert.Equal(inRooms, city.Health.InRooms.ToArray());
        }
    }

    // ---- AC-17 Null city (G9) ----

    [Fact]
    public void AC17_sync_null_after_AC6_throws_ArgumentNullException_and_leaves_the_grid_unchanged()
    {
        var grid = AfterAc6();

        Assert.Throws<ArgumentNullException>(() => grid.Sync(null!));

        ShouldHold(grid, At(Housing, 0), At(Housing, 1), At(Commercial, 2), At(Industry, 3), At(Health, 4));
        ShouldCount(grid, [2, 1, 1, 1], [0, 0, 0, 0]);
    }

    [Fact]
    public void AC17_G9_sync_null_leaves_unplaced_counts_unchanged()
    {
        var grid = FullSmallGrid();
        Assert.True(Sync(grid, 10, 1, 0, 0));

        Assert.Throws<ArgumentNullException>(() => grid.Sync(null!));

        ShouldHold(grid, Houses(0, 8, At3));
        ShouldCount(grid, [9, 0, 0, 0], [1, 1, 0, 0]);
    }

    [Fact]
    public void AC17_sync_null_on_a_new_grid_throws_ArgumentNullException()
    {
        var grid = new CityGrid();

        Assert.Throws<ArgumentNullException>(() => grid.Sync(null!));

        Assert.Empty(grid.Buildings);
        ShouldCount(grid, [0, 0, 0, 0], [0, 0, 0, 0]);
    }

    // ---- AC-18 Snapshots (G10) ----

    [Fact]
    public void AC18_a_buildings_list_read_before_two_syncs_still_holds_AC5s_twenty_houses()
    {
        var grid = new CityGrid();
        Assert.True(Sync(grid, 20, 0, 0, 0));
        var before = grid.Buildings;

        Assert.True(Sync(grid, 20, 0, 1, 0));
        Assert.True(Sync(grid, 19, 0, 1, 0));

        var expected = Houses(0, 19, At);
        Assert.True(expected.SequenceEqual(before),
            $"The list read after AC-5: expected [{Show(expected)}], got [{Show(before)}].");
        Assert.Equal(20, before.Count);
    }

    [Fact]
    public void AC18_a_buildings_list_read_after_the_syncs_holds_19_houses_and_the_workshop_on_index_20()
    {
        var grid = new CityGrid();
        Assert.True(Sync(grid, 20, 0, 0, 0));
        _ = grid.Buildings;
        Assert.True(Sync(grid, 20, 0, 1, 0));
        Assert.True(Sync(grid, 19, 0, 1, 0));

        var after = grid.Buildings;

        var expected = (PlacedBuilding[])[.. Houses(0, 18, At), At(Industry, 20)];
        Assert.True(expected.SequenceEqual(after),
            $"The list read after the Syncs: expected [{Show(expected)}], got [{Show(after)}].");
        Assert.Equal(20, after.Count);
    }

    // ---- AC-19 Read-only (G10) ----

    /// <summary>The four writes AC-19 names, on a list seen as IList&lt;T&gt;.</summary>
    private static void EveryWriteThrowsNotSupported<T>(IList<T> list, T item, string what)
    {
        Assert.True(list.Count > 0, $"{what} should not be empty for this check.");
        var first = list[0];

        Assert.True(Throws<NotSupportedException>(() => list[0] = item), $"{what}: the indexer set should throw NotSupportedException.");
        Assert.True(Throws<NotSupportedException>(() => list.Add(item)), $"{what}: Add should throw NotSupportedException.");
        Assert.True(Throws<NotSupportedException>(() => list.Remove(first)), $"{what}: Remove should throw NotSupportedException.");
        Assert.True(Throws<NotSupportedException>(list.Clear), $"{what}: Clear should throw NotSupportedException.");
    }

    private static bool Throws<TException>(Action write) where TException : Exception
    {
        try
        {
            write();
            return false;
        }
        catch (TException)
        {
            return true;
        }
    }

    [Fact]
    public void AC19_writing_through_buildings_as_an_IList_throws_NotSupportedException_and_the_grid_is_unchanged()
    {
        var grid = new CityGrid();
        Assert.True(Sync(grid, 20, 0, 0, 0));

        EveryWriteThrowsNotSupported((IList<PlacedBuilding>)grid.Buildings, At(Health, 30), "Buildings");

        ShouldHold(grid, Houses(0, 19, At));
        ShouldCount(grid, [20, 0, 0, 0], [0, 0, 0, 0]);
        Assert.False(Sync(grid, 20, 0, 0, 0));
    }

    [Fact]
    public void AC19_writing_through_fill_order_as_an_IList_throws_NotSupportedException()
    {
        EveryWriteThrowsNotSupported((IList<GridCell>)CityGrid.FillOrder(41), new GridCell(99, 99), "FillOrder(41)");
    }

    [Fact]
    public void AC19_a_later_fill_order_starts_with_G2s_cells_and_equals_the_first_call_cell_by_cell()
    {
        var first = CityGrid.FillOrder(41).ToArray();
        try
        {
            ((IList<GridCell>)CityGrid.FillOrder(41))[0] = new GridCell(99, 99);
        }
        catch (NotSupportedException)
        {
        }

        var later = CityGrid.FillOrder(41);

        Assert.Equal(G2Start, later.Take(13).ToArray());
        Assert.Equal(first, later.ToArray());
    }

    [Fact]
    public void AC19_G10_a_grid_still_fills_in_G2_order_after_a_write_to_fill_order_was_refused()
    {
        try
        {
            ((IList<GridCell>)CityGrid.FillOrder(41))[0] = new GridCell(5, 5);
        }
        catch (NotSupportedException)
        {
        }

        var grid = new CityGrid();
        Assert.True(Sync(grid, 13, 0, 0, 0));

        ShouldHold(grid, G2Start.Select(cell => new PlacedBuilding(Housing, cell)).ToArray());
    }

    // ---- AC-20 Huge counts (G11) ----

    /// <summary>
    /// Runs one Sync and fails if the Sync itself takes more than the spec's 1 second (G11).
    /// The Sync runs on a dedicated thread (not the thread pool, which the parallel suite keeps busy), and the clock
    /// starts on that thread right before the call and stops right after it, so only the Sync is timed, never the wait
    /// for a thread. The thread is joined with a longer cap so that an implementation that works per building fails
    /// the test instead of hanging the whole suite.
    /// </summary>
    private static bool SyncWithinOneSecond(CityGrid grid, int housing, int commercial, int industry, int health)
    {
        var limit = TimeSpan.FromSeconds(1);
        var hangCap = TimeSpan.FromSeconds(30);
        var what = $"Sync {housing} / {commercial} / {industry} / {health}";
        var city = Counts(housing, commercial, industry, health);
        var result = false;
        var elapsed = TimeSpan.Zero;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var clock = System.Diagnostics.Stopwatch.StartNew();
                result = grid.Sync(city);
                clock.Stop();
                elapsed = clock.Elapsed;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        })
        {
            IsBackground = true,
        };

        thread.Start();
        Assert.True(thread.Join(hangCap), $"{what} did not return within {hangCap.TotalSeconds:0} seconds (G11 allows 1).");
        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }

        Assert.True(elapsed <= limit, $"{what} took {elapsed.TotalMilliseconds:0} ms; G11 allows 1 second.");
        return result;
    }

    [Fact]
    public void AC20_int_max_counts_return_true_within_1_second_with_the_grid_full_of_houses_and_the_rest_unplaced()
    {
        var grid = new CityGrid();
        const int max = int.MaxValue;

        Assert.True(SyncWithinOneSecond(grid, max, max, max, max));

        ShouldCount(grid, [1681, 0, 0, 0], [max - 1681, max, max, max]);
        ShouldHold(grid, Houses(0, 1680, At));
    }

    [Fact]
    public void AC20_repeating_int_max_counts_returns_false()
    {
        var grid = new CityGrid();
        const int max = int.MaxValue;
        Assert.True(SyncWithinOneSecond(grid, max, max, max, max));

        Assert.False(SyncWithinOneSecond(grid, max, max, max, max));

        ShouldCount(grid, [1681, 0, 0, 0], [max - 1681, max, max, max]);
    }

    [Fact]
    public void AC20_counts_of_0_after_int_max_return_true_within_1_second_and_empty_the_grid()
    {
        var grid = new CityGrid();
        const int max = int.MaxValue;
        Assert.True(SyncWithinOneSecond(grid, max, max, max, max));

        Assert.True(SyncWithinOneSecond(grid, 0, 0, 0, 0));

        Assert.Empty(grid.Buildings);
        ShouldCount(grid, [0, 0, 0, 0], [0, 0, 0, 0]);
    }
}
