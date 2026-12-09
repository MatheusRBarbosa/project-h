using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Education;

// Spec 044 - Education feeds Offices and Security: advanced people work in offices, only none and basic commit crimes.
//
// As the spec says: "Step" is one CitySimulation.Step; "enough utility" means Utilities.Ordered set to the city's
// consumption before each Step (Utility.OrderConsumption); the host sets Population.Growth to 0 before every Step unless
// said otherwise; levels set by the host are set before the first Step and add up to Population.count. The random source
// answers every draw with its lower limit (draws of 1 for City H). Every value not named is 0. Variables are read on the
// state objects and, where the criterion names a script variable, through CityModules.ReadText as a script reads them.
//
// Where each criterion is checked:
// - AC-1 to AC-5, AC-10, AC-11: EducatedOfficesTests below, with the rules of spec 039 that could not be observed while
//   nobody was educated (C4 steps 1 to 3 with the hiring limit, offices let go last; C5 office revenue scaled by capacity,
//   office tax and the OfficeSalary share of the housing tax base) and spec 044 A3's clamp.
// - AC-6, AC-7: EducatedSecurityTests below, with B1 (the share capped at 1, worked out after released prisoners leave),
//   B2 (floor) and B4 (prisoners counted at their level).
// - AC-8: the existing suites of specs 039, 040 and 043, unchanged but for the tests the spec's note names, restated here:
//   the description rows of DescriptionsTests, EconomyVariablesTests, BuiltinEnumsTests, OfficesModuleTests (G5) and
//   SecurityModuleTests (G6); EducationMonthStepTests.AC17_D6_* (offices hire 10, 20, 30; the crime city uses BASIC);
//   SecurityModuleTests.AC20_* and spec040_security.gd's AC-20 check (the "nobody can set educated people" guard gone,
//   spec 039's "no public name about educated people outside Education" kept).
// - AC-9: Spec044DescriptionsTests below.

/// <summary>Helpers shared by the spec 044 tests.</summary>
internal static class Spec044
{
    public const double Tolerance = 0.001;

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

    /// <summary>Enough utility, then one Step. Growth is left as it is.</summary>
    public static CityState StepKeepingGrowth(CityState city)
    {
        Utility.OrderConsumption(city);
        new CitySimulation(new LowestRandom()).Step(city);
        return city;
    }

    /// <summary>One Step with Utilities.Ordered as the host left it.</summary>
    public static CityState StepAtOrdered(CityState city)
    {
        new CitySimulation(new LowestRandom()).Step(city);
        return city;
    }

    /// <summary>The host sets Population.Growth to 0, enough utility, then one Step.</summary>
    public static CityState Step(CityState city)
    {
        city.Population.Growth = 0;
        return StepKeepingGrowth(city);
    }

    /// <summary>A new CityState() with these people and houses, then <paramref name="more"/>.</summary>
    public static CityState City(int people, int houses, Action<CityState>? more = null)
        => Tests.City.Make(city =>
        {
            city.Population.Count = people;
            city.Housing.BuildingCount = houses;
            more?.Invoke(city);
        });

    /// <summary>
    /// Spec 040's City H: 100 people, 20 houses, 1 hospital with 5 staff, no towers, no Security building. Changed by spec 055
    /// (D1, its note for the qa-agent): needs H and S set by the host with month counts 6, and Population.Happiness 50, so the
    /// crime target is worked out (as spec 055 AC-16's City H).
    /// </summary>
    public static CityState CityH(Action<CityState>? more = null)
        => City(100, 20, city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            city.Needs.Health = true;
            city.Needs.HealthMonths = 6;
            city.Needs.Security = true;
            city.Needs.SecurityMonths = 6;
            city.Population.Happiness = 50;
            more?.Invoke(city);
        });

    /// <summary>Spec 040 AC-14's city: City H plus 1 station with 6 officers and 1 prison, Security.Crime 50.</summary>
    public static CityState CityAC14(Action<CityState> levels)
        => CityH(city =>
        {
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 6;
            city.Security.PrisonCount = 1;
            city.Security.Crime = 50;
            levels(city);
        });

    public static void Levels(CityState city, int none = 0, int basic = 0, int middle = 0, int advanced = 0)
    {
        city.Education.Uneducated = none;
        city.Education.BasicEducated = basic;
        city.Education.MiddleEducated = middle;
        city.Education.AdvancedEducated = advanced;
    }

    public static string Read(CityState city, string module, string name)
    {
        try
        {
            return CityModules.ReadText(city, module, name);
        }
        catch (Exception exception)
        {
            return $"<{exception.GetType().Name}>";
        }
    }
}

