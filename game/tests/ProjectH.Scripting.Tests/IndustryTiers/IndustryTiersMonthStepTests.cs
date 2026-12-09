using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.NaturalEvents;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.IndustryTiers;

// Spec 050, the month step: the chain (AC-5 to AC-7), shops (AC-8, AC-9), education and hiring (AC-10 to AC-12, AC-21),
// demand (AC-13, AC-14), salaries by tier (AC-22) and the rules of sections B to F the criteria do not spell out.
//
// As the spec says: "'Step' is one CitySimulation.Step with a scripted random source answering every draw with its upper
// limit (no earthquake). 'Enough utility' means Utilities.Ordered set to the city's consumption before each Step, so every
// capacity is 100. The host sets Population.Growth 0 and the education levels (adding up to Population.count) before the
// first Step. Houses hold exactly the people unless said otherwise." The source is spec 049's Draws (every draw its upper
// limit unless a test names it); "enough utility" is Utility.OrderConsumption (which counts every tier's workshops, F);
// Growth is set back to 0 before every Step. Values are read as a script reads them (print), within the print form.

/// <summary>Spec 050 AC-5 to AC-14, AC-21, AC-22 and the rules of sections B to F.</summary>
public class IndustryTiersMonthStepTests
{
    // ---- Cities ----

    /// <summary>
    /// <paramref name="people"/> people, houses holding exactly them (people / 5) unless given, Growth 0, the education levels
    /// given (NONE takes the rest, so they add up to the count), <paramref name="more"/> applied last.
    /// </summary>
    private static CityState CityOf(int people, int middle = 0, int advanced = 0, int? houses = null, Action<CityState>? more = null)
        => City.Make(city =>
        {
            city.Population.Count = people;
            city.Population.Growth = 0;
            city.Housing.BuildingCount = houses ?? people / 5;
            city.Education.Uneducated = people - middle - advanced;
            city.Education.MiddleEducated = middle;
            city.Education.AdvancedEducated = advanced;
            more?.Invoke(city);
        });

    /// <summary>B, I and H workshops with the given workers, set by the host.</summary>
    private static Action<CityState> Workshops(int basic, int basicWorkers, int intermediate, int intermediateWorkers, int highTech, int highTechWorkers)
        => city =>
        {
            city.Industry.BuildingCount = basic;
            city.Industry.Jobs = basicWorkers;
            city.Industry.IntermediateBuildingCount = intermediate;
            city.Industry.IntermediateJobs = intermediateWorkers;
            city.Industry.HighTechBuildingCount = highTech;
            city.Industry.HighTechJobs = highTechWorkers;
        };

    /// <summary>
    /// AC-5: 60 people, 1 B, 1 I and 1 H workshop with 20 workers each set by the host, AdvancedEducated 60, no shops.
    /// Changed by spec 061 (its "At RED" decision): 75 people in 15 houses, the 15 children at NONE and the 60 adults at
    /// ADVANCED, so the chain keeps 20/20/20 workers and its revenues hold; utility 33 (15 + 3 x 6), maintenance 165.
    /// </summary>
    private static CityState Ac5City(Action<CityState>? more = null)
        => CityOf(75, advanced: 60, more: city =>
        {
            Workshops(1, 20, 1, 20, 1, 20)(city);
            more?.Invoke(city);
        });

    /// <summary>
    /// One Step: Growth 0, then enough utility (Utilities.Ordered = the consumption), or <paramref name="ordered"/> units when
    /// given; the random source answers every draw with its upper limit unless <paramref name="draws"/> is given. The count
    /// must not change.
    /// </summary>
    private static CityState Step(CityState city, double? ordered = null, Draws? draws = null)
    {
        var people = city.Population.Count;
        city.Population.Growth = 0;
        if (ordered is double units)
        {
            city.Utilities.Ordered = units;
        }
        else
        {
            Utility.OrderConsumption(city);
        }

        new CitySimulation(draws ?? new Draws()).Step(city);
        Assert.True(city.Population.Count == people, $"Setup: the Step changed Population.Count from {people} to {city.Population.Count}; the criteria keep it.");
        return city;
    }

