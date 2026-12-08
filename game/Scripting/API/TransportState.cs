using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 045 B3: one transport line: its name, its mode (fixed when it is created), its stops in route order, each on a grid
/// corner, and its colour in the palette of D2.
/// </summary>
public sealed class TransportLine
{
    private readonly List<GridCorner> _stops = [];
    private IReadOnlyList<GridCorner>? _path;

    internal TransportLine(string name, TransportMode mode, int colourIndex)
    {
        Name = name;
        Mode = mode;
        ColourIndex = colourIndex;
        Stops = _stops.AsReadOnly();
    }

    /// <summary>The name it was created with, compared exactly (B6).</summary>
    public string Name { get; }

    /// <summary>Bus or metro, fixed when the line is created.</summary>
    public TransportMode Mode { get; }

    /// <summary>The stops in route order: the order they were added, less the removed ones (B3, B6).</summary>
    public IReadOnlyList<GridCorner> Stops { get; }

    /// <summary>A2: every corner the line passes from its first stop to its last, in order, its stops included.</summary>
    public IReadOnlyList<GridCorner> Path => _path ??= WorkOutPath();

    /// <summary>D2: the line's place in the six-colour palette, 0 to 5, taken in turn when it is created.</summary>
    public int ColourIndex { get; }

    internal bool HasStopOn(GridCorner corner) => _stops.Contains(corner);

    internal void Add(GridCorner corner)
    {
        _stops.Add(corner);
        _path = null;
    }

    internal void Remove(GridCorner corner)
    {
        _stops.Remove(corner);
        _path = null;
    }

    /// <summary>A2: from each stop to the next, first along x on the stop's grid line, then along z.</summary>
    private IReadOnlyList<GridCorner> WorkOutPath()
    {
        var path = new List<GridCorner>();
        if (_stops.Count == 0)
        {
            return path.AsReadOnly();
        }

        path.Add(_stops[0]);
        for (var i = 1; i < _stops.Count; i++)
        {
            var (from, to) = (_stops[i - 1], _stops[i]);
            var x = from.X;
            while (x != to.X)
            {
                x += Math.Sign(to.X - x);
                path.Add(new GridCorner(x, from.Z));
            }

            var z = from.Z;
            while (z != to.Z)
            {
                z += Math.Sign(to.Z - z);
                path.Add(new GridCorner(to.X, z));
            }
        }

        return path.AsReadOnly();
    }
}

/// <summary>
/// Spec 045: the city's public transport, its lines and the houses their stops serve (B4, B5). The script methods of the
/// Transport module and the month step (item R) change it; hosts only read it. new CityState(): no line, every value 0.
/// </summary>
public sealed class TransportState
{
    /// <summary>A1: the smallest and largest corner coordinate.</summary>
    internal const int MinCorner = -20;
    internal const int MaxCorner = 21;

    /// <summary>D2: the number of colours in the palette.</summary>
    public const int PaletteSize = 6;

    private readonly List<TransportLine> _lines = [];
    private int _linesCreated;

    public TransportState()
    {
        Lines = _lines.AsReadOnly();
    }

    /// <summary>The lines in creation order.</summary>
    public IReadOnlyList<TransportLine> Lines { get; }

    /// <summary>Lines in the city (line_count).</summary>
    public int LineCount => _lines.Count;

    /// <summary>Stops of every line, bus stops and metro stations together (stop_count).</summary>
    public int StopCount => BusStopCount + MetroStationCount;

    /// <summary>Stops of every bus line.</summary>
    public int BusStopCount => StopsOf(TransportMode.Bus);

    /// <summary>Stops of every metro line.</summary>
    public int MetroStationCount => StopsOf(TransportMode.Metro);

    /// <summary>Houses standing on a cell that a stop of a line with at least 2 stops reaches (covered_houses).</summary>
    public int CoveredHouses { get; private set; }

    /// <summary>100 x covered_houses / Housing.building_count, 0 to 100; 0 when there are no houses (coverage).</summary>
    public double Coverage { get; private set; }

    /// <summary>Happiness points transport adds this month, set by the month step (happiness_bonus).</summary>
    public double HappinessBonus { get; internal set; }

    /// <summary>
    /// Goes up by one whenever a line or a stop is added or removed, so a host can tell the lines changed without comparing
    /// them.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>B5: whether some stop of a line with at least 2 stops reaches the cell (x, z); false outside the grid.</summary>
    public bool Covers(int x, int z)
    {
        const int half = CityGrid.DefaultSize / 2;
        if (x < -half || x > half || z < -half || z > half)
        {
            return false;
        }

        foreach (var line in _lines)
        {
            if (line.Stops.Count < 2)
            {
                continue;
            }

            var radius = Radius(line.Mode);
            foreach (var stop in line.Stops)
            {
                if (Reaches(stop, radius, x, z))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>B5, spec 056 B1: a stop reaches (x, z) within <paramref name="radius"/> cells, from its grid corner.</summary>
    internal static bool Reaches(GridCorner stop, int radius, int x, int z)
    {
        var (px, pz) = World.Coverage.PointOf(stop);
        return World.Coverage.Reaches(px, pz, radius, new GridCell(x, z));
    }

    /// <summary>Table F: the reach of a stop of that mode, in grid cells.</summary>
    internal static int Radius(TransportMode mode) => mode == TransportMode.Metro ? Tuning.MetroStationRadius : Tuning.BusStopRadius;

    /// <summary>
    /// Spec 048 A3: whether a stop of a line with at least 2 stops stands at most <paramref name="radius"/> cells from the
    /// centre of cell (x, z), by the reach rule of B5 whatever the line's mode.
    /// </summary>
    internal bool AnyStopWithin(int x, int z, int radius)
    {
        foreach (var line in _lines)
        {
            if (line.Stops.Count < 2) continue;
            foreach (var stop in line.Stops)
            {
                if (Reaches(stop, radius, x, z)) return true;
            }
        }

        return false;
    }

    internal TransportLine? Find(string name) => _lines.FirstOrDefault(line => line.Name == name);

    /// <summary>B6 create_line: false when the name is taken.</summary>
    internal bool CreateLine(string name, TransportMode mode)
    {
        if (Find(name) is not null)
        {
            return false;
        }

        _lines.Add(new TransportLine(name, mode, _linesCreated % PaletteSize));
        _linesCreated = _linesCreated % PaletteSize + 1;
        Version++;
        return true;
    }

    internal void RemoveLine(TransportLine line)
    {
        _lines.Remove(line);
        Version++;
    }

    internal void AddStop(TransportLine line, GridCorner corner)
    {
        line.Add(corner);
        Version++;
    }

    internal void RemoveStop(TransportLine line, GridCorner corner)
    {
        line.Remove(corner);
        Version++;
    }

    /// <summary>
    /// Works covered_houses and coverage out again (B4, B5) from <paramref name="grid"/>, which the caller has just synced:
    /// the houses placed on a cell some stop reaches, out of every house the city counts.
    /// </summary>
    internal void Recount(CityGrid grid, int houses)
    {
        var covered = 0;
        if (_lines.Any(line => line.Stops.Count >= 2))
        {
            foreach (var building in grid.Buildings)
            {
                if (building.Type == BuildingType.Housing && Covers(building.Cell.X, building.Cell.Z))
                {
                    covered++;
                }
            }
        }

        CoveredHouses = covered;
        Coverage = houses > 0 ? 100.0 * covered / houses : 0;
    }

    private int StopsOf(TransportMode mode)
    {
        var count = 0;
        foreach (var line in _lines)
        {
            if (line.Mode == mode)
            {
                count += line.Stops.Count;
            }
        }

        return count;
    }
}
