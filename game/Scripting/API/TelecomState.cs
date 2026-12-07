using ProjectH.Scripting.World;

namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 037: the city's telecom towers and the signal they give (B2, B3). The script methods of the Telecom module and the
/// month step (item T) change it. new CityState(): no tower, every value 0.
/// Stub written by the qa-agent at RED: names and signatures of the spec's Contract only.
/// </summary>
public sealed class TelecomState
{
    /// <summary>The towers standing, in build order (oldest first).</summary>
    public IReadOnlyList<GridCell> Towers => throw new NotImplementedException();

    /// <summary>Telecom towers standing (tower_count).</summary>
    public int TowerCount => throw new NotImplementedException();

    /// <summary>Houses standing on a cell that at least one tower reaches (covered_houses).</summary>
    public int CoveredHouses => throw new NotImplementedException();

    /// <summary>100 x covered_houses / Housing.building_count, 0 to 100; 0 when there are no houses (coverage).</summary>
    public double Coverage => throw new NotImplementedException();

    /// <summary>Happiness points the signal adds this month, set by the month step (happiness_bonus).</summary>
    public double HappinessBonus => throw new NotImplementedException();

    /// <summary>B3: whether some tower reaches the cell (x, z); false for a cell outside the grid, never an error.</summary>
    public bool Covers(int x, int z) => throw new NotImplementedException();

    /// <summary>D8: the radius of a tower's circle on the map, TelecomRadius x CityLayout.CellSize (100 m).</summary>
    public double RadiusMetres => throw new NotImplementedException();
}
