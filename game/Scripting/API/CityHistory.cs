using System.Globalization;

namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 054 B: the city's month-by-month history of the indicators of table A, for the Charts window. The host records
/// it; the player's code cannot read it (B5). It lasts as long as its city (B4) and keeps every record (B3).
/// </summary>
public sealed class CityHistory
{
    /// <summary>Table A: each indicator with the way the history reads it from the city, as the player's code does.</summary>
    private static readonly (ChartIndicator Indicator, Func<CityState, double> Read)[] Table =
    [
        (new("Population", "Population", "Population.count"), city => city.Population.Count),
        (new("Population", "Happiness", "Population.happiness"), city => city.Population.Happiness),
        (new("Population", "Employment rate", "Population.employment_rate"), city => city.Population.EmploymentRate),
        (new("Economy", "Budget", "Economy.budget"), city => city.Economy.Budget),
        (new("Economy", "Income", "Economy.income"), city => city.Economy.Income),
        (new("Economy", "Expenses", "Economy.expenses"), city => city.Economy.Expenses),
        (new("Economy", "Profit", "Economy.profit"), city => city.Economy.Profit),
        (new("Demand", "Housing demand", "Housing.demand"), city => city.Housing.Demand),
        (new("Demand", "Commercial demand", "Commercial.demand"), city => city.Commercial.Demand),
        (new("Demand", "Basic industry demand", "Industry.demand"), city => city.Industry.Demand),
        (new("Demand", "Intermediate industry demand", "Industry.tier_demand(IndustryTier.INTERMEDIATE)"), city => city.Industry.DemandOf(IndustryTier.Intermediate)),
        (new("Demand", "High-tech industry demand", "Industry.tier_demand(IndustryTier.HIGH_TECH)"), city => city.Industry.DemandOf(IndustryTier.HighTech)),
        (new("Demand", "Office demand", "Offices.demand"), city => city.Offices.Demand),
        (new("Prices", "Basic goods export price", "Economy.basic_export_price"), city => city.Economy.BasicExportPrice),
        (new("Prices", "Processed goods export price", "Economy.intermediate_export_price"), city => city.Economy.IntermediateExportPrice),
        (new("Prices", "High-tech export price", "Economy.high_tech_export_price"), city => city.Economy.HighTechExportPrice),
        (new("Prices", "Utility import price", "Economy.utility_import_price"), city => city.Economy.UtilityImportPrice),
        (new("Prices", "Utility export price", "Economy.utility_export_price"), city => city.Economy.UtilityExportPrice),
    ];

    private static readonly IReadOnlyList<ChartIndicator> IndicatorList = Array.AsReadOnly(Table.Select(row => row.Indicator).ToArray());

    private readonly List<HistoryRecord> _records = [];

    /// <summary>The 18 indicators of table A, in order.</summary>
    public static IReadOnlyList<ChartIndicator> Indicators => IndicatorList;

    /// <summary>The records, one per month recorded, oldest first.</summary>
    public IReadOnlyList<HistoryRecord> Records => _records.AsReadOnly();

    /// <summary>
    /// B2, B3: records the city's indicator values for the month. A record for the same month as the last one replaces
    /// it; an earlier month is an <see cref="ArgumentException"/>; a month outside 1 to 12 or a year below 1 is an
    /// <see cref="ArgumentOutOfRangeException"/>. A refused record changes nothing.
    /// </summary>
    public void Record(CityState city, int year, int month)
    {
        ArgumentNullException.ThrowIfNull(city);
        ArgumentOutOfRangeException.ThrowIfLessThan(year, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(month, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(month, 12);

        var record = new HistoryRecord(year, month, Table.Select(row => row.Read(city)).ToArray());
        if (_records.Count == 0)
        {
            _records.Add(record);
            return;
        }

        var last = _records[^1];
        var order = (year, month).CompareTo((last.Year, last.Month));
        if (order < 0)
        {
            throw new ArgumentException(
                $"The history already holds {last.MonthText}; {record.MonthText} comes before it.", nameof(month));
        }

        if (order == 0)
        {
            _records[^1] = record;
        }
        else
        {
            _records.Add(record);
        }
    }

    /// <summary>B6: the recorded values of the indicator with this key (written exactly as in table A), one per record.</summary>
    public IReadOnlyList<double> Series(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        var index = Array.FindIndex(Table, row => string.Equals(row.Indicator.Key, key, StringComparison.Ordinal));
        if (index < 0)
        {
            throw new ArgumentException($"'{key}' is not the key of a chart indicator.", nameof(key));
        }

        return Array.AsReadOnly(_records.Select(record => record.Values[index]).ToArray());
    }

    /// <summary>
    /// C6, B7: a value as the Charts window's table writes it: plain digits, at most two decimals (halves away from zero),
    /// no trailing zeros, an ASCII minus, no thousands separator, never <c>-0</c>, whatever the current culture.
    /// NaN and the infinities are written <c>NaN</c>, <c>Infinity</c> and <c>-Infinity</c>.
    /// </summary>
    public static string ValueText(double value)
    {
        if (double.IsNaN(value)) return "NaN";
        if (double.IsPositiveInfinity(value)) return "Infinity";
        if (double.IsNegativeInfinity(value)) return "-Infinity";

        var rounded = Math.Round(value, 2, MidpointRounding.AwayFromZero);
        return rounded == 0 ? "0" : rounded.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
