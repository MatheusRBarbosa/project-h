using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 055 A1 to A5: the city's five needs (health, security, transport, telecom, leisure) and the month count of each since
/// it appeared (the phase-in, hidden from scripts). Not saved (D-046); a new CityState has no need. The host may set each need
/// and each count on its own; the month step only ever adds. Every property a plain get/set, and Count and NextAt getters that
/// never throw (spec 042's snapshot reads every public property).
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

    /// <summary>A3: how many needs have appeared (Population.needs), 0 to 5.</summary>
    public int Count => (Health ? 1 : 0) + (Security ? 1 : 0) + (Transport ? 1 : 0) + (Telecom ? 1 : 0) + (Leisure ? 1 : 0);

    /// <summary>A3: the threshold of the next need still to appear, in the order of A1, 0 when all five have (Population.next_need_at).</summary>
    public int NextAt
        => !Health ? Tuning.NeedHealthAt
            : !Security ? Tuning.NeedSecurityAt
            : !Transport ? Tuning.NeedTransportAt
            : !Telecom ? Tuning.NeedTelecomAt
            : !Leisure ? Tuning.NeedLeisureAt
            : 0;

    /// <summary>
    /// A2 and A5, at the end of M1: every need whose threshold is at most <paramref name="people"/> appears, then the month count
    /// of every appeared need rises by 1, up to NeedRampMonths (a host-set count above it is left as it is).
    /// </summary>
    internal void Advance(long people)
    {
        Health |= people >= Tuning.NeedHealthAt;
        Security |= people >= Tuning.NeedSecurityAt;
        Transport |= people >= Tuning.NeedTransportAt;
        Telecom |= people >= Tuning.NeedTelecomAt;
        Leisure |= people >= Tuning.NeedLeisureAt;

        HealthMonths = Counted(Health, HealthMonths);
        SecurityMonths = Counted(Security, SecurityMonths);
        TransportMonths = Counted(Transport, TransportMonths);
        TelecomMonths = Counted(Telecom, TelecomMonths);
        LeisureMonths = Counted(Leisure, LeisureMonths);
    }

    /// <summary>A5: the share of a need's happiness term that counts, 0 to 1: 0 before it appears, else months / NeedRampMonths.</summary>
    internal static double PhaseIn(bool needed, int months)
        => needed ? Math.Clamp((double)months / Tuning.NeedRampMonths, 0, 1) : 0;

    private static int Counted(bool needed, int months)
        => needed && months < Tuning.NeedRampMonths ? Math.Max(0, months) + 1 : months;
}
