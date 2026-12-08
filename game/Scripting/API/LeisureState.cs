using ProjectH.Scripting.World;

namespace ProjectH.Scripting.API;

/// <summary>Spec 046 Contract: one leisure place, its type and the grid cell it stands on.</summary>
public readonly record struct LeisureItem(LeisureType Type, GridCell Cell);

/// <summary>
/// Spec 046: the city's parks, sports courts and plazas and the houses they reach (B3, B4). The script methods of the
/// Leisure module and the month step (item L) change it; hosts only read it. new CityState(): no place, every value 0.
/// Contract written by the qa-agent at RED: every member is a stub for the game-agent.
/// </summary>
public sealed class LeisureState
{
    /// <summary>The places standing, in build order (oldest first).</summary>
    public IReadOnlyList<LeisureItem> Items => throw new NotImplementedException();

    /// <summary>Parks, sports courts and plazas together (building_count).</summary>
    public int BuildingCount => throw new NotImplementedException();

    /// <summary>How many places of that type stand (count(type)).</summary>
    public int Count(LeisureType type) => throw new NotImplementedException();

    /// <summary>Houses standing on a cell that at least one place reaches (covered_houses).</summary>
    public int CoveredHouses => throw new NotImplementedException();

    /// <summary>100 x covered_houses / Housing.building_count, 0 to 100; 0 when there are no houses (coverage).</summary>
    public double Coverage => throw new NotImplementedException();

    /// <summary>Happiness points leisure adds this month, set by the month step (happiness_bonus).</summary>
    public double HappinessBonus => throw new NotImplementedException();

    /// <summary>B4: whether some place reaches the cell (x, z); false for a cell outside the grid, never an error.</summary>
    public bool Covers(int x, int z) => throw new NotImplementedException();

    /// <summary>D2: the type's radius x 20 m (100 for every type now), so the City stage needs no Tuning. Added at RED.</summary>
    public double RadiusMetres(LeisureType type) => throw new NotImplementedException();
}
