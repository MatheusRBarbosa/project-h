using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 023 (demand eases down after expand()): AC-1 to AC-9 on the public contract <see cref="CitySimulation"/>,
/// <see cref="Tuning"/> and <see cref="CityModules.Describe(string, string)"/>.
///
/// As the spec says: every criterion calls <c>new CitySimulation(random).Step(city)</c> with the scripted random source of
/// spec 019 (always the lower limit). Every value not named is 0. When a criterion steps more than once, Population.Count
/// and Population.Growth are set back to the given values before each step; demands are not set back.
/// Tests named AC&lt;n&gt;_R&lt;k&gt;_… check a sentence of rule R&lt;k&gt; with numbers the criterion does not use.
/// The changed values of specs 016 and 019 are in CitySimulationTests, CitySimulationVerifyTests and PopulationGrowthTests.
/// </summary>
public class DemandEasesTests
{
    private const double Tolerance = 0.001;

    /// <summary>
    /// Every draw gets its lower limit, except Q3's earthquake chance (restated by spec 049, its note for the qa-agent: the
    /// one draw from 1 to 100 these cities ask, after the health draws, is answered 100, so no earthquake is forecast).
    /// </summary>
    private sealed class LowestRandom : IRandomSource
    {
        // Changed by spec 057 (its note for the qa-agent): the chance fire draw of every emergency tick (1 to FireDrawMax,
        // 1,000,000) is answered with its upper limit, so no fire starts by chance and every expected value holds.
        public int Next(int minInclusive, int maxInclusive)
            => (minInclusive, maxInclusive) is (1, 100) or (1, 1_000_000) ? maxInclusive : minInclusive;
    }

    /// <summary>Steps the city <paramref name="steps"/> times, setting Count and Growth back before each step, and returns what <paramref name="read"/> gives after each.</summary>
    private static double[] Steps(CityState city, int steps, int count, int growth, Func<CityState, double> read)
    {
        var simulation = new CitySimulation(new LowestRandom());
        var values = new double[steps];
        for (var step = 0; step < steps; step++)
        {
            city.Population.Count = count;
            city.Population.Growth = growth;
            Utility.OrderConsumption(city); // Spec 035 AC-18
            simulation.Step(city);
            values[step] = read(city);
        }

        return values;
    }

    // Spec 035 AC-18: the city has the utility it needs.
    private static void Step(CityState city) => new CitySimulation(new LowestRandom()).Step(Utility.OrderConsumption(city));

    private static void ShouldRead(double[] expected, double[] actual, string what)
    {
        var same = expected.Length == actual.Length && expected.Zip(actual).All(pair => Math.Abs(pair.First - pair.Second) <= Tolerance);
        Assert.True(same,
            $"{what}: expected {string.Join(", ", expected.Select(Show))}, got {string.Join(", ", actual.Select(Show))}.");
    }

