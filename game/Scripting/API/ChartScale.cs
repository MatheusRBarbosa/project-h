namespace ProjectH.Scripting.API;

/// <summary>Spec 054 C5, B7: the vertical scale of the Charts window's line chart.</summary>
public static class ChartScale
{
    /// <summary>
    /// The lowest and highest ends of the scale for these values: from the smaller of 0 and the lowest value to the
    /// larger of 0 and the highest, so 0 is always on it; 0 to 1 when both ends are 0. Values that are not finite
    /// numbers are left out (B7).
    /// </summary>
    public static (double Min, double Max) Range(IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        double min = 0, max = 0;
        foreach (var value in values)
        {
            if (!double.IsFinite(value)) continue;
            min = Math.Min(min, value);
            max = Math.Max(max, value);
        }

        return min == 0 && max == 0 ? (0, 1) : (min, max);
    }
}
