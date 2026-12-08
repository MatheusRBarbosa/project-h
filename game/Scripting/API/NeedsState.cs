namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 055 A1 to A5: the city's five needs (health, security, transport, telecom, leisure) and the month count of each since
/// it appeared (the phase-in, hidden from scripts). Not saved (D-046); a new CityState has no need. The host may set each need
/// and each count on its own; the month step only ever adds. Contract written by the qa-agent at RED: every property a plain
/// get/set, and Count and NextAt getters that never throw (spec 042's snapshot reads every public property).
/// </summary>
public sealed class NeedsState
{
    public bool Health { get; set; }

    public bool Security { get; set; }

    public bool Transport { get; set; }

    public bool Telecom { get; set; }

    public bool Leisure { get; set; }

    /// <summary>A5: month steps since the health need appeared, up to NeedRampMonths; 0 while it has not.</summary>
    public int HealthMonths { get; set; }

    public int SecurityMonths { get; set; }

    public int TransportMonths { get; set; }

    public int TelecomMonths { get; set; }

    public int LeisureMonths { get; set; }

    /// <summary>A3: how many needs have appeared (Population.needs), 0 to 5. Stub at RED: the game-agent works it out.</summary>
    public int Count { get; }

    /// <summary>A3: the threshold of the next need still to appear, 0 when all five have (Population.next_need_at). Stub at RED.</summary>
    public int NextAt { get; }
}
