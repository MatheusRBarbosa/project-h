using ProjectH.Scripting.API;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.World;

/// <summary>
/// Spec 053 — Streets: 20 m cells, and grey streets framing every 2 × 2 block that holds a building. The Scripting
/// criteria AC-1 to AC-10 and AC-15, on the public contract <see cref="CityLayout"/>, <see cref="CameraRig"/>,
/// <see cref="CityStreets"/>, <see cref="GridCorner"/> and <see cref="StreetSegment"/>. The City-stage criteria AC-11 to
/// AC-14 and AC-16 are in Game/StreetsStageTests.cs (game/tests/godot/spec053_streets.gd).
///
/// As the spec says: "20 houses" means the first 20 cells of the fill order; segments and crossings are compared as
/// sets, with no duplicates. Spec 027's own layout and camera tests, restated with 20 m cells, are in
/// CityLayoutAndCameraRigTests.
/// Tests named AC&lt;n&gt;_B&lt;k&gt;_… check a sentence of rule B&lt;k&gt; with cells the criterion does not use.
/// </summary>
public class StreetsTests
{
    private const double Metres = 0.01;

    private static GridCell C(int x, int z) => new(x, z);

    private static GridCorner K(int x, int z) => new(x, z);

    private static StreetSegment S((int X, int Z) from, (int X, int Z) to) => new(K(from.X, from.Z), K(to.X, to.Z));

    private static void Near(double expected, double actual, string what)
        => Assert.True(Math.Abs(expected - actual) <= Metres, $"{what}: expected {expected:R}, got {actual:R} (within {Metres:R}).");

    private static string Show(StreetSegment s) => $"({s.From.X}, {s.From.Z})–({s.To.X}, {s.To.Z})";

    private static string Show(GridCorner c) => $"({c.X}, {c.Z})";

    /// <summary>The first <paramref name="count"/> cells of the 41 × 41 fill order.</summary>
    private static GridCell[] First(int count) => CityGrid.FillOrder(CityGrid.DefaultSize).Take(count).ToArray();

    /// <summary>The list holds no item twice and, as a set, exactly <paramref name="expected"/>.</summary>
    private static void SameSet<T>(IEnumerable<T> expected, IReadOnlyList<T> actual, Func<T, string> show, string what)
    {
        Assert.NotNull(actual);
        var duplicates = actual.GroupBy(item => item).Where(group => group.Count() > 1).Select(group => show(group.Key)).ToArray();
        Assert.True(duplicates.Length == 0, $"{what} holds duplicates: {string.Join(", ", duplicates)}.");

        var wanted = expected.ToHashSet();
        var got = actual.ToHashSet();
        var missing = wanted.Except(got).Select(show).ToArray();
        var extra = got.Except(wanted).Select(show).ToArray();
        Assert.True(
            missing.Length == 0 && extra.Length == 0,
            $"{what}: missing {(missing.Length == 0 ? "none" : string.Join(", ", missing))}; not expected {(extra.Length == 0 ? "none" : string.Join(", ", extra))}.");
    }

    private static void Segments(IEnumerable<StreetSegment> expected, IReadOnlyList<StreetSegment> actual, string what)
        => SameSet(expected, actual, Show, what);

    private static void Crossings(IEnumerable<GridCorner> expected, IReadOnlyList<GridCorner> actual, string what)
        => SameSet(expected, actual, Show, what);

    private static void NoDuplicates<T>(IReadOnlyList<T> actual, string what)
    {
        Assert.NotNull(actual);
        Assert.True(actual.Count == actual.Distinct().Count(), $"{what} holds duplicates ({actual.Count} items, {actual.Distinct().Count()} different).");
    }

    /// <summary>AC-6's answer: block (0, 0) framed on lines x = 0, x = 2, z = 0, z = 2.</summary>
    private static readonly StreetSegment[] Block00 =
    [
        S((0, 0), (0, 1)), S((0, 1), (0, 2)), S((2, 0), (2, 1)), S((2, 1), (2, 2)),
        S((0, 0), (1, 0)), S((1, 0), (2, 0)), S((0, 2), (1, 2)), S((1, 2), (2, 2)),
    ];

    private static readonly GridCorner[] Block00Crossings = [K(0, 0), K(2, 0), K(0, 2), K(2, 2)];

    private static CityGrid GridWithHouses(int houses)
    {
        var grid = new CityGrid();
        grid.Sync(City.Make(city => city.Housing.BuildingCount = houses));
        return grid;
    }