    private const string Buildings = "Industry.buildings(IndustryTier.BASIC), Industry.buildings(IndustryTier.INTERMEDIATE), Industry.buildings(IndustryTier.HIGH_TECH)";
    private const string Workers = "Industry.workers(IndustryTier.BASIC), Industry.workers(IndustryTier.INTERMEDIATE), Industry.workers(IndustryTier.HIGH_TECH)";
    private const string Output = "Industry.output(IndustryTier.BASIC), Industry.output(IndustryTier.INTERMEDIATE), Industry.output(IndustryTier.HIGH_TECH)";
    private const string Exported = "Industry.exported(IndustryTier.BASIC), Industry.exported(IndustryTier.INTERMEDIATE), Industry.exported(IndustryTier.HIGH_TECH)";
    private const string TierDemand = "Industry.tier_demand(IndustryTier.BASIC), Industry.tier_demand(IndustryTier.INTERMEDIATE), Industry.tier_demand(IndustryTier.HIGH_TECH)";
    private const string StockOf = "Commercial.stock_of(IndustryTier.BASIC), Commercial.stock_of(IndustryTier.INTERMEDIATE), Commercial.stock_of(IndustryTier.HIGH_TECH)";
    private const string Sold = "Commercial.sold(IndustryTier.BASIC), Commercial.sold(IndustryTier.INTERMEDIATE), Commercial.sold(IndustryTier.HIGH_TECH)";

    // ---- AC-5: the full chain ----

    [Fact]
    public void AC5_full_chain_nothing_sold_at_home_each_tier_makes_20_high_tech_exports_20_and_revenue_is_17100()
    {
        var city = Step(Ac5City());

        new Expect("AC-5: 75 people (spec 061), 1 B, 1 I and 1 H workshop with 20 workers each, AdvancedEducated 60, no shops, after a Step")
            .Reads(city,
                (Output, "20 20 20"),
                (Exported, "0 0 20"),
                ("Industry.production, Industry.jobs, Industry.revenue", "60 60 17100"))
            .Check();
    }

    /// <summary>A3: the readings follow IndustryState, which the Step sets (A6: the basic tier's values are BuildingCount, Jobs, Production).</summary>
    [Fact]
    public void AC5_A3_the_Step_sets_each_tiers_values_in_the_state()
    {
        var city = Step(Ac5City());
        var industry = city.Industry;

        new Expect("AC-5 after a Step, IndustryState")
            .Number("Industry.Production (basic)", () => industry.Production, 20)
            .Number("Industry.IntermediateProduction", () => industry.IntermediateProduction, 20)
            .Number("Industry.HighTechProduction", () => industry.HighTechProduction, 20)
            .Number("Industry.Exported (basic)", () => industry.Exported, 0)
            .Number("Industry.IntermediateExported", () => industry.IntermediateExported, 0)
            .Number("Industry.HighTechExported", () => industry.HighTechExported, 20)
            .Number("Industry.Jobs (basic)", () => industry.Jobs, 20)
            .Number("Industry.IntermediateJobs", () => industry.IntermediateJobs, 20)
            .Number("Industry.HighTechJobs", () => industry.HighTechJobs, 20)
            .Number("Industry.Revenue (the total)", () => industry.Revenue, 17100)
            .Check();
    }

    /// <summary>M7: "The industry tax applies to the total revenue as today": 10 % of 17100.</summary>
    [Fact]
    public void AC5_M7_the_industry_tax_is_paid_on_the_total_revenue()
    {
        var city = Step(Ac5City(c => c.Economy.IndustryTaxRate = 10));

        Assert.Equal(1710, city.Economy.TaxRevenue, 3);
    }

    /// <summary>
    /// A5, M7: exports are paid at "that tier's export price on Economy", the city's value, not a constant: with the city's
    /// high-tech price at 400, AC-5's revenue is 11100 + 20 x 400.
    /// </summary>
    [Fact]
    public void AC5_A5_exports_are_paid_at_the_citys_export_price()
    {
        // Restated by spec 051 (B1, D-178): W1 sets every foreign price at every Step, so a price set by the host before a
        // Step is not the one paid; the city's price is moved through a scheduled phase instead. In a boom the high-tech
        // price is 390 (the 400 set by hand is replaced): 11100 + 20 x 390 = 18900.
        var city = Ac5City(c => c.Economy.HighTechExportPrice = 400);
        CitySimulation.ScheduleWorldEconomy(city, WorldEconomy.Boom);
        Step(city);

        new Expect("AC-5 with Economy.HighTechExportPrice 400 set by the host and a boom scheduled, after a Step")
            .Reads(city, ("Industry.revenue", "18900"), ("Economy.high_tech_export_price", "390"))
            .Check();
    }

