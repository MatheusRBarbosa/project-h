using ProjectH.Scripting.API;

namespace ProjectH.Scripting.World;

/// <summary>Spec 045 D1: one stop model on the map: which model, where its node stands (X, Z) and its turn about +Y.</summary>
public sealed record TransportStopModel(TransportMode Mode, double X, double Z, double YawDegrees);

/// <summary>An axis-aligned rectangle on the ground, on X and Z.</summary>
public sealed record GroundRect(double MinX, double MinZ, double MaxX, double MaxZ);

/// <summary>
/// Spec 045 D2: one line's strip on the map: its colour (an index into <see cref="TransportMap.Palette"/>), the height it
/// lies at, and the rectangles that cover it, which never overlap one another.
/// </summary>
public sealed record TransportStrip(string LineName, int ColourIndex, double Height, IReadOnlyList<GroundRect> Rects);

/// <summary>
/// Spec 045 D1 and D2: where the City stage draws the city's transport. Worked out from the lines alone, so the map follows
/// the current lines, not the month's figures. Distances in metres.
/// </summary>
public static class TransportMap
{
    /// <summary>D2: the line colours, taken in turn by creation order.</summary>
    public static IReadOnlyList<string> Palette { get; } = ["#3E8ED0", "#4CAF6A", "#E0A23B", "#C2577A", "#8A6BC9", "#3BB3A9"];

    /// <summary>D2: a strip's width; lines sharing an edge lie this far apart.</summary>
    public const double StripWidth = 2;

    /// <summary>D2: the height of the first strip drawn, and how much higher each later one lies.</summary>
    public const double BaseHeight = 0.06;
    public const double HeightStep = 0.005;

    /// <summary>D1: where a shelter beside a metro station stands: this far along its street and this far to its side.</summary>
    public const double ShelterAlong = 6;
    public const double ShelterAside = 2.75;

    /// <summary>
    /// D1: one bus stop model on every corner with a bus stop and one metro station model on every corner with a metro
    /// station, corners in the order their first stop appears among the lines.
    /// </summary>
    public static IReadOnlyList<TransportStopModel> StopModels(TransportState transport)
    {
        var corners = new List<GridCorner>();
        var seen = new HashSet<GridCorner>();
        foreach (var line in transport.Lines)
        {
            foreach (var stop in line.Stops)
            {
                if (seen.Add(stop))
                {
                    corners.Add(stop);
                }
            }
        }

        var models = new List<TransportStopModel>();
        foreach (var corner in corners)
        {
            var (x, z) = CityLayout.CornerPoint(corner);
            var hasMetro = transport.Lines.Any(line => line.Mode == TransportMode.Metro && line.HasStopOn(corner));
            var firstBus = transport.Lines.FirstOrDefault(line => line.Mode == TransportMode.Bus && line.HasStopOn(corner));
            if (hasMetro)
            {
                models.Add(new TransportStopModel(TransportMode.Metro, x, z, 0));
            }

            if (firstBus is null)
            {
                continue;
            }

            if (!hasMetro)
            {
                models.Add(new TransportStopModel(TransportMode.Bus, x, z, 0));
                continue;
            }

            // Beside the station, on the sidewalk of the bus line's own street, facing it.
            var (dx, dz) = Heading(firstBus, corner);
            var alongX = dx != 0;
            var (sx, sz) = alongX ? (0, -1) : (-1, 0);
            models.Add(new TransportStopModel(
                TransportMode.Bus,
                x + ShelterAlong * dx + ShelterAside * sx,
                z + ShelterAlong * dz + ShelterAside * sz,
                alongX ? 0 : 90));
        }

        return models;
    }

    /// <summary>
    /// D1 "Which way": the unit direction from the line's stop on <paramref name="corner"/> along the first edge of its path
    /// toward the next stop; for its last stop, back along the last edge toward the previous stop; +X with no other stop.
    /// </summary>
    private static (int X, int Z) Heading(TransportLine line, GridCorner corner)
    {
        var stops = line.Stops;
        var at = IndexOf(stops, corner);
        if (at + 1 < stops.Count)
        {
            var next = stops[at + 1];
            return next.X != corner.X ? (Math.Sign(next.X - corner.X), 0) : (0, Math.Sign(next.Z - corner.Z));
        }

        if (at > 0)
        {
            // The path runs along x first, then along z, so its last edge is along z unless the z did not change.
            var previous = stops[at - 1];
            return previous.Z != corner.Z ? (0, Math.Sign(previous.Z - corner.Z)) : (Math.Sign(previous.X - corner.X), 0);
        }

        return (1, 0);
    }

