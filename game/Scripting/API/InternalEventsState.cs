namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 052: rare events inside the city, an economic crisis, a disease outbreak and a festival (A1, A2, D-123 amendment).
/// The month step sets them (items I1 and I2, section B); CitySimulation.ScheduleCrisis, ScheduleOutbreak and
/// ScheduleFestival set the forecasts (B5). Never saved. new CityState(): every value 0 or false. Plain get/set properties
/// that never throw, like ForeignEventsState's (spec 042's snapshot reads every public property). Contract written by the
/// qa-agent at RED (plain values).
/// </summary>
public sealed class InternalEventsState
{
    /// <summary>A2: true while a crisis runs this month (economic_crisis).</summary>
    public bool EconomicCrisis { get; set; }

    /// <summary>A2: true when a crisis starts at the next month step (crisis_forecast).</summary>
    public bool CrisisForecast { get; set; }

    /// <summary>A2: percentage by which shops, workshops and offices work less this month (production_cut).</summary>
    public double ProductionCut { get; set; }

    /// <summary>B1 (hidden from scripts): month steps left in the crisis.</summary>
    public int CrisisMonthsLeft { get; set; }

    /// <summary>A2: true while an outbreak runs this month (outbreak).</summary>
    public bool Outbreak { get; set; }

    /// <summary>A2: true when an outbreak starts at the next month step (outbreak_forecast).</summary>
    public bool OutbreakForecast { get; set; }

    /// <summary>A2: percentage points added to Health.demand this month (extra_sickness).</summary>
    public double ExtraSickness { get; set; }

    /// <summary>B1 (hidden from scripts): month steps left in the outbreak.</summary>
    public int OutbreakMonthsLeft { get; set; }

    /// <summary>D-123 amendment: true while a festival takes place this month (festival).</summary>
    public bool Festival { get; set; }

    /// <summary>D-123 amendment: true when a festival takes place at the next month step (festival_forecast).</summary>
    public bool FestivalForecast { get; set; }

    /// <summary>D-123 amendment (hidden from scripts): percentage of tourists the outbreak keeps away this month.</summary>
    public double OutbreakTourismCut { get; set; }
}
