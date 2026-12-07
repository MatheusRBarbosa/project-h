namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 041: the city's fire service (fire stations, firefighters, fire trucks) and its hidden list of incidents. The script
/// methods of the Emergency module, CitySimulation.StartFire and the month step (M0, M4, M7, item F) change it.
/// new CityState(): every value 0, no incident.
/// Contract written by the qa-agent at RED: the values the host sets are plain properties (no rule lives here); the
/// values worked out from them and the incident list are stubs for the game-agent.
/// </summary>
public sealed class EmergencyState
{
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
    public int TruckCount => throw new NotImplementedException();

    /// <summary>min(truck_count, floor(staff_count / FirefightersPerTruck)).</summary>
    public int TrucksOnDuty => throw new NotImplementedException();

    /// <summary>Trucks sent to an incident (C1).</summary>
    public int TrucksBusy => throw new NotImplementedException();

    /// <summary>Active incidents of any kind.</summary>
    public int Incidents => throw new NotImplementedException();

    /// <summary>Active incidents that are fires.</summary>
    public int Fires => throw new NotImplementedException();

    /// <summary>StaffCount x ServiceSalary.</summary>
    public double OperationalCost => throw new NotImplementedException();

    /// <summary>B1, D1: the active incidents, in dispatch order. Hidden from scripts.</summary>
    public IReadOnlyList<Incident> ActiveIncidents => throw new NotImplementedException();
}

/// <summary>Spec 041 B1: one incident of the hidden list.</summary>
public sealed class Incident
{
    /// <summary>A whole number from 1, increasing per city, never reused.</summary>
    public int Id => throw new NotImplementedException();

    public IncidentKind Kind => throw new NotImplementedException();

    /// <summary>The cell of the house it is on.</summary>
    public int X => throw new NotImplementedException();

    public int Z => throw new NotImplementedException();

    /// <summary>Always 1 in spec 041.</summary>
    public int Stage => throw new NotImplementedException();

    /// <summary>Whether a truck has been sent to it (C1).</summary>
    public bool HasTruck => throw new NotImplementedException();
}

/// <summary>Spec 041 B1: the kinds of incident. Only fires for now.</summary>
public enum IncidentKind
{
    Fire,
}
