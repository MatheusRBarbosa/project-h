namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 054 B: the city's month-by-month history of the indicators of table A, for the Charts window. The player's code
/// cannot read it (B5). Contract of spec 054; stub written by the qa-agent at RED.
/// </summary>
public sealed class CityHistory
{
    /// <summary>The 18 indicators of table A, in order.</summary>
    public static IReadOnlyList<ChartIndicator> Indicators => throw new NotImplementedException();

    /// <summary>The records, one per month recorded.</summary>
    public IReadOnlyList<HistoryRecord> Records => throw new NotImplementedException();

    /// <summary>B2, B3: records the city's indicator values for the month.</summary>
    public void Record(CityState city, int year, int month) => throw new NotImplementedException();

    /// <summary>B6: the recorded values of the indicator with this key, one per record.</summary>
    public IReadOnlyList<double> Series(string key) => throw new NotImplementedException();

    /// <summary>C6, B7: a value as the Charts window's table writes it.</summary>
    public static string ValueText(double value) => throw new NotImplementedException();
}
