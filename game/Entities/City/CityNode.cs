using Godot;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Entities;

/// <summary>
/// The city the running program works on (spec 007, spec 031). Every value of <see cref="State"/> is an exported property, so
/// the user can set it in the inspector before running, or in the remote tree while the game runs. The properties
/// keep nothing of their own: each one reads and writes <see cref="State"/>, so what a script changes is at once
/// what the inspector shows, and what the inspector sets is what the program reads next.
///
/// Only the main thread touches this node and its state (spec 007 N6): CityState is not thread-safe.
/// </summary>
public partial class CityNode : Node
{
	// Range hints (spec 007 N2). The slider is hidden: a count or an amount has no useful slider range.
	// Whole values: 0 up to the largest int, never beyond.
	private const string WholeRange = "0,2147483647,hide_slider";

	// Amounts that cannot go below 0 but have no upper limit. The 1000000 only bounds a slider, which is hidden.
	private const string NotBelowZero = "0,1000000,0.001,or_greater,hide_slider";

	private const string Percentage = "0,100";

	/// <summary>The one city the running program uses. Not exported: the properties below are its values.</summary>
	public CityState State { get; } = new();

	// Spec 022 T2: the game's city starts taxing at Tuning.DefaultTaxRate; a bare CityState keeps 0 (spec 006 AC-2).
	public CityNode()
	{
		State.Economy.HousingTaxRate = Tuning.DefaultTaxRate;
		State.Economy.CommercialTaxRate = Tuning.DefaultTaxRate;
		State.Economy.IndustryTaxRate = Tuning.DefaultTaxRate;
		State.Economy.OfficeTaxRate = Tuning.DefaultTaxRate;

		// Spec 035 C2: the game's city starts at the utility prices of table G; a bare CityState keeps 0.
		State.Economy.UseStartingUtilityPrices();
	}

