using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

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

    /// <summary>Fires put out since the month began; 0 at each month step (item F). Spec 042: rises during the month.</summary>
    public int FiresPutOut { get; set; }

    /// <summary>Houses burnt down since the month began; 0 at each month step (item F). Spec 042: rises during the month.</summary>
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

    /// <summary>Spec 059 A2: the extra money put into the fire service each month (budget), 0 in a new CityState. Contract stub written by.</summary>
    public double Budget { get; set; }

    /// <summary>Spec 059 A3: budget_bonus, read live from Budget and the buildings.</summary>
    public double BudgetBonus => ServiceBudget.Bonus(Budget, BuildingCount);

    /// <summary>Spec 059 A5: StaffCount x ServiceSalary + Budget.</summary>
    public double OperationalCost => StaffCount * Tuning.ServiceSalary + Budget;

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
    /// C1 steps 1 and 2: incidents whose house is gone (<paramref name="standing"/> false) end and free their truck; while
    /// more trucks are busy than on duty, the most recently sent goes back.
    /// </summary>
    internal void EndGoneAndRecall(Func<Incident, bool> standing)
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
    }

    /// <summary>
    /// C1 step 3 with spec 042 B "Which truck goes": at a capacity above 0, every free crewed truck goes to the first
    /// incident in the order that has none. Station i (in placement order) has clamp(trucks_on_duty - i x TrucksPerStation,
    /// 0, TrucksPerStation) crewed trucks; the truck comes from the nearest station with a free one (straight line, ties to
    /// the first placed). Stations counted but not in <paramref name="placed"/> come after every placed one, with a trip of
    /// FireTurnoutSeconds alone. Spec 059 A4: every trip is divided by (100 + budget_bonus) / 100.
    /// </summary>
    internal void Send(IReadOnlyList<GridCell> placed)
    {
        if (!(Capacity > 0))
        {
            return;
        }

        var onDuty = TrucksOnDuty;
        var busy = TrucksBusy;
        if (busy >= onDuty)
        {
            return;
        }

        var busyAt = new Dictionary<int, int>();
        foreach (var incident in _incidents)
        {
            if (incident.HasTruck) busyAt[incident.Station] = busyAt.GetValueOrDefault(incident.Station) + 1;
        }

        foreach (var incident in _incidents)
        {
            if (busy >= onDuty) break;
            if (incident.HasTruck) continue;

            var station = -1;
            var nearest = double.PositiveInfinity;
            for (var i = 0; i < placed.Count && (long)i * Tuning.TrucksPerStation < onDuty; i++)
            {
                if (busyAt.GetValueOrDefault(i) >= Crewed(i, onDuty)) continue;
                double dx = placed[i].X - incident.X, dz = placed[i].Z - incident.Z;
                var distance = Math.Sqrt(dx * dx + dz * dz);
                if (station < 0 || distance < nearest)
                {
                    station = i;
                    nearest = distance;
                }
            }

            if (station < 0)
            {
                // Not on the grid: the first such station with a free crewed truck.
                for (var i = placed.Count; (long)i * Tuning.TrucksPerStation < onDuty; i++)
                {
                    if (busyAt.GetValueOrDefault(i) < Crewed(i, onDuty))
                    {
                        station = i;
                        break;
                    }
                }

                if (station < 0) break;
            }

            // Spec 059 A4: the budget makes the trip shorter, at the bonus of the moment the truck is sent.
            var trip = ServiceBudget.Shortened(
                Tuning.FireTurnoutSeconds + (station < placed.Count ? Tuning.FireTruckSecondsPerCell * nearest : 0), BudgetBonus);
            incident.Send(++_sendCount, station, trip);
            busyAt[station] = busyAt.GetValueOrDefault(station) + 1;
            busy++;
        }
    }

    /// <summary>Crewed trucks of station <paramref name="index"/> (placement order) with <paramref name="onDuty"/> trucks on duty.</summary>
    private static long Crewed(int index, int onDuty)
        => Math.Clamp(onDuty - (long)index * Tuning.TrucksPerStation, 0, Tuning.TrucksPerStation);

    /// <summary>The incident ends: it leaves the list and frees its truck.</summary>
    internal void End(Incident incident) => _incidents.Remove(incident);

    /// <summary>Spec 042 A2: clock seconds waiting in the hidden store.</summary>
    internal double ClockStore { get; set; }

    /// <summary>Spec 042 A2: emergency ticks run since the month began.</summary>
    internal int MonthTicks { get; set; }

    // Spec 042 D3: houses lost in each of the last HouseLossMonths months, oldest first.
    private readonly List<int> _lossHistory = [];

    /// <summary>Spec 042 D3 (item F): the month's houses_lost goes into the history, which keeps the last HouseLossMonths months.</summary>
    internal void RecordLosses()
    {
        _lossHistory.Add(Math.Max(0, HousesLost));
        if (_lossHistory.Count > Tuning.HouseLossMonths)
        {
            _lossHistory.RemoveRange(0, _lossHistory.Count - Tuning.HouseLossMonths);
        }
    }

    /// <summary>Spec 042 D1: houses lost this month and in the HouseLossMonths - 1 months before it.</summary>
    internal long RecentLosses()
        => Math.Max(0, HousesLost) + _lossHistory.Skip(Math.Max(0, _lossHistory.Count - (Tuning.HouseLossMonths - 1))).Sum(lost => (long)lost);
}

/// <summary>Spec 041 B1: one incident of the hidden list. Spec 042: its stage, burn timer, truck's trip and fight.</summary>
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

    /// <summary>From 1 to FireMaxStage (spec 042 B4).</summary>
    public int Stage { get; internal set; } = 1;

    /// <summary>Whether a truck has been sent to it (C1).</summary>
    public bool HasTruck => SentAt > 0;

    /// <summary>When its truck was sent, counted in trucks sent by the city; 0 without a truck.</summary>
    internal long SentAt { get; private set; }

    /// <summary>The station its truck came from (placement order); -1 without a truck.</summary>
    internal int Station { get; private set; } = -1;

    /// <summary>Clock seconds its truck still has to drive.</summary>
    internal double TripLeft { get; set; }

    /// <summary>Whether its truck has arrived (and fights from the next tick).</summary>
    internal bool Arrived { get; set; }

    /// <summary>Clock seconds of fighting done, at full capacity.</summary>
    internal double Progress { get; set; }

    /// <summary>Clock seconds it has burnt unfought since its last stage.</summary>
    internal double BurnTimer { get; set; }

    internal void Send(long sentAt, int station, double trip)
    {
        SentAt = sentAt;
        Station = station;
        TripLeft = trip;
        Arrived = false;
        Progress = 0;
    }

    /// <summary>B1: the truck goes back; the fight's progress is lost, the stage and burn timer stay.</summary>
    internal void Recall()
    {
        SentAt = 0;
        Station = -1;
        TripLeft = 0;
        Arrived = false;
        Progress = 0;
    }
}

/// <summary>Spec 041 B1: the kinds of incident. Only fires for now.</summary>
public enum IncidentKind
{
    Fire,
}