    // ---- AC-1 Layout ----

    [Fact]
    public void AC1_CellSize_is_20()
        => Assert.Equal(20, CityLayout.CellSize);

    [Fact]
    public void AC1_the_centre_of_cell_3_minus_2_is_60_minus_40()
    {
        var centre = CityLayout.CellCentre(C(3, -2));
        Near(60, centre.X, "CellCentre((3, -2)).X");
        Near(-40, centre.Z, "CellCentre((3, -2)).Z");
    }

    [Fact]
    public void AC1_HalfExtent_of_41_is_410()
        => Near(410, CityLayout.HalfExtent(41), "HalfExtent(41)");

    [Fact]
    public void AC1_CornerPoint_0_0_is_minus_10_minus_10()
    {
        var point = CityLayout.CornerPoint(K(0, 0));
        Near(-10, point.X, "CornerPoint((0, 0)).X");
        Near(-10, point.Z, "CornerPoint((0, 0)).Z");
    }

    [Fact]
    public void AC1_CornerPoint_21_minus_20_is_410_minus_410()
    {
        var point = CityLayout.CornerPoint(K(21, -20));
        Near(410, point.X, "CornerPoint((21, -20)).X");
        Near(-410, point.Z, "CornerPoint((21, -20)).Z");
    }

    [Fact]
    public void AC1_StreetWidth_is_7()
        => Assert.Equal(7, CityLayout.StreetWidth);

    /// <summary>A1: "grid corner (x, z) is the point (20x − 10, 0, 20z − 10)", for every corner of the grid.</summary>
    [Fact]
    public void AC1_A1_every_corner_of_the_grid_is_at_20x_minus_10_20z_minus_10()
    {
        for (var x = -20; x <= 21; x++)
        {
            for (var z = -20; z <= 21; z++)
            {
                var point = CityLayout.CornerPoint(K(x, z));
                Near(20 * x - 10, point.X, $"CornerPoint(({x}, {z})).X");
                Near(20 * z - 10, point.Z, $"CornerPoint(({x}, {z})).Z");
            }
        }
    }

    // ---- AC-2 Camera ----

    [Fact]
    public void AC2_the_camera_constants_are_start_170_max_700_min_25()
    {
        Assert.Equal(170, CameraRig.StartDistance);
        Assert.Equal(700, CameraRig.MaxDistance);
        Assert.Equal(25, CameraRig.MinDistance);
    }

    /// <summary>
    /// "HalfExtent 410": HalfExtent is the rig's own limit (spec 027), so this is the rig the City stage makes, over the
    /// 41 × 41 grid.
    /// </summary>
    [Fact]
    public void AC2_the_rig_over_the_41_by_41_grid_has_HalfExtent_410()
        => Near(410, new CameraRig(CityLayout.HalfExtent(CityGrid.DefaultSize)).HalfExtent, "HalfExtent of the rig over the 41 × 41 grid");

    [Fact]
    public void AC2_a_new_rig_is_at_focus_0_0_yaw_45_pitch_50_distance_170()
    {
        var rig = new CameraRig(CityLayout.HalfExtent(CityGrid.DefaultSize));

        Near(0, rig.FocusX, "FocusX");
        Near(0, rig.FocusZ, "FocusZ");
        Near(45, rig.Yaw, "Yaw");
        Near(50, rig.Pitch, "Pitch");
        Near(170, rig.Distance, "Distance");
    }

    [Fact]
    public void AC2_panning_far_toward_plus_X_stops_the_focus_at_410()
    {
        var rig = new CameraRig(CityLayout.HalfExtent(CityGrid.DefaultSize));

        rig.PanWorld(10_000, 0);

        Near(410, rig.FocusX, "FocusX after PanWorld(10000, 0)");
        Near(0, rig.FocusZ, "FocusZ after PanWorld(10000, 0)");
    }

    [Fact]
    public void AC2_zooming_far_out_stops_at_700()
    {
        var rig = new CameraRig(CityLayout.HalfExtent(CityGrid.DefaultSize));

        rig.Zoom(-100, 0, 0);

        Near(700, rig.Distance, "Distance after Zoom(-100, 0, 0)");
    }

    // ---- AC-3 Street lines ----

