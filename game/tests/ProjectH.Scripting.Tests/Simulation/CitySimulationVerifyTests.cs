using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 016, added in VERIFY: rules of the spec (and docs/modules.md sections 4 and 7) that no AC example reaches.
/// Same conventions as <see cref="CitySimulationTests"/>: scripted lowest-limit random source, money within 0.001.
/// </summary>
public class CitySimulationVerifyTests
{
    /// <summary>
    /// Every draw gets its lower limit, except Q3's earthquake chance (restated by spec 049, its note for the qa-agent: the
    /// one draw from 1 to 100 these cities ask, after the health draws, is answered 100, so no earthquake is forecast).
    /// </summary>
    private sealed class LowestRandom : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => (minInclusive, maxInclusive) == (1, 100) ? 100 : minInclusive;
    }

    private static CityState Step(CityState city)
    {
        Utility.OrderConsumption(city); // Spec 035 AC-18: the city has the utility it needs.
        new CitySimulation(new LowestRandom()).Step(city);
        return city;
    }

    /// <summary>
    /// M6 "Stock above storage is exported" with shops still standing, and M11 "Commercial demand = min(100, …)":
    /// stock 400 in 1 shop (storage 300) exports 100, the 20 produced do not fit either, so 120 are exported against a
    /// production of 20 and the demand stops at 100.
    /// </summary>
    [Fact]
    public void AC4_M6_stock_above_a_smaller_storage_is_exported_and_commercial_demand_stops_at_100()
    {
        var city = Step(City.Make(city =>
        {
            city.Population.Count = 20;
            city.Housing.BuildingCount = 4;
            city.Commercial.BuildingCount = 1;
            city.Commercial.Stock = 400;
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 20;
        }));

        Assert.Equal(300, city.Commercial.Stock);
        // Changed by spec 061 (B2): 4 of the 20 people are children, so 16 workers make 16 and 116 are exported (was 20 and 120).
        Assert.Equal(16 * 120 + 116 * 50, city.Industry.Revenue, 3);
        // Spec 023: the export share is still capped at 100 (the target); the demand eases halfway from 0 to it.
        Assert.Equal(50, city.Commercial.Demand, 3);
    }

    /// <summary>
    /// M7: the housing tax base is employed × Salary, and employed includes health staff (docs/modules.md 4.2);
    /// hospital upkeep is in the maintenance cost. City B with 1 hospital and 3 staff, all taxes 10:
    /// employed 20 + 4 + 3 = 27, tax 270 + 240 + 300 = 810, maintenance 180 + 100 = 280, budget 1000 + 810 − 280.
    /// </summary>
    [Fact]
    public void AC1_M7_health_staff_pay_housing_tax_and_hospitals_cost_upkeep()
    {
        var city = Step(City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Commercial.BuildingCount = 1;
            city.Industry.BuildingCount = 2;
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 3;
            city.Economy.HousingTaxRate = 10;
            city.Economy.CommercialTaxRate = 10;
            city.Economy.IndustryTaxRate = 10;
            city.Economy.Budget = 1000;
        }));

        Assert.Equal(3, city.Health.StaffCount);
        Assert.Equal(810, city.Economy.TaxRevenue, 3);
        Assert.Equal(280, city.Economy.MaintenanceCost, 3);
        // Restated by spec 048 (B5): the 100 people bring 5 day visitors, 100 of untaxed tourism revenue (1530 before).
        // Changed by spec 059 (B1): the 3 health staff earn ServiceSalary, 300 more expenses (1630 before). The one patient of
        // the lowest draws is cured at once, so nobody is off work and the tax holds.
        Assert.Equal(1330, city.Economy.Budget, 3);
        // Changed by spec 061 (B3): 27 workers of the 80 adults (was 27 of 100).
        Assert.Equal(33.75, city.Population.EmploymentRate, 3);
    }
}
