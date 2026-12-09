namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 051: the economy of the countries around the city (A1, A3). The month step sets it (items W1 and W2, section B);
/// CitySimulation.ScheduleWorldEconomy sets the forecast (B5). Never saved. Plain get/set properties that never throw, like
/// NaturalEventsState's (spec 042's snapshot reads every public property). Contract written by the qa-agent at RED (plain
/// values). A new one starts NORMAL, NORMAL, 100, Settlers and 100 (A3).
/// </summary>
public sealed class ForeignEventsState
{
    /// <summary>A3: the phase this month (world_economy).</summary>
    public WorldEconomy Phase { get; set; } = WorldEconomy.Normal;

    /// <summary>A3: the phase at the next month step (forecast).</summary>
    public WorldEconomy Forecast { get; set; } = WorldEconomy.Normal;

    /// <summary>A3: percentage applied to every foreign price (price_factor).</summary>
    public double PriceFactor { get; set; } = 100;

    /// <summary>A3: newcomers from abroad a month, used in the growth forecast (immigrants).</summary>
    public int Immigrants { get; set; } = Simulation.Tuning.Settlers;

    /// <summary>A3: percentage of the tourists who want to come (tourism_factor).</summary>
    public double TourismFactor { get; set; } = 100;

    /// <summary>Spec 058 A1: true while an energy crisis runs this month (energy_crisis). Contract stub by the qa-agent at RED (plain value, A10).</summary>
    public bool EnergyCrisis { get; set; }

    /// <summary>Spec 058 A1: true when an energy crisis starts at the next month step (energy_crisis_forecast). Contract stub (plain value, A10).</summary>
    public bool EnergyCrisisForecast { get; set; }

    /// <summary>Spec 058 A10 (hidden from scripts): the crisis's month steps still to come after the current one. Contract stub (plain value).</summary>
    public int EnergyCrisisMonthsLeft { get; set; }

    /// <summary>B4 (hidden from scripts): month steps since the city started.</summary>
    public int StepCount { get; set; }
}
