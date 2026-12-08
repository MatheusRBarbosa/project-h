using ProjectH.Scripting.World;

namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 045 B3: one transport line: its name, its mode (fixed when it is created), its stops in route order, each on a grid
/// corner, and its colour in the palette of D2. Contract written by the qa-agent at RED: every member is a stub for the
/// game-agent.
/// </summary>
public sealed class TransportLine
{
    private TransportLine()
    {
    }

    /// <summary>The name it was created with, compared exactly (B6).</summary>
    public string Name => throw new NotImplementedException();

    /// <summary>Bus or metro, fixed when the line is created.</summary>
    public TransportMode Mode => throw new NotImplementedException();

    /// <summary>The stops in route order: the order they were added, less the removed ones (B3, B6).</summary>
    public IReadOnlyList<GridCorner> Stops => throw new NotImplementedException();

    /// <summary>A2: every corner the line passes from its first stop to its last, in order, its stops included.</summary>
    public IReadOnlyList<GridCorner> Path => throw new NotImplementedException();

    /// <summary>D2: the line's place in the six-colour palette, 0 to 5, taken in turn when it is created.</summary>
    public int ColourIndex => throw new NotImplementedException();
}

/// <summary>
/// Spec 045: the city's public transport, its lines and the houses their stops serve (B4, B5). The script methods of the
/// Transport module and the month step (item R) change it; hosts only read it. new CityState(): no line, every value 0.
/// Contract written by the qa-agent at RED: every member is a stub for the game-agent.
/// </summary>
public sealed class TransportState
{
    /// <summary>The lines in creation order.</summary>
    public IReadOnlyList<TransportLine> Lines => throw new NotImplementedException();

    /// <summary>Lines in the city (line_count).</summary>
    public int LineCount => throw new NotImplementedException();

    /// <summary>Stops of every line, bus stops and metro stations together (stop_count).</summary>
    public int StopCount => throw new NotImplementedException();

    /// <summary>Stops of every bus line.</summary>
    public int BusStopCount => throw new NotImplementedException();

    /// <summary>Stops of every metro line.</summary>
    public int MetroStationCount => throw new NotImplementedException();

    /// <summary>Houses standing on a cell that a stop of a line with at least 2 stops reaches (covered_houses).</summary>
    public int CoveredHouses => throw new NotImplementedException();

    /// <summary>100 x covered_houses / Housing.building_count, 0 to 100; 0 when there are no houses (coverage).</summary>
    public double Coverage => throw new NotImplementedException();

    /// <summary>Happiness points transport adds this month, set by the month step (happiness_bonus).</summary>
    public double HappinessBonus => throw new NotImplementedException();

    /// <summary>B5: whether some stop of a line with at least 2 stops reaches the cell (x, z); false outside the grid.</summary>
    public bool Covers(int x, int z) => throw new NotImplementedException();
}
