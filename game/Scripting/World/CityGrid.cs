using System.Collections.ObjectModel;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.World;

/// <summary>
/// Where every building of the city stands (spec 026 G1 to G11). Follows the building_count values, the utility
/// plant_count and the telecom towers of a <see cref="CityState"/> through <see cref="Sync"/>; it never changes the city's
/// values. Spec 035 (D-116): a utility plant keeps a Chebyshev distance of at least
/// <see cref="Tuning.PlantHouseDistance"/> from every house, both when it is placed and when houses are placed after it.
/// Spec 037: the city owns one (<see cref="CityState.Grid"/>); towers stand on the cells the code chose, placed before
/// every fill-order building. Spec 040 G1 (D-116): police stations take the first free cell, ignoring districts; a prison
/// takes the first free cell among the 8 around any police station, and waits unplaced while there is none. Spec 041 G1:
/// fire stations, placed after prisons, take the first free cell, ignoring districts. Spec 043 E1: so do schools, high
/// schools and universities, in that order after fire stations. Spec 060 C1: and research centres, after universities. Spec 047 C1: and cleaning stations, after them. Spec 048
/// C1: and attractions, then hotels, after cleaning stations. Spec 050 G1: intermediate, then high-tech workshops come right
/// after the basic ones and are placed like them (ZoneType.INDUSTRY).
/// </summary>
public sealed class CityGrid
{
    public const int DefaultSize = 41;

    private static readonly BuildingType[] ModuleOrder =
        [
            BuildingType.Housing, BuildingType.Commercial, BuildingType.Industry, BuildingType.IndustryIntermediate,
            BuildingType.IndustryHighTech, BuildingType.Health, BuildingType.UtilityPlant,
            BuildingType.UtilityStorage, BuildingType.Office, BuildingType.PoliceStation, BuildingType.Prison, BuildingType.FireStation,
            BuildingType.School, BuildingType.HighSchool, BuildingType.University, BuildingType.ResearchCentre,
            BuildingType.CleaningStation,
            BuildingType.Attraction, BuildingType.Hotel,
        ];

    private static readonly Dictionary<int, IReadOnlyList<GridCell>> FillOrders = new();

    private static readonly int TypeCount = Enum.GetValues<BuildingType>().Length;

    private readonly IReadOnlyList<GridCell> _order;
    private readonly int[] _indexAt;              // by (z + half) * size + x + half: the fill-order index of that cell
    private readonly int[][] _near;               // by fill-order index: the cells closer than PlantHouseDistance
    private readonly bool[] _occupied;            // by fill-order index
    private readonly BuildingType?[] _chosen;     // by fill-order index: a tower (spec 037) or leisure place (spec 046) there
    private readonly int[] _housesNear;           // by fill-order index: houses on the cells of _near
    private readonly int[] _plantsNear;           // by fill-order index: plants on the cells of _near
    private readonly int[][] _around;             // by fill-order index: the 8 cells around it (spec 040, D-116)
    private readonly int[] _stationsAround;       // by fill-order index: police stations on the cells of _around
    private readonly List<(BuildingType Type, int Index)> _placed = []; // oldest placing first (G7)
    private readonly int[] _placedCount = new int[TypeCount];
    private readonly int[] _unplacedCount = new int[TypeCount]; // one number per type (G11), fill-order buildings
    private readonly int[] _chosenCount = new int[TypeCount];   // placed on a chosen cell (spec 037, 046, 056), by type
    private readonly int[] _chosenUnplaced = new int[TypeCount]; // given a cell outside the grid or already taken
    private int _searchFrom;                      // no free cell exists before this fill-order index
    private ReadOnlyCollection<PlacedBuilding>? _snapshot;
    private readonly List<Ruin> _ruins = [];      // spec 065 R4: oldest first, at most one per cell
    private ReadOnlyCollection<Ruin>? _ruinSnapshot;
    private int _version;

