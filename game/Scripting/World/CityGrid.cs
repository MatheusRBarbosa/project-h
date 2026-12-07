using System.Collections.ObjectModel;
using ProjectH.Scripting.API;

namespace ProjectH.Scripting.World;

/// <summary>
/// Where every building of the city stands (spec 026 G1 to G11). Follows the four building_count values of a
/// <see cref="CityState"/> through <see cref="Sync"/>; bookkeeping for the view only, it never changes the city.
/// </summary>
public sealed class CityGrid
{
    public const int DefaultSize = 41;

    private static readonly BuildingType[] ModuleOrder =
        [BuildingType.Housing, BuildingType.Commercial, BuildingType.Industry, BuildingType.Health];

    private readonly IReadOnlyList<GridCell> _order;
    private readonly bool[] _occupied;            // by fill-order index
    private readonly List<(BuildingType Type, int Index)> _placed = []; // oldest placing first (G7)
    private readonly int[] _placedCount = new int[ModuleOrder.Length];
    private readonly int[] _unplacedCount = new int[ModuleOrder.Length]; // one number per type (G11)
    private int _searchFrom;                      // no free cell exists before this fill-order index
    private ReadOnlyCollection<PlacedBuilding>? _snapshot;

    /// <summary>ArgumentOutOfRangeException unless <paramref name="size"/> is odd and at least 1.</summary>
    public CityGrid(int size = DefaultSize)
    {
        _order = FillOrder(size);
        _occupied = new bool[_order.Count];
        Size = size;
    }

    public int Size { get; }

    /// <summary>Every placed building, oldest placing first (G7); a read-only snapshot (G10).</summary>
    public IReadOnlyList<PlacedBuilding> Buildings =>
        _snapshot ??= Array.AsReadOnly(_placed.Select(p => new PlacedBuilding(p.Type, _order[p.Index])).ToArray());

    public int PlacedCount(BuildingType type) => _placedCount[(int)type];

    public int UnplacedCount(BuildingType type) => _unplacedCount[(int)type];

    /// <summary>Follows the city's four building counts (G3, G4); true when anything changed (G8).</summary>
    public bool Sync(CityState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        int[] targets =
        [
            Math.Max(0, state.Housing.BuildingCount),
            Math.Max(0, state.Commercial.BuildingCount),
            Math.Max(0, state.Industry.BuildingCount),
            Math.Max(0, state.Health.BuildingCount),
        ];

        var changed = false;

        // Pass 1: removals, unplaced first, then the most recently placed of that type.
        foreach (var type in ModuleOrder)
        {
            var t = (int)type;
            long excess = (long)_placedCount[t] + _unplacedCount[t] - targets[t];
            if (excess <= 0) continue;

            var dropUnplaced = (int)Math.Min(excess, _unplacedCount[t]);
            if (dropUnplaced > 0)
            {
                _unplacedCount[t] -= dropUnplaced;
                excess -= dropUnplaced;
                changed = true;
            }

            for (var i = _placed.Count - 1; i >= 0 && excess > 0; i--)
            {
                if (_placed[i].Type != type) continue;
                var index = _placed[i].Index;
                _occupied[index] = false;
                if (index < _searchFrom) _searchFrom = index;
                _placed.RemoveAt(i);
                _placedCount[t]--;
                excess--;
                changed = true;
            }
        }

        // Pass 2: missing buildings become unplaced.
        foreach (var type in ModuleOrder)
        {
            var t = (int)type;
            long missing = targets[t] - ((long)_placedCount[t] + _unplacedCount[t]);
            if (missing <= 0) continue;
            _unplacedCount[t] += (int)missing;
            changed = true;
        }

        // Pass 3: placing, in module order, each on the first free cell it may take (spec 033 C1, C2).
        var zoning = Zoning(state.Administration.Districts);
        foreach (var type in ModuleOrder)
        {
            var t = (int)type;
            while (_unplacedCount[t] > 0 && _placed.Count < _occupied.Length)
            {
                var index = zoning is null || type == BuildingType.Health ? FirstFree() : FirstFreeFor(type, zoning);
                if (index < 0) break;
                _occupied[index] = true;
                _placed.Add((type, index));
                _unplacedCount[t]--;
                _placedCount[t]++;
                changed = true;
            }
        }

        if (changed) _snapshot = null;
        return changed;
    }

    /// <summary>The first free cell in fill order, anywhere. Only called while a cell is free.</summary>
    private int FirstFree()
    {
        while (_occupied[_searchFrom]) _searchFrom++;
        return _searchFrom;
    }

    /// <summary>
    /// Spec 033 C1: the first free cell in fill order among the districts that allow <paramref name="type"/>, else the
    /// first free cell outside every district, else -1.
    /// </summary>
    private int FirstFreeFor(BuildingType type, ZoneMask[] zoning)
    {
        var allowedBy = type switch
        {
            BuildingType.Housing => ZoneMask.Housing,
            BuildingType.Commercial => ZoneMask.Commercial,
            _ => ZoneMask.Industry,
        };

        var outside = -1;
        for (var i = _searchFrom; i < _occupied.Length; i++)
        {
            if (_occupied[i]) continue;
            var cell = zoning[i];
            if ((cell & allowedBy) != 0) return i;
            if (cell == ZoneMask.Outside && outside < 0) outside = i;
        }

        return outside;
    }

    /// <summary>
    /// What each cell (by fill-order index) allows: the zones of the district it is in, or Outside. Null when the
    /// city has no districts, so placing is exactly that of spec 026 (C3).
    /// </summary>
    private ZoneMask[]? Zoning(IReadOnlyList<District> districts)
    {
        if (districts.Count == 0) return null;

        var zoning = new ZoneMask[_order.Count];
        for (var i = 0; i < zoning.Length; i++)
        {
            var cell = _order[i];
            foreach (var district in districts)
            {
                if (!district.Contains(cell.X, cell.Z)) continue;
                var mask = ZoneMask.InDistrict;
                foreach (var zone in district.Zones)
                {
                    mask |= zone switch
                    {
                        ZoneType.Housing => ZoneMask.Housing,
                        ZoneType.Commercial => ZoneMask.Commercial,
                        _ => ZoneMask.Industry,
                    };
                }

                zoning[i] = mask;
                break;
            }
        }

        return zoning;
    }

    [Flags]
    private enum ZoneMask
    {
        Outside = 0,
        InDistrict = 1,
        Housing = 2,
        Commercial = 4,
        Industry = 8,
    }

    /// <summary>The cells of a size x size grid, nearest the centre first (G2). Same exceptions as the constructor.</summary>
    public static IReadOnlyList<GridCell> FillOrder(int size)
    {
        if (size < 1 || size % 2 == 0)
            throw new ArgumentOutOfRangeException(nameof(size), size, "The grid size must be odd and at least 1.");

        var half = size / 2;
        var cells = new GridCell[size * size];
        var n = 0;
        for (var z = -half; z <= half; z++)
            for (var x = -half; x <= half; x++)
                cells[n++] = new GridCell(x, z);

        Array.Sort(cells, static (a, b) =>
        {
            var byDistance = ((long)a.X * a.X + (long)a.Z * a.Z).CompareTo((long)b.X * b.X + (long)b.Z * b.Z);
            if (byDistance != 0) return byDistance;
            var byZ = a.Z.CompareTo(b.Z);
            return byZ != 0 ? byZ : a.X.CompareTo(b.X);
        });

        return Array.AsReadOnly(cells);
    }
}
