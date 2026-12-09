using System.Collections.ObjectModel;
using ProjectH.Scripting.Runtime;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.API;

/// <summary>
/// One built-in module as scripts see it: its read-only variables and its methods, each reaching into the
/// <see cref="CityState"/> of the run. The members are given in the order of spec 006's M1 table, and
/// <see cref="Info"/> keeps that order; the dictionaries are only for looking a member up by name.
/// </summary>
internal sealed class CityModule
{
    public CityModule(
        string name,
        string description,
        (string Name, string Description, Func<CityState, object?> Read)[] variables,
        (string Name, string Description, CityMethod Method)[] methods)
    {
        Name = name;
        Description = description;
        Variables = variables.ToDictionary(variable => variable.Name, variable => AsValue(variable.Read), StringComparer.Ordinal);
        Methods = methods.ToDictionary(method => method.Name, method => method.Method, StringComparer.Ordinal);
        MemberDescriptions = variables.Select(variable => (variable.Name, variable.Description))
            .Concat(methods.Select(method => (method.Name, method.Description)))
            .ToDictionary(member => member.Name, member => member.Description, StringComparer.Ordinal);
        Info = new ModuleInfo(
            name,
            Array.AsReadOnly(variables.Select(variable => variable.Name).ToArray()),
            Array.AsReadOnly(methods.Select(method => new ModuleMethod(method.Name, method.Method.Parameters)).ToArray()));
    }

    public string Name { get; }

    /// <summary>What the module means, in plain words (spec 009, table D).</summary>
    public string Description { get; }

    /// <summary>Member name (variable or method) -> what it means, in plain words (spec 009, table D).</summary>
    public IReadOnlyDictionary<string, string> MemberDescriptions { get; }

    /// <summary>Variable name -> how to read it from the city, as a value of the language. Scripts can never assign them.</summary>
    public IReadOnlyDictionary<string, Func<CityState, object?>> Variables { get; }

    public IReadOnlyDictionary<string, CityMethod> Methods { get; }

    /// <summary>The module as a host shows it, members in M1 order.</summary>
    public ModuleInfo Info { get; }

    /// <summary>
    /// A reader whose result is a value of the language: whole-number counts become numbers (double); bools,
    /// strings and enum values stay as they are (spec 035: self_supplied, surplus_mode).
    /// </summary>
    private static Func<CityState, object?> AsValue(Func<CityState, object?> read) => city => read(city) switch
    {
        int count => (double)count,
        long count => (double)count,
        var value => value,
    };
}

/// <summary>
/// A method of a built-in module. <see cref="Run"/> gets the city and as many arguments as there are
/// <see cref="Parameters"/> (the interpreter checks the number). A last parameter written "...zones" takes any number
/// of values, so then at least the parameters before it are needed (<see cref="FixedCount"/>, spec 033 A5).
/// It returns whether it did its job, or throws a <see cref="BuiltinException"/> for a typo, before changing anything.
/// A method made with <see cref="Returning"/> gives back a value of the language instead (spec 041: incident_id).
/// </summary>
internal sealed record CityMethod
{
    public CityMethod(string[] parameters, Func<CityState, IReadOnlyList<object?>, bool> run, string? firstArgumentEnum = null)
        : this(parameters, firstArgumentEnum, (city, arguments) => run(city, arguments))
    {
    }

    private CityMethod(string[] parameters, string? firstArgumentEnum, Func<CityState, IReadOnlyList<object?>, object?> run, IReadOnlyList<string>? firstArgumentMembers = null)
    {
        Parameters = Array.AsReadOnly(parameters);
        Run = run;
        FirstArgumentEnum = firstArgumentEnum;
        FirstArgumentMembers = firstArgumentMembers;
    }

    /// <summary>A method whose result is any value of the language (a number, a bool), not only whether it did its job.</summary>
    public static CityMethod Returning(string[] parameters, Func<CityState, IReadOnlyList<object?>, object?> run)
        => new(parameters, null, run);

    /// <summary>
    /// A method whose first argument takes only some members of a built-in enum (spec 043 E4: the taught levels); the
    /// editor offers exactly those. Its result is any value of the language.
    /// </summary>
    public static CityMethod Taking(string[] parameters, string enumName, IReadOnlyList<string> members, Func<CityState, IReadOnlyList<object?>, object?> run)
        => new(parameters, enumName, run, Array.AsReadOnly(members.ToArray()));

    public IReadOnlyList<string> Parameters { get; }

    /// <summary>Whether the last parameter takes any number of values (its name starts with "...").</summary>
    public bool IsVariadic => Parameters.Count > 0 && Parameters[^1].StartsWith(VariadicMark, StringComparison.Ordinal);

    /// <summary>The number of parameters before the variadic one, or all of them.</summary>
    public int FixedCount => IsVariadic ? Parameters.Count - 1 : Parameters.Count;

    public const string VariadicMark = "...";

    /// <summary>Spec 056 D1: the mark that ends an optional parameter's name ("x?"); optional parameters come last, all or none given.</summary>
    public const char OptionalMark = '?';

    /// <summary>Whether the last parameters may be left out, all together (spec 056 A3).</summary>
    public bool HasOptional => Parameters.Count > 0 && Parameters[^1].EndsWith(OptionalMark);

    /// <summary>The number of parameters that are not optional.</summary>
    public int RequiredCount => Parameters.Count(parameter => !parameter.EndsWith(OptionalMark));

    /// <summary>The built-in enum whose values the first argument takes (spec 020 N6), offered by the editor (spec 021 A4); null for none.</summary>
    public string? FirstArgumentEnum { get; }

    /// <summary>The members of <see cref="FirstArgumentEnum"/> the first argument takes; null for all of them.</summary>
    public IReadOnlyList<string>? FirstArgumentMembers { get; }

    /// <summary>Runs the method on the city with its arguments; the result is a value of the language.</summary>
    public Func<CityState, IReadOnlyList<object?>, object?> Run { get; }
}

/// <summary>The built-in city modules of spec 006 (Administration, spec 033, Utilities, spec 035, Telecom, spec 037, Offices, spec 039, Security, spec 040, Emergency, spec 041, and Education, spec 043), by name, and their description for hosts (spec 007).</summary>
public static class CityModules
{
    /// <summary>Spec 043 B5: the levels a school teaches, as the player writes them, in order. Declared before Ordered, which uses it.</summary>
    private static readonly string[] TaughtLevels = ["BASIC", "MIDDLE", "ADVANCED"];

    /// <summary>Spec 050 A1: the members of IndustryTier, as the player writes them, lowest first. Declared before Ordered, which uses it.</summary>
    private static readonly string[] TierMembers = ["BASIC", "INTERMEDIATE", "HIGH_TECH"];

    /// <summary>Spec 056 A1: the optional cell every build method of a service or utility building takes last. Declared before Ordered, which uses it.</summary>
    private static readonly string[] OptionalCell = ["x?", "z?"];

    /// <summary>The modules in the order of spec 006 M1. Everything else here is built from this list.</summary>
    private static readonly CityModule[] Ordered = Create();

    /// <summary>The built-in modules (the six of spec 006, then Administration of spec 033, Utilities of spec 035 and Telecom of spec 037) and their script-visible members, in the order of spec 006 M1. Read-only all the way down.</summary>
    public static IReadOnlyList<ModuleInfo> All { get; } = Array.AsReadOnly(Ordered.Select(module => module.Info).ToArray());

    /// <summary>
    /// The value of Module.variable in that city, as print would show it (spec 001 R4).
    /// ArgumentNullException for a null city, module or variable; ArgumentException for an unknown module or
    /// variable (names are case-sensitive). Changes nothing in the city.
    /// </summary>
    public static string ReadText(CityState city, string module, string variable)
    {
        ArgumentNullException.ThrowIfNull(city);
        ArgumentNullException.ThrowIfNull(module);
        ArgumentNullException.ThrowIfNull(variable);

        if (!ByName.TryGetValue(module, out var found))
        {
            throw new ArgumentException($"There is no built-in module named '{module}'.", nameof(module));
        }

        if (!found.Variables.TryGetValue(variable, out var read))
        {
            throw new ArgumentException($"The module {module} has no variable named '{variable}'.", nameof(variable));
        }

        return Values.Text(read(city));
    }

    /// <summary>The description of a built-in module (spec 009, table D). Case-sensitive. ArgumentNullException for null; ArgumentException for an unknown module.</summary>
    public static string Describe(string module)
    {
        ArgumentNullException.ThrowIfNull(module);
        return Find(module).Description;
    }

    /// <summary>The description of a script-visible member of a built-in module (spec 009, table D). Case-sensitive. ArgumentNullException for null; ArgumentException for an unknown module or member.</summary>
    public static string Describe(string module, string member)
    {
        ArgumentNullException.ThrowIfNull(module);
        ArgumentNullException.ThrowIfNull(member);
        if (!Find(module).MemberDescriptions.TryGetValue(member, out var description))
        {
            throw new ArgumentException($"The module {module} has no variable or method named '{member}'.", nameof(member));
        }

        return description;
    }

    private static CityModule Find(string module)
        => ByName.TryGetValue(module, out var found)
            ? found
            : throw new ArgumentException($"There is no built-in module named '{module}'.", nameof(module));

    // Internal since spec 007 made the class public: CityModule is internal (spec 006).
    internal static IReadOnlyDictionary<string, CityModule> ByName { get; } =
        Ordered.ToDictionary(module => module.Name, StringComparer.Ordinal);

    internal static bool IsModule(string name) => ByName.ContainsKey(name);

