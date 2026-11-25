namespace ProjectH.Scripting.Simulation;

/// <summary>
/// The game's random source: the same seed gives the same numbers on every machine and .NET version
/// (SplitMix64, written out here because System.Random does not promise its sequence across versions).
/// </summary>
public sealed class SeededRandom : IRandomSource
{
    private ulong _state;

    public SeededRandom(int seed)
    {
        _state = unchecked((ulong)seed);
    }

    /// <summary>A whole number from min to max, both included. ArgumentOutOfRangeException when min &gt; max.</summary>
    public int Next(int minInclusive, int maxInclusive)
    {
        if (minInclusive > maxInclusive)
        {
            throw new ArgumentOutOfRangeException(nameof(minInclusive), minInclusive, "The lower limit must not be above the upper limit.");
        }

        var range = (ulong)((long)maxInclusive - minInclusive + 1);
        return (int)(minInclusive + (long)(NextUInt64() % range));
    }

    private ulong NextUInt64()
    {
        unchecked
        {
            _state += 0x9E3779B97F4A7C15UL;
            var z = _state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
