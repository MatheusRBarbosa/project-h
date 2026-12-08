namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 054 B1: one record of the city's history, a month and the values of the indicators at that moment.
/// Made only by <see cref="CityHistory.Record"/>; its values are a copy, so later changes to the city leave it as it was.
/// </summary>
public sealed class HistoryRecord
{
    internal HistoryRecord(int year, int month, double[] values)
    {
        Year = year;
        Month = month;
        Values = Array.AsReadOnly(values);
    }

    /// <summary>The record's year, 1 or more.</summary>
    public int Year { get; }

    /// <summary>The record's month, 1 (January) to 12 (December).</summary>
    public int Month { get; }

    /// <summary>The recorded values, one per indicator, in the order of <see cref="CityHistory.Indicators"/>.</summary>
    public IReadOnlyList<double> Values { get; }

    /// <summary>The month as the clock bar writes it (<c>January 2100</c>).</summary>
    public string MonthText => Simulation.GameClock.MonthText(Year, Month);
}