    // Each module and member carries its description: spec 009's table D, approved by the user (D-042).
    private static CityModule[] Create() =>
    [
        new CityModule(
            "Population",
            "The people who live in the city: how many there are, how fast their number grows and how happy they are.",
            [
                ("count", "How many people live in the city. It changes at the start of every month.", city => city.Population.Count),
                ("growth", "People expected to move in at the start of next month (below 0: to leave). Houses limit how many can come.", city => city.Population.Growth),
                ("happiness", "How happy people are, from 0 to 100. Services raise it; hospital waits, crime, fires and too many tourists lower it.", city => city.Population.Happiness),
                ("employment_rate", "The percentage of adults working this month: those with a job, less those lying in a hospital room.", city => city.Population.EmploymentRate),
                ("needs", "How many of the city's five needs have appeared: health, security, transport, telecom, leisure, in that order.", city => city.Needs.Count),
                ("next_need_at", "Population at which the next need appears. 0 when all five have.", city => city.Needs.NextAt),
                ("off_work", "Workers lying in a hospital room this month. They keep their job but do not count as working.", city => city.Population.OffWork),
                ("children", "Children living in the city, a fifth of the people. They never work and only go to basic school.", city => city.Population.Children),
            ],
            []),
        new CityModule(
            "Economy",
            "The city's money: what comes in, what goes out, and the tax rates you choose.",
            [
                ("budget", "The money the city has available to spend right now.", city => city.Economy.Budget),
                ("income", "The money that came into the city last month, from taxes, utility sold and tourists.", city => city.Economy.Income),
                ("expenses", "The money the city spent last month: building upkeep, services, utility bought by itself and marketing campaigns.", city => city.Economy.Expenses),
                ("profit", "Income minus expenses. Below 0 means the city spends more than it earns.", city => city.Economy.Profit),
                ("housing_tax_rate", "Tax on houses, 0 to 100 percent. Set it with Economy.set_tax_rate(TaxType.HOUSING, rate).", city => city.Economy.HousingTaxRate),
                ("commercial_tax_rate", "Tax on commercial buildings, 0 to 100 percent. Set it with Economy.set_tax_rate(TaxType.COMMERCIAL, rate).", city => city.Economy.CommercialTaxRate),
                ("industry_tax_rate", "Tax on industry, 0 to 100 percent. Set it with Economy.set_tax_rate(TaxType.INDUSTRY, rate).", city => city.Economy.IndustryTaxRate),
                ("office_tax_rate", "Tax on offices, 0 to 100 percent. Set it with Economy.set_tax_rate(TaxType.OFFICE, rate).", city => city.Economy.OfficeTaxRate),
                ("tax_revenue", "The money the city collects from taxes.", city => city.Economy.TaxRevenue),
                ("maintenance_cost", "What the city pays every month to keep its buildings standing.", city => city.Economy.MaintenanceCost),
                ("utility_import_price", "Money paid for each unit of utility bought from outside.", city => city.Economy.UtilityImportPrice),
                ("utility_export_price", "Money received for each unit of utility sold.", city => city.Economy.UtilityExportPrice),
                ("basic_export_price", "Money the city gets for each basic good sold to other cities.", city => city.Economy.BasicExportPrice),
                ("intermediate_export_price", "Money the city gets for each processed good sold to other cities.", city => city.Economy.IntermediateExportPrice),
                ("high_tech_export_price", "Money the city gets for each high-tech product sold to other cities.", city => city.Economy.HighTechExportPrice),
                ("debt_months", "Months in a row the budget has ended below debt_limit. When it reaches 6, the city fails.", city => city.Economy.DebtMonths),
                ("debt_limit", "The deep-debt line. A month that ends with the budget below it adds one to debt_months.", _ => Tuning.DebtLimit),
            ],
            [
                ("set_tax_rate", "Sets a tax rate, 0 to 100, for one TaxType. Example: Economy.set_tax_rate(TaxType.HOUSING, 8)", new CityMethod(["module", "rate"], SetTaxRate, BuiltinEnums.TaxType)),
                ("set_budget", "Puts extra money, 0 or more, into a service. Example: Economy.set_budget(ServiceType.HEALTH, 250)", new CityMethod(["module", "amount"], SetBudget, BuiltinEnums.ServiceType)),
            ]),
        new CityModule(
            "Housing",
            "The houses where the people of the city live.",
            [
                ("demand", "How much the city needs new houses, 0 to 100. High when newcomers find no home; it eases as houses are built.", city => city.Housing.Demand),
                ("capacity", "How full the houses are, as a percentage of the people they can hold.", city => city.Housing.Capacity),
                ("building_count", "How many houses the city has.", city => city.Housing.BuildingCount),
                ("availability", "How many houses stand empty, with nobody living in them.", city => city.Housing.Availability),
                BuildCost("What one more house costs. Housing.expand() needs at least this much in Economy.budget.", Tuning.HouseCost),
            ],
            Buildings(
                city => city.Housing.BuildingCount,
                (city, count) => city.Housing.BuildingCount = count,
                Tuning.HouseCost,
                "Builds one more house for its build_cost. Gives back false when the budget is too small.",
                "Removes one house. Gives back false and changes nothing when there are no houses left.")),
        new CityModule(
            "Commercial",
            "Commercial buildings such as shops, where people work and the city earns money.",
            [
                ("demand", "How much the city wants new shops, 0 to 100. High when shops cannot serve everyone or have no room for goods.", city => city.Commercial.Demand),
                ("capacity", "How hard the shops work, as a percentage. It follows the utility supply and drops in an economic crisis.", city => city.Commercial.Capacity),
                ("building_count", "How many commercial buildings the city has.", city => city.Commercial.BuildingCount),
                ("jobs", "How many people have a job in commercial buildings.", city => city.Commercial.Jobs),
                ("revenue", "The money the shops made last month from what they sold.", city => city.Commercial.Revenue),
                ("stock", "Goods of every kind in the shops.", city => (long)city.Commercial.Stock + city.Commercial.IntermediateStock + city.Commercial.HighTechStock),
                BuildCost("What one more commercial building costs. Commercial.expand() needs at least this much in Economy.budget.", Tuning.CommercialCost),
            ],
            [
                .. Buildings(
                    city => city.Commercial.BuildingCount,
                    (city, count) => city.Commercial.BuildingCount = count,
                    Tuning.CommercialCost,
                    "Builds one more commercial building for its build_cost. Gives back false when the budget is too small.",
                    "Removes one commercial building. Gives back false and changes nothing when there are none left."),
                ("stock_of", "Goods of the given kind in the shops.", TierReading("stock_of", (city, tier) => city.Commercial.StockOf(tier))),
                ("sold", "Goods of the given kind the shops sold last month.", TierReading("sold", (city, tier) => city.Commercial.SoldOf(tier))),
            ]),
        new CityModule(
            "Industry",
            "Industry buildings, which produce goods and give people jobs.",
            [
                ("demand", "Demand for basic workshops, from 0 to 100.", city => city.Industry.Demand),
                ("capacity", "How hard industry works, as a percentage. It follows the utility supply and drops in an economic crisis.", city => city.Industry.Capacity),
                ("building_count", "Workshops of every kind.", city => city.Industry.TotalBuildings()),
                ("production", "Goods of every kind made last month.", city => city.Industry.Production + city.Industry.IntermediateProduction + city.Industry.HighTechProduction),
                ("jobs", "How many people have a job in industry.", city => city.Industry.TotalJobs()),
                ("revenue", "The money industry made last month: its workers' output plus the goods sold to other cities.", city => city.Industry.Revenue),
                BuildCost("What one more industry building costs. Industry.expand() needs at least this much in Economy.budget.", Tuning.IndustryCost),
            ],
            [
                ("expand", "Builds one more workshop of the given kind (basic if you give none). Returns false if the city cannot pay its cost.", BuildWorkshop()),
                ("contract", "Removes one workshop of the given kind (basic if you give none). No money back.", RemoveWorkshop()),
                ("buildings", "Workshops of the given kind.", TierReading("buildings", (city, tier) => city.Industry.BuildingsOf(tier))),
                ("workers", "People working in workshops of the given kind.", TierReading("workers", (city, tier) => city.Industry.JobsOf(tier))),
                ("output", "Goods of the given kind made last month.", TierReading("output", (city, tier) => city.Industry.ProductionOf(tier))),
                ("exported", "Goods of the given kind sold to other cities last month: what the city did not use or store.", TierReading("exported", (city, tier) => city.Industry.ExportedOf(tier))),
                ("tier_demand", "Demand for workshops of the given kind, from 0 to 100.", TierReading("tier_demand", (city, tier) => city.Industry.DemandOf(tier))),
                ("cost", "What one workshop of the given kind costs to build.", TierReading("cost", (_, tier) => WorkshopCost(tier))),
            ]),
        new CityModule(
            "Health",
            "Hospitals and the staff who take care of sick people.",
            [
                ("demand", "The percentage of people who fell ill this month.", city => city.Health.Demand),
                ("capacity", "How hard health care works, as a percentage. It follows the utility supply of essential buildings, served first.", city => city.Health.Capacity),
                ("building_count", "How many hospitals the city has.", city => city.Health.BuildingCount),
                ("staff_count", "How many people work in health care.", city => city.Health.StaffCount),
                ("waiting_time", "How many months, on average, the people in the queue have been waiting.", city => city.Health.WaitingTime),
                ("unattended_patients", "How many sick people are waiting for a free hospital room.", city => city.Health.UnattendedPatients),
                ("budget", "Extra money put into health care. Set it with Economy.set_budget(ServiceType.HEALTH, amount).", city => city.Health.Budget),
                ("budget_bonus", "How much more care hospitals give thanks to the budget: 5 % per 100 a month per hospital, up to 50 %.", city => city.Health.BudgetBonus),
                ("operational_cost", "What health care costs to run: a base cost, plus staff salaries, plus the health budget.", city => city.Health.OperationalCost),
                ("rooms", "How many hospital rooms there are. A sick person needs a free room to be treated.", city => city.Health.Rooms),
                ("treatment_rate", "How much care the health staff give each month. More staff treat people faster.", city => city.Health.TreatmentRate),
                BuildCost("What one more hospital costs. Health.expand() needs at least this much in Economy.budget.", Tuning.HospitalCost),
                ("needed", "True once people can fall ill: from 150 inhabitants. Until then nobody gets sick.", city => city.Needs.Health),
                ("happiness_bonus", "Happiness points health care added this month: up to 5 when nobody is waiting for care. 0 until people can fall ill.", city => city.Health.HappinessBonus),
            ],
            [
                .. PlacedBuildings(
                    BuildingType.Health,
                    city => city.Health.BuildingCount,
                    (city, count) => city.Health.BuildingCount = count,
                    Tuning.HospitalCost,
                    "Builds one hospital, on grid cell (x, z) if given. Returns false if the cell is taken or money is short.",
                    "Removes one hospital. Gives back false and changes nothing when there are none left."),
                ("hire_staff", "Hires one more health care worker. Gives back false when no hospital job is free or nobody is out of work.", new CityMethod([], HireStaff)),
                ("fire_staff", "Lets one health care worker go. Gives back false and changes nothing when there is no staff left.", Shrink(city => city.Health.StaffCount, (city, count) => city.Health.StaffCount = count)),
            ]),
        new CityModule(
            "Administration",
            "The city's administration. For now it divides the city into districts and sets which buildings each one allows.",
            [
                ("district_count", "How many districts the city has.", city => city.Administration.Districts.Count),
            ],
            [
                ("create_district", "Creates a district called name on cells (x1, z1) to (x2, z2) for the zones given. False if the name or area is taken.", new CityMethod(["name", "x1", "z1", "x2", "z2", "...zones"], CreateDistrict)),
                ("set_zones", "Changes the building types the district called name allows. Buildings already there stay. False if no such district.", new CityMethod(["name", "...zones"], SetZones)),
                ("houses_in_range", "How many houses stand within radius cells of the grid cell (x, z), served or not.",
                    CityMethod.Returning(["x", "z", "radius"], HousesInRadius)),
            ]),
        new CityModule(
            "Utilities",
            "The city's energy and water as one resource. Buildings use it and plants make it; short of it, the city works less.",
            [
                ("consumption", "Utility the city's buildings used this month, in units.", city => city.Utilities.Consumption),
                ("production", "Utility the city's plants made this month, in units.", city => city.Utilities.Production),
                ("imported", "Utility bought from outside and used this month, in units, including what was bought by itself before the first plant.", city => city.Utilities.Imported),
                ("exported", "Utility sold this month, in units.", city => city.Utilities.Exported),
                ("wasted", "Utility left over this month that was neither used, sold nor stored, in units.", city => city.Utilities.Wasted),
                ("shortage", "Utility the city needed this month but did not have, in units. 0 when there was enough.", city => city.Utilities.Shortage),
                ("supply", "Percentage of utility need met this month for all but essential buildings, 0 to 100. Shops and industry work at it.", city => city.Utilities.Supply),
                ("essential_supply", "Percentage of utility need met this month for hospitals, fire and police stations, 0 to 100. They are served first.", city => city.Utilities.EssentialSupply),
                ("self_supplied", "False until the first utility plant is built. Until then, missing utility is bought by itself and paid in expenses.", city => city.Utilities.SelfSupplied),
                ("ordered", "Utility already bought for the next month, in units.", city => city.Utilities.Ordered),
                ("plant_count", "Number of utility plants.", city => city.Utilities.PlantCount),
                ("plant_cost", "What one utility plant costs to build.", _ => Tuning.UtilityPlantCost),
                ("surplus_mode", "What happens to utility left over: SurplusMode.WASTE, SurplusMode.SELL or SurplusMode.STORE.", city => SurplusValue(city.Utilities.SurplusMode)),
                ("export_revenue", "Money made this month by selling utility.", city => city.Utilities.ExportRevenue),
                ("storage_count", "Number of utility storage buildings.", city => city.Utilities.StorageCount),
                ("storage_capacity", "How many units of utility the storage buildings can hold together.", city => city.Utilities.StorageCapacity),
                ("stored", "Units of utility held in storage now.", city => city.Utilities.Stored),
                ("drawn", "Units of utility taken from storage this month because the city was short.", city => city.Utilities.Drawn),
                ("storage_cost", "What one storage building costs to build.", _ => Tuning.StorageCost),
            ],
            [
                ("build_plant", "Builds a plant not next to a house, on grid cell (x, z) if given. Returns false if no cell fits or money is short.", new CityMethod(OptionalCell, BuildPlant)),
                ("remove_plant", "Removes one utility plant. Returns false if there is none.", ShrinkPlaced(BuildingType.UtilityPlant, city => city.Utilities.PlantCount, (city, count) => city.Utilities.PlantCount = count)),
                ("buy", "Buys utility at Economy.utility_import_price, paid now, used next month only. Returns false if the budget is too small.", new CityMethod(["amount"], Buy)),
                ("set_surplus", "Chooses what happens to utility left over: SurplusMode.SELL sells it, STORE keeps it in storage, WASTE lets it go.", new CityMethod(["mode"], SetSurplus)),
                ("build_storage", "Builds a utility storage building, on grid cell (x, z) if given. Returns false if the cell is taken or money is short.",
                    Placed(BuildingType.UtilityStorage, city => city.Utilities.StorageCount, (city, count) => city.Utilities.StorageCount = count, Tuning.StorageCost)),
                ("remove_storage", "Removes the most recent storage building. Utility that no longer fits is lost. Returns false if there is none.",
                    new CityMethod([], RemoveStorage)),
            ]),
        new CityModule(
            "Telecom",
            "The city's communications: towers bring signal, like the internet, to nearby houses, making people a little happier.",
            [
                ("tower_count", "Number of telecom towers.", city => city.Telecom.TowerCount),
                ("tower_cost", "What one telecom tower costs to build.", _ => Tuning.TelecomTowerCost),
                ("tower_radius", "How far a tower's signal reaches, in grid cells, in every direction.", _ => Tuning.TelecomRadius),
                ("covered_houses", "Houses within reach of at least one tower.", city => city.Telecom.CoveredHouses),
                ("coverage", "Percentage of the city's houses that have signal, from 0 to 100.", city => city.Telecom.Coverage),
                ("happiness_bonus", "Happiness points signal added this month; below 0 when houses lack it. 0 until people expect signal.", city => city.Telecom.HappinessBonus),
                ("needed", "True once people expect signal: from 800 inhabitants. Then houses with signal raise happiness, the others lower it.", city => city.Needs.Telecom),
            ],
            [
                ("expand", "Builds a tower where it reaches the most houses without signal. Returns false if none is in reach or money is short.", new CityMethod([], ExpandTelecom)),
                ("contract", "Removes the most recently built tower. Returns false if there is none.", new CityMethod([], ContractTelecom)),
                ("build_tower", "Builds a tower on grid cell (x, z), each from -20 to 20. Returns false if the cell is taken or money is short.", new CityMethod(["x", "z"], BuildTower)),
                ("remove_tower", "Removes the tower on the grid cell (x, z). Returns false if there is no tower there.", new CityMethod(["x", "z"], RemoveTower)),
                ("houses_in_range", "How many houses without signal a tower on the grid cell (x, z) would reach. Builds nothing.",
                    CityMethod.Returning(["x", "z"], TelecomHousesInRange)),
            ]),
        new CityModule(
            "Offices",
            "Office buildings: the city's top revenue per worker. Only people who finished university work there, and earn more.",
            [
                ("demand", "Demand for office buildings, from 0 to 100: it grows with people who finished university and have no office job.", city => city.Offices.Demand),
                ("capacity", "How hard the offices work, as a percentage. It follows the utility supply and drops in an economic crisis.", city => city.Offices.Capacity),
                ("building_count", "Number of office buildings.", city => city.Offices.BuildingCount),
                ("jobs", "People who finished university working in offices.", city => city.Offices.Jobs),
                ("revenue", "Money all office buildings made this month.", city => city.Offices.Revenue),
                BuildCost("What one office building costs to build.", Tuning.OfficeCost),
            ],
            Buildings(
                city => city.Offices.BuildingCount,
                (city, count) => city.Offices.BuildingCount = count,
                Tuning.OfficeCost,
                "Builds one office building for its build cost. Returns false if the budget is too small.",
                "Removes one office building. Returns false if there is none.")),
        new CityModule(
            "Security",
            "The city's police: stations with patrol cars, and prisons. Patrols lower crime, and crime makes people less happy.",
            [
                ("crime", "How much crime there is, 0 to 100. Unemployment, unhappiness and city size raise it; police and education lower it.", city => city.Security.Crime),
                ("capacity", "How hard the police works, as a percentage. It follows the utility supply of essential buildings, served first.", city => city.Security.Capacity),
                ("building_count", "Number of police stations.", city => city.Security.BuildingCount),
                ("staff_count", "Police officers employed. They crew the patrol cars.", city => city.Security.StaffCount),
                ("car_count", "Patrol cars of all police stations. Each station comes with its own cars.", city => city.Security.CarCount),
                ("cars_on_duty", "Patrol cars with a full crew of officers. Every one of them patrols each month.", city => city.Security.CarsOnDuty),
                ("prison_count", "Number of prisons.", city => city.Security.PrisonCount),
                ("prison_places", "How many prisoners the prisons can hold.", city => city.Security.PrisonPlaces),
                ("prisoners", "People in prison. They do not work, and are released when their sentence ends.", city => city.Security.Prisoners),
                ("arrests", "People the patrols arrested this month.", city => city.Security.Arrests),
                ("let_go", "People arrested this month who were let go because the prisons were full.", city => city.Security.LetGo),
                ("operational_cost", "What the police costs each month: officers' salaries plus its budget.", city => city.Security.OperationalCost),
                BuildCost("What one police station costs to build.", Tuning.StationCost),
                ("prison_cost", "What one prison costs to build.", _ => Tuning.PrisonCost),
                ("needed", "True once crime can appear: from 300 inhabitants. Until then crime stays 0.", city => city.Needs.Security),
                ("happiness_bonus", "Happiness points safety added this month: up to 5 when crime is below 10. 0 until crime can appear.", city => city.Security.HappinessBonus),
                ("budget", "Extra money put into the police each month. Set it with Economy.set_budget(ServiceType.SECURITY, amount).", city => city.Security.Budget),
                ("budget_bonus", "How many more arrests patrols make thanks to the budget: 5 % per 100 a month per police station, up to 50 %.", city => city.Security.BudgetBonus),
            ],
            [
                .. PlacedBuildings(
                    BuildingType.PoliceStation,
                    city => city.Security.BuildingCount,
                    (city, count) => city.Security.BuildingCount = count,
                    Tuning.StationCost,
                    "Builds a police station, on grid cell (x, z) if given. Returns false if the cell is taken or money is short.",
                    "Removes one police station. Returns false if there is none."),
                ("hire_staff", "Hires one police officer, when a station has a free place and someone is unemployed. Returns false otherwise.", new CityMethod([], HireOfficer)),
                ("fire_staff", "Lets one police officer go. Returns false if there is none.", Shrink(city => city.Security.StaffCount, (city, count) => city.Security.StaffCount = count)),
                ("build_prison", "Builds a prison by a police station, on grid cell (x, z) if given. Returns false if no cell fits or money is short.", new CityMethod(OptionalCell, BuildPrison)),
                ("remove_prison", "Removes one prison. Returns false if there is none. Prisoners who no longer fit are released.", ShrinkPlaced(BuildingType.Prison, city => city.Security.PrisonCount, (city, count) => city.Security.PrisonCount = count)),
            ]),
        new CityModule(
            "Emergency",
            "The city's fire service: fire stations with crewed fire trucks. A fire left to burn grows and destroys its house.",
            [
                ("capacity", "How hard the fire service works, as a percentage. It follows the utility supply of essential buildings, served first.", city => city.Emergency.Capacity),
                ("building_count", "Number of fire stations.", city => city.Emergency.BuildingCount),
                ("staff_count", "Firefighters employed. They crew the fire trucks.", city => city.Emergency.StaffCount),
                ("truck_count", "Fire trucks of all fire stations. Each station comes with its own trucks.", city => city.Emergency.TruckCount),
                ("trucks_on_duty", "Fire trucks with a full crew, ready to go out.", city => city.Emergency.TrucksOnDuty),
                ("trucks_busy", "Fire trucks on their way to an emergency or fighting it right now.", city => city.Emergency.TrucksBusy),
                ("incidents", "Emergencies happening right now, such as fires.", city => city.Emergency.Incidents),
                ("fires", "Fires burning right now.", city => city.Emergency.Fires),
                ("fires_put_out", "Fires put out since the month began.", city => city.Emergency.FiresPutOut),
                ("houses_lost", "Houses burnt down since the month began.", city => city.Emergency.HousesLost),
                ("operational_cost", "What the fire service costs each month: firefighters' salaries plus its budget.", city => city.Emergency.OperationalCost),
                BuildCost("What one fire station costs to build.", Tuning.FireStationCost),
                ("budget", "Extra money put into the fire service each month. Set it with Economy.set_budget(ServiceType.EMERGENCY, amount).", city => city.Emergency.Budget),
                ("budget_bonus", "How much faster fire trucks reach a fire thanks to the budget: 5 % per 100 a month per fire station, up to 50 %.", city => city.Emergency.BudgetBonus),
            ],
            [
                ("expand", "Builds a fire station, on grid cell (x, z) if given. Returns false if the cell is taken or money is short.",
                    Dispatched(Placed(BuildingType.FireStation, city => city.Emergency.BuildingCount, (city, count) => city.Emergency.BuildingCount = count, Tuning.FireStationCost))),
                ("contract", "Removes one fire station. Returns false if there is none.",
                    Dispatched(ShrinkPlaced(BuildingType.FireStation, city => city.Emergency.BuildingCount, (city, count) => city.Emergency.BuildingCount = count))),
                ("hire_staff", "Hires one firefighter, when a station has a free place and someone is unemployed. Returns false otherwise.",
                    Dispatched(new CityMethod([], HireFirefighter))),
                ("fire_staff", "Lets one firefighter go. Returns false if there is none.",
                    Dispatched(Shrink(city => city.Emergency.StaffCount, (city, count) => city.Emergency.StaffCount = count))),
                ("prioritize", "Sends the next free fire truck to this emergency first. Returns false if the emergency is over.",
                    Incident("prioritize", "id", (emergency, id) => emergency.Prioritize(id))),
                ("incident_id", "The id of the emergency at this place in the order fire trucks are sent (0 is the first). Returns 0 if none.",
                    Incident("incident_id", "index", (emergency, index) => (double)(emergency.At(index)?.Id ?? 0))),
                ("incident_stage", "How big a fire is, from 1 to 3. Returns 0 if the emergency is over.",
                    Incident("incident_stage", "id", (emergency, id) => (double)(emergency.Find(id)?.Stage ?? 0))),
                ("incident_has_truck", "Whether a fire truck is on its way to this emergency or fighting it.",
                    Incident("incident_has_truck", "id", (emergency, id) => emergency.Find(id)?.HasTruck ?? false)),
            ]),
        new CityModule(
            "Education",
            "The city's schools: basic at schools, middle at high schools, advanced at universities. Each takes months of study.",
            [
                ("education_level", "The city's education level, from 0 (nobody has studied) to 100 (everyone has finished university).", city => city.Education.EducationLevelIndex),
                ("uneducated", "People with no education.", city => city.Education.Uneducated),
                ("basic_educated", "People whose highest finished level is basic.", city => city.Education.BasicEducated),
                ("middle_educated", "People whose highest finished level is middle.", city => city.Education.MiddleEducated),
                ("advanced_educated", "People who have finished university.", city => city.Education.AdvancedEducated),
                ("capacity", "How hard the schools work, as a percentage. It follows the utility supply.", city => city.Education.Capacity),
                ("building_count", "Number of schools of all levels.", city => city.Education.BuildingCount),
                ("staff_count", "Teachers employed in all schools.", city => city.Education.StaffCount),
                ("graduates", "People who finished a level at the start of this month.", city => city.Education.Graduates),
                ("operational_cost", "What the schools cost each month: teachers' salaries plus their budget.", city => city.Education.OperationalCost),
                ("happiness_bonus", "Happiness points education added this month: a tenth of the education level, up to 10.", city => city.Education.HappinessBonus),
                ("budget", "Extra money put into the schools each month. Set it with Economy.set_budget(ServiceType.EDUCATION, amount).", city => city.Education.Budget),
                ("budget_bonus", "How many more seats schools have thanks to the budget: 5 % per 100 a month per school, up to 50 %.", city => city.Education.BudgetBonus),
                ("research_centres", "Research centres standing. More than one adds nothing.", city => city.Education.ResearchCentres),
                ("research_cost", "What one research centre costs to build.", _ => Tuning.ResearchCentreCost),
                ("research_bonus", "Extra revenue per worker for offices and high-tech workshops, in %: 10 with a research centre and full utility.", city => city.Education.ResearchBonus),
            ],
            [
                ("build_school", "Builds a school of the level, on grid cell (x, z) if given. Returns false if the cell is taken or money is short.",
                    Level("build_school", BuildSchool, ["level", .. OptionalCell])),
                ("remove_school", "Removes one school of the given level. Returns false if there is none. Students who no longer fit lose their place.",
                    Level("remove_school", RemoveSchool)),
                ("hire_staff", "Hires a teacher for the given level when its schools have room and someone is unemployed. Returns false otherwise.",
                    Level("hire_staff", HireTeacher)),
                ("fire_staff", "Lets one teacher of the given level go. Returns false if there is none.",
                    Level("fire_staff", FireTeacher)),
                ("schools", "Number of schools of the given level.",
                    Level("schools", (city, level) => (double)city.Education.SchoolsOf(level))),
                ("seats", "How many students the teachers of the given level can take.",
                    Level("seats", (city, level) =>
                    {
                        city.Grid.Sync(city);
                        return (double)city.Education.Seats(level);
                    })),
                ("students", "People studying for the given level right now.",
                    Level("students", (city, level) => (double)city.Education.StudentsOf(level).Count)),
                ("teachers", "Teachers of the given level.",
                    Level("teachers", (city, level) => (double)city.Education.TeachersOf(level))),
                ("school_cost", "What one school of the given level costs to build.",
                    Level("school_cost", (_, level) => SchoolCost(level))),
                ("build_research_centre", "Builds a research centre, on grid cell (x, z) if given. Returns false if the cell is taken or money is short.",
                    Placed(BuildingType.ResearchCentre, city => city.Education.ResearchCentres, (city, count) => city.Education.ResearchCentres = count, Tuning.ResearchCentreCost)),
                ("remove_research_centre", "Removes the most recently built research centre. Returns false if there is none.",
                    ShrinkPlaced(BuildingType.ResearchCentre, city => city.Education.ResearchCentres, (city, count) => city.Education.ResearchCentres = count)),
            ]),
        new CityModule(
            "Transport",
            "Bus and metro lines. Houses near a stop of a line with two or more stops are served, making people a little happier.",
            [
                ("line_count", "Number of transport lines.", city => city.Transport.LineCount),
                ("stop_count", "Number of stops of every line, bus stops and metro stations together.", city => city.Transport.StopCount),
                ("bus_stop_cost", "What one bus stop costs to build.", _ => Tuning.BusStopCost),
                ("metro_station_cost", "What one metro station costs to build.", _ => Tuning.MetroStationCost),
                ("bus_stop_radius", "How far a bus stop reaches, in grid cells, in every direction.", _ => Tuning.BusStopRadius),
                ("metro_station_radius", "How far a metro station reaches, in grid cells, in every direction.", _ => Tuning.MetroStationRadius),
                ("covered_houses", "Houses near a stop of a line with at least two stops.", city => city.Transport.CoveredHouses),
                ("coverage", "Percentage of the city's houses served by transport, from 0 to 100.", city => city.Transport.Coverage),
                ("happiness_bonus", "Happiness points transit added this month; below 0 when houses lack it. 0 until people expect transit.", city => city.Transport.HappinessBonus),
                ("needed", "True once people expect transit: from 500 inhabitants. Then houses near a stop raise happiness, the others lower it.", city => city.Needs.Transport),
            ],
            [
                ("create_line", "Creates an empty line called name, for TransportMode.BUS or TransportMode.METRO. Returns false if the name is taken.",
                    new CityMethod(["name", "mode"], CreateLine)),
                ("remove_line", "Removes the line called name and all its stops. Returns false if there is no such line.",
                    new CityMethod(["name"], RemoveLine)),
                ("add_stop", "Adds a stop on grid corner (x, z), from -20 to 21, at the line's end. Returns false if already there or money is short.",
                    new CityMethod(["name", "x", "z"], AddStop)),
                ("remove_stop", "Removes the line's stop on the grid corner (x, z). Returns false if there is none.",
                    new CityMethod(["name", "x", "z"], RemoveStop)),
                ("line_name", "The name of a line, by its place in creation order, starting at 0. Null if there is none.",
                    CityMethod.Returning(["index"], LineNameAt)),
                ("line_mode", "Whether the line is a bus or a metro line. Null if there is no such line.",
                    CityMethod.Returning(["name"], LineMode)),
                ("line_stop_count", "How many stops the line has.",
                    CityMethod.Returning(["name"], LineStopCount)),
                ("stop_x", "The x of a line's stop, by its place in the route, starting at 0. Null if there is none.",
                    CityMethod.Returning(["name", "index"], (city, arguments) => StopCoordinate(city, arguments, corner => corner.X))),
                ("stop_z", "The z of a line's stop, by its place in the route, starting at 0. Null if there is none.",
                    CityMethod.Returning(["name", "index"], (city, arguments) => StopCoordinate(city, arguments, corner => corner.Z))),
                ("houses_in_range", "How many houses without transit a stop of the given mode on the grid corner (x, z) would reach. Builds nothing.",
                    CityMethod.Returning(["mode", "x", "z"], TransportHousesInRange)),
            ]),
        new CityModule(
            "Leisure",
            "The city's leisure: parks, sports courts and plazas. People in houses near one are happier.",
            [
                ("building_count", "Number of parks, sports courts and plazas together.", city => city.Leisure.BuildingCount),
                ("covered_houses", "Houses within reach of at least one park, sports court or plaza.", city => city.Leisure.CoveredHouses),
                ("coverage", "Percentage of the city's houses near a leisure place, from 0 to 100.", city => city.Leisure.Coverage),
                ("happiness_bonus", "Happiness points leisure added this month; below 0 when houses lack it. 0 until people expect leisure.", city => city.Leisure.HappinessBonus),
                ("needed", "True once people expect leisure: from 1200 inhabitants. Then houses near a park, sports court or plaza raise happiness.", city => city.Needs.Leisure),
            ],
            [
                ("build", "Builds a place of the type on grid cell (x, z), from -20 to 20. Returns false if the cell is taken or money is short.",
                    new CityMethod(["type", "x", "z"], BuildLeisure)),
                ("remove", "Removes the park, sports court or plaza on the grid cell (x, z). Returns false if there is none there.",
                    new CityMethod(["x", "z"], RemoveLeisure)),
                ("expand", "Builds a place of the type where it reaches the most houses with no leisure. Returns false if none or money is short.",
                    new CityMethod(["type"], ExpandLeisure)),
                ("contract", "Removes the most recently built place of the given type. Returns false if there is none.",
                    new CityMethod(["type"], ContractLeisure)),
                ("count", "How many places of the given type the city has.",
                    LeisureQuery((city, type) => (double)city.Leisure.Count(type))),
                ("cost", "What one place of the given type costs to build.",
                    LeisureQuery((_, type) => LeisureState.Cost(type))),
                ("radius", "How far a place of the given type reaches, in grid cells, in every direction.",
                    LeisureQuery((_, type) => (double)LeisureState.Radius(type))),
                ("houses_in_range", "How many houses without leisure a place of the given type on the grid cell (x, z) would reach. Builds nothing.",
                    CityMethod.Returning(["type", "x", "z"], LeisureHousesInRange)),
            ]),
        new CityModule(
            "Environment",
            "The quality of the city's air and ground water. Pollution makes more people ill; cleaning stations clean it.",
            [
                ("air_quality", "How clean the air is, from 0 (very polluted) to 100 (clean).", city => city.Environment.AirQuality),
                ("water_quality", "How clean the ground water is, from 0 (very polluted) to 100 (clean).", city => city.Environment.WaterQuality),
                ("air_emissions", "Air pollution made this month by workshops. It falls when they work less.", city => city.Environment.AirEmissions),
                ("water_emissions", "Water pollution made this month by workshops and the people's sewage.", city => city.Environment.WaterEmissions),
                ("cleaning", "Pollution points the cleaning stations removed this month, from the air and from the water.", city => city.Environment.Cleaning),
                ("leisure_cleaning", "Pollution points parks, sports courts and plazas removed from the air this month.", city => city.Environment.LeisureCleaning),
                ("capacity", "How hard the cleaning stations work, in percent. It drops when the city is short of utility.", city => city.Environment.Capacity),
                ("sickness_bonus", "Extra percentage of people falling ill this month because of polluted air and water.", city => city.Environment.SicknessBonus),
                ("building_count", "Number of cleaning stations.", city => city.Environment.BuildingCount),
                BuildCost("What one cleaning station costs to build.", Tuning.CleaningStationCost),
            ],
            PlacedBuildings(
                BuildingType.CleaningStation,
                city => city.Environment.BuildingCount,
                (city, count) => city.Environment.BuildingCount = count,
                Tuning.CleaningStationCost,
                "Builds a cleaning station, on grid cell (x, z) if given. Returns false if the cell is taken or money is short.",
                "Removes one cleaning station. Returns false if there is none.")),
        new CityModule(
            "Tourism",
            "The visitors the city receives. Tourists spend money in the city, but too many of them make people less happy.",
            [
                ("tourists", "Tourists who came this month: day visitors drawn by the city, plus overnight tourists as far as the hotel beds allow.", city => city.Tourism.Tourists),
                ("potential_tourists", "Tourists who wanted to come this month, before counting the hotel beds.", city => city.Tourism.PotentialTourists),
                ("organic_tourists", "Tourists drawn by the city itself this month. A bigger city draws more. They come for the day and need no hotel bed.", city => city.Tourism.OrganicTourists),
                ("paid_tourists", "Tourists brought this month by the marketing campaigns.", city => city.Tourism.PaidTourists),
                ("attraction_tourists", "Tourists drawn by the attractions this month.", city => city.Tourism.AttractionTourists),
                ("beds", "Hotel beds this month. Tourists from campaigns and attractions need one and do not come without it.", city => city.Tourism.Beds),
                ("revenue", "Money the tourists spent in the city this month. It goes into the city's income.", city => city.Tourism.Revenue),
                ("crowding", "Tourists as a percentage of the population.", city => city.Tourism.Crowding),
                ("happiness_penalty", "Happiness points lost this month because there are too many tourists for the population.", city => city.Tourism.HappinessPenalty),
                ("campaign_count", "Marketing campaigns still running.", city => city.Tourism.CampaignCount),
                ("campaign_spending", "Money spent this month on marketing campaigns started last month. It is part of the city's expenses.", city => city.Tourism.CampaignSpending),
                ("capacity", "How hard attractions and hotels work, in percent. It drops when the city is short of utility.", city => city.Tourism.Capacity),
                ("building_count", "Number of attractions.", city => city.Tourism.BuildingCount),
                ("hotel_count", "Number of hotels.", city => city.Tourism.HotelCount),
                BuildCost("What one attraction costs to build.", Tuning.AttractionCost),
                ("hotel_cost", "What one hotel costs to build.", _ => Tuning.HotelCost),
            ],
            [
                .. PlacedBuildings(
                    BuildingType.Attraction,
                    city => city.Tourism.BuildingCount,
                    (city, count) => city.Tourism.BuildingCount = count,
                    Tuning.AttractionCost,
                    "Builds an attraction, on grid cell (x, z) if given. Returns false if the cell is taken or money is short.",
                    "Removes one attraction. Returns false if there is none."),
                ("build_hotel", "Builds a hotel for tourists, on grid cell (x, z) if given. Returns false if the cell is taken or money is short.",
                    Placed(BuildingType.Hotel, city => city.Tourism.HotelCount, (city, count) => city.Tourism.HotelCount = count, Tuning.HotelCost)),
                ("remove_hotel", "Removes one hotel. Returns false if there is none.",
                    ShrinkPlaced(BuildingType.Hotel, city => city.Tourism.HotelCount, (city, count) => city.Tourism.HotelCount = count)),
                ("start_campaign", "Starts a campaign paid next month: tourists for 6 months, fewer each month. Returns false if the budget is too small.",
                    new CityMethod(["value"], StartCampaign)),
            ]),
        // Spec 049 A1, A2: a module of the type Events, only read-only values set by the month step.
        new CityModule(
            "NaturalEvents",
            "Natural events that strike the city. For now only earthquakes: rare, announced a month ahead, and destructive.",
            [
                ("earthquake", "True if an earthquake struck the city at the start of this month.", city => city.NaturalEvents.Earthquake),
                ("earthquake_strength", "Strength of this month's earthquake, from 1 to 3. 0 if there was none.", city => city.NaturalEvents.EarthquakeStrength),
                ("earthquake_count", "Earthquakes the city has had since the game started.", city => city.NaturalEvents.EarthquakeCount),
                ("buildings_lost", "Buildings that collapsed in the last earthquake.", city => city.NaturalEvents.BuildingsLost),
                ("earthquake_forecast", "True if an earthquake will strike at the start of next month. The forecast is never wrong.", city => city.NaturalEvents.EarthquakeForecast),
                ("forecast_strength", "Strength of the earthquake coming next month, from 1 to 3. 0 if none is coming.", city => city.NaturalEvents.ForecastStrength),
            ],
            []),
        // Spec 051 A1, A3: a module of the type Events, only read-only values set by the month step (W1, W2).
        new CityModule(
            "ForeignEvents",
            "The economy of the countries around the city. Once a year it may change, moving trade prices, newcomers and tourists.",
            [
                ("world_economy", "The world economy this month: WorldEconomy.BOOM, NORMAL or RECESSION.", city => WorldEconomyValue(city.ForeignEvents.Phase)),
                ("forecast", "The world economy next month. It differs from world_economy only in the month before a change, and it is never wrong.",
                    city => WorldEconomyValue(city.ForeignEvents.Forecast)),
                ("price_factor", "Percentage applied this month to every price of trade abroad: 130 in a boom, 100 when normal, 70 in a recession.",
                    city => city.ForeignEvents.PriceFactor),
                ("immigrants", "Newcomers from abroad each month: 4 in a boom, 5 when normal, 7 in a recession. They still need free houses.",
                    city => city.ForeignEvents.Immigrants),
                ("tourism_factor", "Percentage of the tourists who want to come this month: 130 in a boom, 100 when normal, 70 in a recession.",
                    city => city.ForeignEvents.TourismFactor),
                // Spec 058 A1, A5: the energy crisis abroad.
                ("energy_crisis", "True while an energy crisis abroad doubles the price of buying utility from outside.",
                    city => city.ForeignEvents.EnergyCrisis),
                ("energy_crisis_forecast", "True when an energy crisis abroad starts next month. It lasts 6 months and doubles the price of buying utility.",
                    city => city.ForeignEvents.EnergyCrisisForecast),
            ],
            []),
        // Spec 052 A1, A2 and the D-123 amendment: a module of the type Events, only read-only values set by the month step (I1, I2).
        new CityModule(
            "InternalEvents",
            "Rare events inside the city: an economic crisis, a disease outbreak or a festival, each announced one month ahead.",
            [
                ("economic_crisis", "True while the city is going through an economic crisis.", city => city.InternalEvents.EconomicCrisis),
                ("crisis_forecast", "True if an economic crisis will start at the start of next month. The forecast is never wrong.",
                    city => city.InternalEvents.CrisisForecast),
                ("production_cut", "Percent less work for shops, workshops and offices this month: 30 in a crisis's first month, 5 less each month after.",
                    city => city.InternalEvents.ProductionCut),
                ("outbreak", "True while a disease outbreak is going on.", city => city.InternalEvents.Outbreak),
                ("outbreak_forecast", "True if a disease outbreak will start at the start of next month. The forecast is never wrong.",
                    city => city.InternalEvents.OutbreakForecast),
                ("extra_sickness", "Extra percent of people falling ill this month due to an outbreak: 5 in its first month, then less. 0 without one.",
                    city => city.InternalEvents.ExtraSickness),
                ("festival", "True while a festival in the city draws more tourists this month.", city => city.InternalEvents.Festival),
                ("festival_forecast", "True if a festival takes place next month, bringing 50 % more tourists for that month. The forecast is never wrong.",
                    city => city.InternalEvents.FestivalForecast),
            ],
            []),
    ];

