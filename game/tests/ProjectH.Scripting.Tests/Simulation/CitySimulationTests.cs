using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 016 (the month step: jobs, production, shops and money), "The step (Scripting)": AC-1 to AC-14, on the public
/// contract <see cref="CitySimulation"/>. Tuning (AC-15) is in TuningTests, SeededRandom (AC-16) in SeededRandomTests,
/// the script variables (AC-17, AC-18) in CityModules/EconomyVariablesTests, the Godot side in Game/MonthStepEconomyTests.
///
/// As the spec says: every criterion calls <c>new CitySimulation(random).Step(city)</c> with a scripted random source that,
/// if ever asked, returns its lower limit. Whole values are compared exactly, money and percentages within 0.001.
/// Every city has enough houses for its people, Population.Growth 0 and Health BaseCost, Budget 0 unless
/// the criterion says otherwise (changed by spec 059: HealthState.BaseSalary is gone, health staff earn ServiceSalary 100); when a criterion steps more than once, Population.Count and Growth are set back
/// before each step. Each test checks only the values its criterion names.
///
/// Restated by spec 048 (B5, its note for the qa-agent): every city with 20 people or more receives organic day visitors,
/// floor(count x 0.05), with no hotel, and Economy.income adds Tourism.revenue = 20 for each (untaxed). City B's 100 people
/// bring 5, so its income, profit and budget are 100 higher after each step (AC-1, AC-2, AC-9, AC-10); the 20 people of
/// AC-3 and AC-4 bring 1, so 20 higher. Their day visitors buy nothing: there is no stock or selling limit left for them.
/// </summary>
public class CitySimulationTests
{
    private const double Tolerance = 0.001;

    /// <summary>"A scripted random source that, if ever asked, returns its lower limit."</summary>
    /// <remarks>
    /// Every draw gets its lower limit, except Q3's earthquake chance (restated by spec 049, its note for the qa-agent: the
    /// one draw from 1 to 100 these cities ask, after the health draws, is answered 100, so no earthquake is forecast).
    /// </remarks>
    private sealed class LowestRandom : IRandomSource
    {
        // Changed by spec 057 (its note for the qa-agent): the chance fire draw of every emergency tick (1 to FireDrawMax,
        // 1,000,000) is answered with its upper limit, so no fire starts by chance and every expected value holds.
        public int Next(int minInclusive, int maxInclusive)
            => (minInclusive, maxInclusive) is (1, 100) or (1, 1_000_000) ? maxInclusive : minInclusive;
    }

    /// <summary>City B of the spec.</summary>
    private static CityState CityB(Action<CityState>? change = null) => City.Make(city =>
    {
        city.Population.Count = 100;
        city.Housing.BuildingCount = 20;
        city.Commercial.BuildingCount = 1;
        city.Commercial.Jobs = 0;
        city.Commercial.Stock = 0;
        city.Industry.BuildingCount = 2;
        city.Industry.Jobs = 0;
        city.Health.BuildingCount = 0;
        city.Health.StaffCount = 0;
        city.Economy.HousingTaxRate = 10;
        city.Economy.CommercialTaxRate = 10;
        city.Economy.IndustryTaxRate = 10;
        city.Economy.Budget = 1000;
        change?.Invoke(city);
    });

    private static void TaxRates(CityState city, double rate)
    {
        city.Economy.HousingTaxRate = rate;
        city.Economy.CommercialTaxRate = rate;
        city.Economy.IndustryTaxRate = rate;
    }

    /// <summary>One step on <paramref name="city"/> with a new simulation and the lowest-limit random source.</summary>
    private static CityState Step(CityState city)
    {
        Utility.OrderConsumption(city); // Spec 035 AC-18: the city has the utility it needs.
        new CitySimulation(new LowestRandom()).Step(city);
        return city;
    }

    /// <summary>Collects every mismatch of one criterion and fails once, listing them all.</summary>
    private sealed class Expectations(string when)
    {
        private readonly List<string> _problems = [];

        public Expectations Whole(string what, int actual, int expected)
        {
            if (actual != expected)
            {
                _problems.Add($"{what}: expected {expected}, got {actual}.");
            }

            return this;
        }

        public Expectations Number(string what, double actual, double expected)
        {
            if (!(Math.Abs(actual - expected) <= Tolerance))
            {
                _problems.Add($"{what}: expected {expected} (within {Tolerance}), got {actual}.");
            }

            return this;
        }

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }

    // ---- AC-1 ----

