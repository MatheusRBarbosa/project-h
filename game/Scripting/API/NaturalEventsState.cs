namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 049: the natural events that strike the city, only earthquakes for now (A1, A2). The month step sets them (items Q1
/// and Q3, B1, B2, B4); CitySimulation.ScheduleEarthquake sets the forecast (B6). Never saved. new CityState(): every value
/// 0 or false. Contract written by the qa-agent at RED (plain values).
/// </summary>
public sealed class NaturalEventsState
{
    /// <summary>A2: true when an earthquake struck at the last month step (earthquake).</summary>
    public bool Earthquake { get; set; }

    /// <summary>A2: strength of that earthquake, 1 to 3; 0 when none struck (earthquake_strength).</summary>
    public int EarthquakeStrength { get; set; }

    /// <summary>A2: earthquakes since the city started (earthquake_count).</summary>
    public int EarthquakeCount { get; set; }

    /// <summary>A2: buildings that collapsed in the last earthquake, kept until the next one (buildings_lost).</summary>
    public int BuildingsLost { get; set; }

    /// <summary>A2: true when an earthquake will strike at the next month step (earthquake_forecast).</summary>
    public bool EarthquakeForecast { get; set; }

    /// <summary>A2: strength of the coming earthquake, 1 to 3; 0 when none is coming (forecast_strength).</summary>
    public int ForecastStrength { get; set; }

    /// <summary>B2 step 4, B4 (hidden from scripts): month steps left in the tourism recovery.</summary>
    public int TourismMonthsLeft { get; set; }

    /// <summary>B2 step 4, B4 (hidden from scripts): the tourism cut of the last earthquake, in percent (25, 50 or 75).</summary>
    public int TourismCut { get; set; }
}
