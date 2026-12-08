using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.World;

// Spec 066 - Building variants facing their street: houses, shops, workshops and offices in three looks picked by their
// cell, and buildings turned to face a street of their block. The Scripting criteria AC-1 to AC-8 on the public contract
// BuildingLook (HasVariants, VariantOf, FacingOf, YawDegrees, VariantCount) and Facing, with CityStreets for AC-5. The
// City-stage criteria AC-9 to AC-15 and AC-17 are in Game/BuildingVariantsGameTests.cs
// (game/tests/godot/spec066_building_variants.gd); AC-16 is a review.
//
// As the spec says: "the 41 × 41 grid" is the cells x and z from -20 to 20 (CityGrid.DefaultSize); a cell's x-side street
// line is x when x is even and x + 1 when odd, its z-side line likewise (F1); cell (x, z) spans the grid corners x to x + 1
// and z to z + 1 (spec 053), so its -X side lies on corner line x, its +X side on x + 1, and the same on Z.
// Tests named AC<n>_V<k>_ or AC<n>_F<k>_ check a sentence of that rule with cells the criterion does not use.

public class BuildingLookTests
{
    private static GridCell C(int x, int z) => new(x, z);

    /// <summary>V1: the six types with three looks.</summary>
    private static readonly BuildingType[] VariantTypes =
    [
        BuildingType.Housing, BuildingType.Commercial, BuildingType.Industry,
        BuildingType.IndustryIntermediate, BuildingType.IndustryHighTech, BuildingType.Office,
    ];

    private static readonly BuildingType[] OtherTypes = Enum.GetValues<BuildingType>().Except(VariantTypes).ToArray();

    private const int Half = CityGrid.DefaultSize / 2;

    /// <summary>Every cell of the 41 × 41 grid.</summary>
    private static IEnumerable<GridCell> Grid()
    {
        for (var x = -Half; x <= Half; x++)
        for (var z = -Half; z <= Half; z++)
            yield return C(x, z);
    }

    private static readonly (int X, int Z)[] SideNeighbours = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    private static bool OnGrid(GridCell cell) => Math.Abs(cell.X) <= Half && Math.Abs(cell.Z) <= Half;

    public static TheoryData<BuildingType> VariantTypeData() => new(VariantTypes);

    public static TheoryData<BuildingType> OtherTypeData() => new(OtherTypes);