/// <summary>Collects every mismatch of one criterion and fails once, listing them all.</summary>
internal sealed class Expect044(string when)
{
    private readonly List<string> _problems = [];

    public Expect044 Number(string what, double actual, double expected)
    {
        if (!(Math.Abs(actual - expected) <= Spec044.Tolerance))
        {
            _problems.Add($"{what}: expected {expected.ToString(CultureInfo.InvariantCulture)}, got {actual.ToString(CultureInfo.InvariantCulture)}.");
        }

        return this;
    }

    public Expect044 Reads(CityState city, string module, string name, string expected)
    {
        var actual = Spec044.Read(city, module, name);
        if (actual != expected)
        {
            _problems.Add($"{module}.{name} as a script reads it: expected \"{expected}\", got \"{actual}\".");
        }

        return this;
    }

    public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
}

/// <summary>Spec 044 "Offices" (AC-1 to AC-5, AC-10, AC-11) and the spec 039 rules they make observable.</summary>
public class EducatedOfficesTests
{
    /// <summary>AC-1's city: 100 people, 20 houses, 2 offices, Uneducated 80 and AdvancedEducated 20.</summary>
    private static CityState CityAC1(Action<CityState>? more = null)
        => Spec044.City(100, 20, city =>
        {
            city.Offices.BuildingCount = 2;
            Spec044.Levels(city, none: 80, advanced: 20);
            more?.Invoke(city);
        });

    // ---- AC-1 ----

    [Fact]
    public void AC1_offices_hire_people_with_advanced_education_10_then_20_then_20()
    {
        var city = CityAC1();

        Spec044.Step(city);
        new Expect044("100 people, 20 houses, 2 offices, Uneducated 80, AdvancedEducated 20, enough utility (28), after Step 1")
            .Number("Utilities.Consumption (20 + 2 x 4)", city.Utilities.Consumption, 28)
            .Number("Offices.Jobs", city.Offices.Jobs, 10)
            .Number("Offices.Revenue (10 x 250)", city.Offices.Revenue, 2500)
            // Changed by spec 061 (B3): 10 workers of the 80 adults (was 10 of 100).
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 12.5)
            .Reads(city, "Offices", "jobs", "10")
            .Reads(city, "Offices", "revenue", "2500")
            .Reads(city, "Population", "employment_rate", "12.5")
            .Check();

        Spec044.Step(city);
        new Expect044("After Step 2").Number("Offices.Jobs", city.Offices.Jobs, 20).Reads(city, "Offices", "jobs", "20").Check();