	[ExportGroup("Population")]
	[Export(PropertyHint.Range, WholeRange)]
	public int PopulationCount { get => State.Population.Count; set => State.Population.Count = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int PopulationGrowth { get => State.Population.Growth; set => State.Population.Growth = value; }

	[Export]
	public double PopulationHappiness { get => State.Population.Happiness; set => State.Population.Happiness = Plain(value, PopulationHappiness); }

	[Export]
	public double PopulationEmploymentRate { get => State.Population.EmploymentRate; set => State.Population.EmploymentRate = Plain(value, PopulationEmploymentRate); }

	[ExportGroup("Economy")]
	[Export]
	public double EconomyBudget { get => State.Economy.Budget; set => State.Economy.Budget = Plain(value, EconomyBudget); }

	[Export]
	public double EconomyIncome { get => State.Economy.Income; set => State.Economy.Income = Plain(value, EconomyIncome); }

	[Export]
	public double EconomyExpenses { get => State.Economy.Expenses; set => State.Economy.Expenses = Plain(value, EconomyExpenses); }

	[Export(PropertyHint.Range, Percentage)]
	public double EconomyHousingTaxRate { get => State.Economy.HousingTaxRate; set => State.Economy.HousingTaxRate = Plain(value, EconomyHousingTaxRate); }

	[Export(PropertyHint.Range, Percentage)]
	public double EconomyCommercialTaxRate { get => State.Economy.CommercialTaxRate; set => State.Economy.CommercialTaxRate = Plain(value, EconomyCommercialTaxRate); }

	[Export(PropertyHint.Range, Percentage)]
	public double EconomyIndustryTaxRate { get => State.Economy.IndustryTaxRate; set => State.Economy.IndustryTaxRate = Plain(value, EconomyIndustryTaxRate); }

	// Spec 039 D2, G1.
	[Export(PropertyHint.Range, Percentage)]
	public double EconomyOfficeTaxRate { get => State.Economy.OfficeTaxRate; set => State.Economy.OfficeTaxRate = Plain(value, EconomyOfficeTaxRate); }

	[Export]
	public double EconomyTaxRevenue { get => State.Economy.TaxRevenue; set => State.Economy.TaxRevenue = Plain(value, EconomyTaxRevenue); }

	[Export]
	public double EconomyMaintenanceCost { get => State.Economy.MaintenanceCost; set => State.Economy.MaintenanceCost = Plain(value, EconomyMaintenanceCost); }

	// Spec 035 C1, F1: money per unit of utility, amounts not below 0.
	[Export(PropertyHint.Range, NotBelowZero)]
	public double EconomyUtilityImportPrice { get => State.Economy.UtilityImportPrice; set => State.Economy.UtilityImportPrice = Plain(value, EconomyUtilityImportPrice); }

	[Export(PropertyHint.Range, NotBelowZero)]
	public double EconomyUtilityExportPrice { get => State.Economy.UtilityExportPrice; set => State.Economy.UtilityExportPrice = Plain(value, EconomyUtilityExportPrice); }

	[ExportGroup("Housing")]
	[Export]
	public double HousingDemand { get => State.Housing.Demand; set => State.Housing.Demand = Plain(value, HousingDemand); }

	[Export]
	public double HousingCapacity { get => State.Housing.Capacity; set => State.Housing.Capacity = Plain(value, HousingCapacity); }

	[Export(PropertyHint.Range, WholeRange)]
	public int HousingBuildingCount { get => State.Housing.BuildingCount; set => State.Housing.BuildingCount = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int HousingAvailability { get => State.Housing.Availability; set => State.Housing.Availability = value; }

	[ExportGroup("Commercial")]
	[Export]
	public double CommercialDemand { get => State.Commercial.Demand; set => State.Commercial.Demand = Plain(value, CommercialDemand); }

	[Export]
	public double CommercialCapacity { get => State.Commercial.Capacity; set => State.Commercial.Capacity = Plain(value, CommercialCapacity); }

	[Export(PropertyHint.Range, WholeRange)]
	public int CommercialBuildingCount { get => State.Commercial.BuildingCount; set => State.Commercial.BuildingCount = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int CommercialJobs { get => State.Commercial.Jobs; set => State.Commercial.Jobs = value; }

	[Export]
	public double CommercialRevenue { get => State.Commercial.Revenue; set => State.Commercial.Revenue = Plain(value, CommercialRevenue); }

	[Export(PropertyHint.Range, WholeRange)]
	public int CommercialStock { get => State.Commercial.Stock; set => State.Commercial.Stock = value; }

	[ExportGroup("Industry")]
	[Export]
	public double IndustryDemand { get => State.Industry.Demand; set => State.Industry.Demand = Plain(value, IndustryDemand); }

	[Export]
	public double IndustryCapacity { get => State.Industry.Capacity; set => State.Industry.Capacity = Plain(value, IndustryCapacity); }

	[Export(PropertyHint.Range, WholeRange)]
	public int IndustryBuildingCount { get => State.Industry.BuildingCount; set => State.Industry.BuildingCount = value; }

	// Spec 050 G2: the upper-tier workshops, right after the basic ones.
	[Export(PropertyHint.Range, WholeRange)]
	public int IndustryIntermediateCount { get => State.Industry.IntermediateBuildingCount; set => State.Industry.IntermediateBuildingCount = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int IndustryHighTechCount { get => State.Industry.HighTechBuildingCount; set => State.Industry.HighTechBuildingCount = value; }

	[Export]
	public double IndustryProduction { get => State.Industry.Production; set => State.Industry.Production = Plain(value, IndustryProduction); }

	[Export(PropertyHint.Range, WholeRange)]
	public int IndustryJobs { get => State.Industry.Jobs; set => State.Industry.Jobs = value; }

	[Export]
	public double IndustryRevenue { get => State.Industry.Revenue; set => State.Industry.Revenue = Plain(value, IndustryRevenue); }

	[ExportGroup("Health")]
	[Export]
	public double HealthDemand { get => State.Health.Demand; set => State.Health.Demand = Plain(value, HealthDemand); }

	[Export]
	public double HealthCapacity { get => State.Health.Capacity; set => State.Health.Capacity = Plain(value, HealthCapacity); }

	[Export(PropertyHint.Range, WholeRange)]
	public int HealthBuildingCount { get => State.Health.BuildingCount; set => State.Health.BuildingCount = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int HealthStaffCount { get => State.Health.StaffCount; set => State.Health.StaffCount = value; }

	[Export]
	public double HealthWaitingTime { get => State.Health.WaitingTime; set => State.Health.WaitingTime = Plain(value, HealthWaitingTime); }

	[Export(PropertyHint.Range, WholeRange)]
	public int HealthUnattendedPatients { get => State.Health.UnattendedPatients; set => State.Health.UnattendedPatients = value; }

	[Export(PropertyHint.Range, NotBelowZero)]
	public double HealthBudget { get => State.Health.Budget; set => State.Health.Budget = Plain(value, HealthBudget); }

	[Export(PropertyHint.Range, NotBelowZero)]
	public double HealthBaseCost { get => State.Health.BaseCost; set => State.Health.BaseCost = Plain(value, HealthBaseCost); }

	// Spec 018: computed by the month step; the patients themselves stay hidden in State.Health.
	[Export(PropertyHint.Range, WholeRange)]
	public int HealthRooms { get => State.Health.Rooms; set => State.Health.Rooms = value; }

	[Export]
	public double HealthTreatmentRate { get => State.Health.TreatmentRate; set => State.Health.TreatmentRate = Plain(value, HealthTreatmentRate); }

	// Spec 035 F1: the utility plants (and spec 036 D1, storage); the other Utilities values are not inspector properties.
	[ExportGroup("Utilities")]
	[Export(PropertyHint.Range, WholeRange)]
	public int UtilitiesPlantCount { get => State.Utilities.PlantCount; set => State.Utilities.PlantCount = value; }

	// Spec 036 D1: the storage buildings, exported like the plants; stored is not an inspector property.
	[Export(PropertyHint.Range, WholeRange)]
	public int UtilitiesStorageCount { get => State.Utilities.StorageCount; set => State.Utilities.StorageCount = value; }

	// Spec 039 G1: the hints of their Commercial counterparts.
	[ExportGroup("Offices")]
	[Export]
	public double OfficesDemand { get => State.Offices.Demand; set => State.Offices.Demand = Plain(value, OfficesDemand); }

	[Export]
	public double OfficesCapacity { get => State.Offices.Capacity; set => State.Offices.Capacity = Plain(value, OfficesCapacity); }

	[Export(PropertyHint.Range, WholeRange)]
	public int OfficesBuildingCount { get => State.Offices.BuildingCount; set => State.Offices.BuildingCount = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int OfficesJobs { get => State.Offices.Jobs; set => State.Offices.Jobs = value; }

	[Export]
	public double OfficesRevenue { get => State.Offices.Revenue; set => State.Offices.Revenue = Plain(value, OfficesRevenue); }

	// Spec 040 G2: the hints of their Health counterparts. The prisoners stay hidden in State.Security.
	[ExportGroup("Security")]
	[Export]
	public double SecurityCrime { get => State.Security.Crime; set => State.Security.Crime = Plain(value, SecurityCrime); }

	[Export]
	public double SecurityCapacity { get => State.Security.Capacity; set => State.Security.Capacity = Plain(value, SecurityCapacity); }

	[Export(PropertyHint.Range, WholeRange)]
	public int SecurityBuildingCount { get => State.Security.BuildingCount; set => State.Security.BuildingCount = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int SecurityStaffCount { get => State.Security.StaffCount; set => State.Security.StaffCount = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int SecurityPrisonCount { get => State.Security.PrisonCount; set => State.Security.PrisonCount = value; }

	// Spec 041 G3: the hints of their Health counterparts. The incidents stay hidden in State.Emergency.
	[ExportGroup("Emergency")]
	[Export]
	public double EmergencyCapacity { get => State.Emergency.Capacity; set => State.Emergency.Capacity = Plain(value, EmergencyCapacity); }

	[Export(PropertyHint.Range, WholeRange)]
	public int EmergencyBuildingCount { get => State.Emergency.BuildingCount; set => State.Emergency.BuildingCount = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int EmergencyStaffCount { get => State.Emergency.StaffCount; set => State.Emergency.StaffCount = value; }

	// Spec 043 E2: the types and hints of their Health counterparts. Levels and students stay hidden in State.Education.
	[ExportGroup("Education")]
	[Export]
	public double EducationCapacity { get => State.Education.Capacity; set => State.Education.Capacity = Plain(value, EducationCapacity); }

	[Export(PropertyHint.Range, WholeRange)]
	public int EducationBasicSchools { get => State.Education.BasicSchools; set => State.Education.BasicSchools = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int EducationMiddleSchools { get => State.Education.MiddleSchools; set => State.Education.MiddleSchools = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int EducationAdvancedSchools { get => State.Education.AdvancedSchools; set => State.Education.AdvancedSchools = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int EducationBasicTeachers { get => State.Education.BasicTeachers; set => State.Education.BasicTeachers = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int EducationMiddleTeachers { get => State.Education.MiddleTeachers; set => State.Education.MiddleTeachers = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int EducationAdvancedTeachers { get => State.Education.AdvancedTeachers; set => State.Education.AdvancedTeachers = value; }

	// Spec 060 C1: research centres, after the teachers in the Education group.
	[Export(PropertyHint.Range, WholeRange)]
	public int EducationResearchCentres { get => State.Education.ResearchCentres; set => State.Education.ResearchCentres = value; }

	// Spec 047 C2: the station count alone, with the type and hint of HealthBuildingCount. Pollution is never saved (D-046).
	[ExportGroup("Environment")]
	[Export(PropertyHint.Range, WholeRange)]
	public int EnvironmentStationCount { get => State.Environment.BuildingCount; set => State.Environment.BuildingCount = value; }

	// Spec 048 C2: the attraction and hotel counts alone, with the type and hint of HealthBuildingCount. Campaigns and
	// tourists are never saved (D-046).
	[ExportGroup("Tourism")]
	[Export(PropertyHint.Range, WholeRange)]
	public int TourismAttractionCount { get => State.Tourism.BuildingCount; set => State.Tourism.BuildingCount = value; }

	[Export(PropertyHint.Range, WholeRange)]
	public int TourismHotelCount { get => State.Tourism.HotelCount; set => State.Tourism.HotelCount = value; }

	/// <summary>
	/// Spec 041 Contract, for the Godot checks only: starts a fire on the house at cell (x, z) of the city's grid as last
	/// synced and returns the new incident's id, or 0. Nothing in the game calls it, and the player cannot.
	/// </summary>
	public int StartFire(int x, int z) => CitySimulation.StartFire(State, x, z);

	/// <summary>
	/// Spec 049 B6, for the Godot checks only: schedules an earthquake of that strength (1 to 3) for the next month step.
	/// Nothing in the game calls it, and the player cannot.
	/// </summary>
	public void ScheduleEarthquake(int strength) => CitySimulation.ScheduleEarthquake(State, strength);

	/// <summary>
	/// Spec 051 C4, for the Godot checks only: sets the world economy's phase for the next month step (GDScript passes
	/// Boom 0, Normal 1, Recession 2). Nothing in the game calls it, and the player cannot.
	/// </summary>
	public void ScheduleWorldEconomy(WorldEconomy phase) => CitySimulation.ScheduleWorldEconomy(State, phase);

	/// <summary>Spec 052 C4, for the Godot checks only: a crisis starts at the next month step. Nothing in the game calls it.</summary>
	public void ScheduleCrisis() => CitySimulation.ScheduleCrisis(State);

	/// <summary>Spec 058 A7: an energy crisis starts at the next month step (Godot checks only; nothing in the game calls it).</summary>
	public void ScheduleEnergyCrisis() => CitySimulation.ScheduleEnergyCrisis(State);

	/// <summary>Spec 052 C4, for the Godot checks only: an outbreak starts at the next month step. Nothing in the game calls it.</summary>
	public void ScheduleOutbreak() => CitySimulation.ScheduleOutbreak(State);

	/// <summary>Spec 052 C4, for the Godot checks only: a festival takes place at the next month step. Nothing in the game calls it.</summary>
	public void ScheduleFestival() => CitySimulation.ScheduleFestival(State);

	/// <summary>
	/// Spec 049 B8, for the Godot checks only: turns the month step's chance events (the earthquake chance) on or off. The
	/// game never turns them off by itself.
	/// </summary>
	public void SetChanceEventsOn(bool on) => State.ChanceEventsOn = on;

	// The properties read State, so the script's default value of each is 0 to Godot; the inspector reverts the three tax
	// rates to the city's starting value instead (spec 022 T2).
	public override bool _PropertyCanRevert(StringName property) => IsTaxRate(property) || base._PropertyCanRevert(property);

	public override Variant _PropertyGetRevert(StringName property) =>
		IsTaxRate(property) ? Tuning.DefaultTaxRate : base._PropertyGetRevert(property);

	private static bool IsTaxRate(StringName property) =>
		property == PropertyName.EconomyHousingTaxRate
		|| property == PropertyName.EconomyCommercialTaxRate
		|| property == PropertyName.EconomyIndustryTaxRate
		|| property == PropertyName.EconomyOfficeTaxRate;

	/// <summary>
	/// Only plain numbers reach the city (spec 007 N5): NaN and the infinities are ignored, so the value stays
	/// <paramref name="current"/>, and -0 is stored as 0.
	/// </summary>
	private static double Plain(double value, double current) => !double.IsFinite(value) ? current : value == 0 ? 0 : value;
}
