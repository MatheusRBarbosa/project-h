namespace ProjectH.Scripting.World;

/// <summary>
/// Spec 064: the construction sites of the city's buildings, timed in real seconds. Look only: nothing in the rules
/// knows about sites (A3). Stub written at RED; the game-agent implements it.
/// </summary>
public sealed class ConstructionSites
{
    /// <summary>B3: how long a site stands, in real seconds.</summary>
    public const double Seconds = 4.0;

    /// <summary>
    /// Starts a site for every building in <paramref name="standing"/> not seen before (or records it finished when
    /// <paramref name="built"/> is true) and forgets every tracked building no longer in it.
    /// </summary>
    public void Track(IEnumerable<PlacedBuilding> standing, bool built = false) => throw new NotImplementedException();

    /// <summary>Moves every site's countdown on by <paramref name="realSeconds"/>.</summary>
    public void Advance(double realSeconds) => throw new NotImplementedException();

    public bool IsUnderConstruction(PlacedBuilding building) => throw new NotImplementedException();

    /// <summary>0 when finished or not tracked.</summary>
    public double RemainingSeconds(PlacedBuilding building) => throw new NotImplementedException();

    /// <summary>The buildings under construction.</summary>
    public IReadOnlyCollection<PlacedBuilding> Sites => throw new NotImplementedException();
}