        Spec044.Step(city);
        new Expect044("After Step 3 (no more people at ADVANCED)").Number("Offices.Jobs", city.Offices.Jobs, 20).Check();
    }

    /// <summary>
    /// Spec 039 C4 step 3: hires are at most building_count x OfficeHiresPerBuilding a month and at most the free positions:
    /// 1 office and 40 at ADVANCED fill 5, 10, 15 and stay at 15 (OfficeJobsPerBuilding).
    /// </summary>
    [Fact]
    public void AC1_C4_one_office_hires_5_a_month_up_to_its_15_positions()
    {
        var city = Spec044.City(100, 20, city =>
        {
            city.Offices.BuildingCount = 1;
            Spec044.Levels(city, none: 60, advanced: 40);
        });

        var expected = new[] { 5, 10, 15, 15 };
        for (var step = 1; step <= expected.Length; step++)
        {
            Spec044.Step(city);
            new Expect044($"100 people, 1 office, 40 at ADVANCED, after Step {step}")
                .Number("Offices.Jobs", city.Offices.Jobs, expected[step - 1])
                .Check();
        }
    }

    // ---- AC-2 ----

    [Theory]
    [InlineData("MIDDLE")]
    [InlineData("BASIC")]
    public void AC2_middle_and_basic_do_not_count(string level)
    {
        var city = CityAC1(city =>
        {
            Spec044.Levels(city, none: 80);
            if (level == "MIDDLE") city.Education.MiddleEducated = 20;
            else city.Education.BasicEducated = 20;
        });
        // The same city with ADVANCED 20, so the test shows that the level, not the setup, keeps offices empty.
        var advanced = CityAC1();

        for (var step = 1; step <= 3; step++)
        {
            Spec044.Step(city);
            Spec044.Step(advanced);
        }

        new Expect044($"The city of AC-1 with {level} 20 instead of ADVANCED 20, after 3 Steps")
            .Number("Offices.Jobs", city.Offices.Jobs, 0)
            .Number("Offices.Jobs of the same city with ADVANCED 20", advanced.Offices.Jobs, 20)
            .Check();
    }

    // ---- AC-3 ----

    [Fact]
    public void AC3_office_jobs_above_the_people_with_advanced_education_are_let_go()
    {
        var city = CityAC1(city =>
        {
            Spec044.Levels(city, none: 95, advanced: 5);
            city.Offices.Jobs = 10;
        });

        Spec044.Step(city);

        new Expect044("The city of AC-1 with Uneducated 95, AdvancedEducated 5 and Offices.Jobs 10 set by the host, after a Step")
            .Number("Offices.Jobs", city.Offices.Jobs, 5)
            .Number("Population.EmploymentRate (changed by spec 061, B3: 5 of the 80 adults; was 5)", city.Population.EmploymentRate, 6.25)
            .Check();
    }

    /// <summary>
    /// Spec 039 C4 step 1: the limit is the smaller of the positions and the people at ADVANCED. 20 at ADVANCED and 1 office
    /// with Offices.Jobs 18 set by the host: 15 are kept (the positions), not 18.
    /// </summary>
    [Fact]
    public void AC3_C4_office_jobs_above_the_positions_are_let_go_down_to_the_positions()
    {
        var city = Spec044.City(100, 20, city =>
        {
            city.Offices.BuildingCount = 1;
            Spec044.Levels(city, none: 80, advanced: 20);
            city.Offices.Jobs = 18;
        });

        Spec044.Step(city);

        Assert.Equal(15, city.Offices.Jobs);
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_office_demand_follows_the_people_with_advanced_education_the_offices_cannot_employ()
    {
        static CityState DemandCity(int offices, int advanced)
        {
            var city = Spec044.City(100, 20, city =>
            {
                city.Offices.BuildingCount = offices;
                Spec044.Levels(city, none: 100 - advanced, advanced: advanced);
            });
            return Spec044.Step(city);
        }

        var none = DemandCity(offices: 0, advanced: 30);
        var one = DemandCity(offices: 1, advanced: 30);
        var two = DemandCity(offices: 2, advanced: 30);
        var nobody = DemandCity(offices: 0, advanced: 0);

        new Expect044("100 people, 20 houses, Uneducated 70 and AdvancedEducated 30, after a Step")
            .Number("Offices.Demand with no office (target 100)", none.Offices.Demand, 50)
            .Reads(none, "Offices", "demand", "50")
            .Number("Offices.Demand with 1 office (target 50)", one.Offices.Demand, 25)
            .Number("Offices.Demand with 2 offices (target 0)", two.Offices.Demand, 0)
            .Number("Offices.Demand with nobody at ADVANCED and no office", nobody.Offices.Demand, 0)
            .Check();
    }

    /// <summary>
    /// A3: the target is clamped to 0..100 (3 offices for 30 people at ADVANCED: 100 x (30 − 45) / 30 is below 0) and eases
    /// like the other demands (M11): with no office it reads 50, 75, 88 after Steps 1 to 3 (target 100 each month).
    /// </summary>
    [Fact]
    public void AC4_A3_the_target_is_clamped_and_eases_like_the_other_demands()
    {
        var many = Spec044.City(100, 20, city =>
        {
            city.Offices.BuildingCount = 3;
            city.Offices.Demand = 40;
            Spec044.Levels(city, none: 70, advanced: 30);
        });
        Spec044.Step(many);

        var easing = Spec044.City(100, 20, city => Spec044.Levels(city, none: 70, advanced: 30));
        var read = new List<double>();
        for (var step = 1; step <= 3; step++)
        {
            Spec044.Step(easing);
            read.Add(easing.Offices.Demand);
        }

        new Expect044("Uneducated 70 and AdvancedEducated 30")
            .Number("Offices.Demand with 3 offices, from 40 (target 0)", many.Offices.Demand, 20)
            .Number("Offices.Demand with no office after Step 1", read[0], 50)
            .Number("Offices.Demand with no office after Step 2", read[1], 75)
            .Number("Offices.Demand with no office after Step 3", read[2], 88)
            .Check();
    }

    // ---- AC-5 ----

    [Fact]
    public void AC5_graduates_are_hired_by_offices_the_same_month()
    {
        var city = EducationScript.City(people: 100, houses: 20, universities: 1, advancedTeachers: 3, more: city =>
        {
            city.Offices.BuildingCount = 2;
            Spec044.Levels(city, none: 70, middle: 30);
            city.Education.AdvancedStudents = EducationScript.Students(10, 1);
        });

        Spec044.Step(city);

        new Expect044("City E with 1 university, 3 advanced teachers, 2 offices, Uneducated 70, MiddleEducated 30 and 10 advanced students with 1 month to go, after a Step")
            .Number("Utilities.Consumption (20 + 8 + 2 x 4)", city.Utilities.Consumption, 36)
            .Number("Education.AdvancedEducated", city.Education.AdvancedEducated, 10)
            .Reads(city, "Education", "advanced_educated", "10")
            .Number("Offices.Jobs", city.Offices.Jobs, 10)
            .Reads(city, "Offices", "jobs", "10")
            .Check();
    }

    // ---- AC-11 ----

    [Fact]
    public void AC11_newcomers_bring_advanced_people_without_schools()
    {
        static CityState Newcomers(int offices)
        {
            var city = Spec044.City(90, 20, city =>
            {
                city.Offices.BuildingCount = offices;
                Spec044.Levels(city, none: 90);
                city.Population.Growth = 10;
            });
            return Spec044.StepKeepingGrowth(city);
        }

        var office = Newcomers(offices: 1);
        var noOffice = Newcomers(offices: 0);

        new Expect044("90 people, 20 houses, 1 office, no school, Uneducated 90 and Growth 10, after Step 1")
            .Number("Utilities.Consumption (20 + 4)", office.Utilities.Consumption, 24)
            .Number("Population.Count", office.Population.Count, 100)
            .Reads(office, "Education", "uneducated", "95")
            .Reads(office, "Education", "basic_educated", "3")
            .Reads(office, "Education", "middle_educated", "1")
            .Reads(office, "Education", "advanced_educated", "1")
            .Number("Offices.Jobs", office.Offices.Jobs, 1)
            .Number("Offices.Revenue", office.Offices.Revenue, 250)
            .Check();

        new Expect044("The same city with no office (enough utility 20), after Step 1")
            .Number("Utilities.Consumption", noOffice.Utilities.Consumption, 20)
            .Number("Offices.Demand (target 100)", noOffice.Offices.Demand, 50)
            .Check();
    }

    // ---- AC-10 ----

    /// <summary>
    /// Changed by spec 061 (B1, B2; as its "At RED" decision restates spec 050's hiring cases): the 30 workers are all the
    /// adults, so the city has 37 people (7 children, counted at NONE) in 8 houses, and the moves hold. Enough utility 21.
    /// </summary>
    [Fact]
    public void AC10_advanced_people_move_up_from_the_shops_then_from_the_workshops()
    {
        var city = Spec044.City(37, 8, city =>
        {
            city.Offices.BuildingCount = 1;
            city.Commercial.BuildingCount = 1;
            city.Commercial.Jobs = 10;
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 20;
            Spec044.Levels(city, none: 7, advanced: 30);
        });

        var expected = new (int Offices, int Commercial, int Industry)[] { (5, 5, 20), (10, 0, 20), (15, 0, 15), (15, 0, 15) };
        for (var step = 1; step <= expected.Length; step++)
        {
            Spec044.Step(city);
            var (offices, commercial, industry) = expected[step - 1];
            new Expect044($"37 people (7 children), 8 houses, 1 office, 1 shop with 10 jobs, 1 workshop with 20 jobs, AdvancedEducated 30, after Step {step}")
                .Number("Utilities.Consumption (8 + 4 + 3 + 6)", city.Utilities.Consumption, 21)
                .Number("Offices.Jobs", city.Offices.Jobs, offices)
                .Number("Commercial.Jobs", city.Commercial.Jobs, commercial)
                .Number("Industry.Jobs", city.Industry.Jobs, industry)
                .Number("Population.EmploymentRate", city.Population.EmploymentRate, 100)
                .Check();
        }
    }

    // ---- Spec 039 C4 step 2: offices let go last ----

    /// <summary>
    /// Spec 039 C4 step 2: when more people work than live in the city, office workers go last. 20 people (all at
    /// ADVANCED), 10 in a shop and 10 in an office; the host halves the houses: 10 people stay, item D keeps 10 at ADVANCED,
    /// the 10 shop jobs go and the 10 office jobs stay.
    /// Changed by spec 061 (B2): 2 of the 10 left are children, so 12 workers are too many: the 10 shop jobs go first, then 2
    /// of the office jobs, last (8 stay; was 10).
    /// </summary>
    [Fact]
    public void AC1_C4_when_people_leave_office_workers_are_let_go_last()
    {
        var city = Spec044.City(20, 2, city =>
        {
            city.Offices.BuildingCount = 1;
            city.Offices.Jobs = 10;
            city.Commercial.BuildingCount = 1;
            city.Commercial.Jobs = 10;
            Spec044.Levels(city, advanced: 20);
        });

        Spec044.Step(city);

        new Expect044("20 people at ADVANCED, 10 office jobs and 10 shop jobs, 2 houses (10 places), after a Step")
            .Number("Population.Count", city.Population.Count, 10)
            .Number("Education.AdvancedEducated", city.Education.AdvancedEducated, 10)
            .Number("Commercial.Jobs", city.Commercial.Jobs, 0)
            .Number("Offices.Jobs", city.Offices.Jobs, 8)
            .Check();
    }

    // ---- Spec 039 C5: money ----

    /// <summary>
    /// Spec 039 C5: office tax = office_tax_rate % of Offices.revenue; the housing tax base is (employed − Offices.jobs) x
    /// Salary + Offices.jobs x OfficeSalary. AC-1's city plus 1 hospital with 5 staff, housing and office tax rates 10: after
    /// Step 1, 10 office workers and 5 others: housing tax 10 % of (5 x 100 + 10 x 200) = 250, office tax 10 % of 2500 = 250.
    /// </summary>
    [Fact]
    public void AC1_C5_office_tax_and_the_office_salary_in_the_housing_tax_base()
    {
        var city = CityAC1(city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            city.Economy.HousingTaxRate = 10;
            city.Economy.OfficeTaxRate = 10;
        });

        Spec044.Step(city);

        new Expect044("AC-1's city plus 1 hospital with 5 staff, housing and office tax rates 10, after Step 1")
            .Number("Offices.Jobs", city.Offices.Jobs, 10)
            .Number("Offices.Revenue", city.Offices.Revenue, 2500)
            .Number("Economy.TaxRevenue (250 housing + 250 office)", city.Economy.TaxRevenue, 500)
            .Number("Population.EmploymentRate (changed by spec 061, B3: 15 of the 80 adults; was 15)", city.Population.EmploymentRate, 18.75)
            .Check();
    }

    /// <summary>Spec 039 C5: Offices.revenue = jobs x OfficeRevenuePerWorker x capacity / 100: at half supply, 10 workers make 1250.</summary>
    [Fact]
    public void AC1_C5_office_revenue_is_scaled_by_capacity()
    {
        var city = CityAC1(city => city.Utilities.SelfSupplied = true);

        city.Population.Growth = 0;
        city.Utilities.Ordered = 14; // half of 28
        Spec044.StepAtOrdered(city);

        new Expect044("AC-1's city, self-supplied, 14 of 28 ordered, after Step 1")
            .Number("Offices.Capacity", city.Offices.Capacity, 50)
            .Number("Offices.Jobs", city.Offices.Jobs, 10)
            .Number("Offices.Revenue (10 x 250 x 50 / 100)", city.Offices.Revenue, 1250)
            .Check();
    }
}

