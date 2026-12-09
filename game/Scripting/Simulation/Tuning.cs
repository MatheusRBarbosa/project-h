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

    /// <summary>Spec 036 E: units of utility one storage building can hold.</summary>
    public const double StoragePerBuilding = 100;

    /// <summary>Spec 036 E: what one utility storage building costs to build.</summary>
    public const double StorageCost = 1500;

    /// <summary>Spec 036 E: monthly upkeep of one utility storage building.</summary>
    public const double StorageUpkeep = 15;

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

    /// <summary>Happiness points full signal coverage gives at full utility supply, once signal is a need; a city with no signal loses them (spec 055 B2).</summary>
    public const double TelecomMaxBonus = 10;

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

    /// <summary>What one police station costs to build (spec 040).</summary>
    public const double StationCost = 2500;

    /// <summary>Monthly upkeep of one police station, its patrol cars included.</summary>
    public const double StationUpkeep = 60;

    /// <summary>What one prison costs to build.</summary>
    public const double PrisonCost = 4000;

    /// <summary>Monthly upkeep of one prison.</summary>
    public const double PrisonUpkeep = 120;

    /// <summary>Patrol cars that come with one police station.</summary>
    public const int CarsPerStation = 3;

    /// <summary>Officers one patrol car needs to be on duty.</summary>
    public const int OfficersPerCar = 2;

    /// <summary>Money a service worker earns a month (D-126, spec 059 B1): hospital staff, police officers, firefighters and teachers.</summary>
    public const double ServiceSalary = 100;

    /// <summary>Spec 059 A3: budget per building per month for one bonus step.</summary>
    public const double BudgetStep = 100;

    /// <summary>Spec 059 A3: bonus, in %, for each full step of budget per building.</summary>
    public const double BudgetBonusPerStep = 5;

    /// <summary>Spec 059 A3: the highest bonus, in % (reached at 1000 per building).</summary>
    public const double BudgetBonusMax = 50;

    /// <summary>People one patrolling car covers.</summary>
    public const double PeoplePerCar = 50;

    /// <summary>Share of the crime target that full police coverage removes.</summary>
    public const double PoliceEffect = 0.8;

    /// <summary>Share of the police effect kept when no arrest fits in prison.</summary>
    public const double PoliceDeterrence = 0.5;

    /// <summary>People one patrolling car arrests a month at crime 100.</summary>
    public const double ArrestsPerCar = 2;

    /// <summary>Prisoners one prison holds.</summary>
    public const int PrisonPlaces = 20;

    /// <summary>Months a prisoner stays in prison.</summary>
    public const int PrisonSentence = 6;

    /// <summary>Crime points per percent of people unemployed.</summary>
    public const double CrimeUnemploymentWeight = 0.5;

    /// <summary>Crime points per happiness point below HappinessBase (spec 055 D2).</summary>
    public const double CrimeUnhappinessWeight = 0.3;

    /// <summary>People per crime point that city size adds.</summary>
    public const double CrimePeoplePerPoint = 100;

    /// <summary>The most crime points city size adds.</summary>
    public const double CrimeSizeMax = 20;

    /// <summary>Happiness points lost per crime point. CrimePenalty x CrimeUnhappinessWeight must stay below 1 (spec 040 E2).</summary>
    public const double CrimePenalty = 0.2;

    /// <summary>Utility one police station uses a month (an essential building).</summary>
    public const double UtilityPerStation = 5;

    /// <summary>Utility one prison uses a month.</summary>
    public const double UtilityPerPrison = 8;

    /// <summary>What one fire station costs to build (spec 041).</summary>
    public const double FireStationCost = 2500;

    /// <summary>Monthly upkeep of one fire station, its fire trucks included.</summary>
    public const double FireStationUpkeep = 60;

    /// <summary>Fire trucks that come with one fire station.</summary>
    public const int TrucksPerStation = 2;

    /// <summary>Firefighters one fire truck needs to be on duty (a station has TrucksPerStation x FirefightersPerTruck jobs).</summary>
    public const int FirefightersPerTruck = 3;

    /// <summary>Utility one fire station uses a month (an essential building).</summary>
    public const double UtilityPerFireStation = 5;

    /// <summary>Happiness points lost per fire burning at the month step.</summary>
    public const double FireBurningPenalty = 2;

    /// <summary>The most happiness points fires can take away.</summary>
    public const double FirePenaltyMax = 20;

    /// <summary>Clock seconds of one emergency tick (spec 042 A2): incidents move in these steps, a whole number of them a month.</summary>
    public const double EmergencyTick = 0.5;

    /// <summary>Clock seconds a fire nobody fights takes to grow one stage, or to burn its house down at the last stage.</summary>
    public const double FireStageSeconds = 4;

    /// <summary>The highest stage of a fire.</summary>
    public const int FireMaxStage = 3;

    /// <summary>Chance in % that a fire spreads to each neighbouring house each time it grows.</summary>
    public const int FireSpreadChance = 20;

    /// <summary>Clock seconds before a sent fire truck leaves.</summary>
    public const double FireTurnoutSeconds = 0.5;

    /// <summary>Clock seconds a fire truck drives per cell of distance (straight line).</summary>
    public const double FireTruckSecondsPerCell = 0.25;

    /// <summary>Clock seconds of fighting per stage of a fire, at full capacity.</summary>
    public const double FireFightSeconds = 2;

    /// <summary>Happiness points lost per house burnt down in the last HouseLossMonths months.</summary>
    public const double HouseLostPenalty = 5;

    /// <summary>Month steps a burnt house weighs on happiness.</summary>
    public const int HouseLossMonths = 3;

    /// <summary>What one school (teaches BASIC) costs to build (spec 043).</summary>
    public const double BasicSchoolCost = 2000;

    /// <summary>Monthly upkeep of one school.</summary>
    public const double BasicSchoolUpkeep = 40;

    /// <summary>What one high school (teaches MIDDLE) costs to build.</summary>
    public const double HighSchoolCost = 3000;

    /// <summary>Monthly upkeep of one high school.</summary>
    public const double HighSchoolUpkeep = 60;

    /// <summary>What one university (teaches ADVANCED) costs to build.</summary>
    public const double UniversityCost = 5000;

    /// <summary>Monthly upkeep of one university.</summary>
    public const double UniversityUpkeep = 100;

    /// <summary>Utility one school uses a month.</summary>
    public const double UtilityPerBasicSchool = 4;

    /// <summary>Utility one high school uses a month.</summary>
    public const double UtilityPerHighSchool = 5;

    /// <summary>Utility one university uses a month.</summary>
    public const double UtilityPerUniversity = 8;

    /// <summary>What one research centre costs to build (spec 060).</summary>
    public const double ResearchCentreCost = 6000;

    /// <summary>Spec 060 B: % more revenue per office and high-tech worker while a research centre stands, at full capacity. Centres do not stack.</summary>
    public const double ResearchBonus = 10;

    /// <summary>Monthly upkeep of one research centre.</summary>
    public const double ResearchCentreUpkeep = 100;

    /// <summary>Utility one research centre uses a month.</summary>
    public const double UtilityPerResearchCentre = 8;

    /// <summary>Teacher jobs of one school, at every level. Teachers earn ServiceSalary (D-126).</summary>
    public const int TeachersPerSchool = 3;

    /// <summary>Seats one teacher gives.</summary>
    public const int StudentsPerTeacher = 10;

    /// <summary>Cells a school reaches (the coverage circle of spec 056, Telecom's): houses farther away do not count.</summary>
    public const int SchoolRadius = 5;

    /// <summary>Months a basic course takes.</summary>
    public const int BasicStudyMonths = 3;

    /// <summary>Months a middle course takes.</summary>
    public const int MiddleStudyMonths = 6;

    /// <summary>Months an advanced course takes.</summary>
    public const int AdvancedStudyMonths = 12;

    /// <summary>What one bus stop costs to build (spec 045).</summary>
    public const double BusStopCost = 200;

    /// <summary>Monthly upkeep of one bus stop.</summary>
    public const double BusStopUpkeep = 5;

    /// <summary>What one metro station costs to build.</summary>
    public const double MetroStationCost = 2000;

    /// <summary>Monthly upkeep of one metro station.</summary>
    public const double MetroStationUpkeep = 40;

    /// <summary>How far a bus stop reaches, in grid cells, from its corner to a cell's centre.</summary>
    public const int BusStopRadius = 3;

    /// <summary>How far a metro station reaches, in grid cells, from its corner to a cell's centre.</summary>
    public const int MetroStationRadius = 6;

    /// <summary>Utility one bus stop uses a month.</summary>
    public const double UtilityPerBusStop = 1;

    /// <summary>Utility one metro station uses a month.</summary>
    public const double UtilityPerMetroStation = 5;

    /// <summary>Happiness points full transit coverage gives at full utility supply, once transit is a need; a city with no transit loses them (spec 055 B2).</summary>
    public const double TransportMaxBonus = 10;

    /// <summary>What one park costs to build (spec 046). D-112: every leisure type has the park's values.</summary>
    public const double ParkCost = 1500;

    /// <summary>Monthly upkeep of one park.</summary>
    public const double ParkUpkeep = 20;

    /// <summary>What one sports court costs to build.</summary>
    public const double SportsCourtCost = 1500;

    /// <summary>Monthly upkeep of one sports court.</summary>
    public const double SportsCourtUpkeep = 20;

    /// <summary>What one plaza costs to build.</summary>
    public const double PlazaCost = 1500;

    /// <summary>Monthly upkeep of one plaza.</summary>
    public const double PlazaUpkeep = 20;

    /// <summary>How far a park reaches, in grid cells, from its cell's centre.</summary>
    public const int ParkRadius = 5;

    /// <summary>How far a sports court reaches, in grid cells.</summary>
    public const int SportsCourtRadius = 5;

    /// <summary>How far a plaza reaches, in grid cells.</summary>
    public const int PlazaRadius = 5;

    /// <summary>Utility one park uses a month.</summary>
    public const double UtilityPerPark = 3;

    /// <summary>Utility one sports court uses a month.</summary>
    public const double UtilityPerSportsCourt = 3;

    /// <summary>Utility one plaza uses a month.</summary>
    public const double UtilityPerPlaza = 3;

    /// <summary>Happiness points full leisure coverage gives at full utility supply, once leisure is a need; a city with no leisure loses them (spec 055 B2).</summary>
    public const double LeisureMaxBonus = 20;

    /// <summary>Air pollution one workshop makes a month at full capacity (spec 047, D-120: in proportion to Industry.capacity).</summary>
    public const double AirPerWorkshop = 5;

    /// <summary>Water pollution one workshop makes a month at full capacity.</summary>
    public const double WaterPerWorkshop = 4;

    /// <summary>Water pollution (sewage) one person makes a month (D-120).</summary>
    public const double WaterPerPerson = 0.04;

    /// <summary>Pollution points nature takes out of the air and of the water each month (D-121).</summary>
    public const double NatureCleaning = 5;

    /// <summary>Air pollution points one leisure place takes out a month, whatever the utility supply (D-121).</summary>
    public const double LeisureAirCleaning = 2;

    /// <summary>Pollution points one cleaning station takes out of the air and of the water each month at full capacity.</summary>
    public const double CleaningPerStation = 15;

    /// <summary>Percentage of people falling ill added per air quality point lost.</summary>
    public const double SicknessPerAirPoint = 0.02;

    /// <summary>Percentage of people falling ill added per water quality point lost.</summary>
    public const double SicknessPerWaterPoint = 0.02;

    /// <summary>What one cleaning station costs to build.</summary>
    public const double CleaningStationCost = 2500;

    /// <summary>Monthly upkeep of one cleaning station.</summary>
    public const double CleaningStationUpkeep = 40;

    /// <summary>Utility one cleaning station uses a month.</summary>
    public const double UtilityPerCleaningStation = 6;

    /// <summary>Day visitors one inhabitant draws a month (spec 048).</summary>
    public const double OrganicTouristsPerPerson = 0.05;

    /// <summary>Tourists one attraction draws a month at full capacity.</summary>
    public const int TouristsPerAttraction = 15;

    /// <summary>Beds one hotel gives at full capacity.</summary>
    public const int BedsPerHotel = 20;

    /// <summary>Money one tourist spends a month, into the city's income untaxed.</summary>
    public const double SpendPerTourist = 20;

    /// <summary>Campaign money per tourist a month: a campaign of value v brings floor(v / this) in its first month.</summary>
    public const double CampaignCostPerTourist = 60;

    /// <summary>Month steps a campaign runs.</summary>
    public const int CampaignMonths = 6;

    /// <summary>Percentage of tourists to the population before happiness suffers.</summary>
    public const double CrowdingThreshold = 25;

    /// <summary>Happiness points lost per crowding point above the threshold.</summary>
    public const double CrowdingPenaltyPerPoint = 0.5;

    /// <summary>The most happiness points crowding can take (reached at 45 % crowding).</summary>
    public const double CrowdingMaxPenalty = 10;

    /// <summary>What one attraction costs to build.</summary>
    public const double AttractionCost = 2000;

    /// <summary>Monthly upkeep of one attraction.</summary>
    public const double AttractionUpkeep = 30;

    /// <summary>What one hotel costs to build.</summary>
    public const double HotelCost = 1500;

    /// <summary>Monthly upkeep of one hotel.</summary>
    public const double HotelUpkeep = 20;

    /// <summary>Utility one attraction uses a month.</summary>
    public const double UtilityPerAttraction = 4;

    /// <summary>Utility one hotel uses a month.</summary>
    public const double UtilityPerHotel = 3;

    /// <summary>Percent more day visitors at full leisure coverage (D-123).</summary>
    public const double OrganicLeisureBonus = 50;

    /// <summary>Percent more day visitors at full transit coverage (D-123).</summary>
    public const double OrganicTransportBonus = 25;

    /// <summary>Crime index above which day visitors fall, one percent per point.</summary>
    public const double OrganicCrimeThreshold = 50;

    /// <summary>The largest percentage of day visitors crime can keep away.</summary>
    public const double OrganicCrimeMaxCut = 50;

    /// <summary>Tourists one attraction draws a month at full capacity near a leisure place or a stop.</summary>
    public const int TouristsPerAttractionNearby = 20;

    /// <summary>How near (in 20 m cells) a leisure place or a stop must be for the attraction bonus.</summary>
    public const int AttractionBonusReach = 5;

    // Spec 049 table E: natural events.

    /// <summary>Percent chance per month step that an earthquake is forecast for the next one (user).</summary>
    public const int EarthquakeChance = 1;

    /// <summary>Strength levels of an earthquake, drawn evenly from 1 (user).</summary>
    public const int EarthquakeStrengthMax = 3;

    /// <summary>Percent of the standing buildings that collapse, per strength level (3, 6, 9 %).</summary>
    public const int EarthquakeCollapsePerStrength = 3;

    /// <summary>Buildings that collapse at least, whenever one stands.</summary>
    public const int EarthquakeMinCollapses = 1;

    /// <summary>Fires an earthquake starts, per strength level (1, 2, 3).</summary>
    public const int EarthquakeFiresPerStrength = 1;

    /// <summary>Percent of the population joining the health queue, per strength level (1, 2, 3 %) (user, D-124).</summary>
    public const int EarthquakeInjuredPerStrength = 1;

    /// <summary>Demand points per collapsed building of the type (user).</summary>
    public const double EarthquakeDemandSpike = 10;

    /// <summary>Percent of the tourists kept away the month it strikes, per strength level (25, 50, 75 %) (user, D-124).</summary>
    public const int EarthquakeTourismCutPerStrength = 25;

    /// <summary>Month steps for tourism to recover, in equal steps (user).</summary>
    public const int EarthquakeTourismMonths = 6;

    // Spec 050 table H: industry tiers (D-101, D-127).

    /// <summary>Goods of the tier below one intermediate or high-tech good is made from.</summary>
    public const double InputPerItem = 1;

    /// <summary>Intermediate goods one person buys a month.</summary>
    public const double IntermediateBoughtPerPerson = 0.1;

    /// <summary>High-tech goods one person buys a month.</summary>
    public const double HighTechBoughtPerPerson = 0.05;

    /// <summary>Money a shop makes for one intermediate good sold.</summary>
    public const double IntermediateItemPrice = 300;

    /// <summary>Money a shop makes for one high-tech good sold.</summary>
    public const double HighTechItemPrice = 600;

    /// <summary>Money per intermediate good exported: the start of Economy.intermediate_export_price.</summary>
    public const double IntermediateExportPrice = 120;

    /// <summary>Money per high-tech good exported: the start of Economy.high_tech_export_price.</summary>
    public const double HighTechExportPrice = 300;

    /// <summary>Money an intermediate workshop worker makes a month (D-127).</summary>
    public const double IntermediateRevenuePerWorker = 185;

    /// <summary>Money a high-tech workshop worker makes a month (D-127, as offices).</summary>
    public const double HighTechRevenuePerWorker = 250;

    /// <summary>Money an intermediate workshop worker earns a month: their part of the housing tax base (D-127).</summary>
    public const double IntermediateSalary = 150;

    /// <summary>Money a high-tech workshop worker earns a month: their part of the housing tax base (D-127).</summary>
    public const double HighTechSalary = 200;

    /// <summary>What one intermediate workshop costs to build (D-127).</summary>
    public const double IntermediateIndustryCost = 2250;

    /// <summary>What one high-tech workshop costs to build (D-127).</summary>
    public const double HighTechIndustryCost = 3000;

    // Spec 051 table D: foreign events (D-102).

    /// <summary>Percent up in a boom, down in a recession, for prices and tourists; the other way for newcomers (user).</summary>
    public const int WorldEconomySwing = 30;

    /// <summary>Month steps between two draws of the world economy's phase (user: yearly).</summary>
    public const int WorldEconomyMonths = 12;

    /// <summary>Percent chance that the yearly draw gives a boom (user).</summary>
    public const int WorldEconomyBoomChance = 25;

    /// <summary>Percent chance that the yearly draw gives a recession; the rest is normal (user).</summary>
    public const int WorldEconomyRecessionChance = 25;

    // Spec 052 table D and its D-123 amendment: internal events (D-103, D-123).

    /// <summary>Percent chance per month step of a crisis being announced, when none runs or is announced (user: low).</summary>
    public const int CrisisChance = 2;

    /// <summary>Percent less work for shops, workshops and offices in a crisis's first month (user).</summary>
    public const int CrisisCut = 30;

    /// <summary>Month steps a crisis lasts, fading in equal steps.</summary>
    public const int CrisisMonths = 6;

    /// <summary>Percent chance per month step of an outbreak being announced, when none runs or is announced (user: low).</summary>
    public const int OutbreakChance = 3;

    /// <summary>Percentage points added to Health.demand in an outbreak's first month (user).</summary>
    public const int OutbreakSickness = 5;

    /// <summary>Month steps an outbreak lasts, fading in equal steps.</summary>
    public const int OutbreakMonths = 3;

    /// <summary>Percent fewer tourists in an outbreak's first month, fading with it (D-123).</summary>
    public const int OutbreakTourismCut = 30;

    /// <summary>Percent chance per month step of a festival being announced, when none takes place or is announced (D-123).</summary>
    public const int FestivalChance = 3;

    /// <summary>Percent more tourists during a festival (D-123).</summary>
    public const int FestivalTourismBonus = 50;

    // Spec 058 A6: the energy crisis abroad (D-117).

    /// <summary>Percent chance per month step of an energy crisis being announced, when none runs or is announced (user).</summary>
    public const int EnergyCrisisChance = 1;

    /// <summary>Month steps an energy crisis lasts (user).</summary>
    public const int EnergyCrisisMonths = 6;

    /// <summary>Percentage applied to the utility import price during an energy crisis (user: doubles it).</summary>
    public const int EnergyCrisisImportFactor = 200;

    /// <summary>Happiness a city rests at with no need appeared and nothing wrong (spec 055 B1).</summary>
    public const double HappinessBase = 50;

    /// <summary>Share of the gap to its target that happiness closes each month (spec 055 B3).</summary>
    public const double HappinessResponse = 0.5;

    /// <summary>A new happiness this close to its target, or closer, becomes the target (spec 055 B3).</summary>
    public const double HappinessSnap = 0.1;

    /// <summary>Population at which the health need appears (spec 055 A1).</summary>
    public const int NeedHealthAt = 150;

    /// <summary>Population at which the security need appears.</summary>
    public const int NeedSecurityAt = 300;

    /// <summary>Population at which the transport need appears.</summary>
    public const int NeedTransportAt = 500;

    /// <summary>Population at which the telecom need appears.</summary>
    public const int NeedTelecomAt = 800;

    /// <summary>Population at which the leisure need appears.</summary>
    public const int NeedLeisureAt = 1200;

    /// <summary>Month steps for a need's happiness term to reach its full weight (spec 055 A5).</summary>
    public const int NeedRampMonths = 6;

    /// <summary>Happiness points when health is a need and nobody waits for care (spec 055 B5).</summary>
    public const double HealthHappinessBonus = 5;

    /// <summary>Happiness points when security is a need and last month's crime is below SecurityBonusCrimeBelow (spec 055 B5).</summary>
    public const double SecurityHappinessBonus = 5;

    /// <summary>Crime index below which security adds its happiness bonus.</summary>
    public const double SecurityBonusCrimeBelow = 10;

    /// <summary>Happiness points per point of education_level (spec 055 B6).</summary>
    public const double EducationHappinessPerPoint = 0.1;

    /// <summary>The deep-debt line, money: a month that ends with the budget below it counts toward failure (spec 068 A1).</summary>
    public const double DebtLimit = -5000;

    /// <summary>Month steps in a row ending below DebtLimit that make the city fail (spec 068 A1).</summary>
    public const int DebtFailMonths = 6;

    /// <summary>Percent chance per house per month that it catches fire by chance (spec 057, user).</summary>
    public const double FireChancePerHouse = 0.5;

    /// <summary>Percent chance per house per month while a city that has had a plant is short of utility (spec 057, D-118).</summary>
    public const double FireChancePerHouseShortage = 1;

    /// <summary>Utilities.supply below which a city that has had a plant is short, for chance fires (spec 057, D-122).</summary>
    public const double FireShortageSupplyBelow = 50;

    /// <summary>Upper limit of the chance fire draw; the limit itself means no fire (spec 057).</summary>
    public const int FireDrawMax = 1_000_000;

    /// <summary>Percent of the people who are children: they never work and only study at basic schools (spec 061, user).</summary>
    public const int ChildShare = 20;
}
