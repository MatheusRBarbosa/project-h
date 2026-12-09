using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.NaturalEvents;

namespace ProjectH.Scripting.Tests.IndustryTiers;

// Spec 050, gaps found at VERIFY: rules of section B the criteria only check for one tier.
// - B3 (D-125) is checked by AC-21 for the intermediate tier only; the high-tech tier takes people the same way.
// - B4: "upper-tier workers are never moved"; no criterion has an upper tier short of people while the other one is staffed.

/// <summary>Spec 050 B3, B4: gap tests written at VERIFY.</summary>
public class IndustryTiersVerifyGapsTests
{
    private static CityState CityOf(int people, int middle, int advanced, Action<CityState> more)
        => City.Make(city =>
        {
            city.Population.Count = people;
            city.Population.Growth = 0;
            city.Housing.BuildingCount = people / 5;
            city.Education.Uneducated = people - middle - advanced;
            city.Education.MiddleEducated = middle;
            city.Education.AdvancedEducated = advanced;
            more(city);
        });

    private static void Step(CityState city)
    {
        city.Population.Growth = 0;
        Utility.OrderConsumption(city);
        new CitySimulation(new Draws()).Step(city);
    }

    private const string Jobs =
        "Industry.workers(IndustryTier.HIGH_TECH), Industry.workers(IndustryTier.INTERMEDIATE), Commercial.jobs, Industry.workers(IndustryTier.BASIC)";

    /// <summary>
    /// B3 (D-125) for the high-tech tier, as AC-21 for the intermediate one: 20 people, 4 houses, 1 H workshop with nobody,
    /// 1 shop with 10 workers and 1 B workshop with 10, AdvancedEducated 20, enough utility. Step 1: H hires
    /// min(20 free, 10 a workshop, pool 20, 0 + 10 + 10) = 10, all from the shop. Step 2: 10 more, from the basic workshop.
    /// </summary>
    [Fact]
    public void B3_high_tech_takes_its_hires_from_the_shops_then_from_the_basic_workshops()
    {
        // Changed by spec 061 (its "At RED" decision, B1): the 20 workers are the adults of 25 people (5 children at NONE).
        var city = CityOf(25, middle: 0, advanced: 20, more: c =>
        {
            c.Industry.HighTechBuildingCount = 1;
            c.Industry.BuildingCount = 1;
            c.Industry.Jobs = 10;
            c.Commercial.BuildingCount = 1;
            c.Commercial.Jobs = 10;
        });

        Step(city);
        new Expect("B3: 25 people (5 children), 1 H with nobody, 1 shop with 10, 1 B with 10, AdvancedEducated 20, after Step 1")
            .Reads(city, (Jobs, "10 0 0 10"))
            .Check();

        Step(city);
        new Expect("B3 after Step 2")
            .Reads(city, (Jobs, "20 0 0 0"))
            .Check();
    }

    /// <summary>
    /// B4: "upper-tier workers are never moved". 20 people, 4 houses, 1 H workshop with nobody and 1 I workshop with 20
    /// workers set by the host, AdvancedEducated 20, enough utility. B1 keeps the 20 intermediate jobs (pool 0 + 20 − 0 − 0).
    /// H hires min(20 free, 10, pool 20, 0 unemployed + 0 shop + 0 basic workers) = 0, so nobody leaves the intermediate
    /// workshop.
    /// </summary>
    [Fact]
    public void B4_high_tech_never_takes_people_from_the_intermediate_workshops()
    {
        // Changed by spec 061 (its "At RED" decision, B1): the 20 workers are the adults of 25 people (5 children at NONE).
        var city = CityOf(25, middle: 0, advanced: 20, more: c =>
        {
            c.Industry.HighTechBuildingCount = 1;
            c.Industry.IntermediateBuildingCount = 1;
            c.Industry.IntermediateJobs = 20;
        });

        Step(city);
        new Expect("B4: 25 people (5 children), 1 H with nobody, 1 I with 20, AdvancedEducated 20, after a Step")
            .Reads(city, (Jobs, "0 20 0 0"))
            .Check();
    }
}
