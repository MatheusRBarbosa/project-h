namespace ProjectH.Scripting.API;

// Contract of spec 006 (built-in city modules). Plain values the host sets and reads; scripts reach them only
// through the built-in modules (see CityModules), which read every variable and change only what their methods name.

/// <summary>
/// Every value of the city. The host creates it, fills it, passes it to a run through
/// <see cref="ScriptOptions.City"/> and reads it back afterwards. new CityState(): every value 0.
/// </summary>
public sealed class CityState
{
    public CityState()
    {
        Education = new EducationState(this);
    }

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

    /// <summary>Spec 037: the city's telecom towers.</summary>
    public TelecomState Telecom { get; } = new();

    /// <summary>Spec 039: the city's office buildings. Contract written by the qa-agent at RED (plain values).</summary>
    public OfficesState Offices { get; } = new();

    /// <summary>Spec 040: the city's police and prisons. Contract written by the qa-agent at RED.</summary>
    public SecurityState Security { get; } = new();

    /// <summary>Spec 041: the city's fire service and its incidents. Contract written by the qa-agent at RED.</summary>
    public EmergencyState Emergency { get; } = new();

    /// <summary>Spec 043: the city's schools, teachers, education levels and students. Contract written by the qa-agent at RED.</summary>
    public EducationState Education { get; }

    /// <summary>Spec 045: the city's bus and metro lines. Contract written by the qa-agent at RED.</summary>
    public TransportState Transport { get; } = new();

    /// <summary>Spec 046: the city's parks, sports courts and plazas. Contract written by the qa-agent at RED.</summary>
    public LeisureState Leisure { get; } = new();

    /// <summary>Spec 047: the city's air and water quality and its cleaning stations. Contract written by the qa-agent at RED.</summary>
    public EnvironmentState Environment { get; } = new();

    /// <summary>Spec 048: the city's tourists, attractions, hotels and marketing campaigns. Contract written by the qa-agent at RED.</summary>
    public TourismState Tourism { get; } = new();

    /// <summary>Spec 049: the natural events that strike the city (A2). Contract written by the qa-agent at RED.</summary>
    public NaturalEventsState NaturalEvents { get; } = new();

    /// <summary>
    /// Spec 049 B8 (host only, hidden from scripts, not saved): whether the month step draws chance events (Q3's earthquake
    /// chance). True on a new CityState per the spec; the qa-agent's RED stub is a plain value with no default chosen.
    /// </summary>
    public bool ChanceEventsOn { get; set; }

    /// <summary>
    /// Spec 037 A1: the building grid (CityGrid.DefaultSize), owned by the city; the City stage draws from it. It follows
    /// the counts, the plants and the towers whenever it is synced (A2) and is never saved.
    /// </summary>
    public World.CityGrid Grid { get; } = new();

    /// <summary>
    /// Spec 056 A5: every build of a service or utility building by the code, in build order, with its cell or a null cell.
    /// A removal takes the last entry of its type; CityGrid.Sync places the entries with a cell before the fill order.
    /// Entries stay as long as they fit: when the host sets a count below the entries of that type, the most recent entries
    /// of that type go (on every read) until they match.
    /// </summary>
    public IList<ServicePlacement> Placements
    {
        get
        {
            TrimPlacements();
            return _placements;
        }
    }

    private readonly List<ServicePlacement> _placements = [];

    /// <summary>
    /// Spec 056 A5: the count of the buildings of a type the code can put on a chosen cell (hospitals, plants, police
    /// stations, prisons, fire stations, schools of each level, cleaning stations, attractions, hotels); 0 for any other.
    /// </summary>
    internal int CountOf(World.BuildingType type) => Math.Max(0, type switch
    {
        World.BuildingType.Health => Health.BuildingCount,
        World.BuildingType.UtilityPlant => Utilities.PlantCount,
        World.BuildingType.PoliceStation => Security.BuildingCount,
        World.BuildingType.Prison => Security.PrisonCount,
        World.BuildingType.FireStation => Emergency.BuildingCount,
        World.BuildingType.School => Education.BasicSchools,
        World.BuildingType.HighSchool => Education.MiddleSchools,
        World.BuildingType.University => Education.AdvancedSchools,
        World.BuildingType.CleaningStation => Environment.BuildingCount,
        World.BuildingType.Attraction => Tourism.BuildingCount,
        World.BuildingType.Hotel => Tourism.HotelCount,
        _ => 0,
    });

    /// <summary>Spec 056 A5: the most recent entries of each type go while there are more of them than the type's count.</summary>
    private void TrimPlacements()
    {
        if (_placements.Count == 0) return;
        var entries = new Dictionary<World.BuildingType, int>();
        foreach (var entry in _placements)
        {
            entries[entry.Type] = entries.GetValueOrDefault(entry.Type) + 1;
        }

        foreach (var (type, count) in entries)
        {
            var excess = count - CountOf(type);
            for (var i = _placements.Count - 1; i >= 0 && excess > 0; i--)
            {
                if (_placements[i].Type != type) continue;
                _placements.RemoveAt(i);
                excess--;
            }
        }
    }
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

    /// <summary>Spec 039 D1: the office tax rate, 0 to 100. 0 in new CityState(). Contract written by the qa-agent at RED.</summary>
    public double OfficeTaxRate { get; set; }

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