    /// <summary>
    /// C and M7: potentials and revenue per worker follow Industry.capacity. AC-5's city self-supplied with half its
    /// consumption (30 units: 12 houses and three workshops at 6): supply and capacity 50, each tier makes floor(20 x 0.5) = 10,
    /// revenue 0.5 x (2400 + 3700 + 5000) + 10 x 300 = 8550.
    /// Changed by spec 061 (its "At RED" decision): AC-5's city has 15 houses, so half its 33 units is 16.5.
    /// </summary>
    [Fact]
    public void AC5_C_M7_at_capacity_50_each_tier_makes_10_and_revenue_per_worker_is_halved()
    {
        var city = Ac5City(c => c.Utilities.SelfSupplied = true);

        Step(city, ordered: 16.5);

        new Expect("AC-5 self-supplied with 16.5 of its 33 units, after a Step")
            .Number("Utilities.Consumption (setup: 15 houses and three workshops)", () => city.Utilities.Consumption, 33)
            .Number("Industry.Capacity (setup)", () => city.Industry.Capacity, 50)
            .Reads(city,
                (Output, "10 10 10"),
                (Exported, "0 0 10"),
                ("Industry.revenue", "8550"))
            .Check();
    }

    // ---- AC-6: a missing input ----

    [Fact]
    public void AC6_a_missing_input_limits_the_tier_above_and_basic_demand_rises_to_37()
    {
        // Changed by spec 061 (as its "At RED" decision restates the cities whose workers are all the people): the 30 workers
        // are the adults of 37 people in 8 houses, the 7 children at NONE. The 37 people want 18 basic goods (was 15), so the
        // unmet share is 100 x (10 + 18) / (20 + 18) = 73.68, target 74 and demand 37 (was 36). Renamed after 37.
        var city = Step(CityOf(37, middle: 30, houses: 8, more: Workshops(1, 10, 1, 20, 0, 0)));

        new Expect("AC-6: 37 people (7 children), 1 B workshop with 10 workers, 1 I with 20, MiddleEducated 30, no shops, after a Step")
            .Reads(city,
                ("Industry.output(IndustryTier.BASIC), Industry.output(IndustryTier.INTERMEDIATE)", "10 10"),
                ("Industry.exported(IndustryTier.BASIC), Industry.exported(IndustryTier.INTERMEDIATE)", "0 10"),
                ("Industry.demand", "37"),
                ("Industry.workers(IndustryTier.BASIC), Industry.workers(IndustryTier.INTERMEDIATE)", "10 20"))
            .Check();
    }

    // ---- AC-7: storage per tier ----

    [Fact]
    public void AC7_high_tech_storage_fills_to_300_the_other_10_are_exported_and_revenue_is_14100()
    {
        var city = Step(Ac5City(c =>
        {
            c.Commercial.BuildingCount = 1;
            c.Commercial.Jobs = 0;
            c.Commercial.HighTechStock = 290;
        }));

        new Expect("AC-7: AC-5's city plus 1 shop with no workers and HighTechStock 290, after a Step")
            .Reads(city,
                ("Commercial.stock_of(IndustryTier.HIGH_TECH)", "300"),
                ("Industry.exported(IndustryTier.HIGH_TECH)", "10"),
                ("Industry.revenue", "14100"))
            .Number("Commercial.HighTechStock", () => city.Commercial.HighTechStock, 300)
            .Check();
    }

    /// <summary>
    /// D1, D2: "every shop stores up to that many goods of each tier. Stock of a tier above its storage is exported", at its
    /// own price. 0 people, 1 shop, stocks 320, 350 and 310: 20, 50 and 10 exported, 1000 + 6000 + 3000 of revenue.
    /// </summary>
    [Fact]
    public void AC7_D1_stock_above_storage_is_exported_per_tier_at_each_tiers_price()
    {
        var city = Step(CityOf(0, more: c =>
        {
            c.Commercial.BuildingCount = 1;
            c.Commercial.Stock = 320;
            c.Commercial.IntermediateStock = 350;
            c.Commercial.HighTechStock = 310;
        }));

        new Expect("0 people, 1 shop with stocks 320, 350 and 310 set by the host, after a Step")
            .Reads(city,
                (StockOf, "300 300 300"),
                (Exported, "20 50 10"),
                ("Commercial.stock, Industry.production, Industry.revenue", "900 0 10000"))
            .Check();
    }