    /// <summary>ArgumentOutOfRangeException unless <paramref name="size"/> is odd and at least 1.</summary>
    public CityGrid(int size = DefaultSize)
    {
        _order = CachedFillOrder(size);
        _occupied = new bool[_order.Count];
        _chosen = new BuildingType?[_order.Count];
        _housesNear = new int[_order.Count];
        _plantsNear = new int[_order.Count];
        _indexAt = IndexAt(_order, size);
        _near = Neighbourhoods(_order, _indexAt, size, Tuning.PlantHouseDistance - 1);
        _around = Neighbourhoods(_order, _indexAt, size, 1);
        _stationsAround = new int[_order.Count];
        Size = size;
    }

    public int Size { get; }

    /// <summary>Every placed building, oldest placing first (G7); a read-only snapshot (G10).</summary>
    public IReadOnlyList<PlacedBuilding> Buildings =>
        _snapshot ??= Array.AsReadOnly(_placed.Select(p => new PlacedBuilding(p.Type, _order[p.Index])).ToArray());

    /// <summary>Spec 065 R4: the ruins on the grid, oldest first, at most one per cell; a read-only snapshot.</summary>
    public IReadOnlyList<Ruin> Ruins => _ruinSnapshot ??= Array.AsReadOnly(_ruins.ToArray());

    /// <summary>Spec 065 R4: the kind of the ruin on <paramref name="cell"/>; null when none stands there or the cell is beyond the grid.</summary>
    public RuinKind? RuinAt(GridCell cell)
    {
        if (IndexOf(cell) < 0) return null;
        foreach (var ruin in _ruins)
        {
            if (ruin.Cell == cell) return ruin.Kind;
        }

        return null;
    }

    /// <summary>Spec 065 R7: rises whenever the grid changes, a ruin appearing or going included.</summary>
    public int Version => _version;

    public int PlacedCount(BuildingType type) => _placedCount[(int)type];

    public int UnplacedCount(BuildingType type) => _unplacedCount[(int)type] + _chosenUnplaced[(int)type];

