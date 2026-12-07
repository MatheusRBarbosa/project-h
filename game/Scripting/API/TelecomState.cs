using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 037: the city's telecom towers and the signal they give (B2, B3). The script methods of the Telecom module and the
/// month step (item T) change it; hosts only read it. new CityState(): no tower, every value 0.
/// </summary>
public sealed class TelecomState
{
    private readonly List<GridCell> _towers = [];

    public TelecomState()
    {
        Towers = _towers.AsReadOnly();
    }

    /// <summary>The towers standing, in build order (oldest first).</summary>
    public IReadOnlyList<GridCell> Towers { get; }

    /// <summary>Telecom towers standing (tower_count).</summary>
    public int TowerCount => _towers.Count;

    /// <summary>Houses standing on a cell that at least one tower reaches (covered_houses).</summary>
    public int CoveredHouses { get; private set; }

    /// <summary>100 x covered_houses / Housing.building_count, 0 to 100; 0 when there are no houses (coverage).</summary>
    public double Coverage { get; private set; }

    /// <summary>Happiness points the signal adds this month, set by the month step (happiness_bonus).</summary>
    public double HappinessBonus { get; internal set; }

    /// <summary>D8: the radius of a tower's circle on the map, TelecomRadius x CityLayout.CellSize (100 m).</summary>
    public double RadiusMetres => Tuning.TelecomRadius * CityLayout.CellSize;

    /// <summary>B3: whether some tower reaches the cell (x, z); false for a cell outside the grid, never an error.</summary>
    public bool Covers(int x, int z)
    {
        const int half = CityGrid.DefaultSize / 2;
        if (x < -half || x > half || z < -half || z > half)
        {
            return false;
        }

        foreach (var tower in _towers)
        {
            if (Reaches(tower, x, z))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>B3: a tower on <paramref name="tower"/> reaches (x, z) when the distance between cell centres is at most TelecomRadius.</summary>
    internal static bool Reaches(GridCell tower, int x, int z)
    {
        long dx = (long)x - tower.X, dz = (long)z - tower.Z;
        return dx * dx + dz * dz <= (long)Tuning.TelecomRadius * Tuning.TelecomRadius;
    }

    internal bool HasTowerOn(GridCell cell) => _towers.Contains(cell);

    internal void Add(GridCell cell) => _towers.Add(cell);

    internal void Remove(GridCell cell) => _towers.Remove(cell);

    internal void RemoveLast() => _towers.RemoveAt(_towers.Count - 1);

    /// <summary>
    /// Works covered_houses and coverage out again (B2, B3) from <paramref name="grid"/>, which the caller has just synced:
    /// the houses placed on a cell some tower reaches, out of every house the city counts.
    /// </summary>
    internal void Recount(CityGrid grid, int houses)
    {
        var covered = 0;
        if (_towers.Count > 0)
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