    /// <summary>D1 with A5: the same city with the city's export prices at 60, 100 and 400: 1200 + 5000 + 4000. Restated by spec 051: the city's prices now come from the world economy (see below).</summary>
    [Fact]
    public void AC7_D1_A5_the_stock_exported_is_paid_at_the_citys_three_prices()
    {
        // Restated by spec 051 (B1, D-178): the host's prices (60, 100, 400) are replaced at W1; a scheduled recession moves
        // the city's three prices to 35, 84 and 210: 20 x 35 + 50 x 84 + 10 x 210 = 7000.
        var city = CityOf(0, more: c =>
        {
            c.Commercial.BuildingCount = 1;
            c.Commercial.Stock = 320;
            c.Commercial.IntermediateStock = 350;
            c.Commercial.HighTechStock = 310;
            c.Economy.BasicExportPrice = 60;
            c.Economy.IntermediateExportPrice = 100;
            c.Economy.HighTechExportPrice = 400;
        });
        CitySimulation.ScheduleWorldEconomy(city, WorldEconomy.Recession);
        Step(city);

        Assert.Equal("7000", Tiers.Value(city, "Industry.revenue"));
    }

    /// <summary>
    /// C: "Inputs come only from this month's output of the tier below, never from the shops' stock." 40 people, 1 I workshop
    /// with 20 workers (MiddleEducated 20), no basic workshop, 1 shop with 10 workers and 300 basic goods: the I workshop
    /// makes nothing; the shop sells 20 to residents and 1 to the 2 day visitors (spec 048 B6).
    /// </summary>
    [Fact]
    public void AC6_C_inputs_are_never_taken_from_the_shops_stock()
    {
        var city = Step(CityOf(40, middle: 20, more: c =>
        {
            Workshops(0, 0, 1, 20, 0, 0)(c);
            c.Commercial.BuildingCount = 1;
            c.Commercial.Jobs = 10;
            c.Commercial.Stock = 300;
        }));

        new Expect("40 people, 1 I workshop with 20 workers, no B workshop, 1 shop with 10 workers and 300 basic goods, after a Step")
            .Reads(city,
                ("Industry.output(IndustryTier.INTERMEDIATE), Industry.exported(IndustryTier.INTERMEDIATE), Industry.production", "0 0 0"),
                ("Commercial.stock_of(IndustryTier.BASIC), Commercial.sold(IndustryTier.BASIC)", "279 21"))
            .Check();
    }

    // ---- AC-8, AC-9: shops ----

    private static CityState ShopCity(int people)
        => CityOf(people, more: c =>
        {
            c.Commercial.BuildingCount = 1;
            c.Commercial.Jobs = 10;
            c.Commercial.Stock = 100;
            c.Commercial.IntermediateStock = 100;
            c.Commercial.HighTechStock = 100;
        });

    /// <summary>AC-8 as amended by D-123: the 100 people draw 5 day visitors, who buy 2 basic goods after the residents.</summary>
    [Fact]
    public void AC8_shops_sell_all_three_tiers_52_10_and_5_and_revenue_is_13800()
    {
        var city = Step(ShopCity(100));

        new Expect("AC-8: 100 people, 1 shop with 10 workers, stocks of 100 for each tier, no workshops, after a Step")
            .Number("Tourism.Tourists (setup: 5 day visitors)", () => city.Tourism.Tourists, 5)
            .Reads(city,
                (Sold, "52 10 5"),
                (StockOf, "48 90 95"),
                ("Commercial.stock, Commercial.revenue", "233 13800"))
            .Number("Commercial.SoldBasic", () => city.Commercial.SoldBasic, 52)
            .Number("Commercial.SoldIntermediate", () => city.Commercial.SoldIntermediate, 10)
            .Number("Commercial.SoldHighTech", () => city.Commercial.SoldHighTech, 5)
            .Check();
    }

    [Fact]
    public void AC9_one_shared_selling_limit_basic_first_sold_100_0_0_revenue_15000_and_commercial_demand_12()
    {
        var city = Step(ShopCity(200));

        new Expect("AC-9: 200 people, otherwise AC-8, after a Step")
            .Reads(city,
                (Sold, "100 0 0"),
                ("Commercial.revenue, Commercial.demand", "15000 12"))
            .Check();
    }

