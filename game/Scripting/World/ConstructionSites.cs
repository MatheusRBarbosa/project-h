namespace ProjectH.Scripting.World;

/// <summary>
/// Spec 064: the construction sites of the city's buildings, timed in real seconds. Look only: nothing in the rules
/// knows about sites (A3).
/// </summary>
public sealed class ConstructionSites
{
    /// <summary>B3: how long a site stands, in real seconds.</summary>
    public const double Seconds = 4.0;

    /// <summary>A countdown this close to zero is over, so floating-point rounding never leaves a site standing.</summary>
    private const double Epsilon = 1e-9;

    /// <summary>Every tracked building and its remaining seconds; 0 when finished.</summary>
    private readonly Dictionary<PlacedBuilding, double> _remaining = new();

    /// <summary>
    /// Starts a site for every building in <paramref name="standing"/> not seen before (or records it finished when
    /// <paramref name="built"/> is true) and forgets every tracked building no longer in it.
    /// </summary>
    public void Track(IEnumerable<PlacedBuilding> standing, bool built = false)
    {
        ArgumentNullException.ThrowIfNull(standing);
        var current = standing.ToHashSet();

        foreach (var gone in _remaining.Keys.Where(b => !current.Contains(b)).ToList())
        {
            _remaining.Remove(gone);
        }

        foreach (var building in current)
        {
            _remaining.TryAdd(building, built ? 0.0 : Seconds);
        }
    }

    /// <summary>Moves every site's countdown on by <paramref name="realSeconds"/>.</summary>
    public void Advance(double realSeconds)
    {
        if (!double.IsFinite(realSeconds) || realSeconds <= 0)
        {
            return;
        }

        foreach (var building in Sites.ToList())
        {
            var left = _remaining[building] - realSeconds;
            _remaining[building] = left <= Epsilon ? 0.0 : left;
        }
    }

    public bool IsUnderConstruction(PlacedBuilding building) => RemainingSeconds(building) > 0;

    /// <summary>0 when finished or not tracked.</summary>
    public double RemainingSeconds(PlacedBuilding building) => _remaining.GetValueOrDefault(building);

    /// <summary>The buildings under construction.</summary>
    public IReadOnlyCollection<PlacedBuilding> Sites => _remaining.Where(e => e.Value > 0).Select(e => e.Key).ToList();
}