    /// <summary>
    /// Follows the city's building counts, plant count and towers (G3, G4; spec 037 A4); true when anything changed (G8).
    /// </summary>
    public bool Sync(CityState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        // By BuildingType; towers follow their own cells (spec 037 A4), not a count.
        var targets = new int[TypeCount];
        targets[(int)BuildingType.Housing] = Math.Max(0, state.Housing.BuildingCount);
        targets[(int)BuildingType.Commercial] = Math.Max(0, state.Commercial.BuildingCount);
        targets[(int)BuildingType.Industry] = Math.Max(0, state.Industry.BuildingCount);
        targets[(int)BuildingType.IndustryIntermediate] = Math.Max(0, state.Industry.IntermediateBuildingCount);
        targets[(int)BuildingType.IndustryHighTech] = Math.Max(0, state.Industry.HighTechBuildingCount);
        targets[(int)BuildingType.Health] = Math.Max(0, state.Health.BuildingCount);
        targets[(int)BuildingType.UtilityPlant] = Math.Max(0, state.Utilities.PlantCount);
        targets[(int)BuildingType.UtilityStorage] = Math.Max(0, state.Utilities.StorageCount);
        targets[(int)BuildingType.Office] = Math.Max(0, state.Offices.BuildingCount);
        targets[(int)BuildingType.PoliceStation] = Math.Max(0, state.Security.BuildingCount);
        targets[(int)BuildingType.Prison] = Math.Max(0, state.Security.PrisonCount);
        targets[(int)BuildingType.FireStation] = Math.Max(0, state.Emergency.BuildingCount);
        targets[(int)BuildingType.School] = Math.Max(0, state.Education.BasicSchools);
        targets[(int)BuildingType.HighSchool] = Math.Max(0, state.Education.MiddleSchools);
        targets[(int)BuildingType.University] = Math.Max(0, state.Education.AdvancedSchools);
        targets[(int)BuildingType.ResearchCentre] = Math.Max(0, state.Education.ResearchCentres);
        targets[(int)BuildingType.CleaningStation] = Math.Max(0, state.Environment.BuildingCount);
        targets[(int)BuildingType.Attraction] = Math.Max(0, state.Tourism.BuildingCount);
        targets[(int)BuildingType.Hotel] = Math.Max(0, state.Tourism.HotelCount);

        // Spec 056 A4: the buildings the code put on a chosen cell are not part of the fill order.
        var wanted = ChosenCells(state);
        foreach (var (type, _) in wanted) targets[(int)type]--;
        for (var t = 0; t < TypeCount; t++) targets[t] = Math.Max(0, targets[t]);
        var changed = RemoveChosen(wanted);

        // Pass 1: removals, unplaced first, then the most recently placed of that type.
        foreach (var type in ModuleOrder)
        {
            var t = (int)type;
            long excess = (long)_placedCount[t] - _chosenCount[t] + _unplacedCount[t] - targets[t];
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
                if (_placed[i].Type != type || _chosen[_placed[i].Index] == type) continue;
                var index = _placed[i].Index;
                _occupied[index] = false;
                if (index < _searchFrom) _searchFrom = index;
                Mark(type, index, -1);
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
            long missing = targets[t] - ((long)_placedCount[t] - _chosenCount[t] + _unplacedCount[t]);
            if (missing <= 0) continue;
            _unplacedCount[t] += (int)missing;
            changed = true;
        }

        // Spec 037 A4, spec 046 A2, spec 056 A4: towers, leisure places and service buildings on chosen cells stand on their
        // cells before any fill-order building is placed.
        changed |= PlaceChosen(wanted);

        // Pass 3: placing, in module order, each on the first free cell it may take (spec 033 C1, C2; spec 035 D-116).
        var zoning = Zoning(state.Administration.Districts);
        foreach (var type in ModuleOrder)
        {
            var t = (int)type;
            while (_unplacedCount[t] > 0 && _placed.Count < _occupied.Length)
            {
                var index = type switch
                {
                    BuildingType.Health or BuildingType.UtilityStorage or BuildingType.PoliceStation or BuildingType.FireStation
                        or BuildingType.School or BuildingType.HighSchool or BuildingType.University or BuildingType.ResearchCentre
                        or BuildingType.CleaningStation or BuildingType.Attraction or BuildingType.Hotel => FirstFree(),
                    BuildingType.Prison => FirstFreeNextToStation(),
                    BuildingType.UtilityPlant => FirstFreeAwayFrom(_housesNear),
                    BuildingType.Housing when zoning is null => FirstFreeAwayFrom(_plantsNear),
                    _ when zoning is null => FirstFree(),
                    _ => FirstFreeFor(type, zoning),
                };
                if (index < 0) break;
                _occupied[index] = true;
                ClearRuin(index);
                Mark(type, index, 1);
                _placed.Add((type, index));
                _unplacedCount[t]--;
                _placedCount[t]++;
                changed = true;
            }
        }

        if (changed) Changed();
        return changed;
    }

    /// <summary>
    /// Spec 037 A5: whether one more utility plant would find a cell on this grid, a free cell with no house closer than
    /// <see cref="Tuning.PlantHouseDistance"/> (D-116). Utilities.build_plant() asks it of CityState.Grid after syncing it.
    /// </summary>
    public bool HasCellForPlant() => FirstFreeAwayFrom(_housesNear) >= 0;

    /// <summary>
    /// Spec 040 G1 (D-116): whether one more prison would find a cell on this grid, a free cell among the 8 around a police
    /// station. Security.build_prison() asks it of CityState.Grid after syncing it.
    /// </summary>
    public bool HasCellForPrison() => FirstFreeNextToStation() >= 0;

    /// <summary>Spec 056 A3: whether the cell is on this grid and nothing stands on it, as last synced.</summary>
    internal bool IsFreeCell(GridCell cell)
    {
        var index = IndexOf(cell);
        return index >= 0 && !_occupied[index];
    }

