namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 054 B1: one record of the city's history, a month and the values of the indicators at that moment.
/// Contract of spec 054; stub written by the qa-agent at RED.
/// </summary>
public sealed class HistoryRecord
{
    /// <summary>The record's year, 1 or more.</summary>
    public int Year => throw new NotImplementedException();

    /// <summary>The record's month, 1 (January) to 12 (December).</summary>
    public int Month => throw new NotImplementedException();

    /// <summary>The recorded values, one per indicator, in the order of <see cref="CityHistory.Indicators"/>.</summary>
    public IReadOnlyList<double> Values => throw new NotImplementedException();

    /// <summary>The month as the clock bar writes it (<c>January 2100</c>).</summary>
    public string MonthText => throw new NotImplementedException();
}