/// <summary>Spec 044 "Security" (AC-6, AC-7) and the rules B1, B2 and B4.</summary>
public class EducatedSecurityTests
{
    // ---- AC-6 ----

    /// <summary>
    /// Restated by spec 045 (C2): these cities have no transport line, so happiness is 90 and raw = 0.5 x 95 + 0.3 x 10 + 1 =
    /// 51.5: share 0.5 gives target 26 and crime 13 as before; share 1 gives target 52 and crime 26 (spec 040 AC-8 restated).
    /// Restated by spec 046 (C2): no leisure place either, so happiness is 80 and raw = 0.5 x 95 + 0.3 x 20 + 1 = 54.5: share
    /// 0.5 gives target 27 and crime 14 (13.5 away from zero); share 1 gives target 55 and crime 28.
    /// Changed by spec 055 (D2, B6): needs H and S, happiness 50; happiness ends above 50, so the unhappiness term is 0 and
    /// raw = 0.5 x 95 + 0 + 1 = 48.5: share 0.5 gives target 24 and crime 12; share 1 gives target 49 and crime 25 (spec 055
    /// AC-16). With 50 at MIDDLE the education level is 33.33, so education adds 3.33 (B6): target 63.33, happiness 56.67.
    /// Changed by spec 061 (B1, C1): 20 of the 100 are children, so unemployed 75 and raw = 0.5 x 75 + 0 + 1 = 38.5; with 50
    /// at NONE and 50 at MIDDLE the share is (50 - 20) / 80 = 0.375, target 14 and crime 7 (spec 061 AC-6); with 50 at NONE
    /// and 50 at BASIC the share is 1, target 39 and crime 20.
    /// </summary>
    [Fact]
    public void AC6_education_lowers_crime()
    {
        static CityState After(int none = 0, int basic = 0, int middle = 0, int advanced = 0)
            => Spec044.Step(Spec044.CityH(city => Spec044.Levels(city, none, basic, middle, advanced)));

        var middleHalf = After(none: 50, middle: 50);
        var basicHalf = After(none: 50, basic: 50);
        var allAdvanced = After(advanced: 100);
        var allMiddle = After(middle: 100);

        new Expect044("City H (no Security building), needs H and S, with the levels set by the host, after one Step (raw 48.5)")
            .Number("Security.Crime with Uneducated 50 and MiddleEducated 50 (share 0.375, target 14; spec 061)", middleHalf.Security.Crime, 7)
            .Reads(middleHalf, "Security", "crime", "7")
            .Number("Population.Happiness with Uneducated 50 and MiddleEducated 50", middleHalf.Population.Happiness, 50 + (60 + 10.0 / 3 - 50) * 0.5)
            .Number("Security.Crime with Uneducated 50 and BasicEducated 50 (share 1, as spec 040 AC-8; spec 061: raw 38.5)", basicHalf.Security.Crime, 20)
            .Number("Security.Crime with AdvancedEducated 100", allAdvanced.Security.Crime, 0)
            .Number("Security.Crime with MiddleEducated 100", allMiddle.Security.Crime, 0)
            .Check();
    }