    /// <summary>Spec 056 amendment (D-116): whether a plant fits on the cell: free, with no house on the 8 cells around it.</summary>
    internal bool FitsPlant(GridCell cell)
    {
        var index = IndexOf(cell);
        return index >= 0 && !_occupied[index] && _housesNear[index] == 0;
    }

    /// <summary>Spec 056 amendment (D-116): whether a prison fits on the cell: free, with a police station on the 8 cells around it.</summary>
    internal bool FitsPrison(GridCell cell)
    {
        var index = IndexOf(cell);
        return index >= 0 && !_occupied[index] && _stationsAround[index] > 0;
    }

    /// <summary>Spec 041 B2, C1: whether a house stands on the cell (x, z) of this grid as last synced.</summary>
    internal bool HasHouseOn(int x, int z)
    {
        var index = IndexOf(new GridCell(x, z));
        if (index < 0 || !_occupied[index]) return false;
        foreach (var (type, at) in _placed)
        {
            if (at == index) return type == BuildingType.Housing;
        }

        return false;
    }

    /// <summary>
    /// Spec 042 C2: the house on the cell (x, z) burns down and leaves the grid, so its cell is free for later buildings.
    /// The caller lowers Housing.building_count by 1 at the same moment, so the next Sync removes no other house. False
    /// (nothing changes) when no house stands there.
    /// </summary>
    internal bool RemoveHouseOn(int x, int z)
        => HasHouseOn(x, z) && Remove(new GridCell(x, z), RuinKind.CharredHouse);

    /// <summary>
    /// Spec 049 B2: the building on <paramref name="cell"/>, whatever its type and whether it stands on a chosen cell or
    /// where the fill order put it, leaves the grid, so its cell is free. The caller lowers that type's count (and, for a
    /// building on a chosen cell, removes its entry) at the same moment, so the next Sync neither rebuilds it nor removes
    /// another. False (nothing changes) when nothing stands there.
    /// </summary>
    internal bool Remove(GridCell cell, RuinKind? leaves = null)
    {
        var index = IndexOf(cell);
        if (index < 0 || !_occupied[index]) return false;
        var at = _placed.FindIndex(placed => placed.Index == index);
        if (at < 0) return false;

        var type = _placed[at].Type;
        if (_chosen[index] == type)
        {
            _chosen[index] = null;
            _chosenCount[(int)type]--;
        }

        _occupied[index] = false;
        if (index < _searchFrom) _searchFrom = index;
        Mark(type, index, -1);
        _placed.RemoveAt(at);
        _placedCount[(int)type]--;
        if (leaves is { } kind)
        {
            ClearRuin(index);
            _ruins.Add(new Ruin(cell, kind));
            _ruinSnapshot = null;
        }

        Changed();
        return true;
    }

    /// <summary>Spec 065 R6: a building moving onto the cell at that fill-order index takes the place of its ruin, if any.</summary>
    private void ClearRuin(int index)
    {
        if (_ruins.Count == 0) return;
        var cell = _order[index];
        if (_ruins.RemoveAll(ruin => ruin.Cell == cell) > 0) _ruinSnapshot = null;
    }

    /// <summary>Spec 065 R7: the buildings or the ruins changed.</summary>
    private void Changed()
    {
        _snapshot = null;
        _version = _version == int.MaxValue ? 1 : _version + 1;
    }

    /// <summary>Spec 042 B: the cells of the fire stations on this grid, in the order they were placed.</summary>
    internal IReadOnlyList<GridCell> FireStationCells() => CellsOf(BuildingType.FireStation);

    /// <summary>The cells of the buildings of one type on this grid, in the order they were placed.</summary>
    internal IReadOnlyList<GridCell> CellsOf(BuildingType type)
        => _placed.Where(placed => placed.Type == type).Select(placed => _order[placed.Index]).ToArray();

