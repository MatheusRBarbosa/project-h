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

    /// <summary>Spec 051: the world economy around the city (A3). Contract written by the qa-agent at RED.</summary>
    public ForeignEventsState ForeignEvents { get; } = new();

    /// <summary>Spec 052: the internal events of the city (A2). Contract written by the qa-agent at RED.</summary>
    public InternalEventsState InternalEvents { get; } = new();

    /// <summary>Spec 055 A4: the city's needs, not saved; a new CityState has none. Contract written by the qa-agent at RED.</summary>
    public NeedsState Needs { get; } = new();

    /// <summary>
    /// Spec 049 B8 (host only, hidden from scripts, not saved): whether the month step draws chance events (Q3's earthquake
    /// chance). True on a new CityState; the game never turns it off by itself.
    /// </summary>
    public bool ChanceEventsOn { get; set; } = true;

    /// <summary>
    /// Spec 054 B1, B4 (host only, hidden from scripts, not saved): the city's month-by-month history of the indicators of
    /// the Charts window. A new city has no record.
    /// </summary>
    public CityHistory History { get; } = new();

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
    /// Spec 056 A5: the count of the buildings of a type the code can put on a chosen cell (hospitals, plants, storage, police
    /// stations, prisons, fire stations, schools of each level, cleaning stations, attractions, hotels); 0 for any other.
    /// </summary>
    internal int CountOf(World.BuildingType type) => Math.Max(0, type switch
    {
        World.BuildingType.Health => Health.BuildingCount,
        World.BuildingType.UtilityPlant => Utilities.PlantCount,
        World.BuildingType.UtilityStorage => Utilities.StorageCount,
        World.BuildingType.PoliceStation => Security.BuildingCount,
        World.BuildingType.Prison => Security.PrisonCount,
        World.BuildingType.FireStation => Emergency.BuildingCount,
        World.BuildingType.School => Education.BasicSchools,
        World.BuildingType.HighSchool => Education.MiddleSchools,
        World.BuildingType.University => Education.AdvancedSchools,
        World.BuildingType.ResearchCentre => Education.ResearchCentres,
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

    /// <summary>Spec 059 C1: Population.off_work, the employed share of the patients in hospital rooms, set at M7.</summary>
    public int OffWork { get; set; }

    /// <summary>
    /// Spec 061 A1, A4: Population.children, read live from Count: floor(max(0, Count) x Tuning.ChildShare / 100), worked out
    /// so int.MaxValue cannot overflow. Contract stub written by the qa-agent at RED (a read-only plain property that never
    /// throws, A4; the game-agent works it out).
    /// </summary>
    public int Children { get; }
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
    /// Spec 050 A5: money per basic good exported (Economy.basic_export_price). A city value, kept here so events can change
    /// it later; every city, new CityState() included, starts it at Tuning.ExportPrice. Contract written by the qa-agent at
    /// RED (plain value; its starting value is the game-agent's).
    /// </summary>
    public double BasicExportPrice { get; set; } = Simulation.Tuning.ExportPrice;

    /// <summary>Spec 050 A5: money per intermediate good exported; starts at Tuning.IntermediateExportPrice. Contract written by the qa-agent at RED.</summary>
    public double IntermediateExportPrice { get; set; } = Simulation.Tuning.IntermediateExportPrice;

    /// <summary>Spec 050 A5: money per high-tech good exported; starts at Tuning.HighTechExportPrice. Contract written by the qa-agent at RED.</summary>
    public double HighTechExportPrice { get; set; } = Simulation.Tuning.HighTechExportPrice;

    /// <summary>Spec 050 A5, M7: the city's export price of that tier's goods.</summary>
    public double ExportPriceOf(IndustryTier tier) => tier switch
    {
        IndustryTier.Basic => BasicExportPrice,
        IndustryTier.Intermediate => IntermediateExportPrice,
        _ => HighTechExportPrice,
    };

    /// <summary>
    /// Spec 068 A2: months in a row the budget has ended below Tuning.DebtLimit, counted at item B of the month step. 0 on a
    /// new CityState. Contract written by the qa-agent at RED (a plain property that never throws).
    /// </summary>
    public int DebtMonths { get; set; }

    /// <summary>
    /// Spec 068 A2: whether the city has failed (DebtMonths reached Tuning.DebtFailMonths). False on a new CityState.
    /// Contract written by the qa-agent at RED (a plain property that never throws).
    /// </summary>
    public bool Failed { get; set; }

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

    /// <summary>Spec 016: items in the shops. Spec 050: the basic goods in the shops (Commercial.stock is the total of the three tiers).</summary>
    public int Stock { get; set; }

    /// <summary>Spec 050 D: intermediate goods in the shops (stock_of(IndustryTier.INTERMEDIATE)). Contract written by the qa-agent at RED.</summary>
    public int IntermediateStock { get; set; }

    /// <summary>Spec 050 D: high-tech goods in the shops (stock_of(IndustryTier.HIGH_TECH)). Contract written by the qa-agent at RED.</summary>
    public int HighTechStock { get; set; }

    /// <summary>Spec 050 D4: basic goods the shops sold at the last month step, tourists' included (sold(IndustryTier.BASIC)). Contract written by the qa-agent at RED.</summary>
    public int SoldBasic { get; set; }

    /// <summary>Spec 050 D4: intermediate goods sold at the last month step (sold(IndustryTier.INTERMEDIATE)). Contract written by the qa-agent at RED.</summary>
    public int SoldIntermediate { get; set; }

    /// <summary>Spec 050 D4: high-tech goods sold at the last month step (sold(IndustryTier.HIGH_TECH)). Contract written by the qa-agent at RED.</summary>
    public int SoldHighTech { get; set; }

    /// <summary>Spec 050 D: the goods of that tier in the shops.</summary>
    public int StockOf(IndustryTier tier) => tier switch
    {
        IndustryTier.Basic => Stock,
        IndustryTier.Intermediate => IntermediateStock,
        _ => HighTechStock,
    };

    /// <summary>Spec 050 D: sets the goods of that tier in the shops.</summary>
    public void SetStock(IndustryTier tier, int stock)
    {
        switch (tier)
        {
            case IndustryTier.Basic: Stock = stock; break;
            case IndustryTier.Intermediate: IntermediateStock = stock; break;
            default: HighTechStock = stock; break;
        }
    }

    /// <summary>Spec 050 D4: the goods of that tier sold at the last month step.</summary>
    public int SoldOf(IndustryTier tier) => tier switch
    {
        IndustryTier.Basic => SoldBasic,
        IndustryTier.Intermediate => SoldIntermediate,
        _ => SoldHighTech,
    };

    /// <summary>Spec 050 D4: sets the goods of that tier sold at the last month step.</summary>
    public void SetSold(IndustryTier tier, int sold)
    {
        switch (tier)
        {
            case IndustryTier.Basic: SoldBasic = sold; break;
            case IndustryTier.Intermediate: SoldIntermediate = sold; break;
            default: SoldHighTech = sold; break;
        }
    }
}

/// <summary>
/// Spec 050 A6: Demand, BuildingCount, Production and Jobs are the basic tier's (today's workshops are basic workshops);
/// Revenue is the total of the three tiers. The script variables building_count, jobs and production are the totals.
/// The Intermediate* and HighTech* values and Exported: contract written by the qa-agent at RED (plain values).
/// </summary>
public sealed class IndustryState
{
    public double Demand { get; set; }

    public double Capacity { get; set; }

    public int BuildingCount { get; set; }

    public double Production { get; set; }

    public int Jobs { get; set; }

    /// <summary>Spec 016: the money industry made last month. Spec 050 D (M7): the total of the three tiers.</summary>
    public double Revenue { get; set; }

    /// <summary>Spec 050 D2: basic goods exported at the last month step (exported(IndustryTier.BASIC)).</summary>
    public double Exported { get; set; }

    /// <summary>Spec 050: intermediate workshops (buildings(IndustryTier.INTERMEDIATE)).</summary>
    public int IntermediateBuildingCount { get; set; }

    /// <summary>Spec 050 B: people working in intermediate workshops (workers(IndustryTier.INTERMEDIATE)).</summary>
    public int IntermediateJobs { get; set; }

    /// <summary>Spec 050 C: intermediate goods made at the last month step (output(IndustryTier.INTERMEDIATE)).</summary>
    public double IntermediateProduction { get; set; }

    /// <summary>Spec 050 E: demand for intermediate workshops, 0 to 100 (tier_demand(IndustryTier.INTERMEDIATE)).</summary>
    public double IntermediateDemand { get; set; }

    /// <summary>Spec 050 D2: intermediate goods exported at the last month step (exported(IndustryTier.INTERMEDIATE)).</summary>
    public double IntermediateExported { get; set; }

    /// <summary>Spec 050: high-tech workshops (buildings(IndustryTier.HIGH_TECH)).</summary>
    public int HighTechBuildingCount { get; set; }

    /// <summary>Spec 050 B: people working in high-tech workshops (workers(IndustryTier.HIGH_TECH)).</summary>
    public int HighTechJobs { get; set; }

    /// <summary>Spec 050 C: high-tech goods made at the last month step (output(IndustryTier.HIGH_TECH)).</summary>
    public double HighTechProduction { get; set; }

    /// <summary>Spec 050 E: demand for high-tech workshops, 0 to 100 (tier_demand(IndustryTier.HIGH_TECH)).</summary>
    public double HighTechDemand { get; set; }

    /// <summary>Spec 050 D2: high-tech goods exported at the last month step (exported(IndustryTier.HIGH_TECH)).</summary>
    public double HighTechExported { get; set; }

    /// <summary>Spec 050: the workshops of that tier.</summary>
    public int BuildingsOf(IndustryTier tier) => tier switch
    {
        IndustryTier.Basic => BuildingCount,
        IndustryTier.Intermediate => IntermediateBuildingCount,
        _ => HighTechBuildingCount,
    };

    /// <summary>Spec 050: sets the workshops of that tier.</summary>
    public void SetBuildings(IndustryTier tier, int count)
    {
        switch (tier)
        {
            case IndustryTier.Basic: BuildingCount = count; break;
            case IndustryTier.Intermediate: IntermediateBuildingCount = count; break;
            default: HighTechBuildingCount = count; break;
        }
    }

    /// <summary>Spec 050 B: the people working in workshops of that tier.</summary>
    public int JobsOf(IndustryTier tier) => tier switch
    {
        IndustryTier.Basic => Jobs,
        IndustryTier.Intermediate => IntermediateJobs,
        _ => HighTechJobs,
    };

    /// <summary>Spec 050 B: sets the people working in workshops of that tier.</summary>
    public void SetJobs(IndustryTier tier, int jobs)
    {
        switch (tier)
        {
            case IndustryTier.Basic: Jobs = jobs; break;
            case IndustryTier.Intermediate: IntermediateJobs = jobs; break;
            default: HighTechJobs = jobs; break;
        }
    }

    /// <summary>Spec 050 C: the goods of that tier made at the last month step.</summary>
    public double ProductionOf(IndustryTier tier) => tier switch
    {
        IndustryTier.Basic => Production,
        IndustryTier.Intermediate => IntermediateProduction,
        _ => HighTechProduction,
    };

    /// <summary>Spec 050 D2: the goods of that tier exported at the last month step.</summary>
    public double ExportedOf(IndustryTier tier) => tier switch
    {
        IndustryTier.Basic => Exported,
        IndustryTier.Intermediate => IntermediateExported,
        _ => HighTechExported,
    };

    /// <summary>Spec 050 E: the demand for workshops of that tier.</summary>
    public double DemandOf(IndustryTier tier) => tier switch
    {
        IndustryTier.Basic => Demand,
        IndustryTier.Intermediate => IntermediateDemand,
        _ => HighTechDemand,
    };

    /// <summary>Spec 050 A4: the workshops of every tier.</summary>
    public long TotalBuildings() => (long)BuildingCount + IntermediateBuildingCount + HighTechBuildingCount;

    /// <summary>Spec 050 A4: the people working in workshops of every tier.</summary>
    public long TotalJobs() => (long)Jobs + IntermediateJobs + HighTechJobs;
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

    /// <summary>Spec 059 A3: Health.budget_bonus, read live from Budget and the hospitals.</summary>
    public double BudgetBonus => ServiceBudget.Bonus(Budget, BuildingCount);

    /// <summary>Spec 059 B1: BaseCost + StaffCount x ServiceSalary + Budget, worked out on every read.</summary>
    public double OperationalCost => BaseCost + StaffCount * Simulation.Tuning.ServiceSalary + Budget;

    /// <summary>Spec 018: building_count x RoomsPerHospital, set by the month step (M2).</summary>
    public int Rooms { get; set; }

    /// <summary>Spec 018: care points given each month, set by the month step (M2).</summary>
    public double TreatmentRate { get; set; }

    /// <summary>Spec 018: the patients waiting for a room, front first. Hidden from scripts.</summary>
    public List<Patient> Queue { get; } = new();

    /// <summary>Spec 018: the patients in rooms, in admission order. Hidden from scripts.</summary>
    public List<Patient> InRooms { get; } = new();

    /// <summary>Spec 055 B5: Health.happiness_bonus, worked out at M3. Contract written by the qa-agent at RED (plain value).</summary>
    public double HappinessBonus { get; set; }
}

/// <summary>Spec 018: one sick person. CareNeeded: care points still needed (&gt;= 1 while ill). MonthsWaited: months spent in the queue.</summary>
public sealed record Patient(int CareNeeded, int MonthsWaited);
