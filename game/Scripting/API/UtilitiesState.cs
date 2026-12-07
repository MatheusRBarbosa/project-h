namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 035: the city's utility (energy and water as one resource). Plain values the host sets and reads; the month step
/// (item E) and the script methods of the Utilities module change them. new CityState(): every number 0, SurplusMode
/// Waste, SelfSupplied false.
/// Contract written by the qa-agent at RED: plain values only (no rule lives here), so the restated month-step tests can
/// set Ordered before each step.
/// </summary>
public sealed class UtilitiesState
{
    public int PlantCount { get; set; }

    public double Consumption { get; set; }

    public double Production { get; set; }

    public double Imported { get; set; }

    public double Exported { get; set; }

    public double Wasted { get; set; }

    public double Shortage { get; set; }

    public double Supply { get; set; }

    /// <summary>Amended 2026-11-25 (D-114): the share of the essential buildings' need that was met.</summary>
    public double EssentialSupply { get; set; }

    /// <summary>Amended 2026-11-25 (D-122): false until the city's first plant.</summary>
    public bool SelfSupplied { get; set; }

    public double Ordered { get; set; }

    public SurplusMode SurplusMode { get; set; }

    public double ExportRevenue { get; set; }
}