    [Theory]
    [InlineData(-20)]
    [InlineData(-2)]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(20)]
    public void AC3_even_lines_are_street_lines(int coordinate)
        => Assert.True(CityStreets.IsStreetLine(coordinate), $"IsStreetLine({coordinate}) is false; expected true.");

    [Theory]
    [InlineData(-21)]
    [InlineData(-19)]
    [InlineData(-1)]
    [InlineData(1)]
    [InlineData(21)]
    [InlineData(22)]
    [InlineData(-22)]
    public void AC3_odd_lines_and_lines_off_the_grid_are_not_street_lines(int coordinate)
        => Assert.False(CityStreets.IsStreetLine(coordinate), $"IsStreetLine({coordinate}) is true; expected false.");

    // ---- AC-4 Blocks ----

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(1, 1, 0, 0)]
    [InlineData(-1, 0, -1, 0)]
    [InlineData(-2, -1, -1, -1)]
    [InlineData(20, 20, 10, 10)]
    [InlineData(19, -20, 9, -10)]
    public void AC4_BlockOf_gives_the_block_of_a_cell(int x, int z, int blockX, int blockZ)
        => Assert.Equal((blockX, blockZ), CityStreets.BlockOf(C(x, z)));

    /// <summary>B2: "block (0, 0) is cells (0, 0), (1, 0), (0, 1), (1, 1)", and no other cell.</summary>
    [Fact]
    public void AC4_B2_block_0_0_is_exactly_cells_0_0_1_0_0_1_1_1()
    {
        var cells = CityGrid.FillOrder(CityGrid.DefaultSize).Where(cell => CityStreets.BlockOf(cell) == (0, 0)).ToHashSet();
        Assert.Equal(new HashSet<GridCell> { C(0, 0), C(1, 0), C(0, 1), C(1, 1) }, cells);
    }

    // ---- AC-5 to AC-9 Segments and crossings ----

    [Fact]
    public void AC5_no_taken_cell_gives_no_segment_and_no_crossing()
    {
        Assert.Empty(CityStreets.Segments(Array.Empty<GridCell>()));
        Assert.Empty(CityStreets.Crossings(Array.Empty<GridCell>()));
    }

    [Fact]
    public void AC6_one_taken_cell_0_0_frames_block_0_0_with_8_segments()
        => Segments(Block00, CityStreets.Segments([C(0, 0)]), "Segments of taken cell (0, 0)");

    [Fact]
    public void AC6_one_taken_cell_0_0_gives_the_4_crossings_of_block_0_0()
        => Crossings(Block00Crossings, CityStreets.Crossings([C(0, 0)]), "Crossings of taken cell (0, 0)");

    [Fact]
    public void AC6_the_whole_block_0_0_taken_gives_the_same_segments_and_crossings()
    {
        GridCell[] taken = [C(0, 0), C(1, 0), C(0, 1), C(1, 1)];
        Segments(Block00, CityStreets.Segments(taken), "Segments of taken cells (0, 0), (1, 0), (0, 1), (1, 1)");
        Crossings(Block00Crossings, CityStreets.Crossings(taken), "Crossings of taken cells (0, 0), (1, 0), (0, 1), (1, 1)");
    }

    /// <summary>B4: a segment is written with the corner of the smaller x or z first, and is one cell edge long.</summary>
    [Fact]
    public void AC6_B4_every_segment_runs_from_the_smaller_corner_and_is_one_cell_edge()
    {
        foreach (var segment in CityStreets.Segments(First(25)))
        {
            var dx = segment.To.X - segment.From.X;
            var dz = segment.To.Z - segment.From.Z;
            Assert.True(
                (dx == 1 && dz == 0) || (dx == 0 && dz == 1),
                $"Segment {Show(segment)} is not one cell edge from its smaller corner to its larger one.");
        }
    }

    [Fact]
    public void AC7_two_blocks_sharing_a_side_give_14_segments_with_the_shared_side_once()
    {
        StreetSegment[] blockBelow =
        [
            S((0, -2), (0, -1)), S((0, -1), (0, 0)), S((2, -2), (2, -1)), S((2, -1), (2, 0)),
            S((0, -2), (1, -2)), S((1, -2), (2, -2)), S((0, 0), (1, 0)), S((1, 0), (2, 0)),
        ];
        var expected = Block00.Concat(blockBelow).Distinct().ToArray();
        Assert.Equal(14, expected.Length); // the side on line z = 0, x from 0 to 2, is in both blocks

        Segments(expected, CityStreets.Segments([C(0, 0), C(0, -1)]), "Segments of taken cells (0, 0) and (0, -1)");
    }

    [Fact]
    public void AC7_two_blocks_sharing_a_side_give_6_crossings()
        => Crossings(
            [K(0, -2), K(2, -2), K(0, 0), K(2, 0), K(0, 2), K(2, 2)],
            CityStreets.Crossings([C(0, 0), C(0, -1)]),
            "Crossings of taken cells (0, 0) and (0, -1)");

    [Fact]
    public void AC8_taken_cell_20_20_gives_2_segments_and_1_crossing()
    {
        Segments([S((20, 20), (20, 21)), S((20, 20), (21, 20))], CityStreets.Segments([C(20, 20)]), "Segments of taken cell (20, 20)");
        Crossings([K(20, 20)], CityStreets.Crossings([C(20, 20)]), "Crossings of taken cell (20, 20)");
    }

    [Fact]
    public void AC8_taken_cell_minus_20_minus_20_gives_8_segments_and_4_crossings()
    {
        StreetSegment[] expected =
        [
            S((-20, -20), (-20, -19)), S((-20, -19), (-20, -18)),
            S((-18, -20), (-18, -19)), S((-18, -19), (-18, -18)),
            S((-20, -20), (-19, -20)), S((-19, -20), (-18, -20)),
            S((-20, -18), (-19, -18)), S((-19, -18), (-18, -18)),
        ];
        Segments(expected, CityStreets.Segments([C(-20, -20)]), "Segments of taken cell (-20, -20)");
        Crossings(
            [K(-20, -20), K(-18, -20), K(-20, -18), K(-18, -18)],
            CityStreets.Crossings([C(-20, -20)]),
            "Crossings of taken cell (-20, -20)");
    }

    /// <summary>"No segment ever lies on line 21": with every cell of the grid taken, and with the +x and +z edge cells.</summary>
    [Fact]
    public void AC8_no_segment_ever_lies_on_line_21()
    {
        GridCell[][] cases =
        [
            CityGrid.FillOrder(CityGrid.DefaultSize).ToArray(),
            [C(20, 20)],
            [C(20, 0)],
            [C(0, 20)],
            [C(20, -20), C(-20, 20)],
        ];

        foreach (var taken in cases)
        {
            foreach (var segment in CityStreets.Segments(taken))
            {
                var onLine21 = (segment.From.X == 21 && segment.To.X == 21) || (segment.From.Z == 21 && segment.To.Z == 21);
                Assert.False(onLine21, $"Segment {Show(segment)} lies on line 21.");
            }
        }
    }

    /// <summary>
    /// B2 and B4 at the +x edge: block (10, 0) is cells (20, 0) and (20, 1), one cell wide; it is framed on lines x = 20,
    /// z = 0 and z = 2 (not on x = 21).
    /// </summary>
    [Fact]
    public void AC8_B2_an_edge_block_1_cell_wide_is_framed_on_its_street_lines_only()
    {
        Segments(
            [S((20, 0), (20, 1)), S((20, 1), (20, 2)), S((20, 0), (21, 0)), S((20, 2), (21, 2))],
            CityStreets.Segments([C(20, 1)]),
            "Segments of taken cell (20, 1)");
        Crossings([K(20, 0), K(20, 2)], CityStreets.Crossings([C(20, 1)]), "Crossings of taken cell (20, 1)");
    }

    [Fact]
    public void AC9_the_20_houses_cells_give_44_segments()
    {
        var segments = CityStreets.Segments(First(20));
        NoDuplicates(segments, "Segments of the 20 houses' cells");
        Assert.Equal(44, segments.Count);
    }

    [Fact]
    public void AC9_the_20_houses_cells_give_15_crossings_at_minus_2_0_2_4_except_4_4()
    {
        var expected =
            from x in new[] { -2, 0, 2, 4 }
            from z in new[] { -2, 0, 2, 4 }
            where (x, z) != (4, 4)
            select K(x, z);

        Crossings(expected, CityStreets.Crossings(First(20)), "Crossings of the 20 houses' cells");
    }

    [Fact]
    public void AC9_the_first_25_cells_give_48_segments_and_16_crossings()
    {
        var segments = CityStreets.Segments(First(25));
        NoDuplicates(segments, "Segments of the first 25 cells");
        Assert.Equal(48, segments.Count);

        var expected = from x in new[] { -2, 0, 2, 4 } from z in new[] { -2, 0, 2, 4 } select K(x, z);
        Crossings(expected, CityStreets.Crossings(First(25)), "Crossings of the first 25 cells");
    }

    /// <summary>
    /// C2: with the 20 houses, the built blocks are the 3 × 3 blocks around the centre except block (1, 1). Each segment
    /// lies on a street line and beside at least one of those blocks (B4), and every side of them is there.
    /// </summary>
    [Fact]
    public void AC9_C2_the_20_houses_frame_the_3_by_3_blocks_around_the_centre_except_1_1()
    {
        var built = (from bx in new[] { -1, 0, 1 } from bz in new[] { -1, 0, 1 } where (bx, bz) != (1, 1) select (bx, bz)).ToArray();
        var expected = new HashSet<StreetSegment>();
        foreach (var (bx, bz) in built)
        {
            int x0 = 2 * bx, z0 = 2 * bz;
            for (var i = 0; i < 2; i++)
            {
                expected.Add(S((x0, z0 + i), (x0, z0 + i + 1)));
                expected.Add(S((x0 + 2, z0 + i), (x0 + 2, z0 + i + 1)));
                expected.Add(S((x0 + i, z0), (x0 + i + 1, z0)));
                expected.Add(S((x0 + i, z0 + 2), (x0 + i + 1, z0 + 2)));
            }
        }

        Segments(expected, CityStreets.Segments(First(20)), "Segments of the 20 houses' cells");
    }

    /// <summary>B4: "When a block empties, its streets go, except those another built block still needs."</summary>
    [Fact]
    public void AC9_B4_when_a_block_empties_only_the_streets_no_other_built_block_needs_go()
    {
        // 19 houses: the 20th, on cell (-1, 2), was the only one in block (-1, 1).
        var with20 = CityStreets.Segments(First(20)).ToHashSet();
        var with19 = CityStreets.Segments(First(19));

        Segments(
            with20.Except([S((-2, 2), (-2, 3)), S((-2, 3), (-2, 4)), S((-2, 4), (-1, 4)), S((-1, 4), (0, 4))]),
            with19,
            "Segments of the first 19 cells");
        Assert.Equal(40, with19.Count);
        Assert.Equal(14, CityStreets.Crossings(First(19)).Count);
    }

    /// <summary>The order the taken cells come in does not matter: the result is the same set.</summary>
    [Fact]
    public void AC9_the_order_of_the_taken_cells_does_not_change_the_streets()
    {
        var forward = First(25);
        var backward = forward.Reverse().ToArray();

        Segments(CityStreets.Segments(forward), CityStreets.Segments(backward), "Segments of the first 25 cells, given last first");
        Crossings(CityStreets.Crossings(forward), CityStreets.Crossings(backward), "Crossings of the first 25 cells, given last first");
    }

    /// <summary>
    /// Added in VERIFY: a cell given twice, and every cell of one block given, still frames the block once ("compared as
    /// sets, with no duplicates"; B4 "a street between two built blocks is there once").
    /// </summary>
    [Fact]
    public void AC6_a_cell_given_twice_gives_each_segment_and_crossing_once()
    {
        var taken = new[] { C(0, 0), C(0, 0), C(1, 1), C(0, 0) };

        Segments(CityStreets.Segments(new[] { C(0, 0) }), CityStreets.Segments(taken), "Segments of cell (0, 0) given three times and (1, 1)");
        Crossings(CityStreets.Crossings(new[] { C(0, 0) }), CityStreets.Crossings(taken), "Crossings of cell (0, 0) given three times and (1, 1)");
    }

    // ---- AC-10 From the grid ----

    [Fact]
    public void AC10_a_grid_synced_with_1_house_gives_the_8_segments_of_AC6()
    {
        var grid = GridWithHouses(1);

        Segments(Block00, CityStreets.Segments(grid), "Segments of a grid synced with Housing.BuildingCount 1");
        Crossings(Block00Crossings, CityStreets.Crossings(grid), "Crossings of a grid synced with Housing.BuildingCount 1");
    }

    [Fact]
    public void AC10_synced_again_with_0_houses_the_grid_gives_no_streets()
    {
        var grid = GridWithHouses(1);
        Assert.Equal(8, CityStreets.Segments(grid).Count);

        grid.Sync(City.Make(city => city.Housing.BuildingCount = 0));

        Assert.Empty(CityStreets.Segments(grid));
        Assert.Empty(CityStreets.Crossings(grid));
    }

    [Fact]
    public void AC10_a_grid_with_20_houses_gives_the_streets_of_AC9()
    {
        var grid = GridWithHouses(20);

        Segments(CityStreets.Segments(First(20)), CityStreets.Segments(grid), "Segments of a grid synced with 20 houses");
        Assert.Equal(44, CityStreets.Segments(grid).Count);
        Assert.Equal(15, CityStreets.Crossings(grid).Count);
    }

    /// <summary>B3: every type of building builds its block, not only houses.</summary>
    [Fact]
    public void AC10_B3_a_building_of_any_type_builds_its_block()
    {
        foreach (Action<CityState> set in new Action<CityState>[]
                 {
                     city => city.Commercial.BuildingCount = 1,
                     city => city.Industry.BuildingCount = 1,
                     city => city.Health.BuildingCount = 1,
                 })
        {
            var grid = new CityGrid();
            grid.Sync(City.Make(set));
            Assert.Single(grid.Buildings);

            Segments(Block00, CityStreets.Segments(grid), $"Segments of a grid with one {grid.Buildings[0].Type} building");
        }
    }

    /// <summary>
    /// "A city with more buildings than cells gives the streets of the placed ones only": 1700 houses fill the 1681 cells,
    /// so every block is built: every edge on the 21 even lines of each direction, 21 × 41 × 2 = 1722 segments, and the
    /// 21 × 21 = 441 even corners.
    /// </summary>
    [Fact]
    public void AC10_a_city_with_more_buildings_than_cells_gives_the_streets_of_the_placed_ones_only()
    {
        var grid = GridWithHouses(1700);
        Assert.Equal(1681, grid.Buildings.Count);
        Assert.Equal(19, grid.UnplacedCount(BuildingType.Housing));

        var segments = CityStreets.Segments(grid);
        Segments(CityStreets.Segments(grid.Buildings.Select(b => b.Cell)), segments, "Segments of a grid with 1700 houses");
        Assert.Equal(1722, segments.Count);

        var crossings = CityStreets.Crossings(grid);
        NoDuplicates(crossings, "Crossings of a grid with 1700 houses");
        Assert.Equal(441, crossings.Count);
    }

    // ---- AC-15 Internal ----

    /// <summary>Restated by spec 033 (A1), spec 035 (A1), spec 037 (B1), spec 039 (A1), spec 040 (A1), spec 041 (A1) and spec 043 (B1): the six modules as before, then Administration, Utilities, Telecom, Offices, Security, Emergency and Education, and no streets module.</summary>
    [Fact]
    public void AC15_CityModules_All_lists_the_same_six_modules_as_before_then_Administration()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 045 (B1): Transport fourteenth; restated by spec 046 (B1): Leisure fifteenth; restated by spec 047 (A1): Environment sixteenth; restated by spec 048 (A1): Tourism seventeenth; restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    [Fact]
    public void AC15_no_module_and_no_module_member_is_about_streets()
    {
        foreach (var module in CityModules.All)
        {
            Assert.DoesNotContain("street", module.Name, StringComparison.OrdinalIgnoreCase);
            foreach (var name in module.Variables.Concat(module.Methods.Select(method => method.Name)))
            {
                Assert.DoesNotContain("street", name, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    /// <summary>
    /// "import Streets gives the same error as importing any unknown name": the same kind, line and column, and the same
    /// message once the name is swapped, on a run with a city.
    /// </summary>
    [Fact]
    public void AC15_import_Streets_gives_the_same_error_as_importing_an_unknown_name()
    {
        var streets = Script.Run("import Streets\n", City.Options(City.Make()));
        var unknown = Script.Run("import Pavements\n", City.Options(City.Make()));

        Assert.NotNull(streets.Result);
        Assert.NotNull(unknown.Result);
        Assert.False(streets.Result!.Success, "import Streets succeeded; streets are not a module.");
        Assert.False(unknown.Result!.Success, "Setup: import Pavements succeeded.");

        var a = streets.Result.Error!;
        var b = unknown.Result.Error!;
        Assert.Equal(b.Kind, a.Kind);
        Assert.Equal(b.Line, a.Line);
        Assert.Equal(b.Column, a.Column);
        Assert.Equal(b.Message.Replace("Pavements", "Streets", StringComparison.Ordinal), a.Message);
    }
}
