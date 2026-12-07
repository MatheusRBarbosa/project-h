using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 041: the city's fire service (fire stations, firefighters, fire trucks) and its hidden list of incidents. The script
/// methods of the Emergency module, CitySimulation.StartFire and the month step (M0, M4, M7, item F) change it.
/// new CityState(): every value 0, no incident. The values the host sets are plain properties; the read-only ones are worked
/// out from them and from the incident list on every read.
/// </summary>
public sealed class EmergencyState
{
    // B1, D1: the active incidents, always kept in dispatch order: the prioritised ones first (most recently prioritised
    // first), then the others by id. A new incident has the highest id, so it goes at the end.
    private readonly List<Incident> _incidents = [];
    private int _lastId;
    private long _sendCount; // how many trucks have been sent so far: tells the most recently sent one (C1 step 2)

    /// <summary>How hard the fire service works: Capacity x Utilities.essential_supply / 100 (M0).</summary>
    public double Capacity { get; set; }

    /// <summary>Fire stations.</summary>
    public int BuildingCount { get; set; }

    /// <summary>Firefighters.</summary>
    public int StaffCount { get; set; }

    /// <summary>Fires put out since the month began; 0 at each month step (item F). Always 0 until spec 042.</summary>
    public int FiresPutOut { get; set; }

    /// <summary>Houses burnt down since the month began; 0 at each month step (item F). Always 0 until spec 042.</summary>
    public int HousesLost { get; set; }

    /// <summary>BuildingCount x TrucksPerStation.</summary>
    public int TruckCount => (int)Math.Clamp((long)BuildingCount * Tuning.TrucksPerStation, 0, int.MaxValue);

    /// <summary>min(truck_count, floor(staff_count / FirefightersPerTruck)).</summary>
    public int TrucksOnDuty => Math.Max(0, Math.Min(TruckCount, StaffCount / Tuning.FirefightersPerTruck));

    /// <summary>Trucks sent to an incident (C1).</summary>
    public int TrucksBusy => _incidents.Count(incident => incident.HasTruck);

    /// <summary>Active incidents of any kind.</summary>
    public int Incidents => _incidents.Count;

    /// <summary>Active incidents that are fires.</summary>
    public int Fires => _incidents.Count(incident => incident.Kind == IncidentKind.Fire);

    /// <summary>StaffCount x ServiceSalary.</summary>
    public double OperationalCost => StaffCount * Tuning.ServiceSalary;

    /// <summary>B1, D1: the active incidents, in dispatch order. Hidden from scripts.</summary>
    public IReadOnlyList<Incident> ActiveIncidents => _incidents.AsReadOnly();

    /// <summary>Whether an active incident stands on that cell.</summary>
    internal bool HasIncidentOn(int x, int z) => _incidents.Exists(incident => incident.X == x && incident.Z == z);

    /// <summary>B2: a new incident at stage 1, with no truck, last in the order. Returns it.</summary>
    internal Incident Start(IncidentKind kind, int x, int z)
    {
        var incident = new Incident(++_lastId, kind, x, z);
        _incidents.Add(incident);
        return incident;
    }

    /// <summary>The active incident with that id (any number; one that is not a whole id names nothing), or null.</summary>
    internal Incident? Find(double id) => _incidents.Find(incident => incident.Id == id);

    /// <summary>The incident at that place in the dispatch order, or null.</summary>
    internal Incident? At(double index)
        => index >= 0 && index < _incidents.Count ? _incidents[(int)index] : null;

    /// <summary>D2: the incident moves to the front of the order; false and nothing changes when no active incident has that id.</summary>
    internal bool Prioritize(double id)
    {
        var incident = Find(id);
        if (incident is null)
        {
            return false;
        }

        _incidents.Remove(incident);
        _incidents.Insert(0, incident);
        return true;
    }

    /// <summary>
    /// C1, the dispatch check: 1. incidents whose house is gone (<paramref name="standing"/> false) end and free their truck;
    /// 2. while more trucks are busy than on duty, the most recently sent goes back; 3. at a capacity above 0, every free
    /// crewed truck goes to the first incident in the order that has none.
    /// </summary>
    internal void Check(Func<Incident, bool> standing)
    {
        _incidents.RemoveAll(incident => !standing(incident));

        var busy = TrucksBusy;
        var onDuty = TrucksOnDuty;
        for (; busy > onDuty; busy--)
        {
            Incident? last = null;
            foreach (var incident in _incidents)
            {
                if (incident.HasTruck && (last is null || incident.SentAt > last.SentAt)) last = incident;
            }

            last!.Recall();
        }

        if (!(Capacity > 0))
        {
            return;
        }

        foreach (var incident in _incidents)
        {
            if (busy >= onDuty) break;
            if (incident.HasTruck) continue;
            incident.Send(++_sendCount);
            busy++;
        }
    }
}

/// <summary>Spec 041 B1: one incident of the hidden list.</summary>
public sealed class Incident
{
    internal Incident(int id, IncidentKind kind, int x, int z)
    {
        Id = id;
        Kind = kind;
        X = x;
        Z = z;
    }

    /// <summary>A whole number from 1, increasing per city, never reused.</summary>
    public int Id { get; }

    public IncidentKind Kind { get; }

    /// <summary>The cell of the house it is on.</summary>
    public int X { get; }

    public int Z { get; }

    /// <summary>Always 1 in spec 041.</summary>
    public int Stage => 1;

    /// <summary>Whether a truck has been sent to it (C1).</summary>
    public bool HasTruck => SentAt > 0;

    /// <summary>When its truck was sent, counted in trucks sent by the city; 0 without a truck.</summary>
    internal long SentAt { get; private set; }

    internal void Send(long sentAt) => SentAt = sentAt;

    internal void Recall() => SentAt = 0;
}

/// <summary>Spec 041 B1: the kinds of incident. Only fires for now.</summary>
public enum IncidentKind
{
    Fire,
}