    /// <summary>
    /// Tourism.start_campaign(value) (spec 048 A5): value a finite number above 0. No money is taken now: false when the
    /// budget is below the value plus the campaigns started since the last month step; otherwise the campaign runs from
    /// the next month step, which charges its whole value.
    /// </summary>
    private static bool StartCampaign(CityState city, IReadOnlyList<object?> arguments)
    {
        if (arguments[0] is not double value || !double.IsFinite(value) || value <= 0)
        {
            throw new BuiltinException($"'start_campaign' needs an amount of money greater than 0, but it was given {Given(arguments[0])}.");
        }

        var tourism = city.Tourism;
        if (!(city.Economy.Budget >= value + tourism.PendingCampaignCost))
        {
            return false;
        }

        tourism.PendingCampaignCost += value;
        tourism.Campaigns.Add(new TourismCampaign
        {
            TouristsPerMonth = (int)Math.Min(int.MaxValue, Math.Floor(Math.Round(value / Tuning.CampaignCostPerTourist, 9))),
            MonthsLeft = Tuning.CampaignMonths,
        });
        return true;
    }

    /// <summary>
    /// Spec 046 B5: the LeisureType a Leisure method was given; anything else is an error listing the three members. Not a
    /// FirstArgumentEnum, so the editor's list does not open by itself at the argument (E3).
    /// </summary>
    private static LeisureType LeisureTypeOf(object? argument) => argument switch
    {
        EnumValue { Enum: BuiltinEnums.LeisureType, Member: "PARK" } => LeisureType.Park,
        EnumValue { Enum: BuiltinEnums.LeisureType, Member: "SPORTS_COURT" } => LeisureType.SportsCourt,
        EnumValue { Enum: BuiltinEnums.LeisureType, Member: "PLAZA" } => LeisureType.Plaza,
        _ => throw new BuiltinException(
            $"A leisure place's type is {BuiltinEnums.Options(BuiltinEnums.LeisureType)}, but it was given {Given(argument)}."),
    };

