namespace ProjectH.Scripting.World;

/// <summary>
/// Spec 053 B1 to B6: the streets of the 41 x 41 grid, worked out from the cells that are taken. Streets run on the
/// grid lines with an even corner coordinate, and frame every 2 x 2 block (1 wide at the +x and +z edge) that holds
/// at least one taken cell. Cells outside the grid are ignored.
/// </summary>
public static class CityStreets
{
    private const int Half = CityGrid.DefaultSize / 2; // cells and street lines from −20 to 20

    /// <summary>B1: an even corner coordinate inside the grid (−20 to 20). Line 21 and anything outside never carry a street.</summary>
    public static bool IsStreetLine(int coordinate) => coordinate % 2 == 0 && coordinate >= -Half && coordinate <= Half;

    /// <summary>B2: the block of a cell, (floor(X / 2), floor(Z / 2)).</summary>
    public static (int X, int Z) BlockOf(GridCell cell) => (FloorHalf(cell.X), FloorHalf(cell.Z));

    /// <summary>B4: every segment next to a built block, once each, in a stable order.</summary>
    public static IReadOnlyList<StreetSegment> Segments(IEnumerable<GridCell> taken)
    {
        var segments = new List<StreetSegment>();
        var seen = new HashSet<StreetSegment>();
        void Add(StreetSegment segment)
        {
            if (seen.Add(segment)) segments.Add(segment);
        }

        foreach (var (bx, bz) in BuiltBlocks(taken))
        {
            // Corner span of the block: from 2b to 2b + width, width 2 except at the +x / +z edge.
            int x0 = 2 * bx, z0 = 2 * bz;
            int x1 = Math.Min(x0 + 2, Half + 1), z1 = Math.Min(z0 + 2, Half + 1);

            foreach (var x in new[] { x0, x1 })
            {
                if (!IsStreetLine(x)) continue;
                for (var z = z0; z < z1; z++) Add(new StreetSegment(new GridCorner(x, z), new GridCorner(x, z + 1)));
            }

            foreach (var z in new[] { z0, z1 })
            {
                if (!IsStreetLine(z)) continue;
                for (var x = x0; x < x1; x++) Add(new StreetSegment(new GridCorner(x, z), new GridCorner(x + 1, z)));
            }
        }

        return segments.AsReadOnly();
    }

    /// <summary>B5: every corner with both coordinates even that ends at least one segment, once each.</summary>
    public static IReadOnlyList<GridCorner> Crossings(IEnumerable<GridCell> taken)
    {
        var crossings = new List<GridCorner>();
        var seen = new HashSet<GridCorner>();
        foreach (var segment in Segments(taken))
        {
            foreach (var end in new[] { segment.From, segment.To })
            {
                if (IsStreetLine(end.X) && IsStreetLine(end.Z) && seen.Add(end)) crossings.Add(end);
            }
        }

        return crossings.AsReadOnly();
    }

    /// <summary>
    /// B3: the streets of the grid's placed buildings; counted but unplaced buildings build nothing. Spec 065 R9: a ruin
    /// counts as something standing in its block until a new building takes its cell.
    /// </summary>
    public static IReadOnlyList<StreetSegment> Segments(CityGrid grid) => Segments(TakenCells(grid));

    public static IReadOnlyList<GridCorner> Crossings(CityGrid grid) => Crossings(TakenCells(grid));

    private static IEnumerable<GridCell> TakenCells(CityGrid grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        return grid.Buildings.Select(building => building.Cell).Concat(grid.Ruins.Select(ruin => ruin.Cell));
    }

    /// <summary>The built blocks, each once, sorted by Z then X so the result does not depend on the cells' order.</summary>
    private static IEnumerable<(int X, int Z)> BuiltBlocks(IEnumerable<GridCell> taken)
    {
        ArgumentNullException.ThrowIfNull(taken);
        return taken
            .Where(cell => Math.Abs(cell.X) <= Half && Math.Abs(cell.Z) <= Half)
            .Select(BlockOf)
            .Distinct()
            .OrderBy(block => block.Z)
            .ThenBy(block => block.X);
    }

    private static int FloorHalf(int value) => value >> 1; // arithmetic shift floors toward −infinity
}