    private static string Show(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    // ---- AC-1 Easing (R5) ----

    [Fact]
    public void AC1_toward_a_target_of_100_housing_demand_reads_50_75_88_94_97_99_100()
    {
        var city = City.Make(city =>
        {
            city.Housing.BuildingCount = 0;
            city.Housing.Demand = 0;
        });

        ShouldRead([50, 75, 88, 94, 97, 99, 100], Steps(city, 7, count: 0, growth: 5, c => c.Housing.Demand),
            "AC-1: Housing Demand 0, no houses, Growth 5 each month, after each of seven steps");
    }

    [Fact]
    public void AC1_toward_a_target_of_0_housing_demand_reads_50_25_12_6_3_1_0()
    {
        var city = City.Make(city => city.Housing.Demand = 100);

        ShouldRead([50, 25, 12, 6, 3, 1, 0], Steps(city, 7, count: 0, growth: 0, c => c.Housing.Demand),
            "AC-1: Housing Demand 100, Growth 0 each month, after each of seven steps");
    }

    // ---- AC-2 Out-of-range or fractional starting demand ----

    [Theory]
    [InlineData(150, 0, 50)]
    [InlineData(10.4, 0, 5)]
    [InlineData(-20, 5, 50)]
    public void AC2_the_starting_demand_is_clamped_and_rounded(double start, int growth, double expected)
    {
        var city = City.Make(city =>
        {
            city.Housing.Demand = start;
            city.Population.Growth = growth;
        });

        Step(city);

        Assert.True(Math.Abs(city.Housing.Demand - expected) <= Tolerance,
            $"AC-2: Housing Demand {Show(start)}, Growth {growth}, no houses, after one step: expected {Show(expected)}, got {Show(city.Housing.Demand)}.");
    }

    // ---- AC-3 More houses, less demand (R2) ----

    [Theory]
    [InlineData(20, 100, 100)]
    [InlineData(21, 105, 75)]
    [InlineData(22, 110, 50)]
    public void AC3_more_houses_less_housing_demand(int houses, int countAfter, double demandAfter)
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 100;
            city.Population.Growth = 10;
            city.Housing.Demand = 100;
            city.Housing.BuildingCount = houses;
        });

        Step(city);

        Assert.True(city.Population.Count == countAfter && Math.Abs(city.Housing.Demand - demandAfter) <= Tolerance,
            $"AC-3: Count 100, Growth 10, Housing Demand 100, {houses} houses, after one step: expected Count {countAfter} and Housing Demand {Show(demandAfter)}, got {city.Population.Count} and {Show(city.Housing.Demand)}.");
    }

    // ---- AC-4 expand() lowers housing demand from the next month (R6) ----

    [Fact]
    public void AC4_expand_changes_no_demand_at_once_and_lowers_housing_demand_at_the_next_step()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 100;
            city.Population.Growth = 10;
            city.Housing.BuildingCount = 20;
            city.Housing.Demand = 100;
            city.Economy.Budget = 10000;
        });

        Script.Run(Script.Listing("import Housing", "Housing.expand()", "Housing.expand()", "print(Housing.demand)"),
                City.Options(city), "023 AC-4")
            .ShouldSucceedPrinting("100");
        Assert.Equal(22, city.Housing.BuildingCount);

        Step(city);

        Assert.True(Math.Abs(city.Housing.Demand - 50) <= Tolerance, $"AC-4: after the step, Housing Demand is {Show(city.Housing.Demand)}; expected 50.");
    }

    /// <summary>R6: "expand() and contract() change nothing in any demand at once", for all three modules.</summary>
    [Fact]
    public void AC4_R6_expand_and_contract_leave_every_demand_as_it_was()
    {
        var city = City.Make(city =>
        {
            city.Housing.BuildingCount = 2;
            city.Commercial.BuildingCount = 2;
            city.Industry.BuildingCount = 2;
            city.Housing.Demand = 40;
            city.Commercial.Demand = 25;
            city.Industry.Demand = 18;
            city.Economy.Budget = 10000;
        });

        Script.Run(Script.Listing(
                    "import Housing", "import Commercial", "import Industry",
                    "Housing.expand()", "Commercial.expand()", "Industry.expand()",
                    "Housing.contract()", "Housing.contract()", "Commercial.contract()", "Industry.contract()", "Industry.contract()",
                    "print(Housing.demand, Commercial.demand, Industry.demand)"),
                City.Options(city), "023 R6")
            .ShouldSucceedPrinting("40 25 18");
        Assert.Equal([40.0, 25.0, 18.0], [city.Housing.Demand, city.Commercial.Demand, city.Industry.Demand]);
    }

    // ---- AC-5 A new shop fills with workers (R3) ----

    private static CityState ShopCity(int shops) => City.Make(city =>
    {
        city.Population.Count = 100;
        city.Housing.BuildingCount = 20;
        city.Commercial.BuildingCount = shops;
        city.Commercial.Jobs = 0;
        city.Commercial.Stock = 0;
        city.Commercial.Demand = 100;
        city.Industry.BuildingCount = 0;
    });

    [Fact]
    public void AC5_a_new_shop_hires_and_commercial_demand_eases_60_30_15_7()
    {
        var city = ShopCity(1);
        var jobs = new List<double>();

        var demand = Steps(city, 4, count: 100, growth: 0, c =>
        {
            jobs.Add(c.Commercial.Jobs);
            return c.Commercial.Demand;
        });

        ShouldRead([4, 8, 10, 10], jobs.ToArray(), "AC-5: Commercial.Jobs after each of four steps");
        ShouldRead([60, 30, 15, 7], demand, "AC-5: Commercial.Demand after each of four steps");
    }

    [Fact]
    public void AC5_with_no_shop_commercial_demand_stays_100()
        => ShouldRead([100, 100, 100, 100], Steps(ShopCity(0), 4, count: 100, growth: 0, c => c.Commercial.Demand),
            "AC-5: the same city with no shop, Commercial.Demand after each of four steps");

    // ---- AC-6 A new factory fills with workers (R4) ----

    private static CityState FactoryCity(int factories) => City.Make(city =>
    {
        city.Population.Count = 40;
        city.Housing.BuildingCount = 8;
        city.Industry.BuildingCount = factories;
        city.Industry.Jobs = 0;
        city.Industry.Demand = 100;
        city.Commercial.BuildingCount = 0;
    });

    [Fact]
    public void AC6_a_new_factory_hires_and_industry_demand_eases_84_61_49_43()
    {
        var city = FactoryCity(1);
        var jobs = new List<double>();
        var employment = new List<double>();

        var demand = Steps(city, 4, count: 40, growth: 0, c =>
        {
            jobs.Add(c.Industry.Jobs);
            employment.Add(c.Population.EmploymentRate);
            return c.Industry.Demand;
        });

        ShouldRead([10, 20, 20, 20], jobs.ToArray(), "AC-6: Industry.Jobs after each of four steps");
        // Changed by spec 061 (B3): over the 32 adults of the 40 people (was 25, 50, 50, 50).
        ShouldRead([31.25, 62.5, 62.5, 62.5], employment.ToArray(), "AC-6: Population.EmploymentRate after each of four steps");
        // Changed by spec 061 (B5): the targets are 100 x (32 - jobs) / 32 = 69, 38, 38, 38 (was 75, 50, 50, 50), so the demand
        // eases 84, 61, 49, 43 (was 87, 68, 59, 54). Renamed after them.
        ShouldRead([84, 61, 49, 43], demand, "AC-6: Industry.Demand after each of four steps");
    }

    [Fact]
    public void AC6_with_no_factory_industry_demand_stays_100()
        => ShouldRead([100, 100, 100, 100], Steps(FactoryCity(0), 4, count: 40, growth: 0, c => c.Industry.Demand),
            "AC-6: the same city with no factory, Industry.Demand after each of four steps");

    // ---- AC-7 Exported goods still count (R3) ----

    [Fact]
    public void AC7_with_no_shops_everything_exported_commercial_demand_goes_to_50()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 20;
            city.Housing.BuildingCount = 4;
            city.Commercial.BuildingCount = 0;
            city.Commercial.Stock = 0;
            city.Commercial.Demand = 0;
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 20;
            city.Economy.HousingTaxRate = 10;
            city.Economy.CommercialTaxRate = 10;
            city.Economy.IndustryTaxRate = 10;
        });

        Step(city);

        Assert.True(Math.Abs(city.Commercial.Demand - 50) <= Tolerance, $"AC-7: Commercial.Demand is {Show(city.Commercial.Demand)}; expected 50.");
    }

    /// <summary>
    /// R3: the target is the larger of the two shares. Shops with workers enough to serve everyone, but no room for what
    /// industry makes: Count 20 (wanted 10), one shop with 10 workers (can sell 100), stock 300 (full), one factory with 10
    /// workers (nobody else is out of work, so it hires no one): the 10 made are all exported, so the export share is 100 and
    /// the unserved share 0: target 100, demand 50.
    /// </summary>
    [Fact]
    public void AC7_R3_the_export_share_counts_when_every_shopper_is_served()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 20;
            city.Housing.BuildingCount = 4;
            city.Commercial.BuildingCount = 1;
            city.Commercial.Jobs = 10;
            city.Commercial.Stock = 300;
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 10;
        });

        Step(city);

        Assert.True(Math.Abs(city.Commercial.Demand - 50) <= Tolerance, $"R3: Commercial.Demand is {Show(city.Commercial.Demand)}; expected 50 (target 100, the export share).");
    }

    // ---- Rules beyond the criteria's numbers ----

    /// <summary>
    /// R2: "free = places − Population.count, never below 0". Count 12 in 1 house (5 places) with a forecast of 5: no
    /// place is free, all 5 are turned away: target 100, demand 50 from 0.
    /// </summary>
    [Fact]
    public void Rule_R2_free_places_never_go_below_0()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 12;
            city.Population.Growth = 5;
            city.Housing.BuildingCount = 1;
        });

        Step(city);

        Assert.True(Math.Abs(city.Housing.Demand - 50) <= Tolerance, $"R2: Housing.Demand is {Show(city.Housing.Demand)}; expected 50.");
    }

    /// <summary>
    /// R5 steps 1 and 4: the target is rounded and the demand is a whole number. Count 30 in 6 houses, one factory with 10
    /// workers that hires to 20: employment 66.67 %, unemployment 33.33 %, the goods are exported (no shops), so the
    /// industry target is 33.33, rounded to 33; from 0 the move is round(16.5) = 17.
    /// Changed by spec 061 (B5): 6 of the 30 are children, so the target is 100 x (24 - 20) / 24 = 16.67, rounded to 17;
    /// from 0 the move is round(8.5) = 9, still a half rounded away from zero.
    /// </summary>
    [Fact]
    public void Rule_R5_the_target_is_rounded_and_the_demand_is_a_whole_number()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 30;
            city.Housing.BuildingCount = 6;
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 10;
        });

        Step(city);

        Assert.Equal(20, city.Industry.Jobs);
        Assert.Equal(9, city.Industry.Demand); // changed by spec 061 (B5): was 17
        foreach (var demand in new[] { city.Housing.Demand, city.Commercial.Demand, city.Industry.Demand })
        {
            Assert.Equal(Math.Round(demand), demand);
        }
    }

    /// <summary>
    /// R1: "Health demand is not changed": it is still the share of people falling ill, the lower limit here (1). Changed by
    /// spec 055 (C1): the health need is set by the host, since before it the demand reads 0.
    /// </summary>
    [Fact]
    public void Rule_R1_health_demand_is_not_eased()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Health.Demand = 80;
            city.Needs.Health = true;
            city.Needs.HealthMonths = 6;
        });

        Step(city);

        Assert.Equal(Tuning.HealthDemandMin, city.Health.Demand);
    }

    // ---- AC-8 Tuning ----

    [Fact]
    public void AC8_Tuning_DemandResponse_is_0_5()
    {
        var field = typeof(Tuning).GetField("DemandResponse", BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, "Tuning has no public static field DemandResponse (spec 023 R7: 0.5).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, "Tuning.DemandResponse is not a const field.");
        Assert.Equal(0.5, Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture));
    }

    // ---- AC-9 Descriptions ----

    [Theory]
    [InlineData("Housing", "How much the city needs new houses, 0 to 100. High when newcomers find no home; it eases as houses are built.")]
    [InlineData("Commercial", "How much the city wants new shops, 0 to 100. High when shops cannot serve everyone or have no room for goods.")]
    [InlineData("Industry", "Demand for basic workshops, from 0 to 100.")] // restated by spec 050 (G4)
    public void AC9_the_demand_descriptions_are_R8s_and_at_most_120_characters(string module, string text)
    {
        Assert.Equal(text, CityModules.Describe(module, "demand"));
        Assert.True(text.Length <= 120, $"{module}.demand's text is {text.Length} characters.");
    }
}