    /// <summary>Leisure.count, cost and radius (spec 046 B5, B7): the type is checked, the grid synced, nothing else changes.</summary>
    private static CityMethod LeisureQuery(Func<CityState, LeisureType, object?> read) => CityMethod.Returning(["type"], (city, arguments) =>
    {
        var type = LeisureTypeOf(arguments[0]);
        city.Grid.Sync(city);
        return read(city, type);
    });

    /// <summary>
    /// Leisure.build(type, x, z) (spec 046 B5): arguments left to right, then the grid is synced (A4); a cell holding a
    /// building, a tower or a place, or a budget below the type's cost, gives false and changes nothing.
    /// </summary>
    private static bool BuildLeisure(CityState city, IReadOnlyList<object?> arguments)
    {
        var type = LeisureTypeOf(arguments[0]);
        var cell = new GridCell(GridCoordinate(arguments[1]), GridCoordinate(arguments[2]));
        city.Grid.Sync(city);
        return city.Grid.IsFree(city.Grid.IndexOf(cell)) && PutLeisure(city, type, cell);
    }

    /// <summary>Leisure.remove(x, z) (spec 046 B5): the place on that cell, of any type, goes; no money back; false when there is none.</summary>
    private static bool RemoveLeisure(CityState city, IReadOnlyList<object?> arguments)
    {
        var cell = new GridCell(GridCoordinate(arguments[0]), GridCoordinate(arguments[1]));
        city.Grid.Sync(city);
        if (!city.Leisure.HasPlaceOn(cell))
        {
            return false;
        }

        city.Leisure.Remove(cell);
        LeisureChanged(city);
        return true;
    }