    /// <summary>
    /// E3: "W = wanted_basic plus wanted_t of each upper tier whose stock was above 0 after step D2". AC-9's city with no
    /// intermediate or high-tech goods: W is the 100 basic goods wanted, which the limit of 100 serves, so the target is 0.
    /// </summary>
    [Fact]
    public void AC9_E3_an_upper_tier_the_shops_hold_none_of_is_left_out_of_the_unserved_share()
    {
        var city = ShopCity(200);
        city.Commercial.IntermediateStock = 0;
        city.Commercial.HighTechStock = 0;

        Step(city);

        new Expect("AC-9's city with no intermediate or high-tech stock, after a Step")
            .Reads(city, (Sold, "100 0 0"), ("Commercial.demand", "0"))
            .Check();
    }

    /// <summary>
    /// D4: "basic sells first, then intermediate, then high-tech": 180 people want 90, 18 and 9; the limit of 100 leaves 10
    /// for intermediate and none for high-tech (nor for the 9 day visitors).
    /// </summary>
    [Fact]
    public void AC9_D4_intermediate_sells_before_high_tech()
    {
        var city = Step(ShopCity(180));

        new Expect("180 people, otherwise AC-8, after a Step")
            .Reads(city,
                (Sold, "90 10 0"),
                (StockOf, "10 90 100"),
                ("Commercial.revenue", "16500"))
            .Check();
    }

    // ---- AC-10 to AC-12, AC-21: education and hiring ----

    [Fact]
    public void AC10_without_middle_or_advanced_education_only_basic_works_and_upper_tier_demand_is_0()
    {
        var city = Step(CityOf(60, more: Workshops(1, 20, 1, 20, 1, 20)));

        new Expect("AC-10: AC-5's city with everyone at NONE, after a Step")
            .Reads(city,
                (Workers, "20 0 0"),
                (Output, "20 0 0"),
                ("Industry.exported(IndustryTier.BASIC), Industry.revenue", "20 3400"),
                ("Industry.tier_demand(IndustryTier.INTERMEDIATE), Industry.tier_demand(IndustryTier.HIGH_TECH)", "0 0"))
            .Check();
    }

    /// <summary>
    /// AC-10, B5: "They still cost IndustryUpkeep": the three workshops are in Economy.maintenance_cost, 12 houses x 5 + 3 x 30.
    /// E1: the basic tier exported 20, so no shortage counts; the target is the unemployment, 100 - 33.33 = 66.67, so the
    /// demand eases from 0 to 34.
    /// Changed by spec 061 (B5): 12 of the 60 are children, so the target is 100 x (48 - 20) / 48 = 58.33, rounded to 58, and
    /// the demand eases from 0 to 29.
    /// </summary>
    [Fact]
    public void AC10_B5_the_three_workshops_are_in_the_upkeep_and_basic_demand_follows_the_unemployment()
    {
        var city = Step(CityOf(60, more: Workshops(1, 20, 1, 20, 1, 20)));

        new Expect("AC-10's city after a Step")
            .Reads(city, ("Economy.maintenance_cost", "150"), ("Industry.demand", "29"))
            .Check();
    }

    [Fact]
    public void AC11_hiring_order_offices_then_high_tech_then_intermediate_then_basic()
    {
        var city = CityOf(100, middle: 10, advanced: 12, more: c =>
        {
            c.Offices.BuildingCount = 1;
            Workshops(1, 0, 1, 0, 1, 0)(c);
        });

        Step(city);
        new Expect("AC-11: 100 people, 1 office, 1 H, 1 I and 1 B workshop with no workers, Advanced 12, Middle 10, after Step 1")
            .Number("Offices.Jobs", () => city.Offices.Jobs, 5)
            .Reads(city,
                ("Industry.workers(IndustryTier.HIGH_TECH), Industry.workers(IndustryTier.INTERMEDIATE), Industry.workers(IndustryTier.BASIC)", "7 10 10"),
                (Output, "10 10 7"),
                ("Industry.exported(IndustryTier.INTERMEDIATE)", "3"))
            .Check();

        Step(city);
        new Expect("AC-11 after Step 2")
            .Number("Offices.Jobs", () => city.Offices.Jobs, 5)
            .Reads(city, ("Industry.workers(IndustryTier.HIGH_TECH), Industry.workers(IndustryTier.INTERMEDIATE), Industry.workers(IndustryTier.BASIC)", "7 10 20"))
            .Check();
    }

