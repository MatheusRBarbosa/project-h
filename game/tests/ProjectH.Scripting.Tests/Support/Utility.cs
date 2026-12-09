using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 035 (Utilities), AC-18 and its notes for the qa-agent: "every existing month-step test gives its expected values
/// once its city has Utilities.Ordered equal to its consumption before each Step and WASTE (supply 100, no plants, export
/// revenue 0)". The month-step tests of specs 016 to 019 and 023 call <see cref="OrderConsumption"/> right before every
/// CitySimulation.Step, so their cities are never short and never pay a cover (D-122), whatever the import price.
/// </summary>
public static class Utility
{
    /// <summary>Table G of spec 035, written here from the spec so the tests do not read the values under test.</summary>
    public const double PerHouse = 1;
    public const double PerShop = 3;
    public const double PerWorkshop = 6;
    public const double PerHospital = 10;
    public const double PlantOutput = 20;
    public const double PlantCost = 2000;
    public const double PlantUpkeep = 20;

    /// <summary>Spec 039 table H: utility one office uses a month (C2).</summary>
    public const double PerOffice = 4;

    /// <summary>Spec 040 table H: utility one police station and one prison use a month (F2).</summary>
    public const double PerStation = 5;
    public const double PerPrison = 8;

    /// <summary>Spec 041 table H: utility one fire station uses a month (F5).</summary>
    public const double PerFireStation = 5;

    /// <summary>Spec 043 table F: utility one school, high school and university use a month (D5).</summary>
    public const double PerBasicSchool = 4;
    public const double PerHighSchool = 5;
    public const double PerUniversity = 8;

    /// <summary>Spec 047 table E: utility one cleaning station uses a month (B4).</summary>
    public const double PerCleaningStation = 6;

    /// <summary>Spec 048 table E: utility one attraction and one hotel use a month (B4).</summary>
    public const double PerAttraction = 4;
    public const double PerHotel = 3;

    /// <summary>Spec 060 table D: utility one research centre uses a month (A5).</summary>
    public const double PerResearchCentre = 8;

    /// <summary>D1 step 1: what the city's buildings use in a month. Spec 039 C2 adds the offices, spec 040 F2 the police stations and prisons, spec 041 F5 the fire stations, spec 043 D5 the schools, spec 047 B4 the cleaning stations, spec 048 B4 the attractions and hotels, spec 050 F the intermediate and high-tech workshops, spec 060 A5 the research centres.</summary>
    public static double Consumption(CityState city)
        => city.Housing.BuildingCount * PerHouse
            + city.Commercial.BuildingCount * PerShop
            + city.Industry.BuildingCount * PerWorkshop
            + (city.Industry.IntermediateBuildingCount + city.Industry.HighTechBuildingCount) * PerWorkshop // restated by spec 050 (F): every tier uses a workshop's utility
            + city.Health.BuildingCount * PerHospital
            + city.Offices.BuildingCount * PerOffice // spec 039 C2
            + city.Security.BuildingCount * PerStation // spec 040 F2
            + city.Security.PrisonCount * PerPrison
            + city.Emergency.BuildingCount * PerFireStation // spec 041 F5
            + city.Education.BasicSchools * PerBasicSchool // spec 043 D5
            + city.Education.MiddleSchools * PerHighSchool
            + city.Education.AdvancedSchools * PerUniversity
            + city.Environment.BuildingCount * PerCleaningStation // spec 047 B4
            + city.Tourism.BuildingCount * PerAttraction // spec 048 B4
            + city.Tourism.HotelCount * PerHotel
            + Math.Max(0, city.Education.ResearchCentres) * PerResearchCentre; // changed by spec 060 (A5, "enough utility ... centres included"): a count below 0 counts as 0

    /// <summary>
    /// AC-18: Utilities.Ordered = the city's consumption (never below 0) and SurplusMode.Waste, set by the host before a
    /// Step. Returns the city.
    /// </summary>
    public static CityState OrderConsumption(CityState city)
    {
        city.Utilities.Ordered = Math.Max(0, Consumption(city));
        city.Utilities.SurplusMode = SurplusMode.Waste;
        return city;
    }
}