    private static int IndexOf(IReadOnlyList<GridCorner> stops, GridCorner corner)
    {
        for (var i = 0; i < stops.Count; i++)
        {
            if (stops[i] == corner)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>D2: a strip for every line with at least 2 stops, in creation order.</summary>
    public static IReadOnlyList<TransportStrip> Strips(TransportState transport)
    {
        var drawn = transport.Lines.Where(line => line.Stops.Count >= 2).ToList();

        // "Offset on an edge": the lines on each edge, in creation order, each counted once.
        var onEdge = new Dictionary<(GridCorner, GridCorner), List<TransportLine>>();
        foreach (var line in drawn)
        {
            var path = line.Path;
            for (var k = 1; k < path.Count; k++)
            {
                var edge = Edge(path[k - 1], path[k]);
                if (!onEdge.TryGetValue(edge, out var lines))
                {
                    lines = [];
                    onEdge[edge] = lines;
                }

                if (lines.Count == 0 || !ReferenceEquals(lines[^1], line))
                {
                    lines.Add(line);
                }
            }
        }

        double Offset(TransportLine line, GridCorner from, GridCorner to)
        {
            var lines = onEdge[Edge(from, to)];
            return (lines.IndexOf(line) - (lines.Count - 1) / 2.0) * StripWidth;
        }

        var strips = new List<TransportStrip>();
        for (var order = 0; order < drawn.Count; order++)
        {
            var line = drawn[order];
            var centre = CentreLine(line.Path, (from, to) => Offset(line, from, to));
            var swept = new List<GroundRect>();
            for (var k = 1; k < centre.Count; k++)
            {
                var (a, b) = (centre[k - 1], centre[k]);
                const double half = StripWidth / 2;
                swept.Add(new GroundRect(
                    Math.Min(a.X, b.X) - half, Math.Min(a.Z, b.Z) - half, Math.Max(a.X, b.X) + half, Math.Max(a.Z, b.Z) + half));
            }

            strips.Add(new TransportStrip(line.Name, line.ColourIndex, BaseHeight + HeightStep * order, Disjoint(swept)));
        }

        return strips;
    }

    /// <summary>An edge as a key, whichever way it is walked.</summary>
    private static (GridCorner, GridCorner) Edge(GridCorner a, GridCorner b)
        => a.X < b.X || (a.X == b.X && a.Z < b.Z) ? (a, b) : (b, a);

    /// <summary>
    /// D2 "Centre line": each edge moved sideways by its offset (+Z for an edge along X, +X for an edge along Z); one point
    /// where the path turns, two where it goes straight on or turns back (a sideways step when the offset changes).
    /// </summary>
    private static List<(double X, double Z)> CentreLine(IReadOnlyList<GridCorner> path, Func<GridCorner, GridCorner, double> offset)
    {
        (double X, double Z) Shift(int edge)
        {
            var (from, to) = (path[edge - 1], path[edge]);
            var o = offset(from, to);
            return from.Z == to.Z ? (0, o) : (o, 0);
        }

        (double X, double Z) Moved(GridCorner corner, params (double X, double Z)[] shifts)
        {
            var (x, z) = CityLayout.CornerPoint(corner);
            foreach (var shift in shifts)
            {
                x += shift.X;
                z += shift.Z;
            }

            return (x, z);
        }

        var m = path.Count - 1;
        var points = new List<(double X, double Z)> { Moved(path[0], Shift(1)) };
        for (var k = 1; k < m; k++)
        {
            var alongXBefore = path[k - 1].Z == path[k].Z;
            var alongXAfter = path[k].Z == path[k + 1].Z;
            if (alongXBefore != alongXAfter)
            {
                points.Add(Moved(path[k], Shift(k), Shift(k + 1)));
            }
            else
            {
                points.Add(Moved(path[k], Shift(k)));
                points.Add(Moved(path[k], Shift(k + 1)));
            }
        }

        points.Add(Moved(path[m], Shift(m)));
        return points;
    }

    /// <summary>
    /// The union of the rectangles as rectangles that never overlap: the plane is cut along every rectangle side, the
    /// covered pieces of each band are joined into runs, and a run that repeats in the next band grows into it.
    /// </summary>
    public static IReadOnlyList<GroundRect> Disjoint(IReadOnlyList<GroundRect> rects)
    {
        var xs = rects.SelectMany(rect => new[] { rect.MinX, rect.MaxX }).Distinct().Order().ToArray();
        var zs = rects.SelectMany(rect => new[] { rect.MinZ, rect.MaxZ }).Distinct().Order().ToArray();
        var covered = new bool[Math.Max(0, xs.Length - 1), Math.Max(0, zs.Length - 1)];
        foreach (var rect in rects)
        {
            for (var i = Array.BinarySearch(xs, rect.MinX); xs[i] < rect.MaxX; i++)
            {
                for (var j = Array.BinarySearch(zs, rect.MinZ); zs[j] < rect.MaxZ; j++)
                {
                    covered[i, j] = true;
                }
            }
        }

        var result = new List<GroundRect>();
        var open = new Dictionary<(int From, int To), int>();
        for (var j = 0; j <= zs.Length - 1; j++)
        {
            var runs = new HashSet<(int, int)>();
            if (j < zs.Length - 1)
            {
                for (var i = 0; i < xs.Length - 1; i++)
                {
                    if (!covered[i, j]) continue;
                    var start = i;
                    while (i + 1 < xs.Length - 1 && covered[i + 1, j]) i++;
                    runs.Add((start, i + 1));
                }
            }

            foreach (var (run, from) in open.ToList())
            {
                if (!runs.Contains(run))
                {
                    result.Add(new GroundRect(xs[run.From], zs[from], xs[run.To], zs[j]));
                    open.Remove(run);
                }
            }

            foreach (var run in runs)
            {
                open.TryAdd(run, j);
            }
        }

        return result;
    }
}