    // ---- AC-7 ----

    /// <summary>
    /// Changed by spec 061 (its "At RED" decision, C1): the 20 children of City H are counted at NONE first, so the small
    /// low-educated share is set as NONE 22 and ADVANCED 78 (was 2 and 98): share (22 - 20) / 80 = 0.025 of the 69 adult
    /// unemployed (100 - 20 - 5 - 6), floor(1.725) = 1 arrest as before.
    /// </summary>
    [Fact]
    public void AC7_only_people_with_no_or_basic_education_are_arrested()
    {
        var advanced = Spec044.CityAC14(city => Spec044.Levels(city, none: 22, advanced: 78));
        var middle = Spec044.CityAC14(city => Spec044.Levels(city, middle: 100));
        var basic = Spec044.CityAC14(city => Spec044.Levels(city, none: 2, basic: 98));

        Spec044.Step(advanced);
        Spec044.Step(middle);
        Spec044.Step(basic);

        new Expect044("Spec 040 AC-14's city with the levels set by the host, after the Step")
            .Number("Security.Arrests with Uneducated 22 and AdvancedEducated 78 (floor(69 x 0.025))", advanced.Security.Arrests, 1)
            .Number("Security.Prisoners with Uneducated 22 and AdvancedEducated 78", advanced.Security.Prisoners, 1)
            .Reads(advanced, "Security", "arrests", "1")
            .Reads(advanced, "Security", "prisoners", "1")
            .Number("Security.Arrests with MiddleEducated 100", middle.Security.Arrests, 0)
            .Number("Security.Prisoners with MiddleEducated 100", middle.Security.Prisoners, 0)
            .Number("Security.Arrests with Uneducated 2 and BasicEducated 98 (as spec 040 AC-14)", basic.Security.Arrests, 3)
            .Check();
    }