    [Fact]
    public void AC12_high_tech_jobs_above_the_advanced_pool_are_let_go()
    {
        var city = Step(CityOf(50, advanced: 8, more: Workshops(0, 0, 0, 0, 1, 20)));

        Assert.Equal("8", Tiers.Value(city, "Industry.workers(IndustryTier.HIGH_TECH)"));
    }

    /// <summary>
    /// B1: intermediate jobs above middle + advanced - office jobs - high-tech jobs are let go, after high-tech's. 30 people,
    /// Middle 5, Advanced 5, 1 I with 20 and 1 H with 10 set by the host: high-tech keeps 5, intermediate 10 - 5 = 5.
    /// </summary>
    [Fact]
    public void AC12_B1_intermediate_jobs_above_their_pool_less_the_high_tech_jobs_are_let_go()
    {
        var city = Step(CityOf(30, middle: 5, advanced: 5, more: Workshops(0, 0, 1, 20, 1, 10)));

        Assert.Equal("0 5 5", Tiers.Value(city, Workers));
    }

    /// <summary>
    /// B2: "When employed > count, industry is let go at its place in today's order, basic workers first, then intermediate,
    /// then high-tech", before the hospital staff. 20 people, all advanced, 1 I and 1 H with 10 each, and hospitals with
    /// their staff: 5 too many take 5 intermediate workers; 15 too many (3 hospitals, 15 staff) take all 10 intermediate and 5
    /// high-tech. Nobody is
    /// free to fill the places again.
    /// </summary>
    [Theory]
    [InlineData(1, 5, "0 5 10")]
    [InlineData(3, 15, "0 0 5")]
    public void AC12_B2_too_many_employed_let_intermediate_go_before_high_tech_and_both_before_health_staff(int hospitals, int staff, string workers)
    {
        // Changed by spec 061 (B2, as its "At RED" decision restates spec 050's hiring cases): 25 people, the 5 children at NONE,
        // so the 20 advanced adults are the people free to work, as before.
        var city = Step(CityOf(25, advanced: 20, more: c =>
        {
            Workshops(0, 0, 1, 10, 1, 10)(c);
            c.Health.BuildingCount = hospitals;
            c.Health.StaffCount = staff;
        }));

        new Expect($"25 people (20 advanced adults, 5 children), 1 I and 1 H with 10 each, {hospitals} hospital(s) with {staff} staff, after a Step")
            .Reads(city, (Workers, workers))
            .Number("Health.StaffCount", () => city.Health.StaffCount, staff)
            .Check();
    }

    /// <summary>
    /// B4: offices' pool is advanced_educated - Offices.jobs - high-tech jobs, "so people working in high-tech are not counted
    /// twice". 100 people, 20 advanced, 1 office and 1 H with nobody: Step 1 offices 5, high-tech 10; Step 2 offices 10,
    /// high-tech 10 (its pool is empty); Step 3 nobody more, as the 20 advanced people all work.
    /// </summary>
    [Fact]
    public void AC11_B4_offices_do_not_hire_the_advanced_people_who_work_in_high_tech()
    {
        var city = CityOf(100, advanced: 20, more: c =>
        {
            c.Offices.BuildingCount = 1;
            Workshops(0, 0, 0, 0, 1, 0)(c);
        });

        var seen = new List<string>();
        for (var step = 1; step <= 3; step++)
        {
            Step(city);
            seen.Add($"Step {step}: offices {city.Offices.Jobs}, high-tech {Tiers.Value(city, "Industry.workers(IndustryTier.HIGH_TECH)")}");
        }

        Assert.Equal(["Step 1: offices 5, high-tech 10", "Step 2: offices 10, high-tech 10", "Step 3: offices 10, high-tech 10"], seen);
    }

    [Fact]
    public void AC21_educated_people_move_up_from_the_shops_then_from_the_basic_workshops()
    {
        // Changed by spec 061 (its "At RED" decision): the 20 workers are the adults of 25 people in 5 houses (5 children at NONE).
        var city = CityOf(25, middle: 20, houses: 5, more: c =>
        {
            Workshops(1, 10, 1, 0, 0, 0)(c);
            c.Commercial.BuildingCount = 1;
            c.Commercial.Jobs = 10;
        });

        Step(city);
        new Expect("AC-21: 25 people (5 children), 5 houses, 1 I workshop with nobody, 1 shop with 10, 1 B with 10, MiddleEducated 20, after Step 1")
            .Reads(city, ("Industry.workers(IndustryTier.INTERMEDIATE), Commercial.jobs, Industry.workers(IndustryTier.BASIC)", "10 0 10"))
            .Check();

        Step(city);
        new Expect("AC-21 after Step 2")
            .Reads(city, ("Industry.workers(IndustryTier.INTERMEDIATE), Commercial.jobs, Industry.workers(IndustryTier.BASIC)", "20 0 0"))
            .Check();
    }

