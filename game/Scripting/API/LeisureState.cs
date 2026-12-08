using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.API;

/// <summary>Spec 046 Contract: one leisure place, its type and the grid cell it stands on.</summary>
public readonly record struct LeisureItem(LeisureType Type, GridCell Cell);

/// <summary>
/// Spec 046: the city's parks, sports courts and plazas and the houses they reach (B3, B4). The script methods of the
/// Leisure module and the month step (item L) change it; hosts only read it. new CityState(): no place, every value 0.
/// </summary>
public sealed class LeisureState
{
    private readonly List<LeisureItem> _items = [];

    public LeisureState()
    {
        Items = _items.AsReadOnly();
    }

    /// <summary>The places standing, in build order (oldest first).</summary>
    public IReadOnlyList<LeisureItem> Items { get; }

    /// <summary>Parks, sports courts and plazas together (building_count).</summary>
    public int BuildingCount => _items.Count;

    /// <summary>How many places of that type stand (count(type)).</summary>
    public int Count(LeisureType type) => _items.Count(item => item.Type == type);

    /// <summary>Houses standing on a cell that at least one place reaches (covered_houses).</summary>
    public int CoveredHouses { get; private set; }

    /// <summary>100 x covered_houses / Housing.building_count, 0 to 100; 0 when there are no houses (coverage).</summary>
    public double Coverage { get; private set; }

    /// <summary>Happiness points leisure adds this month, set by the month step (happiness_bonus).</summary>
    public double HappinessBonus { get; internal set; }

    /// <summary>B4: whether some place reaches the cell (x, z); false for a cell outside the grid, never an error.</summary>
    public bool Covers(int x, int z)
    {
        const int half = CityGrid.DefaultSize / 2;
        if (x < -half || x > half || z < -half || z > half)
        {
            return false;
        }

        foreach (var item in _items)
        {
            if (Reaches(item.Type, item.Cell, x, z))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>D2: the type's radius x 20 m (100 for every type now), so the City stage needs no Tuning.</summary>
    public double RadiusMetres(LeisureType type) => Radius(type) * CityLayout.CellSize;

    /// <summary>Table F: ParkRadius, SportsCourtRadius or PlazaRadius, in grid cells.</summary>
    internal static int Radius(LeisureType type) => type switch
    {
        LeisureType.Park => Tuning.ParkRadius,
        LeisureType.SportsCourt => Tuning.SportsCourtRadius,
        _ => Tuning.PlazaRadius,
    };

    /// <summary>Table F: ParkCost, SportsCourtCost or PlazaCost.</summary>
    internal static double Cost(LeisureType type) => type switch
    {
        LeisureType.Park => Tuning.ParkCost,
        LeisureType.SportsCourt => Tuning.SportsCourtCost,
        _ => Tuning.PlazaCost,
    };

    /// <summary>C4: the utility the places use each month.</summary>
    internal double UtilityUse()
        => Count(LeisureType.Park) * Tuning.UtilityPerPark
           + Count(LeisureType.SportsCourt) * Tuning.UtilityPerSportsCourt
           + Count(LeisureType.Plaza) * Tuning.UtilityPerPlaza;

    /// <summary>C5: the places' upkeep each month.</summary>
    internal double Upkeep()
        => Count(LeisureType.Park) * Tuning.ParkUpkeep
           + Count(LeisureType.SportsCourt) * Tuning.SportsCourtUpkeep
           + Count(LeisureType.Plaza) * Tuning.PlazaUpkeep;

    /// <summary>B4: a place of <paramref name="type"/> on <paramref name="place"/> reaches (x, z) within its type's radius.</summary>
    internal static bool Reaches(LeisureType type, GridCell place, int x, int z)
    {
        long dx = (long)x - place.X, dz = (long)z - place.Z, r = Radius(type);
        return dx * dx + dz * dz <= r * r;
    }

    /// <summary>Spec 048 A3: whether some place's cell centre is at most <paramref name="radius"/> cells from that of (x, z).</summary>
    internal bool AnyWithin(int x, int z, int radius)
    {
        long reach = (long)radius * radius;
        foreach (var item in _items)
        {
            long dx = (long)x - item.Cell.X, dz = (long)z - item.Cell.Z;
            if (dx * dx + dz * dz <= reach) return true;
        }

        return false;
    }

    internal bool HasPlaceOn(LeisureType type, GridCell cell) => _items.Contains(new LeisureItem(type, cell));

    internal bool HasPlaceOn(GridCell cell) => _items.Exists(item => item.Cell == cell);

    internal void Add(LeisureType type, GridCell cell) => _items.Add(new LeisureItem(type, cell));

    internal void Remove(GridCell cell) => _items.RemoveAll(item => item.Cell == cell);

    /// <summary>Removes the most recently built place of that type; false when there is none.</summary>
    internal bool RemoveLast(LeisureType type)
    {
        var index = _items.FindLastIndex(item => item.Type == type);
        if (index < 0)
        {
            return false;
        }

        _items.RemoveAt(index);
        return true;
    }

    /// <summary>
    /// Works covered_houses and coverage out again (B3, B4) from <paramref name="grid"/>, which the caller has just synced:
    /// the houses placed on a cell some place reaches, out of every house the city counts.
    /// </summary>
    internal void Recount(CityGrid grid, int houses)
    {
        var covered = 0;
        if (_items.Count > 0)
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
}