    [Fact]
    public void AC1_one_month_of_city_B()
    {
        var city = Step(CityB());

        new Expectations("City B after one step")
            .Whole("Industry.Jobs", city.Industry.Jobs, 20)
            .Whole("Commercial.Jobs", city.Commercial.Jobs, 4)
            .Number("Industry.Production", city.Industry.Production, 20)
            .Whole("Commercial.Stock", city.Commercial.Stock, 0)
            .Number("Commercial.Revenue", city.Commercial.Revenue, 3000)
            .Number("Industry.Revenue", city.Industry.Revenue, 2400)
            .Number("Economy.TaxRevenue", city.Economy.TaxRevenue, 780)
            .Number("Economy.Income (restated by spec 048: 780 + 5 day visitors x 20)", city.Economy.Income, 880)
            .Number("Economy.MaintenanceCost", city.Economy.MaintenanceCost, 180)
            .Number("Economy.Expenses", city.Economy.Expenses, 180)
            .Number("Economy.Profit (restated by spec 048)", city.Economy.Profit, 700)
            .Number("Economy.Budget (restated by spec 048)", city.Economy.Budget, 1700)
            // Changed by spec 061 (B3): 24 workers of 80 adults (20 of the 100 are children).
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 30)
            // Spec 023: Commercial target 20 (40 of 50 wanted can be sold), Industry target 76; each eased halfway from 0.
            // Changed by spec 061 (B5): the Industry target is 100 x (80 - 24) / 80 = 70, eased halfway to 35.
            .Number("Commercial.Demand", city.Commercial.Demand, 10)
            .Number("Industry.Demand", city.Industry.Demand, 35)
            .Number("Commercial.Capacity", city.Commercial.Capacity, 100)
            .Number("Industry.Capacity", city.Industry.Capacity, 100)
            .Number("Health.Capacity", city.Health.Capacity, 100)
            .Check();
    }

    // ---- AC-2 ----

    public static TheoryData<int, int, int, double, double, double, double, double, double> AC2Rows() => new()
    {
        // After step, Industry.Jobs, Commercial.Jobs, Production, Commercial.Revenue, TaxRevenue, Budget, EmploymentRate, Industry.Demand
        // Spec 023: Industry.Demand eases toward the targets 76, 52, 50, 50 (was the target itself).
        // Restated by spec 048 (B5): the budget gains 100 of tourism revenue each step (1600, 2980, 4380, 5780 before).
        // Changed by spec 061 (B3, B5): the rate is over the 80 adults (24, 48, 50, 50 of 100 before) and the Industry
        // targets are 100 x (80 - employed) / 80 = 70, 40, 37.5, 37.5 (eased 35, 38, 38, 38; was 38, 45, 48, 49).
        { 1, 20, 4, 20, 3000, 780, 1700, 30, 35 },
        { 2, 40, 8, 40, 6000, 1560, 3180, 60, 38 },
        { 3, 40, 10, 40, 6000, 1580, 4680, 62.5, 38 },
        { 4, 40, 10, 40, 6000, 1580, 6180, 62.5, 38 },
    };

    [Theory]
    [MemberData(nameof(AC2Rows))]
    public void AC2_jobs_fill_over_months(
        int steps, int industryJobs, int commercialJobs, double production, double commercialRevenue, double taxRevenue,
        double budget, double employmentRate, double industryDemand)
    {
        var city = CityB();
        var simulation = new CitySimulation(new LowestRandom());
        for (var step = 0; step < steps; step++)
        {
            // "The test sets Population.Count and Population.Growth back to the given values before each step."
            city.Population.Count = 100;
            city.Population.Growth = 0;
            Utility.OrderConsumption(city); // Spec 035 AC-18
            simulation.Step(city);
        }

        new Expectations($"City B after step {steps}")
            .Whole("Industry.Jobs", city.Industry.Jobs, industryJobs)
            .Whole("Commercial.Jobs", city.Commercial.Jobs, commercialJobs)
            .Number("Industry.Production", city.Industry.Production, production)
            .Number("Commercial.Revenue", city.Commercial.Revenue, commercialRevenue)
            .Number("Economy.TaxRevenue", city.Economy.TaxRevenue, taxRevenue)
            .Number("Economy.Budget", city.Economy.Budget, budget)
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, employmentRate)
            .Number("Industry.Demand", city.Industry.Demand, industryDemand)
            .Check();
    }

    // ---- AC-3 ----

    [Fact]
    public void AC3_full_storage_the_rest_is_exported()
    {
        var city = Step(City.Make(city =>
        {
            city.Population.Count = 20;
            city.Housing.BuildingCount = 4;
            city.Commercial.BuildingCount = 1;
            city.Commercial.Jobs = 0;
            city.Commercial.Stock = 290;
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 20;
            TaxRates(city, 10);
            city.Economy.Budget = 0;
        }));

        // Changed by spec 061 (B2): 4 of the 20 people are children, so 4 of the 20 workers are let go: 16 make 16 items, 10
        // fill the storage to 300 and 6 are exported. Revenue 16 x 120 + 6 x 50 = 2220 (was 2900); tax 10 % of 16 x 100
        // salaries + 10 % of 2220 = 382 (was 490); budget 382 + 20 - 70 = 332 (was 440).
        new Expectations("AC-3's city after one step")
            .Whole("Commercial.Jobs", city.Commercial.Jobs, 0)
            .Whole("Industry.Jobs", city.Industry.Jobs, 16)
            .Number("Industry.Production", city.Industry.Production, 16)
            .Whole("Commercial.Stock", city.Commercial.Stock, 300)
            .Number("Commercial.Revenue", city.Commercial.Revenue, 0)
            .Number("Industry.Revenue", city.Industry.Revenue, 2220)
            .Number("Economy.TaxRevenue", city.Economy.TaxRevenue, 382)
            .Number("Economy.MaintenanceCost", city.Economy.MaintenanceCost, 70)
            .Number("Economy.Budget (restated by spec 048: 420 + 1 day visitor x 20; changed by spec 061)", city.Economy.Budget, 332)
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 100)
            // Spec 023: Commercial target 100 (no shop workers), eased halfway from 0.
            .Number("Commercial.Demand", city.Commercial.Demand, 50)
            .Number("Industry.Demand", city.Industry.Demand, 0)
            .Check();
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_no_shops_everything_is_exported()
    {
        var city = Step(City.Make(city =>
        {
            city.Population.Count = 20;
            city.Housing.BuildingCount = 4;
            city.Commercial.BuildingCount = 0;
            city.Commercial.Stock = 0;
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 20;
            TaxRates(city, 10);
            city.Economy.Budget = 0;
        }));

        // Changed by spec 061 (B2): 4 of the 20 people are children, so 16 workers make 16 items, all exported: revenue
        // 16 x 120 + 16 x 50 = 2720 (was 3400); tax 160 + 272 = 432 (was 540); budget 432 + 20 - 50 = 402 (was 510).
        new Expectations("AC-4's city after one step")
            .Whole("Commercial.Stock", city.Commercial.Stock, 0)
            .Number("Industry.Revenue", city.Industry.Revenue, 2720)
            .Number("Economy.TaxRevenue", city.Economy.TaxRevenue, 432)
            .Number("Economy.MaintenanceCost", city.Economy.MaintenanceCost, 50)
            .Number("Economy.Budget (restated by spec 048: 490 + 1 day visitor x 20; changed by spec 061)", city.Economy.Budget, 402)
            // Spec 023: Commercial target 100, eased halfway from 0.
            .Number("Commercial.Demand", city.Commercial.Demand, 50)
            .Number("Industry.Demand", city.Industry.Demand, 0)
            .Check();
    }

    // ---- AC-5 ----

    [Fact]
    public void AC5_shops_removed_their_jobs_and_stock_go()
    {
        var city = Step(City.Make(city =>
        {
            city.Population.Count = 20;
            city.Housing.BuildingCount = 4;
            city.Commercial.BuildingCount = 0;
            city.Commercial.Jobs = 6;
            city.Commercial.Stock = 50;
            city.Industry.BuildingCount = 0;
            city.Industry.Jobs = 0;
            TaxRates(city, 0);
        }));

        new Expectations("AC-5's city after one step")
            .Whole("Commercial.Jobs", city.Commercial.Jobs, 0)
            .Whole("Commercial.Stock", city.Commercial.Stock, 0)
            .Number("Industry.Production", city.Industry.Production, 0)
            .Number("Industry.Revenue (the 50 items exported)", city.Industry.Revenue, 2500)
            // Spec 023: both targets 100 (no shop workers for 10 wanted; no jobs), eased halfway from 0.
            .Number("Commercial.Demand", city.Commercial.Demand, 50)
            .Number("Industry.Demand", city.Industry.Demand, 50)
            .Check();
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_shop_workers_limit_sales()
    {
        var city = Step(City.Make(city =>
        {
            city.Population.Count = 200;
            city.Housing.BuildingCount = 40;
            city.Commercial.BuildingCount = 1;
            city.Commercial.Jobs = 2;
            city.Commercial.Stock = 100;
            city.Industry.BuildingCount = 0;
            TaxRates(city, 0);
        }));

        new Expectations("AC-6's city after one step")
            .Whole("Commercial.Jobs", city.Commercial.Jobs, 6)
            .Whole("Commercial.Stock", city.Commercial.Stock, 40)
            .Number("Commercial.Revenue", city.Commercial.Revenue, 9000)
            .Number("Economy.MaintenanceCost", city.Economy.MaintenanceCost, 220)
            // Changed by spec 061 (B3): 6 workers of 160 adults (was 6 of 200).
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 3.75)
            // Spec 023: Industry target 97 (round(48.5) = 49); Commercial target 40 (60 of 100 wanted can be sold).
            // Changed by spec 061 (B5): Industry target 100 x (160 - 6) / 160 = 96.25, eased halfway to 48.
            .Number("Industry.Demand", city.Industry.Demand, 48)
            .Number("Commercial.Demand", city.Commercial.Demand, 20)
            .Check();
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_too_many_workers_commercial_goes_first_then_industry()
    {
        var city = Step(City.Make(city =>
        {
            city.Population.Count = 10;
            city.Housing.BuildingCount = 2;
            city.Commercial.BuildingCount = 1;
            city.Commercial.Jobs = 10;
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 20;
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 3;
        }));

        // Changed by spec 061 (B2): 2 of the 10 people are children, so 8 adults: 3 health staff and 5 workshop workers (was 7).
        new Expectations("AC-7's first city after one step")
            .Whole("Commercial.Jobs", city.Commercial.Jobs, 0)
            .Whole("Industry.Jobs", city.Industry.Jobs, 5)
            .Whole("Health.StaffCount", city.Health.StaffCount, 3)
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 100)
            .Check();
    }

    [Fact]
    public void AC7_too_many_workers_health_staff_go_last()
    {
        var city = Step(City.Make(city =>
        {
            city.Population.Count = 2;
            city.Housing.BuildingCount = 1;
            city.Commercial.BuildingCount = 1;
            city.Commercial.Jobs = 1;
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 1;
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 3;
        }));

        new Expectations("AC-7's second city after one step")
            .Whole("Commercial.Jobs", city.Commercial.Jobs, 0)
            .Whole("Industry.Jobs", city.Industry.Jobs, 0)
            .Whole("Health.StaffCount", city.Health.StaffCount, 2)
            .Check();
    }

    // ---- AC-8 ----

    [Fact]
    public void AC8_jobs_above_the_positions_are_let_go()
    {
        var city = Step(City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Commercial.BuildingCount = 1;
            city.Commercial.Jobs = 12;
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 35;
        }));

        new Expectations("AC-8's first city after one step")
            .Whole("Commercial.Jobs", city.Commercial.Jobs, 10)
            .Whole("Industry.Jobs", city.Industry.Jobs, 20)
            .Check();
    }

    [Fact]
    public void AC8_hiring_needs_unemployed_people_and_stock_left_means_no_shortage()
    {
        var city = Step(City.Make(city =>
        {
            city.Population.Count = 15;
            city.Housing.BuildingCount = 3;
            city.Commercial.BuildingCount = 1;
            city.Commercial.Jobs = 0;
            city.Industry.BuildingCount = 2;
            city.Industry.Jobs = 0;
        }));

        // Changed by spec 061 (B1, B3): 3 of the 15 people are children, so the workshops hire the 12 adults (was 15), all
        // of them working.
        new Expectations("AC-8's second city after one step")
            .Whole("Industry.Jobs", city.Industry.Jobs, 12)
            .Whole("Commercial.Jobs", city.Commercial.Jobs, 0)
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 100)
            .Number("Industry.Demand (wanted 7, sold 0, but 12 items stored)", city.Industry.Demand, 0)
            .Check();
    }

    // ---- AC-9 ----

    [Fact]
    public void AC9_health_costs_are_expenses()
    {
        var city = Step(CityB(city =>
        {
            TaxRates(city, 0);
            city.Health.BaseCost = 200;
            city.Health.Budget = 50;
        }));

        new Expectations("City B with tax rates 0, Health BaseCost 200 and Budget 50, after one step")
            .Number("Economy.TaxRevenue", city.Economy.TaxRevenue, 0)
            .Number("Economy.Income (restated by spec 048: the 5 day visitors' 100, untaxed)", city.Economy.Income, 100)
            .Number("Economy.Expenses", city.Economy.Expenses, 430)
            .Number("Economy.Profit (restated by spec 048)", city.Economy.Profit, -330)
            .Number("Economy.Budget (restated by spec 048)", city.Economy.Budget, 670)
            .Check();
    }

    // ---- AC-10 ----

    /// <summary>Restated by spec 048 (its note for the qa-agent): the city starts at budget 0, not 100, so with the 100 of
    /// tourism revenue it still ends at −80.</summary>
    [Fact]
    public void AC10_debt_is_allowed()
    {
        var city = Step(CityB(city =>
        {
            TaxRates(city, 0);
            city.Economy.Budget = 0;
        }));

        new Expectations("City B with tax rates 0 and Budget 0 (restated by spec 048), after one step")
            .Number("Economy.Budget", city.Economy.Budget, -80)
            .Check();
    }

    // ---- AC-11 ----

    [Fact]
    public void AC11_an_empty_city_stays_at_0_except_the_three_capacities()
    {
        var city = Step(new CityState());

        new Expectations("new CityState() after one step")
            .Whole("Commercial.Jobs", city.Commercial.Jobs, 0)
            .Whole("Industry.Jobs", city.Industry.Jobs, 0)
            .Whole("Health.StaffCount", city.Health.StaffCount, 0)
            .Number("Industry.Production", city.Industry.Production, 0)
            .Whole("Commercial.Stock", city.Commercial.Stock, 0)
            .Number("Commercial.Revenue", city.Commercial.Revenue, 0)
            .Number("Industry.Revenue", city.Industry.Revenue, 0)
            .Number("Economy.TaxRevenue", city.Economy.TaxRevenue, 0)
            .Number("Economy.Income", city.Economy.Income, 0)
            .Number("Economy.MaintenanceCost", city.Economy.MaintenanceCost, 0)
            .Number("Economy.Expenses", city.Economy.Expenses, 0)
            .Number("Economy.Profit", city.Economy.Profit, 0)
            .Number("Economy.Budget", city.Economy.Budget, 0)
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 0)
            .Number("Commercial.Demand", city.Commercial.Demand, 0)
            .Number("Industry.Demand", city.Industry.Demand, 0)
            .Number("Commercial.Capacity", city.Commercial.Capacity, 100)
            .Number("Industry.Capacity", city.Industry.Capacity, 100)
            .Number("Health.Capacity", city.Health.Capacity, 100)
            .Check();
    }

    [Fact]
    public void AC11_an_empty_city_computes_no_NaN_or_infinity()
    {
        // "Every value this spec computes is 0": a division by the empty population or production must not leak NaN.
        var city = Step(new CityState());
        var broken = City.Snapshot(city).Where(pair => !double.IsFinite(pair.Value)).Select(pair => $"{pair.Key} = {pair.Value}").ToArray();

        Assert.True(broken.Length == 0, "After one step of new CityState(), these values are not finite numbers: " + string.Join(", ", broken));
    }

    // ---- AC-12 ----

    [Fact]
    public void AC12_capacity_is_set_not_read_from_before()
    {
        var city = Step(CityB(city =>
        {
            city.Commercial.Capacity = 0;
            city.Industry.Capacity = 0;
            city.Health.Capacity = 0;
        }));

        new Expectations("City B with the three capacities 0, after one step")
            .Number("Commercial.Capacity", city.Commercial.Capacity, 100)
            .Number("Industry.Capacity", city.Industry.Capacity, 100)
            .Number("Health.Capacity", city.Health.Capacity, 100)
            .Number("Industry.Production", city.Industry.Production, 20)
            .Check();
    }

    // ---- AC-13 ----

    [Fact]
    public void AC13_what_the_step_leaves_alone()
    {
        var city = CityB(city =>
        {
            city.Health.Budget = 50;
            city.Health.BaseCost = 20;
            city.Economy.CommercialTaxRate = 12.5; // changed by spec 059 (B2): no BaseSalary to set
        });
        var before = City.Snapshot(city);
        Step(city);
        var after = City.Snapshot(city);

        string[] untouched =
        [
            "Housing.BuildingCount", "Commercial.BuildingCount", "Industry.BuildingCount", "Health.BuildingCount",
            "Economy.HousingTaxRate", "Economy.CommercialTaxRate", "Economy.IndustryTaxRate",
            "Health.Budget", "Health.BaseCost", "Health.StaffCount", // changed by spec 059 (B2): Health.BaseSalary removed
        ];
        var changed = untouched.Where(name => !after[name].Equals(before[name])).Select(name => $"{name}: {before[name]} became {after[name]}").ToArray();

        Assert.True(changed.Length == 0, "The step changed values it leaves alone:\n  " + string.Join("\n  ", changed));
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_Step_null_throws_ArgumentNullException()
    {
        var simulation = new CitySimulation(new LowestRandom());

        Assert.Throws<ArgumentNullException>(() => simulation.Step(null!));
    }

    [Fact]
    public void AC14_a_simulation_without_a_random_source_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new CitySimulation(null!));
    }
}