    [Fact]
    public void AC22_salaries_by_tier_give_a_housing_tax_of_900()
    {
        var city = Step(Ac5City(c =>
        {
            c.Economy.HousingTaxRate = 10;
            c.Economy.CommercialTaxRate = 0;
            c.Economy.IndustryTaxRate = 0;
            c.Economy.OfficeTaxRate = 0;
        }));

        Assert.Equal("900", Tiers.Value(city, "Economy.tax_revenue"));
    }

    // ---- AC-13, AC-14: demand ----

    [Fact]
    public void AC13_upper_tier_demand_follows_chain_and_education()
    {
        var city = Step(CityOf(100, advanced: 40, more: Workshops(0, 0, 0, 0, 1, 0)));

        new Expect("AC-13: 100 people, 1 H workshop with no workers, no shops, AdvancedEducated 40, after a Step")
            .Reads(city,
                ("Industry.workers(IndustryTier.HIGH_TECH), Industry.output(IndustryTier.HIGH_TECH)", "10 0"),
                ("Industry.tier_demand(IndustryTier.INTERMEDIATE), Industry.tier_demand(IndustryTier.HIGH_TECH), Industry.demand", "50 25 50"))
            .Number("Industry.IntermediateDemand", () => city.Industry.IntermediateDemand, 50)
            .Number("Industry.HighTechDemand", () => city.Industry.HighTechDemand, 25)
            .Check();
    }

    [Fact]
    public void AC13_with_only_20_advanced_people_both_upper_tier_demands_are_0()
    {
        var city = Step(CityOf(100, advanced: 20, more: Workshops(0, 0, 0, 0, 1, 0)));

        new Expect("AC-13 with AdvancedEducated 20 and Uneducated 80, after a Step")
            .Reads(city, ("Industry.workers(IndustryTier.HIGH_TECH)", "10"), ("Industry.tier_demand(IndustryTier.INTERMEDIATE), Industry.tier_demand(IndustryTier.HIGH_TECH)", "0 0"))
            .Check();
    }

    /// <summary>
    /// E1 to E3 together. 70 people (60 advanced), AC-5's chain and 1 shop with 10 workers and 290 high-tech goods:
    /// E3 export share 100 x 10 / 20 = 50 (nobody unserved: W = 35 + 3 is below the limit of 100), so Commercial.demand 25;
    /// E1 basic: need 35 + 20, unmet 35 (no basic stock and none exported), target 64, demand 32; intermediate: need 7 + 20,
    /// unmet 7, chain share 25.9, education share 100 x (40 - 20) / 40 = 50, target 26, demand 13; high-tech: its stock is
    /// left after the sales, so nothing unmet, demand 0.
    /// </summary>
    [Fact]
    public void AC13_E1_E2_E3_a_full_chain_with_a_staffed_shop()
    {
        // Changed by spec 061 (its "At RED" decision): the 70 workers are the adults of 87 people (17 children at NONE) in 18 houses.
        var city = Step(CityOf(87, advanced: 60, houses: 18, more: c =>
        {
            Workshops(1, 20, 1, 20, 1, 20)(c);
            c.Commercial.BuildingCount = 1;
            c.Commercial.Jobs = 10;
            c.Commercial.HighTechStock = 290;
        }));

        // The 87 people want more (spec 050's wanted per person): 4 high-tech goods sold (was 3), so stock 296 and shop revenue
        // 2400; basic need 43 + 20, unmet 43, target 68, demand 34 (was 32); intermediate need 8 + 20, unmet 8, chain share
        // 28.57, target 29, demand 15 (was 13); the export share and Commercial.demand hold.
        new Expect("87 people (17 children, 60 advanced), 1 B, 1 I and 1 H with 20 each, 1 shop with 10 workers and HighTechStock 290, after a Step")
            .Reads(city,
                (Exported, "0 0 10"),
                (Sold, "0 0 4"),
                ("Commercial.stock_of(IndustryTier.HIGH_TECH), Commercial.revenue, Industry.revenue", "296 2400 14100"),
                ("Commercial.demand", "25"),
                (TierDemand, "34 15 0"))
            .Check();
    }

