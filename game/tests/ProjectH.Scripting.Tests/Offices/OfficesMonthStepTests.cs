using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Offices;

/// <summary>
/// Spec 039 "The month step, with nobody educated": AC-7 to AC-12 and the rules of section C (C1 employed, C2 utility,
/// C3 capacity, C4 jobs, C5 money, C6 demand) that can be observed while nobody is educated (B2), on the public contract
/// (restated by spec 044: "educated" is Education.advanced_educated, A1. These cities set no level and have no school and no
/// newcomer, so item D puts everyone at NONE, nobody is at ADVANCED and every value below holds, as spec 044 D says. Hiring,
/// office revenue and tax, office salaries, offices let go last and the office demand target are checked with people at
/// ADVANCED in Education/EducationFeedsOfficesAndSecurityTests.cs)
/// <see cref="CitySimulation"/>. "Step" is one CitySimulation.Step with a scripted random source (here always the lower
/// limit). "Enough utility" is <see cref="Utility.OrderConsumption"/> (Utilities.Ordered = consumption, which counts
/// UtilityPerOffice 4 for each office, C2) right before each Step. Every value not named is 0. Money and percentages are
/// compared within 0.001.
///
/// Where a criterion names an Offices variable, it is read both on CityState.Offices and through the script module
/// (<c>print(Offices.jobs)</c> and so on), as a player's code reads it.
///
/// AC-13 ("with no offices every existing month-step test gives its expected values") is the existing month-step suites,
/// unchanged except that their utility helper now counts offices: Simulation/CitySimulationTests.cs,
/// CitySimulationVerifyTests.cs, DemandEasesTests.cs, HealthQueueTests.cs, PopulationGrowthTests.cs,
/// Utilities/UtilitiesMonthStepTests.cs and Telecom/TelecomMonthStepTests.cs.
/// </summary>
public class OfficesMonthStepTests
{
    private const double Tolerance = 0.001;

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
        new CitySimulation(new LowestRandom()).Step(city);
        return city;
    }

    /// <summary>"Enough utility", then a Step.</summary>
    private static CityState StepWithEnoughUtility(CityState city) => Step(Utility.OrderConsumption(city));

    /// <summary>A new CityState() with these people, houses and offices, budget 10000.</summary>
    private static CityState City(int people, int houses, int offices, Action<CityState>? more = null)
        => Tests.City.Make(city =>
        {
            city.Population.Count = people;
            city.Housing.BuildingCount = houses;
            city.Offices.BuildingCount = offices;
            city.Economy.Budget = 10000;
            more?.Invoke(city);
        });

    /// <summary>What the script reads: print(Offices.jobs, Offices.revenue, Offices.demand, Offices.capacity).</summary>
    private static string ScriptReads(CityState city)
    {
        var outcome = Script.Run(
                Script.Listing("import Offices", "print(Offices.jobs, Offices.revenue, Offices.demand, Offices.capacity)"),
                Tests.City.Options(city),
                "039 read after Step")
            .ShouldSucceed();
        return string.Join("\n", outcome.Printed);
    }

    /// <summary>Collects every mismatch of one criterion and fails once, listing them all.</summary>
    private sealed class Expect(string when)
    {
        private readonly List<string> _problems = [];

        public Expect Number(string what, double actual, double expected)
        {
            if (!(Math.Abs(actual - expected) <= Tolerance))
            {
                _problems.Add($"{what}: expected {expected} (within {Tolerance}), got {actual}.");
            }

            return this;
        }

        public Expect Text(string what, string actual, string expected)
        {
            if (actual != expected)
            {
                _problems.Add($"{what}: expected \"{expected}\", got \"{actual}\".");
            }

            return this;
        }

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_offices_stay_empty_after_a_Step_and_after_3_more()
    {
        var city = City(people: 100, houses: 20, offices: 2);

        StepWithEnoughUtility(city);

        new Expect("100 people, 20 houses, 2 offices, enough utility, after a Step")
            .Number("Utilities.Consumption (20 x 1 + 2 x 4)", city.Utilities.Consumption, 28)
            .Number("Offices.Jobs", city.Offices.Jobs, 0)
            .Number("Offices.Revenue", city.Offices.Revenue, 0)
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 0)
            .Text("print(Offices.jobs, Offices.revenue, Offices.demand, Offices.capacity)", ScriptReads(city), "0 0 0 100")
            .Check();

        for (var month = 0; month < 3; month++)
        {
            StepWithEnoughUtility(city);
        }

        new Expect("The same city after 3 more Steps")
            .Number("Offices.Jobs", city.Offices.Jobs, 0)
            .Number("Offices.Revenue", city.Offices.Revenue, 0)
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 0)
            .Number("Offices.BuildingCount", city.Offices.BuildingCount, 2)
            .Check();
        Assert.Equal("0", CityModules.ReadText(city, "Offices", "jobs"));
        Assert.Equal("0", CityModules.ReadText(city, "Population", "employment_rate"));
    }

    // ---- AC-8 ----

    [Fact]
    public void AC8_office_jobs_set_by_hand_are_let_go_at_the_Step()
    {
        var city = City(people: 100, houses: 20, offices: 2, more: city => city.Offices.Jobs = 5);

        StepWithEnoughUtility(city);

        new Expect("The city of AC-7 with Offices.Jobs 5 set by the host, after a Step")
            .Number("Offices.Jobs", city.Offices.Jobs, 0)
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 0)
            .Number("Offices.Revenue", city.Offices.Revenue, 0)
            .Text("print(Offices.jobs, ...)", ScriptReads(city).Split(' ')[0], "0")
            .Check();
    }

    /// <summary>C4 step 1 / B2: office jobs above educated (0) go even with no office at all.</summary>
    [Fact]
    public void AC8_C4_office_jobs_set_by_hand_with_no_office_are_let_go_too()
    {
        var city = City(people: 10, houses: 2, offices: 0, more: city => city.Offices.Jobs = 3);

        StepWithEnoughUtility(city);

        Assert.Equal(0, city.Offices.Jobs);
        Assert.Equal(0, city.Population.EmploymentRate, Tolerance);
    }

    // ---- AC-9 ----

    [Fact]
    public void AC9_offices_take_nobody_from_industry_and_shops()
    {
        var withOffices = City(people: 100, houses: 20, offices: 2, more: city =>
        {
            city.Industry.BuildingCount = 1;
            city.Commercial.BuildingCount = 1;
        });
        var withoutOffices = City(people: 100, houses: 20, offices: 0, more: city =>
        {
            city.Industry.BuildingCount = 1;
            city.Commercial.BuildingCount = 1;
        });

        StepWithEnoughUtility(withOffices);
        StepWithEnoughUtility(withoutOffices);

        new Expect("100 people, 20 houses, 1 workshop, 1 shop, 2 offices, enough utility, after a Step")
            .Number("Utilities.Consumption (20 + 6 + 3 + 2 x 4)", withOffices.Utilities.Consumption, 37)
            .Number("Industry.Jobs", withOffices.Industry.Jobs, 10)
            .Number("Commercial.Jobs", withOffices.Commercial.Jobs, 4)
            .Number("Offices.Jobs", withOffices.Offices.Jobs, 0)
            .Number("Industry.Jobs (the same as without offices)", withOffices.Industry.Jobs, withoutOffices.Industry.Jobs)
            .Number("Commercial.Jobs (the same as without offices)", withOffices.Commercial.Jobs, withoutOffices.Commercial.Jobs)
            .Text("print(Offices.jobs, ...)", ScriptReads(withOffices).Split(' ')[0], "0")
            .Check();
    }

    // ---- AC-10 ----

    [Fact]
    public void AC10_demand_is_0_after_a_Step()
    {
        var city = City(people: 100, houses: 20, offices: 3);

        StepWithEnoughUtility(city);

        new Expect("100 people, 20 houses, 3 offices, enough utility, after a Step")
            .Number("Offices.Demand", city.Offices.Demand, 0)
            .Text("print(Offices.jobs, Offices.revenue, Offices.demand, Offices.capacity)", ScriptReads(city), "0 0 0 100")
            .Check();
    }

    [Fact]
    public void AC10_C6_demand_set_to_40_by_the_host_eases_to_20_then_10()
    {
        var city = City(people: 100, houses: 20, offices: 3, more: city => city.Offices.Demand = 40);

        StepWithEnoughUtility(city);
        Assert.Equal(20, city.Offices.Demand, Tolerance);
        Assert.Equal("20", CityModules.ReadText(city, "Offices", "demand"));

        StepWithEnoughUtility(city);
        Assert.Equal(10, city.Offices.Demand, Tolerance);
    }

    // ---- AC-11 ----

    [Fact]
    public void AC11_build_upkeep_and_utility_are_still_charged()
    {
        // Not self-supplied: the missing 28 units are bought by themselves (D-122). Restated by spec 051 (AC-18, D-178): W1
        // sets utility_import_price to 15 before E, so they cost 28 x 15 = 420, no longer nothing.
        var city = City(people: 0, houses: 20, offices: 2, more: city => city.Economy.OfficeTaxRate = 50);

        Step(city);

        new Expect("Budget 10000, 20 houses, nobody, 2 offices, nothing ordered, office_tax_rate 50, after a Step")
            .Number("Utilities.Consumption (20 + 2 x 4)", city.Utilities.Consumption, 28)
            .Number("Economy.MaintenanceCost (20 x 5 + 2 x 40)", city.Economy.MaintenanceCost, 180)
            .Number("Economy.TaxRevenue", city.Economy.TaxRevenue, 0)
            .Number("Economy.Expenses (180 + 28 x 15)", city.Economy.Expenses, 600)
            .Number("Economy.Budget (10000 - 600)", city.Economy.Budget, 9400)
            .Number("Offices.Revenue", city.Offices.Revenue, 0)
            .Check();
    }

    /// <summary>C5: the office upkeep is OfficeUpkeep per office, on top of the other buildings' (here a shop and a workshop).</summary>
    [Fact]
    public void AC11_C5_maintenance_adds_40_per_office_to_the_other_upkeeps()
    {
        var city = City(people: 0, houses: 0, offices: 3, more: city =>
        {
            city.Commercial.BuildingCount = 1;
            city.Industry.BuildingCount = 1;
        });

        StepWithEnoughUtility(city);

        new Expect("No houses, a shop, a workshop and 3 offices, enough utility, after a Step")
            .Number("Utilities.Consumption (3 + 6 + 3 x 4)", city.Utilities.Consumption, 21)
            .Number("Economy.MaintenanceCost (20 + 30 + 3 x 40)", city.Economy.MaintenanceCost, 170)
            .Check();
    }

    // ---- AC-12 ----

    [Theory]
    [InlineData(20, 50)]
    [InlineData(40, 100)]
    [InlineData(0, 0)]
    public void AC12_capacity_follows_the_utility_supply(double ordered, double capacity)
    {
        var city = City(people: 0, houses: 20, offices: 5, more: city =>
        {
            city.Utilities.SelfSupplied = true; // nothing missing is bought by itself (D-122)
            city.Utilities.Ordered = ordered;
        });

        Step(city);

        new Expect($"Self-supplied, 20 houses, 5 offices, no plant, ordered {ordered}, after a Step")
            .Number("Utilities.Consumption (20 + 5 x 4)", city.Utilities.Consumption, 40)
            .Number("Offices.Capacity", city.Offices.Capacity, capacity)
            .Text("print(Offices.capacity)", ScriptReads(city).Split(' ')[3], capacity.ToString(System.Globalization.CultureInfo.InvariantCulture))
            .Check();
    }

    // ---- C1: office workers are not out of work ----

    /// <summary>
    /// C1: "Health.hire_staff finds nobody to hire when Offices.jobs (set by the host) and the other jobs fill the
    /// population". Without the office jobs the same call hires one, so the office workers are what fills the city.
    /// </summary>
    [Fact]
    public void C1_hire_staff_finds_nobody_when_office_jobs_fill_the_population()
    {
        static CityState Hospital(int officeJobs, int commercialJobs) => Tests.City.Make(city =>
        {
            city.Population.Count = 10;
            city.Housing.BuildingCount = 2;
            city.Health.BuildingCount = 1;
            city.Commercial.BuildingCount = 1;
            city.Commercial.Jobs = commercialJobs;
            city.Offices.BuildingCount = 1;
            city.Offices.Jobs = officeJobs;
        });

        var withoutOfficeJobs = Hospital(officeJobs: 0, commercialJobs: 4);
        Script.Run(Script.Listing("import Health", "print(Health.hire_staff())"), Tests.City.Options(withoutOfficeJobs), "039 C1 setup")
            .ShouldSucceedPrinting("true");

        var full = Hospital(officeJobs: 6, commercialJobs: 4);
        Script.Run(Script.Listing("import Health", "print(Health.hire_staff(), Health.staff_count)"), Tests.City.Options(full), "039 C1")
            .ShouldSucceedPrinting("false 0");
        Assert.Equal(0, full.Health.StaffCount);
    }
}