    /// <summary>
    /// Spec 043 B3 (the coverage rule of spec 056, Telecom's circle): the houses on this grid whose cell centre is at most
    /// <paramref name="radius"/> cells from <paramref name="cell"/>'s.
    /// </summary>
    internal int HousesWithin(GridCell cell, int radius)
    {
        var (px, pz) = Coverage.CentreOf(cell);
        var houses = 0;
        foreach (var (type, index) in _placed)
        {
            if (type == BuildingType.Housing && Coverage.Reaches(px, pz, radius, _order[index])) houses++;
        }

        return houses;
    }

    /// <summary>The number of cells; fill-order indices run from 0 to CellCount - 1.</summary>
    internal int CellCount => _order.Count;

    /// <summary>The cell at a fill-order index.</summary>
    internal GridCell CellAt(int index) => _order[index];

    /// <summary>The fill-order index of a cell, or -1 when it is outside the grid.</summary>
    internal int IndexOf(GridCell cell)
    {
        var half = Size / 2;
        if (cell.X < -half || cell.X > half || cell.Z < -half || cell.Z > half) return -1;
        return _indexAt[(cell.Z + half) * Size + cell.X + half];
    }

    /// <summary>Whether nothing (no building, no tower) stands on the cell at that fill-order index.</summary>
    internal bool IsFree(int index) => !_occupied[index];

    /// <summary>Spec 046 A1: the building type a leisure place stands as.</summary>
    internal static BuildingType TypeOf(LeisureType type) => type switch
    {
        LeisureType.Park => BuildingType.Park,
        LeisureType.SportsCourt => BuildingType.SportsCourt,
        _ => BuildingType.Plaza,
    };

    /// <summary>
    /// The towers, then the leisure places, then the service buildings the code put on a chosen cell (spec 056 A4), of the
    /// city, each with the cell it was given, oldest first.
    /// </summary>
    private static List<(BuildingType Type, GridCell Cell)> ChosenCells(CityState state)
    {
        var placements = state.Placements;
        var wanted = new List<(BuildingType, GridCell)>(state.Telecom.Towers.Count + state.Leisure.Items.Count + placements.Count);
        foreach (var tower in state.Telecom.Towers) wanted.Add((BuildingType.TelecomTower, tower));
        foreach (var item in state.Leisure.Items) wanted.Add((TypeOf(item.Type), item.Cell));
        foreach (var placement in placements)
        {
            if (placement.Cell is { } cell) wanted.Add((placement.Type, cell));
        }

        return wanted;
    }

    /// <summary>Spec 037 A4, spec 046 A2: towers and leisure places that are no longer the city's leave their cells. True when one did.</summary>
    private bool RemoveChosen(List<(BuildingType Type, GridCell Cell)> wanted)
    {
        var keep = wanted.ToHashSet();
        var changed = false;
        for (var i = _placed.Count - 1; i >= 0; i--)
        {
            var (type, index) = _placed[i];
            if (_chosen[index] != type || keep.Contains((type, _order[index]))) continue;
            _occupied[index] = false;
            _chosen[index] = null;
            if (index < _searchFrom) _searchFrom = index;
            Mark(type, index, -1);
            _placed.RemoveAt(i);
            _placedCount[(int)type]--;
            _chosenCount[(int)type]--;
            changed = true;
        }

        return changed;
    }

    /// <summary>
    /// Spec 037 A4, spec 046 A2: every tower and leisure place of the city not yet on the grid takes its own cell. One whose
    /// cell is outside the grid or already taken stays unplaced, counted in UnplacedCount, and is tried again at the next
    /// sync. True when one moved in.
    /// </summary>
    private bool PlaceChosen(List<(BuildingType Type, GridCell Cell)> wanted)
    {
        var changed = false;
        var unplaced = new int[TypeCount];
        foreach (var (type, cell) in wanted)
        {
            var index = IndexOf(cell);
            if (index >= 0 && _chosen[index] == type) continue;
            if (index < 0 || _occupied[index])
            {
                unplaced[(int)type]++;
                continue;
            }

            _occupied[index] = true;
            ClearRuin(index);
            _chosen[index] = type;
            Mark(type, index, 1);
            _placed.Add((type, index));
            _placedCount[(int)type]++;
            _chosenCount[(int)type]++;
            changed = true;
        }

        for (var t = 0; t < TypeCount; t++)
        {
            if (_chosenUnplaced[t] == unplaced[t]) continue;
            _chosenUnplaced[t] = unplaced[t];
            changed = true;
        }

        return changed;
    }