    // ---- B1: the share is at most 1, worked out after released prisoners leave ----

    /// <summary>
    /// B1 (added at verify, 2026-11-28): the share is worked out once at S step 3, after released prisoners leave, and is at
    /// most 1. City H plus 1 prison and 10 prisoners with 1 month left, 110 people (100 residents fill the 20 houses), so the
    /// 10 released prisoners leave at S and the count is 100. With 60 at NONE and 50 at MIDDLE the share is 60 / 100 = 0.6:
    /// target 30, crime 15 (60 / 110 would give 14). With 110 at NONE the plain ratio is 110 / 100; capped at 1 the target
    /// is 50 and crime 25 (not 28).
    /// Restated by spec 045 (C2): no transport line, so happiness 90 and raw 51.5: share 0.6 gives target 31 and crime 16;
    /// share 1 gives target 52 and crime 26.
    /// Restated by spec 046 (C2): no leisure place either, so happiness 80 and raw 54.5: share 0.6 gives target 33 and crime
    /// 17; share 1 gives target 55 and crime 28.
    /// Changed by spec 055 (D2): needs H and S, happiness above 50, raw 48.5: share 0.6 gives target 29 and crime 15 (60 / 110
    /// would give 26 and 13); share 1 gives target 49 and crime 25.
    /// Changed by spec 061 (B1, C1): after the release 20 of the 100 are children, unemployed 75, raw 38.5: share (60 - 20) /
    /// 80 = 0.5 gives target 19 and crime 10 ((60 - 20) / (110 - 20) would give 17 and 9); 110 at NONE gives (110 - 20) / 80,
    /// capped at 1: target 39 and crime 20 (not 22).
    /// </summary>
    [Fact]
    public void AC6_B1_the_share_is_worked_out_after_released_prisoners_leave_and_is_at_most_1()
    {
        static CityState Releasing(int none, int middle)
        {
            var city = Spec044.CityH(city =>
            {
                city.Population.Count = 110;
                city.Security.PrisonCount = 1;
                city.Security.Inmates = Enumerable.Range(0, 10).Select(_ => new Prisoner(1)).ToList();
                Spec044.Levels(city, none: none, middle: middle);
            });
            return Spec044.Step(city);
        }

        var mixed = Releasing(none: 60, middle: 50);
        var allNone = Releasing(none: 110, middle: 0);

        new Expect044("City H with 110 people, 1 prison and 10 prisoners released this month who find no house, after the Step")
            .Number("Population.Count (the 10 released leave)", mixed.Population.Count, 100)
            .Number("Security.Prisoners", mixed.Security.Prisoners, 0)
            .Number("Security.Crime with 60 at NONE and 50 at MIDDLE (share 0.5 with the children out; spec 061)", mixed.Security.Crime, 10)
            .Number("Security.Crime with 110 at NONE (share capped at 1; spec 061)", allNone.Security.Crime, 20)
            .Check();
    }