    public static TheoryData<string, string> CollapsingTiers() => new()
    {
        { "HIGH_TECH", "IndustryHighTech" },
        { "INTERMEDIATE", "IndustryIntermediate" },
    };

    /// <summary>
    /// AC-14 (and the same for an intermediate workshop): City Q of spec 049 plus 1 upper-tier workshop placed in a sync
    /// after the houses, then 1 B workshop in a later sync, so the upper-tier one is the 21st entry of Grid.Buildings. Strike 1
    /// with the collapse draw (1 to 22) answered 21.
    /// </summary>
    [Theory]
    [MemberData(nameof(CollapsingTiers))]
    public void AC14_a_collapsed_upper_tier_workshop_spikes_its_own_tiers_demand_and_leaves_rubble(string tier, string type)
    {
        var buildingType = Enum.Parse<BuildingType>(type);
        var quake = CityQ();
        SetCount(quake, tier, 1);
        quake.Grid.Sync(quake);
        quake.Industry.BuildingCount = 1;
        quake.Grid.Sync(quake);
        Assert.True(quake.Grid.Buildings.Count == 22 && quake.Grid.Buildings[20].Type == buildingType,
            $"Setup: the 21st entry of Grid.Buildings is not the {type} workshop: {string.Join(" ", quake.Grid.Buildings.Select(b => b.Type))}.");
        var cell = quake.Grid.Buildings[20].Cell;

        var calm = CityQ();
        calm.Industry.BuildingCount = 1;
        calm.Grid.Sync(calm);

        CitySimulation.ScheduleEarthquake(quake, 1);
        new CitySimulation(new Draws().Answer(1, 22, 21)).Step(quake);
        new CitySimulation(new Draws()).Step(calm);

        new Expect($"City Q plus 1 {tier} workshop, then 1 B workshop, struck at strength 1 with the collapse draw answered 21")
            .Number("NaturalEvents.BuildingsLost (setup)", () => quake.NaturalEvents.BuildingsLost, 1)
            .Reads(quake,
                ($"Industry.buildings(IndustryTier.{tier})", "0"),
                ($"Industry.tier_demand(IndustryTier.{tier})", "10"),
                ("Industry.buildings(IndustryTier.BASIC)", "1"))
            .Text($"Grid.RuinAt({cell.X}, {cell.Z})", Tiers.Safe(() => quake.Grid.RuinAt(cell)), nameof(RuinKind.Rubble))
            .Number("Industry.Demand (that of City Q plus 1 B workshop with no earthquake)", () => quake.Industry.Demand, calm.Industry.Demand)
            .Check();
    }

    /// <summary>City Q of spec 049: 100 people, 20 houses on the grid, nothing else, Growth 0, Budget 10000.</summary>
    private static CityState CityQ()
    {
        var city = City.Make(c =>
        {
            c.Population.Count = 100;
            c.Population.Growth = 0;
            c.Housing.BuildingCount = 20;
            c.Economy.Budget = 10000;
        });
        city.Grid.Sync(city);
        return city;
    }

    private static void SetCount(CityState city, string tier, int count)
    {
        if (tier == "HIGH_TECH") city.Industry.HighTechBuildingCount = count;
        else city.Industry.IntermediateBuildingCount = count;
    }

    // ---- F: what else holds ----

    /// <summary>
    /// F: "Every tier uses a workshop's utility and pollutes as a workshop"; Economy.maintenance_cost "counts every workshop at
    /// IndustryUpkeep". 0 people, 1 I and 1 H workshop: 12 units, air 10 and water 8 at capacity 100, upkeep 60.
    /// </summary>
    [Fact]
    public void F_upper_tier_workshops_use_utility_pollute_and_cost_upkeep_like_a_workshop()
    {
        var city = Step(CityOf(0, more: Workshops(0, 0, 1, 0, 1, 0)));

        new Expect("0 people, 1 I and 1 H workshop, after a Step")
            .Number("Utilities.Consumption (2 x 6)", () => city.Utilities.Consumption, 12)
            .Number("Environment.AirEmissions (2 x 5)", () => city.Environment.AirEmissions, 10)
            .Number("Environment.WaterEmissions (2 x 4)", () => city.Environment.WaterEmissions, 8)
            .Number("Economy.MaintenanceCost (2 x 30)", () => city.Economy.MaintenanceCost, 60)
            .Check();
    }
}