    /// <summary>Leisure.contract(type) (spec 046 B5): removes the most recently built place of that type; false when there is none.</summary>
    private static bool ContractLeisure(CityState city, IReadOnlyList<object?> arguments)
    {
        var type = LeisureTypeOf(arguments[0]);
        city.Grid.Sync(city);
        if (!city.Leisure.RemoveLast(type))
        {
            return false;
        }

        LeisureChanged(city);
        return true;
    }

    /// <summary>
    /// Leisure.expand(type) (spec 046 B5): a place on the free cell that reaches the most houses still without leisure, the
    /// first in fill order between equals. False and nothing changes without the money, without a free cell or when no
    /// such cell reaches any house without leisure.
    /// </summary>
    private static bool ExpandLeisure(CityState city, IReadOnlyList<object?> arguments)
    {
        var type = LeisureTypeOf(arguments[0]);
        var grid = city.Grid;
        grid.Sync(city);
        if (!(city.Economy.Budget >= LeisureState.Cost(type)))
        {
            return false;
        }

        // Each house without leisure adds 1 to the gain of every cell a place of this type would reach it from.
        var gain = new int[grid.CellCount];
        var radius = LeisureState.Radius(type);
        foreach (var building in grid.Buildings)
        {
            var house = building.Cell;
            if (building.Type != BuildingType.Housing || city.Leisure.Covers(house.X, house.Z)) continue;
            for (var dz = -radius; dz <= radius; dz++)
            {
                for (var dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dz * dz > radius * radius) continue;
                    var index = grid.IndexOf(new GridCell(house.X + dx, house.Z + dz));
                    if (index >= 0) gain[index]++;
                }
            }
        }

        var best = -1;
        for (var index = 0; index < gain.Length; index++)
        {
            if (gain[index] > 0 && grid.IsFree(index) && (best < 0 || gain[index] > gain[best]))
            {
                best = index;
            }
        }