    // ---- B4: prisoners count in the share at their level ----

    /// <summary>
    /// B4: Population.count includes prisoners, and the share is (uneducated + basic_educated) / count. City H plus 1 prison
    /// with 20 prisoners (6 months left), 50 at NONE and 50 at MIDDLE: unemployed 100 − 20 − 5 = 75, raw 0.5 x 75 + 0.3 x 5 + 1
    /// = 40, share 50 / 100 = 0.5, target 20, crime 10 (not 13, as 50 / 80 residents would give).
    /// Restated by spec 045 (C2): no transport line, so happiness 90 and raw 0.5 x 75 + 0.3 x 10 + 1 = 41.5; share 0.5 gives
    /// target 21 and crime 11 (50 / 80 residents would give 13 or more).
    /// Restated by spec 046 (C2): no leisure place either, so happiness 80 and raw 0.5 x 75 + 0.3 x 20 + 1 = 44.5; share 0.5
    /// gives target 22 and crime 11, unchanged (50 / 80 residents would give 14).
    /// Changed by spec 055 (D2): needs H and S, happiness above 50, raw 0.5 x 75 + 0 + 1 = 38.5; share 0.5 gives target 19 and
    /// crime 10 (50 / 80 residents would give target 24 and crime 12).
    /// Changed by spec 061 (B1, C1): 20 children, so unemployed 100 - 20 - 20 - 5 = 55, raw 0.5 x 55 + 0 + 1 = 28.5; share
    /// (50 - 20) / 80 = 0.375 (prisoners in both parts) gives target 11 and crime 6 ((50 - 20) / (80 - 20) residents would
    /// give target 14 and crime 7).
    /// </summary>
    [Fact]
    public void AC6_B4_prisoners_count_in_the_share_at_their_level()
    {
        var city = Spec044.CityH(city =>
        {
            city.Security.PrisonCount = 1;
            city.Security.Inmates = Enumerable.Range(0, 20).Select(_ => new Prisoner(6)).ToList();
            Spec044.Levels(city, none: 50, middle: 50);
        });

        Spec044.Step(city);

        new Expect044("City H plus 1 prison with 20 prisoners, Uneducated 50 and MiddleEducated 50, after the Step")
            .Number("Security.Prisoners", city.Security.Prisoners, 20)
            .Number("Population.Count", city.Population.Count, 100)
            .Number("Security.Crime (changed by spec 061: was 10)", city.Security.Crime, 6)
            .Check();
    }
}

