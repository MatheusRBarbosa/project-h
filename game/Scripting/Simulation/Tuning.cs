namespace ProjectH.Scripting.Simulation;

/// <summary>
/// The tunable constants of docs/modules.md section 8, named as in that table, with its values (D-060).
/// </summary>
public static class Tuning
{
    /// <summary>How hard Commercial, Industry and Health work, in percent (M0).</summary>
    public const double Capacity = 100;

    /// <summary>The housing, commercial and industry tax rate a new City node starts with, in percent (spec 022).</summary>
    public const double DefaultTaxRate = 5;

    /// <summary>The share of the gap to its target that Housing, Commercial and Industry demand close each month (spec 023 R5).</summary>
    public const double DemandResponse = 0.5;

    /// <summary>People one house holds.</summary>
    public const int PeoplePerHouse = 5;

    /// <summary>People who move in every month whatever the city's mood (growth).</summary>
    public const int Settlers = 5;

    /// <summary>The largest share of the population that can arrive or leave in a month, beyond the settlers (growth).</summary>
    public const double MaxGrowthRate = 0.1;

    /// <summary>Money an employed person earns a month: the base of the housing tax.</summary>
    public const double Salary = 100;

    /// <summary>Money an industry worker makes a month.</summary>
    public const double IndustryRevenuePerWorker = 120;

    /// <summary>Money a shop makes for one item sold.</summary>
    public const double ItemPrice = 150;

    /// <summary>Money industry makes for one item exported.</summary>
    public const double ExportPrice = 50;

    /// <summary>Items one industry worker makes a month.</summary>
    public const int ItemsPerIndustryWorker = 1;

    /// <summary>Items one person buys a month.</summary>
    public const double ItemsBoughtPerPerson = 0.5;

    /// <summary>Items one shop worker can sell a month.</summary>
    public const int ItemsSoldPerWorker = 10;

    /// <summary>Items one commercial building can store.</summary>
    public const int StoragePerCommercialBuilding = 300;

    /// <summary>Jobs in one commercial building.</summary>
    public const int CommercialJobsPerBuilding = 10;

    /// <summary>People one commercial building hires at most a month.</summary>
    public const int CommercialHiresPerBuilding = 4;

    /// <summary>Jobs in one industry building.</summary>
    public const int IndustryJobsPerBuilding = 20;

    /// <summary>People one industry building hires at most a month.</summary>
    public const int IndustryHiresPerBuilding = 10;

    /// <summary>Health jobs in one hospital.</summary>
    public const int StaffPerHospital = 5;

    /// <summary>Rooms in one hospital.</summary>
    public const int RoomsPerHospital = 5;

    /// <summary>Care points one health worker gives a month.</summary>
    public const double CarePerStaff = 2;

    /// <summary>Fewest care points a new patient needs.</summary>
    public const int CareNeededMin = 1;

    /// <summary>Most care points a new patient needs.</summary>
    public const int CareNeededMax = 4;

    /// <summary>Lowest percentage of people falling ill in a month.</summary>
    public const int HealthDemandMin = 1;

    /// <summary>Highest percentage of people falling ill in a month.</summary>
    public const int HealthDemandMax = 5;

    /// <summary>Happiness lost per month the queue has waited on average.</summary>
    public const double WaitPenalty = 10;

    /// <summary>Happiness lost per percent of the people waiting in the queue.</summary>
    public const double QueuePenalty = 2;

    /// <summary>Monthly upkeep of one house.</summary>
    public const double HouseUpkeep = 5;

    /// <summary>Monthly upkeep of one commercial building.</summary>
    public const double CommercialUpkeep = 20;

    /// <summary>Monthly upkeep of one industry building.</summary>
    public const double IndustryUpkeep = 30;

    /// <summary>Monthly upkeep of one hospital.</summary>
    public const double HospitalUpkeep = 100;

    /// <summary>What one house costs to build (spec 017 B2).</summary>
    public const double HouseCost = 500;

    /// <summary>What one commercial building costs to build.</summary>
    public const double CommercialCost = 1000;

    /// <summary>What one industry building costs to build.</summary>
    public const double IndustryCost = 1500;

    /// <summary>What one hospital costs to build.</summary>
    public const double HospitalCost = 3000;

    /// <summary>Utility one house uses a month, in units (spec 035).</summary>
    public const double UtilityPerHouse = 1;

    /// <summary>Utility one commercial building uses a month.</summary>
    public const double UtilityPerShop = 3;

    /// <summary>Utility one industry building uses a month.</summary>
    public const double UtilityPerWorkshop = 6;

    /// <summary>Utility one hospital uses a month.</summary>
    public const double UtilityPerHospital = 10;

    /// <summary>Utility one plant makes a month.</summary>
    public const double UtilityPlantOutput = 20;

    /// <summary>What one utility plant costs to build.</summary>
    public const double UtilityPlantCost = 2000;

    /// <summary>Monthly upkeep of one utility plant.</summary>
    public const double UtilityPlantUpkeep = 20;

    /// <summary>The utility import price a new City node starts with, money per unit.</summary>
    public const double UtilityImportPrice = 15;

    /// <summary>The utility export price a new City node starts with, money per unit.</summary>
    public const double UtilityExportPrice = 5;

    /// <summary>The smallest Chebyshev distance, in cells, between a utility plant and any house (D-116).</summary>
    public const int PlantHouseDistance = 2;

    /// <summary>What one telecom tower costs to build (spec 037).</summary>
    public const double TelecomTowerCost = 800;

    /// <summary>Monthly upkeep of one telecom tower.</summary>
    public const double TelecomTowerUpkeep = 10;

    /// <summary>How far a telecom tower reaches, in grid cells, between cell centres.</summary>
    public const int TelecomRadius = 5;

    /// <summary>Happiness points full signal coverage gives at full utility supply; a city with no signal loses them.</summary>
    public const double TelecomMaxBonus = 5;

    /// <summary>Utility one telecom tower uses a month.</summary>
    public const double UtilityPerTower = 2;

    /// <summary>Office jobs in one office building (spec 039), open only to educated people.</summary>
    public const int OfficeJobsPerBuilding = 15;

    /// <summary>Educated people one office building hires at most a month.</summary>
    public const int OfficeHiresPerBuilding = 5;

    /// <summary>Money an office worker makes a month.</summary>
    public const double OfficeRevenuePerWorker = 250;

    /// <summary>Money an office worker earns a month: their part of the housing tax base.</summary>
    public const double OfficeSalary = 200;

    /// <summary>What one office building costs to build.</summary>
    public const double OfficeCost = 2500;

    /// <summary>Monthly upkeep of one office building.</summary>
    public const double OfficeUpkeep = 40;

    /// <summary>Utility one office building uses a month.</summary>
    public const double UtilityPerOffice = 4;
}