    // --- AC-1: the variant from the cell (V2) -------------------------------------------------------------

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 0, 1)]
    [InlineData(0, 1, 2)]
    [InlineData(1, 1, 0)]
    [InlineData(-1, 0, 2)]
    [InlineData(0, -1, 1)]
    [InlineData(1, 2, 2)]
    public void AC1_VariantOf_Housing_on_the_cell_is_the_spec_value(int x, int z, int expected)
        => Assert.Equal(expected, BuildingLook.VariantOf(BuildingType.Housing, C(x, z)));

    /// <summary>V2: (x + 2z) mod 3, the remainder from 0 to 2 also for negative x and z, for each of the six types.</summary>
    [Theory]
    [MemberData(nameof(VariantTypeData))]
    public void AC1_V2_every_variant_type_uses_x_plus_2z_mod_3_with_a_remainder_from_0_to_2(BuildingType type)
    {
        foreach (var cell in new[] { C(-20, -20), C(-7, 3), C(5, -11), C(20, 20), C(-1, -1), C(2, -2), C(-3, 0), C(13, 17) })
        {
            var expected = ((cell.X + 2 * cell.Z) % 3 + 3) % 3;
            Assert.True(BuildingLook.VariantOf(type, cell) == expected,
                $"VariantOf({type}, ({cell.X}, {cell.Z})) is {BuildingLook.VariantOf(type, cell)}; (x + 2z) mod 3 is {expected}.");
        }
    }

    [Fact]
    public void AC1_V1_VariantCount_is_3()
        => Assert.Equal(3, BuildingLook.VariantCount);

    // --- AC-2: neighbours never share a variant (V2) ----------------------------------------------------------

    [Theory]
    [MemberData(nameof(VariantTypeData))]
    public void AC2_on_every_cell_the_variant_is_0_1_or_2_and_differs_from_every_cell_sharing_a_side(BuildingType type)
    {
        var bad = new List<string>();
        foreach (var cell in Grid())
        {
            var variant = BuildingLook.VariantOf(type, cell);
            if (variant is < 0 or > 2)
                bad.Add($"({cell.X}, {cell.Z}) is {variant}");
            foreach (var (dx, dz) in SideNeighbours)
            {
                var next = C(cell.X + dx, cell.Z + dz);
                if (OnGrid(next) && BuildingLook.VariantOf(type, next) == variant)
                    bad.Add($"({cell.X}, {cell.Z}) and ({next.X}, {next.Z}) are both {variant}");
            }
        }

        Assert.True(bad.Count == 0, $"{type}: {bad.Count} problems, first {string.Join("; ", bad.Take(5))}.");
    }

    /// <summary>V2: "two cells that touch only at a corner may" share a variant: (0, 0) and (1, 1) are both a.</summary>
    [Fact]
    public void AC2_V2_cells_touching_only_at_a_corner_may_share_a_variant()
        => Assert.Equal(BuildingLook.VariantOf(BuildingType.Office, C(0, 0)), BuildingLook.VariantOf(BuildingType.Office, C(1, 1)));

    /// <summary>V2: "whatever stands on them": a house and a shop side by side still differ.</summary>
    [Fact]
    public void AC2_V2_two_side_neighbours_of_different_variant_types_also_differ()
    {
        Assert.NotEqual(BuildingLook.VariantOf(BuildingType.Housing, C(0, 0)), BuildingLook.VariantOf(BuildingType.Commercial, C(1, 0)));
        Assert.NotEqual(BuildingLook.VariantOf(BuildingType.IndustryHighTech, C(4, 4)), BuildingLook.VariantOf(BuildingType.Office, C(4, 5)));
    }

    // --- AC-3: which types have variants (V1) ----------------------------------------------------------------

    [Theory]
    [MemberData(nameof(VariantTypeData))]
    public void AC3_HasVariants_is_true_for_the_six_variant_types(BuildingType type)
        => Assert.True(BuildingLook.HasVariants(type), $"HasVariants({type}) is false.");

    [Theory]
    [MemberData(nameof(OtherTypeData))]
    public void AC3_HasVariants_is_false_for_every_other_type(BuildingType type)
        => Assert.False(BuildingLook.HasVariants(type), $"HasVariants({type}) is true.");

    [Theory]
    [MemberData(nameof(OtherTypeData))]
    public void AC3_VariantOf_is_0_on_every_cell_for_a_type_without_variants(BuildingType type)
    {
        var bad = Grid().Where(cell => BuildingLook.VariantOf(type, cell) != 0).Take(5).Select(cell => $"({cell.X}, {cell.Z})").ToArray();
        Assert.True(bad.Length == 0, $"VariantOf({type}, …) is not 0 on {string.Join(", ", bad)}.");
    }

    /// <summary>"on any cell": beyond the grid too, the rule needs no grid.</summary>
    [Theory]
    [MemberData(nameof(OtherTypeData))]
    public void AC3_VariantOf_is_0_for_a_type_without_variants_on_cells_beyond_the_grid(BuildingType type)
    {
        Assert.Equal(0, BuildingLook.VariantOf(type, C(1, 0)));
        Assert.Equal(0, BuildingLook.VariantOf(type, C(-31, 47)));
    }

    // --- AC-4: the facing (F2) ---------------------------------------------------------------------------

    [Theory]
    [InlineData(0, 0, Facing.MinusZ)]
    [InlineData(1, 0, Facing.PlusX)]
    [InlineData(1, 1, Facing.PlusZ)]
    [InlineData(0, 1, Facing.MinusX)]
    [InlineData(-1, 0, Facing.PlusX)]
    [InlineData(2, -1, Facing.MinusX)]
    [InlineData(20, 20, Facing.MinusZ)]
    public void AC4_FacingOf_the_cell_is_the_spec_facing(int x, int z, Facing expected)
        => Assert.Equal(expected, BuildingLook.FacingOf(C(x, z)));

    /// <summary>F2: odd and even as for any whole number, negatives included (-1 is odd).</summary>
    [Theory]
    [InlineData(-2, -2, Facing.MinusZ)]
    [InlineData(-1, -2, Facing.PlusX)]
    [InlineData(-1, -1, Facing.PlusZ)]
    [InlineData(-2, -1, Facing.MinusX)]
    [InlineData(-20, -20, Facing.MinusZ)]
    [InlineData(-19, -19, Facing.PlusZ)]
    [InlineData(20, -19, Facing.MinusX)]
    [InlineData(-19, 20, Facing.PlusX)]
    public void AC4_F2_negative_cells_take_odd_and_even_as_for_any_whole_number(int x, int z, Facing expected)
        => Assert.Equal(expected, BuildingLook.FacingOf(C(x, z)));

    // --- AC-5: every facing points at a street of the cell's block (F1) ----------------------------------------

    [Fact]
    public void AC5_on_every_cell_the_facing_points_at_a_street_line_with_a_segment_of_that_cells_block_on_that_side()
    {
        var bad = new List<string>();
        foreach (var cell in Grid())
        {
            var facing = BuildingLook.FacingOf(cell);
            var xLine = cell.X % 2 == 0 ? cell.X : cell.X + 1;
            var zLine = cell.Z % 2 == 0 ? cell.Z : cell.Z + 1;
            var line = facing is Facing.PlusX or Facing.MinusX ? xLine : zLine;
            if (!CityStreets.IsStreetLine(line))
                bad.Add($"({cell.X}, {cell.Z}) faces {facing}, line {line} is no street line");

            // The side of the cell the facing names, as the corners of its edge.
            var edge = facing switch
            {
                Facing.MinusZ => (new GridCorner(cell.X, cell.Z), new GridCorner(cell.X + 1, cell.Z)),
                Facing.PlusZ => (new GridCorner(cell.X, cell.Z + 1), new GridCorner(cell.X + 1, cell.Z + 1)),
                Facing.MinusX => (new GridCorner(cell.X, cell.Z), new GridCorner(cell.X, cell.Z + 1)),
                _ => (new GridCorner(cell.X + 1, cell.Z), new GridCorner(cell.X + 1, cell.Z + 1)),
            };
            var onSide = facing is Facing.PlusX or Facing.MinusX ? edge.Item1.X == line : edge.Item1.Z == line;
            if (!onSide)
                bad.Add($"({cell.X}, {cell.Z}) faces {facing}, whose side is not on its street line {line}");
            var segments = CityStreets.Segments([cell]);
            if (!segments.Any(s => (s.From == edge.Item1 && s.To == edge.Item2) || (s.From == edge.Item2 && s.To == edge.Item1)))
                bad.Add($"({cell.X}, {cell.Z}) faces {facing}: no segment of Segments([cell]) lies on that side");
        }

        Assert.True(bad.Count == 0, $"{bad.Count} cells, first {string.Join("; ", bad.Take(5))}.");
    }

    /// <summary>F1: the +x and +z edge cells (20) are even, so they never face the grass border line 21.</summary>
    [Theory]
    [InlineData(20, 0)]
    [InlineData(20, 7)]
    [InlineData(3, 20)]
    [InlineData(20, 20)]
    public void AC5_F1_edge_cells_never_face_the_border_line_21(int x, int z)
    {
        var facing = BuildingLook.FacingOf(C(x, z));
        if (x == 20)
            Assert.NotEqual(Facing.PlusX, facing);
        if (z == 20)
            Assert.NotEqual(Facing.PlusZ, facing);
    }

    // --- AC-6: the pinwheel ------------------------------------------------------------------------------

    [Fact]
    public void AC6_in_every_2_x_2_block_the_four_cells_have_four_different_facings()
    {
        var bad = new List<string>();
        for (var bx = -Half; bx <= Half; bx += 2)
        for (var bz = -Half; bz <= Half; bz += 2)
        {
            var facings = new[] { C(bx, bz), C(bx + 1, bz), C(bx, bz + 1), C(bx + 1, bz + 1) }.Select(BuildingLook.FacingOf).ToArray();
            if (facings.Distinct().Count() != 4)
                bad.Add($"block ({bx}, {bz}): {string.Join(", ", facings)}");
        }

        Assert.True(bad.Count == 0, $"{bad.Count} blocks, first {string.Join("; ", bad.Take(5))}.");
    }

    // --- AC-7: the yaw (F4) ------------------------------------------------------------------------------

    [Theory]
    [InlineData(Facing.PlusZ, 0)]
    [InlineData(Facing.PlusX, 90)]
    [InlineData(Facing.MinusZ, 180)]
    [InlineData(Facing.MinusX, 270)]
    public void AC7_YawDegrees_of_the_facing(Facing facing, double expected)
        => Assert.Equal(expected, BuildingLook.YawDegrees(facing), 6);

    [Fact]
    public void AC7_Facing_has_exactly_the_four_values_PlusZ_PlusX_MinusZ_MinusX()
        => Assert.Equal(["PlusZ", "PlusX", "MinusZ", "MinusX"], Enum.GetNames<Facing>());

    // --- AC-8: no state (V3, F5) ---------------------------------------------------------------------------

    private static Dictionary<(BuildingType, GridCell), (int, Facing)> Everything()
    {
        var all = new Dictionary<(BuildingType, GridCell), (int, Facing)>();
        foreach (var type in Enum.GetValues<BuildingType>())
        foreach (var cell in Grid())
            all[(type, cell)] = (BuildingLook.VariantOf(type, cell), BuildingLook.FacingOf(cell));
        return all;
    }

    private static void Same(Dictionary<(BuildingType, GridCell), (int, Facing)> before, string when)
    {
        var after = Everything();
        var changed = before.Where(pair => after[pair.Key] != pair.Value).Take(5)
            .Select(pair => $"{pair.Key.Item1} on ({pair.Key.Item2.X}, {pair.Key.Item2.Z})").ToArray();
        Assert.True(changed.Length == 0, $"{when}, VariantOf or FacingOf changed for {string.Join(", ", changed)}.");
    }

    [Fact]
    public void AC8_the_same_calls_give_the_same_results_on_a_new_grid_after_syncs_removals_and_rebuilds()
    {
        var before = Everything();
        var yaws = Enum.GetValues<Facing>().Select(BuildingLook.YawDegrees).ToArray();

        var grid = new CityGrid();
        Same(before, "On a new CityGrid");

        var state = City.Make(city =>
        {
            city.Housing.BuildingCount = 20;
            city.Commercial.BuildingCount = 3;
            city.Industry.BuildingCount = 3;
            city.Offices.BuildingCount = 2;
        });
        grid.Sync(state);
        Same(before, "After a sync with 20 houses, 3 shops, 3 workshops and 2 offices");

        state.Housing.BuildingCount = 12;
        state.Commercial.BuildingCount = 0;
        grid.Sync(state);
        Same(before, "After removals (12 houses, no shop)");

        state.Housing.BuildingCount = 25;
        state.Commercial.BuildingCount = 4;
        grid.Sync(state);
        Same(before, "After rebuilds (25 houses, 4 shops)");

        _ = new CityGrid(11);
        Same(before, "After a new CityGrid of size 11");
        Assert.Equal(yaws, Enum.GetValues<Facing>().Select(BuildingLook.YawDegrees).ToArray());
    }

    /// <summary>V3: the same building type on the same cell always shows the same variant, whatever it is asked between.</summary>
    [Fact]
    public void AC8_V3_asking_in_any_order_gives_the_same_variant_and_facing()
    {
        var first = BuildingLook.VariantOf(BuildingType.Housing, C(1, 2));
        var facing = BuildingLook.FacingOf(C(1, 2));
        foreach (var cell in Grid().Reverse())
        {
            BuildingLook.VariantOf(BuildingType.Office, cell);
            BuildingLook.FacingOf(cell);
        }

        Assert.Equal(first, BuildingLook.VariantOf(BuildingType.Housing, C(1, 2)));
        Assert.Equal(facing, BuildingLook.FacingOf(C(1, 2)));
    }
}
