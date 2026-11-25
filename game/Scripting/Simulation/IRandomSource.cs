namespace ProjectH.Scripting.Simulation;

/// <summary>
/// Spec 016: a source of whole random numbers, given to the simulation when it is made (docs/modules.md section 6).
/// Spec 018 is the first to draw.
/// </summary>
public interface IRandomSource
{
    /// <summary>A whole number from <paramref name="minInclusive"/> to <paramref name="maxInclusive"/>, both included.</summary>
    int Next(int minInclusive, int maxInclusive);
}