/// <summary>Spec 044 AC-9: the texts of table C.</summary>
public class Spec044DescriptionsTests
{
    public static TheoryData<string, string, string> TableC => new()
    {
        { "Offices", "", "Office buildings: the city's top revenue per worker. Only people who finished university work there, and earn more." },
        { "Offices", "demand", "Demand for office buildings, from 0 to 100: it grows with people who finished university and have no office job." },
        { "Offices", "jobs", "People who finished university working in offices." },
        { "Security", "crime", "How much crime there is, 0 to 100. Unemployment, unhappiness and city size raise it; police and education lower it." },
        { "Commercial", "capacity", "How hard the shops work, as a percentage. It follows the utility supply and drops in an economic crisis." }, // restated by spec 052 (C5): the crisis lowers it too
        { "Industry", "capacity", "How hard industry works, as a percentage. It follows the utility supply and drops in an economic crisis." }, // restated by spec 052 (C5): the crisis lowers it too
    };

    [Theory]
    [MemberData(nameof(TableC))]
    public void AC9_CityModules_Describe_returns_exactly_the_text_of_table_C(string module, string member, string text)
    {
        var actual = member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member);

        Assert.Equal(text, actual);
        Assert.True(text.Length <= 120, $"Table C's text is {text.Length} characters.");
        Assert.DoesNotContain('\n', actual);
    }

    [Fact]
    public void AC9_BuiltinEnums_Describe_ZoneType_OFFICE_returns_exactly_the_text_of_table_C()
    {
        const string text = "Office buildings, where people who finished university work.";

        Assert.Equal(text, BuiltinEnums.Describe("ZoneType", "OFFICE"));
    }
}