    /// <summary>Counts a house, a plant or a police station on <paramref name="index"/> in the cells around it (+1 placed, -1 removed).</summary>
    private void Mark(BuildingType type, int index, int change)
    {
        var (counts, cells) = type switch
        {
            BuildingType.Housing => (_housesNear, _near),
            BuildingType.UtilityPlant => (_plantsNear, _near),
            BuildingType.PoliceStation => (_stationsAround, _around),
            _ => (null, null),
        };
        if (counts is null || cells is null) return;
        foreach (var near in cells[index]) counts[near] += change;
    }

    /// <summary>The first free cell in fill order, anywhere. Only called while a cell is free.</summary>
    private int FirstFree()
    {
        while (_occupied[_searchFrom]) _searchFrom++;
        return _searchFrom;
    }

    /// <summary>The first free cell in fill order whose count in <paramref name="near"/> is 0, else -1.</summary>
    private int FirstFreeAwayFrom(int[] near)
    {
        while (_searchFrom < _occupied.Length && _occupied[_searchFrom]) _searchFrom++;
        for (var i = _searchFrom; i < _occupied.Length; i++)
        {
            if (!_occupied[i] && near[i] == 0) return i;
        }

        return -1;
    }

    /// <summary>Spec 040 G1: the first free cell in fill order with a police station on one of the 8 cells around it, else -1.</summary>
    private int FirstFreeNextToStation()
    {
        for (var i = _searchFrom; i < _occupied.Length; i++)
        {
            if (!_occupied[i] && _stationsAround[i] > 0) return i;
        }

        return -1;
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
            BuildingType.Office => ZoneMask.Office,
            _ => ZoneMask.Industry,
        };

        var outside = -1;
        for (var i = _searchFrom; i < _occupied.Length; i++)
        {
            if (_occupied[i] || (type == BuildingType.Housing && _plantsNear[i] > 0)) continue;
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
                        ZoneType.Office => ZoneMask.Office,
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
        Office = 16,
    }

    /// <summary>The fill order of a grid of that size, worked out once per size.</summary>
    private static IReadOnlyList<GridCell> CachedFillOrder(int size)
    {
        lock (FillOrders)
        {
            if (!FillOrders.TryGetValue(size, out var order))
            {
                order = FillOrder(size);
                FillOrders[size] = order;
            }

            return order;
        }
    }

    /// <summary>The fill-order index of every cell, by (z + half) * size + x + half.</summary>
    private static int[] IndexAt(IReadOnlyList<GridCell> order, int size)
    {
        var half = size / 2;
        var indexAt = new int[order.Count];
        for (var i = 0; i < order.Count; i++)
        {
            indexAt[(order[i].Z + half) * size + order[i].X + half] = i;
        }

        return indexAt;
    }

    /// <summary>For each cell (by fill-order index), the other cells within <paramref name="reach"/> of it (Chebyshev).</summary>
    private static int[][] Neighbourhoods(IReadOnlyList<GridCell> order, int[] indexAt, int size, int reach)
    {
        var half = size / 2;
        var near = new int[order.Count][];
        var cells = new List<int>();
        for (var i = 0; i < order.Count; i++)
        {
            cells.Clear();
            var cell = order[i];
            for (var dz = -reach; dz <= reach; dz++)
            {
                for (var dx = -reach; dx <= reach; dx++)
                {
                    int x = cell.X + dx, z = cell.Z + dz;
                    if ((dx == 0 && dz == 0) || x < -half || x > half || z < -half || z > half) continue;
                    cells.Add(indexAt[(z + half) * size + x + half]);
                }
            }

            near[i] = cells.ToArray();
        }

        return near;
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
