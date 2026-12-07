namespace ProjectH.Scripting.API;

// Contract of spec 006 (built-in city modules). Plain values the host sets and reads; scripts reach them only
// through the built-in modules (see CityModules), which read every variable and change only what their methods name.

/// <summary>
/// Every value of the city. The host creates it, fills it, passes it to a run through
/// <see cref="ScriptOptions.City"/> and reads it back afterwards. new CityState(): every value 0.
/// </summary>
public sealed class CityState
{
    public PopulationState Population { get; } = new();

    public EconomyState Economy { get; } = new();

    public HousingState Housing { get; } = new();

    public CommercialState Commercial { get; } = new();

    public IndustryState Industry { get; } = new();

    public HealthState Health { get; } = new();

    /// <summary>Spec 033: the city's districts. new CityState() has none.</summary>
    public AdministrationState Administration { get; } = new();

    /// <summary>Spec 035: the city's utility.</summary>
    public UtilitiesState Utilities { get; } = new();

    /// <summary>Spec 037: the city's telecom towers. Stub written by the qa-agent at RED.</summary>
    public TelecomState Telecom => throw new NotImplementedException();

    /// <summary>
    /// Spec 037 A1: the building grid (CityGrid.DefaultSize), owned by the city; the City stage draws from it. Stub written
    /// by the qa-agent at RED.
    /// </summary>
    public World.CityGrid Grid => throw new NotImplementedException();
}

public sealed class PopulationState
{
    public int Count { get; set; }

    public int Growth { get; set; }

    public double Happiness { get; set; }

    /// <summary>Spec 016: percentage of the population with a job.</summary>
    public double EmploymentRate { get; set; }
}

public sealed class EconomyState
{
    public double Budget { get; set; }

    public double Income { get; set; }

    public double Expenses { get; set; }

    /// <summary>Income - Expenses, worked out on every read.</summary>
    public double Profit => Income - Expenses;

    public double HousingTaxRate { get; set; }

    public double CommercialTaxRate { get; set; }

    public double IndustryTaxRate { get; set; }

    public double TaxRevenue { get; set; }

    public double MaintenanceCost { get; set; }

    /// <summary>Spec 035 C1: money per unit of utility bought. 0 in new CityState().</summary>
    public double UtilityImportPrice { get; set; }

    /// <summary>Spec 035 C1: money per unit of utility sold. 0 in new CityState().</summary>
    public double UtilityExportPrice { get; set; }

    /// <summary>
    /// Spec 035 C2: sets both utility prices to the starting prices of the game's city (Tuning.UtilityImportPrice and
    /// Tuning.UtilityExportPrice). A new City node calls it; new CityState() keeps 0.
    /// </summary>
    public void UseStartingUtilityPrices()
    {
        UtilityImportPrice = Simulation.Tuning.UtilityImportPrice;
        UtilityExportPrice = Simulation.Tuning.UtilityExportPrice;
    }
}

public sealed class HousingState
{
    public double Demand { get; set; }

    public double Capacity { get; set; }

    public int BuildingCount { get; set; }

    /// <summary>Spec 019: houses with nobody living in them, set by the month step (M9).</summary>
    public int Availability { get; set; }
}

public sealed class CommercialState
{
    public double Demand { get; set; }

    public double Capacity { get; set; }

    public int BuildingCount { get; set; }

    public int Jobs { get; set; }

    public double Revenue { get; set; }

    /// <summary>Spec 016: items in the shops.</summary>
    public int Stock { get; set; }
}

public sealed class IndustryState
{
    public double Demand { get; set; }

    public double Capacity { get; set; }

    public int BuildingCount { get; set; }

    public double Production { get; set; }

    public int Jobs { get; set; }

    /// <summary>Spec 016: the money industry made last month.</summary>
    public double Revenue { get; set; }
}

public sealed class HealthState
{
    public double Demand { get; set; }

    public double Capacity { get; set; }

    /// <summary>Hospitals.</summary>
    public int BuildingCount { get; set; }

    public int StaffCount { get; set; }

    public double WaitingTime { get; set; }

    public int UnattendedPatients { get; set; }

    public double Budget { get; set; }

    /// <summary>Host only: not visible to scripts. Feeds <see cref="OperationalCost"/>.</summary>
    public double BaseCost { get; set; }

    /// <summary>Host only: not visible to scripts. Feeds <see cref="OperationalCost"/>.</summary>
    public double BaseSalary { get; set; }

    /// <summary>BaseCost + StaffCount * BaseSalary + Budget, worked out on every read.</summary>
    public double OperationalCost => BaseCost + StaffCount * BaseSalary + Budget;

    /// <summary>Spec 018: building_count x RoomsPerHospital, set by the month step (M2).</summary>
    public int Rooms { get; set; }

    /// <summary>Spec 018: care points given each month, set by the month step (M2).</summary>
    public double TreatmentRate { get; set; }

    /// <summary>Spec 018: the patients waiting for a room, front first. Hidden from scripts.</summary>
    public List<Patient> Queue { get; } = new();

    /// <summary>Spec 018: the patients in rooms, in admission order. Hidden from scripts.</summary>
    public List<Patient> InRooms { get; } = new();
}

/// <summary>Spec 018: one sick person. CareNeeded: care points still needed (&gt;= 1 while ill). MonthsWaited: months spent in the queue.</summary>
public sealed record Patient(int CareNeeded, int MonthsWaited);