        return best >= 0 && PutLeisure(city, type, grid.CellAt(best));
    }

    /// <summary>A place on a free cell, paid from the budget; false and nothing changes when the budget is below the cost.</summary>
    private static bool PutLeisure(CityState city, LeisureType type, GridCell cell)
    {
        var cost = LeisureState.Cost(type);
        if (!(city.Economy.Budget >= cost))
        {
            return false;
        }

        city.Economy.Budget -= cost;
        city.Leisure.Add(type, cell);
        LeisureChanged(city);
        return true;
    }

    /// <summary>
    /// After a place is built or removed (B7): the grid follows (a freed cell may go to a waiting building) and
    /// covered_houses and coverage are worked out again from the grid as it now stands.
    /// </summary>
    private static void LeisureChanged(CityState city)
    {
        city.Grid.Sync(city);
        city.Leisure.Recount(city.Grid, city.Housing.BuildingCount);
    }

    /// <summary>
    /// Spec 050 A2, A3: the IndustryTier a method was given; anything else is an error naming the method and listing the
    /// three tiers, before anything changes.
    /// </summary>
    private static IndustryTier TierOf(string name, object? argument)
    {
        var index = argument is EnumValue { Enum: BuiltinEnums.IndustryTier } value ? Array.IndexOf(TierMembers, value.Member) : -1;
        if (index < 0)
        {
            throw new BuiltinException(
                $"'{name}' needs a kind of industry: {BuiltinEnums.Options(BuiltinEnums.IndustryTier)}, but it was given {Given(argument)}.");
        }

        return (IndustryTier)index;
    }

    /// <summary>Spec 050 A3: a reading taking one IndustryTier; the editor offers the three at its argument (G3).</summary>
    private static CityMethod TierReading(string name, Func<CityState, IndustryTier, object?> read)
        => CityMethod.Taking(["tier"], BuiltinEnums.IndustryTier, TierMembers, (city, arguments) => read(city, TierOf(name, arguments[0])));

    /// <summary>Spec 050 A2 (D-127): what one workshop of that tier costs to build.</summary>
    internal static double WorkshopCost(IndustryTier tier) => tier switch
    {
        IndustryTier.Basic => Tuning.IndustryCost,
        IndustryTier.Intermediate => Tuning.IntermediateIndustryCost,
        _ => Tuning.HighTechIndustryCost,
    };

    /// <summary>
    /// Industry.expand(tier?) (spec 050 A2): one workshop of that tier, basic without an argument, for its tier's cost (spec
    /// 017 B1: at int.MaxValue or with less than the cost in the budget, false and nothing changes).
    /// </summary>
    private static CityMethod BuildWorkshop() => CityMethod.Taking(["tier?"], BuiltinEnums.IndustryTier, TierMembers, (city, arguments) =>
    {
        var tier = arguments.Count == 0 ? IndustryTier.Basic : TierOf("expand", arguments[0]);
        var count = city.Industry.BuildingsOf(tier);
        var cost = WorkshopCost(tier);
        if (count >= int.MaxValue || !(city.Economy.Budget >= cost))
        {
            return false;
        }

        city.Economy.Budget -= cost;
        city.Industry.SetBuildings(tier, count + 1);
        return true;
    });

    /// <summary>Industry.contract(tier?) (spec 050 A2): one workshop of that tier fewer, basic without an argument, no money back; false at 0.</summary>
    private static CityMethod RemoveWorkshop() => CityMethod.Taking(["tier?"], BuiltinEnums.IndustryTier, TierMembers, (city, arguments) =>
    {
        var tier = arguments.Count == 0 ? IndustryTier.Basic : TierOf("contract", arguments[0]);
        var count = city.Industry.BuildingsOf(tier);
        if (count <= 0)
        {
            return false;
        }

        city.Industry.SetBuildings(tier, count - 1);
        return true;
    });

    /// <summary>
    /// Spec 043 B5: an Education method taking one taught level (EducationLevel.BASIC, MIDDLE or ADVANCED); anything else is
    /// an error naming the method and the three levels, before anything changes.
    /// </summary>
    private static CityMethod Level(string name, Func<CityState, EducationLevel, object?> work, string[]? parameters = null)
        => Level(name, (city, level, _) => work(city, level), parameters);

    /// <summary>As above, for a method that also reads the arguments after the level (spec 056: build_school's cell).</summary>
    private static CityMethod Level(string name, Func<CityState, EducationLevel, IReadOnlyList<object?>, object?> work, string[]? parameters = null)
        => CityMethod.Taking(parameters ?? ["level"], BuiltinEnums.EducationLevel, TaughtLevels, (city, arguments) =>
        {
            var level = arguments[0] is EnumValue { Enum: BuiltinEnums.EducationLevel } value
                ? Array.IndexOf(TaughtLevels, value.Member)
                : -1;
            if (level < 0)
            {
                var options = string.Join(", ", TaughtLevels[..^1].Select(member => $"{BuiltinEnums.EducationLevel}.{member}"))
                    + $" or {BuiltinEnums.EducationLevel}.{TaughtLevels[^1]}";
                throw new BuiltinException($"'{name}' needs a level that schools teach: {options}, but it was given {Given(arguments[0])}.");
            }

            return work(city, (EducationLevel)(level + 1), arguments);
        });

    /// <summary>Spec 043 B5: what one school of that level costs.</summary>
    private static double SchoolCost(EducationLevel level) => level switch
    {
        EducationLevel.Basic => Tuning.BasicSchoolCost,
        EducationLevel.Middle => Tuning.HighSchoolCost,
        _ => Tuning.UniversityCost,
    };

    /// <summary>
    /// Education.build_school(level, x?, z?) (spec 043 B5, spec 056 A1): one school of that level for its cost, when the
    /// budget holds it, on the cell given if it is free.
    /// </summary>
    private static object? BuildSchool(CityState city, EducationLevel level, IReadOnlyList<object?> arguments)
    {
        var cell = ChosenCell(arguments, 1);
        return Place(
            city, SchoolType(level), cell, SchoolCost(level),
            c => Math.Max(0, c.Education.SchoolsOf(level)),
            (c, count) => c.Education.SetSchools(level, count),
            static (grid, chosen) => grid.IsFreeCell(chosen));
    }

    /// <summary>Spec 043 E1: the building a school of that level stands as.</summary>
    private static BuildingType SchoolType(EducationLevel level) => level switch
    {
        EducationLevel.Basic => BuildingType.School,
        EducationLevel.Middle => BuildingType.HighSchool,
        _ => BuildingType.University,
    };

    /// <summary>Education.remove_school(level) (spec 043 B5): one school of that level fewer, no money back; false at 0.</summary>
    private static object? RemoveSchool(CityState city, EducationLevel level)
    {
        var schools = city.Education.SchoolsOf(level);
        if (schools <= 0)
        {
            return false;
        }

        RemoveLastPlacement(city, SchoolType(level));
        city.Education.SetSchools(level, schools - 1);
        return true;
    }

    /// <summary>
    /// Education.hire_staff(level) (spec 043 B5): one more teacher of that level only when a teacher job of that level is free
    /// (teachers &lt; schools x TeachersPerSchool) and someone is unemployed.
    /// </summary>
    private static object? HireTeacher(CityState city, EducationLevel level)
    {
        long teachers = city.Education.TeachersOf(level);
        var jobs = (long)city.Education.SchoolsOf(level) * Tuning.TeachersPerSchool;
        if (teachers >= jobs || CitySimulation.Unemployed(city) <= 0 || teachers >= int.MaxValue)
        {
            return false;
        }

        city.Education.SetTeachers(level, (int)Math.Max(0, teachers + 1));
        return true;
    }

    /// <summary>Education.fire_staff(level) (spec 043 B5): one teacher of that level fewer; false at 0.</summary>
    private static object? FireTeacher(CityState city, EducationLevel level)
    {
        var teachers = city.Education.TeachersOf(level);
        if (teachers <= 0)
        {
            return false;
        }

        city.Education.SetTeachers(level, teachers - 1);
        return true;
    }

    /// <summary>
    /// Spec 041 C1: an Emergency method with the dispatch check right before it (so it answers for the grid as last synced)
    /// and right after it (so what it changed takes effect at once). Its result comes from its own work, between the two.
    /// </summary>
    private static CityMethod Dispatched(CityMethod method) => CityMethod.Returning(
        method.Parameters.ToArray(),
        (city, arguments) =>
        {
            CitySimulation.Dispatch(city);
            var result = method.Run(city, arguments);
            CitySimulation.Dispatch(city);
            return result;
        });

    /// <summary>
    /// Spec 041 A3, D: an Emergency method taking one whole number (written with a point or not, of any size); anything else
    /// is an error naming the method, before anything changes. The dispatch check runs around its work (C1).
    /// </summary>
    private static CityMethod Incident(string name, string parameter, Func<EmergencyState, double, object?> work)
        => CityMethod.Returning([parameter], (city, arguments) =>
        {
            if (arguments[0] is not double number || !double.IsFinite(number) || number != Math.Floor(number))
            {
                throw new BuiltinException($"'{name}' takes a whole number, but it was given {Given(arguments[0])}.");
            }

            CitySimulation.Dispatch(city);
            var result = work(city.Emergency, number);
            CitySimulation.Dispatch(city);
            return result;
        });

    /// <summary>
    /// Emergency.hire_staff() (spec 041 A3): one more firefighter only when a station job is free
    /// (building_count x TrucksPerStation x FirefightersPerTruck) and someone is unemployed.
    /// </summary>
    private static bool HireFirefighter(CityState city, IReadOnlyList<object?> _)
    {
        long staff = city.Emergency.StaffCount;
        var jobs = (long)city.Emergency.BuildingCount * Tuning.TrucksPerStation * Tuning.FirefightersPerTruck;
        if (staff >= jobs || CitySimulation.Unemployed(city) <= 0 || staff >= int.MaxValue)
        {
            return false;
        }

        city.Emergency.StaffCount = (int)(staff + 1);
        return true;
    }

    /// <summary>The read-only build_cost of a module with buildings (spec 017 B5): always the Tuning cost, never a value of the city.</summary>
    private static (string Name, string Description, Func<CityState, object?> Read) BuildCost(string description, double cost)
        => ("build_cost", description, _ => cost);

    /// <summary>expand() and contract() of a module with buildings, with what each means for that module.</summary>
    private static (string Name, string Description, CityMethod Method)[] Buildings(
        Func<CityState, int> get, Action<CityState, int> set, double buildCost, string expandDescription, string contractDescription) =>
    [
        ("expand", expandDescription, Build(get, set, buildCost)),
        ("contract", contractDescription, Shrink(get, set)),
    ];

    /// <summary>
    /// One more building, paid from the budget (spec 017 B1). At int.MaxValue (checked first, spec 017 B3 and spec 007 H1)
    /// or with less than the cost in the budget, nothing changes and the method returns false.
    /// </summary>
    private static CityMethod Build(Func<CityState, int> get, Action<CityState, int> set, double cost) => new([], (city, _) =>
    {
        var count = get(city);
        if (count >= int.MaxValue || !(city.Economy.Budget >= cost))
        {
            return false;
        }

        city.Economy.Budget -= cost;
        set(city, count + 1);
        return true;
    });

    /// <summary>expand(x?, z?) and contract() of a module whose buildings the code may put on a chosen cell (spec 056 A1, A5).</summary>
    private static (string Name, string Description, CityMethod Method)[] PlacedBuildings(
        BuildingType type, Func<CityState, int> get, Action<CityState, int> set, double buildCost, string expandDescription, string contractDescription) =>
    [
        ("expand", expandDescription, Placed(type, get, set, buildCost)),
        ("contract", contractDescription, ShrinkPlaced(type, get, set)),
    ];

    /// <summary>Spec 056 A1 to A3: one more building, on the first free cell in fill order or on the cell given.</summary>
    private static CityMethod Placed(BuildingType type, Func<CityState, int> get, Action<CityState, int> set, double cost)
        => new(OptionalCell, (city, arguments) =>
            Place(city, type, ChosenCell(arguments, 0), cost, get, set, static (grid, chosen) => grid.IsFreeCell(chosen)));

    /// <summary>Spec 056 A3: the cell given from <paramref name="first"/> on, checked before anything else; null when none was given.</summary>
    private static GridCell? ChosenCell(IReadOnlyList<object?> arguments, int first)
        => arguments.Count > first ? new GridCell(GridCoordinate(arguments[first]), GridCoordinate(arguments[first + 1])) : null;

    /// <summary>
    /// Spec 017 B1, spec 056 A3: at int.MaxValue or with less than the cost in the budget, false. With a cell, the grid is
    /// synced first and the cell must fit (<paramref name="fits"/>), or false. Otherwise the budget pays, the count rises
    /// and the build is added to CityState.Placements with its cell (A5).
    /// </summary>
    private static bool Place(
        CityState city, BuildingType type, GridCell? cell, double cost, Func<CityState, int> get, Action<CityState, int> set,
        Func<CityGrid, GridCell, bool> fits)
    {
        var count = get(city);
        if (count >= int.MaxValue || !(city.Economy.Budget >= cost))
        {
            return false;
        }

        if (cell is { } chosen)
        {
            city.Grid.Sync(city);
            if (!fits(city.Grid, chosen))
            {
                return false;
            }
        }

        city.Economy.Budget -= cost;
        set(city, count + 1);
        city.Placements.Add(new ServicePlacement(type, cell));
        return true;
    }

    /// <summary>Spec 056 A5: one fewer, the most recently built; at 0 nothing changes and the method returns false.</summary>
    private static CityMethod ShrinkPlaced(BuildingType type, Func<CityState, int> get, Action<CityState, int> set) => new([], (city, _) =>
    {
        var count = get(city);
        if (count <= 0)
        {
            return false;
        }

        RemoveLastPlacement(city, type);
        set(city, count - 1);
        return true;
    });

    /// <summary>
    /// Spec 056 A5: the last entry of that type leaves CityState.Placements; with none, a fill-order building goes. Called
    /// before the count drops, so the entries still fit it and none is trimmed on the read.
    /// </summary>
    private static void RemoveLastPlacement(CityState city, BuildingType type)
    {
        var placements = city.Placements;
        for (var i = placements.Count - 1; i >= 0; i--)
        {
            if (placements[i].Type != type) continue;
            placements.RemoveAt(i);
            return;
        }
    }

    /// <summary>
    /// Health.hire_staff() (spec 018): one more worker only when a hospital job is free and someone is out of work;
    /// otherwise false and nothing changes. Worked out in long, so the count never wraps round (spec 007 H1).
    /// </summary>
    private static bool HireStaff(CityState city, IReadOnlyList<object?> _)
    {
        long staff = city.Health.StaffCount;
        var jobs = (long)city.Health.BuildingCount * Tuning.StaffPerHospital;
        if (staff >= jobs || CitySimulation.Unemployed(city) <= 0 || staff >= int.MaxValue)
        {
            return false;
        }

        city.Health.StaffCount = (int)(staff + 1);
        return true;
    }

    /// <summary>
    /// Security.hire_staff() (spec 040 A3): one more officer only when a station job is free
    /// (building_count x CarsPerStation x OfficersPerCar) and someone is unemployed (prisoners are not, C1).
    /// </summary>
    private static bool HireOfficer(CityState city, IReadOnlyList<object?> _)
    {
        long staff = city.Security.StaffCount;
        var jobs = (long)city.Security.BuildingCount * Tuning.CarsPerStation * Tuning.OfficersPerCar;
        if (staff >= jobs || CitySimulation.Unemployed(city) <= 0 || staff >= int.MaxValue)
        {
            return false;
        }

        city.Security.StaffCount = (int)(staff + 1);
        return true;
    }

    /// <summary>
    /// Security.build_prison() (spec 040 A3, G1, D-116): the grid is synced first, so stations built earlier in the run
    /// stand on their cells; with less than the cost in the budget, or no free cell around any police station, false and
    /// nothing changes. Otherwise the budget pays, the count rises and the grid is synced again so the prison takes its
    /// cell at once.
    /// </summary>
    private static bool BuildPrison(CityState city, IReadOnlyList<object?> arguments)
    {
        var cell = ChosenCell(arguments, 0);
        var security = city.Security;
        if (security.PrisonCount >= int.MaxValue || !(city.Economy.Budget >= Tuning.PrisonCost))
        {
            return false;
        }

        city.Grid.Sync(city);
        if (cell is { } chosen ? !city.Grid.FitsPrison(chosen) : !city.Grid.HasCellForPrison())
        {
            return false;
        }

        city.Economy.Budget -= Tuning.PrisonCost;
        security.PrisonCount = Math.Max(0, security.PrisonCount) + 1;
        city.Placements.Add(new ServicePlacement(BuildingType.Prison, cell));
        city.Grid.Sync(city);
        return true;
    }

    /// <summary>One fewer; at 0 nothing changes and the method returns false.</summary>
    private static CityMethod Shrink(Func<CityState, int> get, Action<CityState, int> set) => new([], (city, _) =>
    {
        var count = get(city);
        if (count <= 0)
        {
            return false;
        }

        set(city, count - 1);
        return true;
    });

    /// <summary>
    /// Utilities.build_plant() (spec 035 A3, D-116, D-122; spec 037 A5): at int.MaxValue plants or with less than the cost
    /// in the budget, false. The plant needs a free cell, with no house on the 8 cells around it, on the city's grid once
    /// synced; without one, false. Otherwise the budget pays, the count rises and the city is self-supplied for good.
    /// </summary>
    private static bool BuildPlant(CityState city, IReadOnlyList<object?> arguments)
    {
        var cell = ChosenCell(arguments, 0);
        var utilities = city.Utilities;
        if (utilities.PlantCount >= int.MaxValue || !(city.Economy.Budget >= Tuning.UtilityPlantCost))
        {
            return false;
        }

        city.Grid.Sync(city);
        if (cell is { } chosen ? !city.Grid.FitsPlant(chosen) : !city.Grid.HasCellForPlant())
        {
            return false;
        }

        city.Economy.Budget -= Tuning.UtilityPlantCost;
        utilities.PlantCount = Math.Max(0, utilities.PlantCount) + 1;
        utilities.SelfSupplied = true;
        city.Placements.Add(new ServicePlacement(BuildingType.UtilityPlant, cell));
        return true;
    }

    /// <summary>
    /// Telecom.build_tower(x, z) (spec 037 B4): the grid is synced first (A2); a cell holding a building or a tower, or a
    /// budget below the cost, gives false and changes nothing.
    /// </summary>
    private static bool BuildTower(CityState city, IReadOnlyList<object?> arguments)
    {
        city.Grid.Sync(city);
        var cell = new GridCell(GridCoordinate(arguments[0]), GridCoordinate(arguments[1]));
        return city.Grid.IsFree(city.Grid.IndexOf(cell)) && PutTower(city, cell);
    }

    /// <summary>Telecom.remove_tower(x, z) (spec 037 B4): false and nothing changes when no tower stands there; no money back.</summary>
    private static bool RemoveTower(CityState city, IReadOnlyList<object?> arguments)
    {
        city.Grid.Sync(city);
        var cell = new GridCell(GridCoordinate(arguments[0]), GridCoordinate(arguments[1]));
        if (!city.Telecom.HasTowerOn(cell))
        {
            return false;
        }

        city.Telecom.Remove(cell);
        TowersChanged(city);
        return true;
    }

    /// <summary>Telecom.contract() (spec 037 B4): removes the most recently built tower still standing; false at 0.</summary>
    private static bool ContractTelecom(CityState city, IReadOnlyList<object?> _)
    {
        city.Grid.Sync(city);
        if (city.Telecom.TowerCount == 0)
        {
            return false;
        }

        city.Telecom.RemoveLast();
        TowersChanged(city);
        return true;
    }

    /// <summary>
    /// Telecom.expand() (spec 037 B4): a tower on the free cell that reaches the most houses still without signal, the
    /// first in fill order between equals. False and nothing changes without the money, without a free cell or when no
    /// such cell reaches any house without signal.
    /// </summary>
    private static bool ExpandTelecom(CityState city, IReadOnlyList<object?> _)
    {
        var grid = city.Grid;
        grid.Sync(city);
        if (!(city.Economy.Budget >= Tuning.TelecomTowerCost))
        {
            return false;
        }

        // Each house without signal adds 1 to the gain of every cell a tower would reach it from.
        var gain = new int[grid.CellCount];
        var radius = Tuning.TelecomRadius;
        foreach (var building in grid.Buildings)
        {
            var house = building.Cell;
            if (building.Type != BuildingType.Housing || city.Telecom.Covers(house.X, house.Z)) continue;
            for (var dz = -radius; dz <= radius; dz++)
            {
                for (var dx = -radius; dx <= radius; dx++)
                {
                    if (dx * dx + dz * dz > radius * radius) continue;
                    var index = grid.IndexOf(new GridCell(house.X + dx, house.Z + dz));
                    if (index >= 0) gain[index]++;
                }
            }
        }

        var best = -1;
        for (var index = 0; index < gain.Length; index++)
        {
            if (gain[index] > 0 && grid.IsFree(index) && (best < 0 || gain[index] > gain[best]))
            {
                best = index;
            }
        }

        return best >= 0 && PutTower(city, grid.CellAt(best));
    }

    /// <summary>A tower on a free cell, paid from the budget; false and nothing changes when the budget is below the cost.</summary>
    private static bool PutTower(CityState city, GridCell cell)
    {
        if (!(city.Economy.Budget >= Tuning.TelecomTowerCost))
        {
            return false;
        }

        city.Economy.Budget -= Tuning.TelecomTowerCost;
        city.Telecom.Add(cell);
        TowersChanged(city);
        return true;
    }

    /// <summary>
    /// After a tower is built or removed: the grid follows (a freed cell may go to a waiting building) and
    /// covered_houses and coverage are worked out again from the grid as it now stands (B6).
    /// </summary>
    private static void TowersChanged(CityState city)
    {
        city.Grid.Sync(city);
        city.Telecom.Recount(city.Grid, city.Housing.BuildingCount);
    }

    /// <summary>A cell coordinate of a Telecom method (spec 037 B4): a whole number from -20 to 20, as a district corner.</summary>
    private static int GridCoordinate(object? argument)
        => argument is double number && AdministrationState.IsValidCorner(number)
            ? (int)number
            : throw new BuiltinException($"A grid cell is given by whole numbers from -20 to 20, but it was given {Given(argument)}.");

    /// <summary>
    /// Transport.create_line(name, mode) (spec 045 B6): free; false when a line has that name, whatever its mode. Like every
    /// Transport method, it checks its arguments left to right, then syncs the grid.
    /// </summary>
    private static bool CreateLine(CityState city, IReadOnlyList<object?> arguments)
    {
        var name = LineName(arguments[0]);
        var mode = ModeOf(arguments[1]);
        city.Grid.Sync(city);
        return city.Transport.CreateLine(name, mode);
    }

    /// <summary>A transport mode (spec 045 B6): TransportMode.BUS or TransportMode.METRO; anything else is an error listing both.</summary>
    private static TransportMode ModeOf(object? argument)
        => argument is EnumValue { Enum: BuiltinEnums.TransportMode } value
            ? (value.Member == "METRO" ? TransportMode.Metro : TransportMode.Bus)
            : throw new BuiltinException(
                $"A transport line's mode is {BuiltinEnums.Options(BuiltinEnums.TransportMode)}, but it was given {Given(argument)}.");

    /// <summary>
    /// Telecom.houses_in_range(x, z) (spec 056 C1): the houses without signal a tower on the cell would reach. The grid is
    /// synced first; nothing changes.
    /// </summary>
    private static object? TelecomHousesInRange(CityState city, IReadOnlyList<object?> arguments)
    {
        var cell = new GridCell(GridCoordinate(arguments[0]), GridCoordinate(arguments[1]));
        city.Grid.Sync(city);
        var (x, z) = Coverage.CentreOf(cell);
        return (double)Coverage.HousesInRange(city, x, z, Tuning.TelecomRadius, house => !city.Telecom.Covers(house.X, house.Z));
    }

    /// <summary>Leisure.houses_in_range(type, x, z) (spec 056 C1): the houses without leisure a place of that type would reach.</summary>
    private static object? LeisureHousesInRange(CityState city, IReadOnlyList<object?> arguments)
    {
        var type = LeisureTypeOf(arguments[0]);
        var cell = new GridCell(GridCoordinate(arguments[1]), GridCoordinate(arguments[2]));
        city.Grid.Sync(city);
        var (x, z) = Coverage.CentreOf(cell);
        return (double)Coverage.HousesInRange(city, x, z, LeisureState.Radius(type), house => !city.Leisure.Covers(house.X, house.Z));
    }

    /// <summary>
    /// Transport.houses_in_range(mode, x, z) (spec 056 C1): the houses without transit a stop of that mode on the corner
    /// would reach, as if its line had at least two stops.
    /// </summary>
    private static object? TransportHousesInRange(CityState city, IReadOnlyList<object?> arguments)
    {
        var mode = ModeOf(arguments[0]);
        var corner = new GridCorner(CornerCoordinate(arguments[1]), CornerCoordinate(arguments[2]));
        city.Grid.Sync(city);
        var (x, z) = Coverage.PointOf(corner);
        return (double)Coverage.HousesInRange(city, x, z, TransportState.Radius(mode), house => !city.Transport.Covers(house.X, house.Z));
    }

    /// <summary>
    /// Administration.houses_in_range(x, z, radius) (spec 056 C2): every placed house whose cell centre lies within radius
    /// cells of the centre of (x, z), served or not.
    /// </summary>
    private static object? HousesInRadius(CityState city, IReadOnlyList<object?> arguments)
    {
        var cell = new GridCell(GridCoordinate(arguments[0]), GridCoordinate(arguments[1]));
        if (arguments[2] is not double radius || double.IsNaN(radius) || radius < 0)
        {
            throw new BuiltinException($"A radius is a number of grid cells, 0 or more, but it was given {Given(arguments[2])}.");
        }

        city.Grid.Sync(city);
        var (x, z) = Coverage.CentreOf(cell);
        return (double)Coverage.HousesInRange(city, x, z, radius);
    }

    /// <summary>Transport.remove_line(name) (spec 045 B6): the line and all its stops go, no money back; false when there is none.</summary>
    private static bool RemoveLine(CityState city, IReadOnlyList<object?> arguments)
    {
        var name = LineName(arguments[0]);
        city.Grid.Sync(city);
        if (city.Transport.Find(name) is not { } line)
        {
            return false;
        }

        city.Transport.RemoveLine(line);
        StopsChanged(city);
        return true;
    }

    /// <summary>
    /// Transport.add_stop(name, x, z) (spec 045 B6): a stop at the end of the line's route, paid by the line's mode; false for
    /// an unknown line, a corner the line already stops on, or a budget below the cost.
    /// </summary>
    private static bool AddStop(CityState city, IReadOnlyList<object?> arguments)
    {
        var name = LineName(arguments[0]);
        var corner = new GridCorner(CornerCoordinate(arguments[1]), CornerCoordinate(arguments[2]));
        city.Grid.Sync(city);
        if (city.Transport.Find(name) is not { } line || line.HasStopOn(corner))
        {
            return false;
        }

        var cost = line.Mode == TransportMode.Metro ? Tuning.MetroStationCost : Tuning.BusStopCost;
        if (!(city.Economy.Budget >= cost))
        {
            return false;
        }

        city.Economy.Budget -= cost;
        city.Transport.AddStop(line, corner);
        StopsChanged(city);
        return true;
    }

    /// <summary>Transport.remove_stop(name, x, z) (spec 045 B6): no money back; false when the line has no stop there.</summary>
    private static bool RemoveStop(CityState city, IReadOnlyList<object?> arguments)
    {
        var name = LineName(arguments[0]);
        var corner = new GridCorner(CornerCoordinate(arguments[1]), CornerCoordinate(arguments[2]));
        city.Grid.Sync(city);
        if (city.Transport.Find(name) is not { } line || !line.HasStopOn(corner))
        {
            return false;
        }

        city.Transport.RemoveStop(line, corner);
        StopsChanged(city);
        return true;
    }

    /// <summary>Transport.line_name(index) (spec 045 B6): the name of the line at that place in creation order, or null.</summary>
    private static object? LineNameAt(CityState city, IReadOnlyList<object?> arguments)
    {
        var index = Index(arguments[0]);
        city.Grid.Sync(city);
        var lines = city.Transport.Lines;
        return index < lines.Count ? lines[(int)index].Name : null;
    }

    /// <summary>Transport.line_mode(name) (spec 045 B6): TransportMode.BUS or TransportMode.METRO, or null for no such line.</summary>
    private static object? LineMode(CityState city, IReadOnlyList<object?> arguments)
    {
        var name = LineName(arguments[0]);
        city.Grid.Sync(city);
        return city.Transport.Find(name) is { } line
            ? new EnumValue(BuiltinEnums.TransportMode, line.Mode == TransportMode.Metro ? "METRO" : "BUS")
            : null;
    }

    /// <summary>Transport.line_stop_count(name) (spec 045 B6): 0 for no such line.</summary>
    private static object? LineStopCount(CityState city, IReadOnlyList<object?> arguments)
    {
        var name = LineName(arguments[0]);
        city.Grid.Sync(city);
        return (double)(city.Transport.Find(name)?.Stops.Count ?? 0);
    }

    /// <summary>Transport.stop_x and stop_z (spec 045 B6): a coordinate of the line's stop at that place in its route, or null.</summary>
    private static object? StopCoordinate(CityState city, IReadOnlyList<object?> arguments, Func<GridCorner, int> coordinate)
    {
        var name = LineName(arguments[0]);
        var index = Index(arguments[1]);
        city.Grid.Sync(city);
        return city.Transport.Find(name) is { } line && index < line.Stops.Count
            ? (double)coordinate(line.Stops[(int)index])
            : null;
    }

    /// <summary>Spec 045 B6, B8: after a stop method that returns true, coverage is worked out again from the synced grid.</summary>
    private static void StopsChanged(CityState city)
    {
        city.Grid.Sync(city);
        city.Transport.Recount(city.Grid, city.Housing.BuildingCount);
    }

    /// <summary>A transport line's name (spec 045 B6): a string with a character other than a space, kept exactly as written.</summary>
    private static string LineName(object? argument)
        => argument is string name && !string.IsNullOrWhiteSpace(name)
            ? name
            : throw new BuiltinException(
                $"A transport line name is a string with at least one character other than a space, but it was given {Given(argument)}.");

    /// <summary>A grid corner coordinate (spec 045 A1): a whole number from -20 to 21.</summary>
    private static int CornerCoordinate(object? argument)
        => argument is double number && double.IsFinite(number) && number == Math.Floor(number)
                && number >= TransportState.MinCorner && number <= TransportState.MaxCorner
            ? (int)number
            : throw new BuiltinException($"A grid corner is given by whole numbers from -20 to 21, but it was given {Given(argument)}.");

    /// <summary>A place in a list (spec 045 B6): a whole number of 0 or more; any size, since a large one simply finds nothing.</summary>
    private static double Index(object? argument)
        => argument is double number && double.IsFinite(number) && number == Math.Floor(number) && number >= 0
            ? number
            : throw new BuiltinException($"An index is a whole number of 0 or more, but it was given {Given(argument)}.");

    /// <summary>
    /// Utilities.buy(amount) (spec 035 A3): amount a finite number above 0; the cost, amount x the import price, is
    /// paid at once when the budget holds it, and the amount is ordered for the next month step.
    /// </summary>
    private static bool Buy(CityState city, IReadOnlyList<object?> arguments)
    {
        if (arguments[0] is not double amount || !double.IsFinite(amount) || amount <= 0)
        {
            throw new BuiltinException($"An amount of utility to buy is a number greater than 0, but it was given {Given(arguments[0])}.");
        }

        var cost = amount * city.Economy.UtilityImportPrice;
        if (!double.IsFinite(cost) || !(city.Economy.Budget >= cost))
        {
            return false;
        }

        city.Economy.Budget -= cost;
        city.Utilities.Ordered += amount;
        return true;
    }

    /// <summary>Utilities.set_surplus(mode) (spec 035 A3): mode a SurplusMode value, nothing else.</summary>
    private static bool SetSurplus(CityState city, IReadOnlyList<object?> arguments)
    {
        if (arguments[0] is not EnumValue { Enum: BuiltinEnums.SurplusMode } value)
        {
            throw new BuiltinException(
                $"'set_surplus' needs what to do with utility left over: {BuiltinEnums.Options(BuiltinEnums.SurplusMode)}, but it was given {Given(arguments[0])}.");
        }

        city.Utilities.SurplusMode = value.Member switch
        {
            "SELL" => SurplusMode.Sell,
            "STORE" => SurplusMode.Store,
            _ => SurplusMode.Waste,
        };
        return true;
    }

    /// <summary>The script value of a world economy phase: WorldEconomy.BOOM, NORMAL or RECESSION (spec 051 A2).</summary>
    private static EnumValue WorldEconomyValue(WorldEconomy phase) => new(BuiltinEnums.WorldEconomy, phase switch
    {
        WorldEconomy.Boom => "BOOM",
        WorldEconomy.Recession => "RECESSION",
        _ => "NORMAL",
    });

    /// <summary>The script value of a surplus mode: SurplusMode.WASTE, SurplusMode.SELL or SurplusMode.STORE.</summary>
    private static EnumValue SurplusValue(SurplusMode mode)
        => new(BuiltinEnums.SurplusMode, mode switch
        {
            SurplusMode.Sell => "SELL",
            SurplusMode.Store => "STORE",
            _ => "WASTE",
        });

    /// <summary>
    /// Utilities.remove_storage() (spec 036 A2): the most recently built storage goes, no money back; false at 0. Then what
    /// no longer fits in the capacity left is lost. Only this method trims stored.
    /// </summary>
    private static bool RemoveStorage(CityState city, IReadOnlyList<object?> _)
    {
        var utilities = city.Utilities;
        if (utilities.StorageCount <= 0)
        {
            return false;
        }

        RemoveLastPlacement(city, BuildingType.UtilityStorage);
        utilities.StorageCount--;
        utilities.Stored = Math.Min(utilities.Stored, utilities.StorageCapacity);
        return true;
    }

    /// <summary>
    /// Economy.set_tax_rate(module, rate): module a TaxType member, or the old string of the same name in lower case
    /// (spec 020 N6); rate a finite number from 0 to 100.
    /// </summary>
    private static bool SetTaxRate(CityState city, IReadOnlyList<object?> arguments)
    {
        // Spec 039 D1: TaxType.OFFICE has no string form; "office" is a wrong option like any unknown string.
        var module = Option(arguments[0], BuiltinEnums.TaxType);
        if (module is null || (module == "OFFICE" && arguments[0] is string))
        {
            throw new BuiltinException(
                $"'set_tax_rate' needs the kind of tax first: {BuiltinEnums.Options(BuiltinEnums.TaxType)}, but it was given {Given(arguments[0])}.");
        }

        // NaN and the infinities can only come from a host value; they fail like any number out of range (spec 007 H2).
        if (arguments[1] is not double rate || !double.IsFinite(rate) || rate < 0 || rate > 100)
        {
            throw new BuiltinException($"A tax rate is a number from 0 to 100, but it was given {Given(arguments[1])}.");
        }

        rate = WithoutNegativeZero(rate);
        switch (module)
        {
            case "HOUSING":
                city.Economy.HousingTaxRate = rate;
                break;
            case "COMMERCIAL":
                city.Economy.CommercialTaxRate = rate;
                break;
            case "OFFICE":
                city.Economy.OfficeTaxRate = rate;
                break;
            default:
                city.Economy.IndustryTaxRate = rate;
                break;
        }

        return true;
    }

    /// <summary>
    /// Economy.set_budget(module, amount): module a ServiceType, or the old string "health" (spec 020 N6; spec 059 A1: the
    /// only string form); amount a finite number of 0 or more. Sets that module's budget.
    /// </summary>
    private static bool SetBudget(CityState city, IReadOnlyList<object?> arguments)
    {
        var service = arguments[0] switch
        {
            EnumValue value when value.Enum == BuiltinEnums.ServiceType => value.Member,
            "health" => "HEALTH",
            _ => null,
        };
        if (service is null)
        {
            throw new BuiltinException(
                $"'set_budget' needs the service first: {BuiltinEnums.Options(BuiltinEnums.ServiceType)}, but it was given {Given(arguments[0])}.");
        }

        if (arguments[1] is not double amount || !double.IsFinite(amount) || amount < 0)
        {
            throw new BuiltinException($"A budget is a number of 0 or more, but it was given {Given(arguments[1])}.");
        }

        amount = WithoutNegativeZero(amount);
        switch (service)
        {
            case "SECURITY":
                city.Security.Budget = amount;
                break;
            case "EMERGENCY":
                city.Emergency.Budget = amount;
                break;
            case "EDUCATION":
                city.Education.Budget = amount;
                break;
            default:
                city.Health.Budget = amount;
                break;
        }

        return true;
    }

    /// <summary>
    /// Administration.create_district(name, x1, z1, x2, z2, ...zones) (spec 033 A3, A5): the arguments are checked left
    /// to right before anything changes; a taken name or a shared cell gives false.
    /// </summary>
    private static bool CreateDistrict(CityState city, IReadOnlyList<object?> arguments)
    {
        var name = DistrictName(arguments[0]);
        var corners = new int[4];
        for (var i = 0; i < corners.Length; i++)
        {
            corners[i] = Corner(arguments[i + 1]);
        }

        var zones = Zones("create_district", arguments, 5);
        return city.Administration.CreateDistrict(name, corners[0], corners[1], corners[2], corners[3], zones);
    }

    /// <summary>Administration.set_zones(name, ...zones) (spec 033 A4, A5): false only for a valid name no district has.</summary>
    private static bool SetZones(CityState city, IReadOnlyList<object?> arguments)
    {
        var name = DistrictName(arguments[0]);
        var zones = Zones("set_zones", arguments, 1);
        return city.Administration.SetZones(name, zones);
    }

    private static string DistrictName(object? argument)
        => argument is string name && AdministrationState.IsValidName(name)
            ? name
            : throw new BuiltinException(
                $"A district name is a string with at least one character other than a space, but it was given {Given(argument)}.");

    private static int Corner(object? argument)
        => argument is double number && AdministrationState.IsValidCorner(number)
            ? (int)number
            : throw new BuiltinException($"A district corner is a whole number from -20 to 20, but it was given {Given(argument)}.");

    /// <summary>The ZoneType values from <paramref name="first"/> on: one or more, each a ZoneType member.</summary>
    private static ZoneType[] Zones(string method, IReadOnlyList<object?> arguments, int first)
    {
        var options = BuiltinEnums.Options(BuiltinEnums.ZoneType);
        if (arguments.Count <= first)
        {
            throw new BuiltinException($"'{method}' needs one or more zones after the {(first == 1 ? "name" : "corners")}: {options}, but it was given none.");
        }

        var zones = new ZoneType[arguments.Count - first];
        for (var i = first; i < arguments.Count; i++)
        {
            if (arguments[i] is not EnumValue { Enum: BuiltinEnums.ZoneType } value)
            {
                throw new BuiltinException($"A zone is one of {options}, but it was given {Given(arguments[i])}.");
            }

            zones[i - first] = value.Member switch
            {
                "HOUSING" => ZoneType.Housing,
                "COMMERCIAL" => ZoneType.Commercial,
                "OFFICE" => ZoneType.Office,
                _ => ZoneType.Industry,
            };
        }

        return zones;
    }

    /// <summary>
    /// The member of <paramref name="enumName"/> a module argument stands for: one of its values, or the old string
    /// that is the member's name in lower case ("housing" for TaxType.HOUSING). Null for anything else.
    /// </summary>
    private static string? Option(object? argument, string enumName) => argument switch
    {
        EnumValue value when value.Enum == enumName => value.Member,
        string text => BuiltinEnums.All.First(info => info.Name == enumName).Members
            .FirstOrDefault(member => string.Equals(member.ToLowerInvariant(), text, StringComparison.Ordinal)),
        _ => null,
    };

    /// <summary>-0 becomes 0 (spec 007 H3); every other number stays as it is.</summary>
    private static double WithoutNegativeZero(double number) => number == 0 ? 0 : number;

    /// <summary>A value as an error message shows it: strings in quotes, so "10" and 10 read differently; long ones cut.</summary>
    private static string Given(object? value) => value switch
    {
        string { Length: > 30 } text => $"the string \"{text[..30]}...\"",
        string text => $"the string \"{text}\"",
        _ => Values.Text(value),
    };
}
