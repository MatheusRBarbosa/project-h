using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Utilities;

/// <summary>
/// Spec 035 "The month step": AC-9 to AC-16, the export price of AC-17, AC-18, and the amended criteria AC-26, AC-27
/// (essential buildings first, D-114), AC-31, AC-32, AC-34 to AC-36 (utility bought by itself before the first plant,
/// D-122), on the public contract <see cref="CitySimulation"/>. AC-33 is carried by spec 036 (its AC-19).
///
/// As the spec says: "Step" is one <c>CitySimulation.Step</c> with a scripted random source (here, always the lower limit:
/// health demand 1 %, every new patient needs 1 care point). Constants have the values of table G (Support/Utility.cs).
/// Every value not named is 0 (new CityState()); a city with no plant that must run short has
/// <c>Utilities.SelfSupplied</c> set to true by the host (amendment D-122: AC-12, AC-14, AC-15, AC-26, AC-27).
/// Money and percentages are compared within 0.001. When a criterion compares two cities ("higher than for the same city
/// Stepped with ordered 30"), both are made by the same function and Stepped once.
/// </summary>
public class UtilitiesMonthStepTests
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

    private static CityState Buildings(int houses, int shops = 0, int workshops = 0, int hospitals = 0, int plants = 0, Action<CityState>? more = null)
        => City.Make(city =>
        {
            city.Housing.BuildingCount = houses;
            city.Commercial.BuildingCount = shops;
            city.Industry.BuildingCount = workshops;
            city.Health.BuildingCount = hospitals;
            city.Utilities.PlantCount = plants;
            more?.Invoke(city);
        });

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

        public Expect Whole(string what, int actual, int expected)
        {
            if (actual != expected)
            {
                _problems.Add($"{what}: expected {expected}, got {actual}.");
            }

            return this;
        }

        public Expect That(string what, bool condition)
        {
            if (!condition)
            {
                _problems.Add(what);
            }

            return this;
        }

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }

    // ---- AC-9 ----

    [Fact]
    public void AC9_consumption_42_and_production_40()
    {
        var city = Step(Buildings(houses: 20, shops: 2, workshops: 1, hospitals: 1, plants: 2));

        new Expect("20 houses, 2 shops, 1 workshop, 1 hospital, 2 plants after Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 42)
            .Number("Utilities.Production", city.Utilities.Production, 40)
            .Check();
    }

    /// <summary>D1 step 1, each building type alone, so a wrong factor cannot hide behind the sum of AC-9.</summary>
    [Theory]
    [InlineData(7, 0, 0, 0, 7)]
    [InlineData(0, 4, 0, 0, 12)]
    [InlineData(0, 0, 3, 0, 18)]
    [InlineData(0, 0, 0, 2, 20)]
    public void AC9_D1_each_building_type_uses_its_own_amount(int houses, int shops, int workshops, int hospitals, double consumption)
    {
        var city = Step(Buildings(houses, shops, workshops, hospitals, plants: 3));

        new Expect($"{houses} houses, {shops} shops, {workshops} workshops, {hospitals} hospitals, 3 plants after Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, consumption)
            .Number("Utilities.Production", city.Utilities.Production, 60)
            .Check();
    }

    // ---- AC-10 ----

    [Fact]
    public void AC10_two_plants_for_20_houses_with_WASTE_waste_20()
    {
        var city = Step(Buildings(houses: 20, plants: 2));

        new Expect("20 houses, 2 plants, WASTE after Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 20)
            .Number("Utilities.Production", city.Utilities.Production, 40)
            .Number("Utilities.Imported", city.Utilities.Imported, 0)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, 100)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 0)
            .Number("Utilities.Exported", city.Utilities.Exported, 0)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 20)
            .Number("Utilities.ExportRevenue", city.Utilities.ExportRevenue, 0)
            .Check();
    }

    // ---- AC-11 ----

    [Fact]
    public void AC11_with_SELL_and_price_5_the_surplus_is_sold_and_paid_into_income()
    {
        var city = Step(Buildings(houses: 20, plants: 2, more: city =>
        {
            city.Utilities.SurplusMode = SurplusMode.Sell;
            city.Economy.UtilityExportPrice = 5;
            city.Economy.Budget = 1000;
        }));

        new Expect("20 houses, 2 plants, SELL, export price 5, nobody living there, after Step")
            .Number("Utilities.Exported", city.Utilities.Exported, 20)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 0)
            .Number("Utilities.ExportRevenue", city.Utilities.ExportRevenue, 100)
            .Number("Economy.Income", city.Economy.Income, 100)
            .Number("Economy.TaxRevenue", city.Economy.TaxRevenue, 0)
            .Number("Economy.MaintenanceCost (20 x 5 + 2 x 20)", city.Economy.MaintenanceCost, 140)
            .Number("Economy.Expenses", city.Economy.Expenses, 140)
            .Number("Economy.Budget (40 lower)", city.Economy.Budget, 960)
            .Check();
    }

    /// <summary>D4: plant upkeep alone, with no houses and nothing sold.</summary>
    [Fact]
    public void AC11_D4_each_plant_adds_its_upkeep_to_maintenance_cost()
    {
        var city = Step(Buildings(houses: 0, plants: 3, more: city => city.Economy.Budget = 500));

        new Expect("3 plants, nothing else, after Step")
            .Number("Economy.MaintenanceCost", city.Economy.MaintenanceCost, 60)
            .Number("Economy.Expenses", city.Economy.Expenses, 60)
            .Number("Economy.Income", city.Economy.Income, 0)
            .Number("Economy.Budget", city.Economy.Budget, 440)
            .Check();
    }

    // ---- AC-12 ----

    [Fact]
    public void AC12_an_order_is_used_once()
    {
        var city = Buildings(houses: 20, more: city =>
        {
            city.Utilities.SelfSupplied = true;
            city.Utilities.Ordered = 25;
        });

        Step(city);
        new Expect("20 houses, no plants, ordered 25, WASTE, after the first Step")
            .Number("Utilities.Imported", city.Utilities.Imported, 25)
            .Number("Utilities.Ordered", city.Utilities.Ordered, 0)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 0)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 5)
            .Number("Utilities.Exported", city.Utilities.Exported, 0)
            .Check();

        Step(city);
        new Expect("after a second Step with nothing bought")
            .Number("Utilities.Imported", city.Utilities.Imported, 0)
            .Number("Utilities.Ordered", city.Utilities.Ordered, 0)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 20)
            .Number("Utilities.Supply", city.Utilities.Supply, 0)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 0)
            .Check();
    }

    // ---- AC-13 ----

    [Fact]
    public void AC13_with_80_percent_of_the_need_shops_and_industry_work_at_80_and_health_at_100()
    {
        var city = Step(Buildings(houses: 20, workshops: 5, plants: 1, more: city =>
        {
            city.Utilities.Ordered = 20;
            city.Utilities.SurplusMode = SurplusMode.Sell;
        }));

        new Expect("20 houses, 5 workshops (50), 1 plant and ordered 20 (40 available), SELL, after Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 50)
            .Number("Utilities.Supply", city.Utilities.Supply, 80)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 10)
            .Number("Utilities.Exported", city.Utilities.Exported, 0)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 0)
            .Number("Utilities.Imported (a plant: no cover)", city.Utilities.Imported, 20)
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, 100)
            .Number("Commercial.Capacity", city.Commercial.Capacity, 80)
            .Number("Industry.Capacity", city.Industry.Capacity, 80)
            .Number("Health.Capacity", city.Health.Capacity, 100)
            .That("Utilities.SelfSupplied: expected true (plant_count is above 0 at E), got false.", city.Utilities.SelfSupplied)
            .Check();
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_at_half_supply_industry_makes_half_and_earns_half_for_its_workers()
    {
        var city = Step(Buildings(houses: 20, workshops: 1, more: city =>
        {
            city.Population.Count = 100;
            city.Industry.Jobs = 20;
            city.Utilities.SelfSupplied = true;
            city.Utilities.Ordered = 13;
        }));

        new Expect("100 people, 20 houses, 1 workshop with 20 jobs, no shops, no plants, ordered 13 (of 26), after Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 26)
            .Number("Utilities.Supply", city.Utilities.Supply, 50)
            .Number("Industry.Capacity", city.Industry.Capacity, 50)
            .Number("Industry.Production", city.Industry.Production, 10)
            .Whole("Commercial.Stock (all 10 exported: no shop stores them)", city.Commercial.Stock, 0)
            .Number("Industry.Revenue (20 x 120 x 0.5 + 10 x 50)", city.Industry.Revenue, 1700)
            .Whole("Industry.Jobs", city.Industry.Jobs, 20)
            .Check();
    }

    // ---- AC-15 ----

    [Fact]
    public void AC15_with_no_utility_at_all_shops_industry_and_hospitals_stop_and_keep_their_workers()
    {
        var city = Step(Buildings(houses: 20, shops: 1, workshops: 1, hospitals: 1, more: city =>
        {
            city.Population.Count = 100;
            city.Commercial.Jobs = 10;
            city.Commercial.Stock = 100;
            city.Industry.Jobs = 20;
            city.Health.StaffCount = 5;
            city.Utilities.SelfSupplied = true;
            city.Needs.Health = true; // changed by spec 055 (C1): the health need, so the 1 % fall ill as before
            city.Needs.HealthMonths = 6;
        }));

        new Expect("100 people, 20 houses, 1 shop (10 jobs, stock 100), 1 workshop (20 jobs), 1 hospital (5 staff), no plants, nothing ordered, after Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 39)
            .Number("Utilities.Supply", city.Utilities.Supply, 0)
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, 0)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 39)
            .Number("Commercial.Capacity", city.Commercial.Capacity, 0)
            .Number("Industry.Capacity", city.Industry.Capacity, 0)
            .Number("Health.Capacity", city.Health.Capacity, 0)
            .Number("Industry.Production", city.Industry.Production, 0)
            .Number("Industry.Revenue", city.Industry.Revenue, 0)
            .Number("Commercial.Revenue", city.Commercial.Revenue, 0)
            .Whole("Commercial.Stock", city.Commercial.Stock, 100)
            .Number("Health.TreatmentRate", city.Health.TreatmentRate, 0)
            .Whole("Commercial.Jobs", city.Commercial.Jobs, 10)
            .Whole("Industry.Jobs", city.Industry.Jobs, 20)
            .Whole("Health.StaffCount", city.Health.StaffCount, 5)
            // The 1 % who fell ill (1 person, 1 care point) is in a room and not cured.
            .Whole("patients in rooms", city.Health.InRooms.Count, 1)
            .That("The patient in the room was given care.", city.Health.InRooms.All(patient => patient.CareNeeded == 1))
            .Check();
    }

    // ---- AC-16 ----

    [Fact]
    public void AC16_with_no_consumption_supply_is_100_and_the_plants_output_is_wasted()
    {
        var city = Step(Buildings(houses: 0, plants: 1));

        new Expect("A new city with 1 plant after Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 0)
            .Number("Utilities.Production", city.Utilities.Production, 20)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, 100)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 20)
            .Number("Commercial.Capacity", city.Commercial.Capacity, 100)
            .Number("Industry.Capacity", city.Industry.Capacity, 100)
            .Number("Health.Capacity", city.Health.Capacity, 100)
            .Check();
    }

    /// <summary>D1 step 5 "When consumption is 0, supply is 100", with nothing available either (no plant, nothing ordered).</summary>
    [Fact]
    public void AC16_D1_nothing_used_and_nothing_available_is_still_supply_100()
    {
        var city = Step(Buildings(houses: 0, more: city => city.Utilities.SelfSupplied = true));

        new Expect("A new self-supplied city with nothing, after Step")
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, 100)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 0)
            .Number("Commercial.Capacity", city.Commercial.Capacity, 100)
            .Check();
    }

    // ---- AC-17 (export price) ----

    /// <summary>
    /// Restated by spec 051 (B1, D-178), which supersedes "export price 8 set by the host": W1 sets the export price at every
    /// Step, before E, so the price paid comes from the world economy. In a boom (scheduled) it is 6.5: 20 x 6.5 = 130; the
    /// 8 set by the host is replaced.
    /// </summary>
    [Fact]
    public void AC17_with_UtilityExportPrice_8_and_20_units_sold_export_revenue_is_160()
    {
        var city = Buildings(houses: 20, plants: 2, more: city =>
        {
            city.Utilities.SurplusMode = SurplusMode.Sell;
            city.Economy.UtilityExportPrice = 8;
        });
        CitySimulation.ScheduleWorldEconomy(city, WorldEconomy.Boom);
        Step(city);

        new Expect("20 houses, 2 plants, SELL, export price 8 set by the host, a boom scheduled, after Step")
            .Number("Utilities.Exported", city.Utilities.Exported, 20)
            .Number("Utilities.ExportRevenue", city.Utilities.ExportRevenue, 130)
            .Number("Economy.Income", city.Economy.Income, 130)
            .Number("Economy.UtilityExportPrice", city.Economy.UtilityExportPrice, 6.5)
            .Check();
    }

    /// <summary>
    /// C1 "Nothing changes them during the game for now" is superseded by spec 051 (B1, D-178): every Step sets both prices
    /// to their Tuning start times the phase's factor, whatever the host set; in NORMAL, 15 and 5.
    /// </summary>
    [Fact]
    public void AC17_C1_a_Step_leaves_the_prices_unchanged()
    {
        var city = Step(Buildings(houses: 20, more: city =>
        {
            city.Economy.UtilityImportPrice = 30;
            city.Economy.UtilityExportPrice = 8;
        }));

        Assert.Equal(15, city.Economy.UtilityImportPrice);
        Assert.Equal(5, city.Economy.UtilityExportPrice);
        // Only meaningful once E runs: the 20 houses' consumption was worked out.
        Assert.Equal(20, city.Utilities.Consumption);
    }

    // ---- AC-18 ----

    /// <summary>
    /// "With enough utility nothing else changes": city B of spec 016 (AC-1), with Utilities.Ordered equal to its
    /// consumption and WASTE, gives spec 016's AC-1 values, and the utility values say it had all it needed. The other
    /// month-step tests of specs 016, 018, 019 and 023 are restated the same way (Support/Utility.cs).
    /// </summary>
    [Fact]
    public void AC18_city_B_of_spec_016_with_its_consumption_ordered_gives_the_values_of_spec_016()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Commercial.BuildingCount = 1;
            city.Industry.BuildingCount = 2;
            city.Economy.HousingTaxRate = 10;
            city.Economy.CommercialTaxRate = 10;
            city.Economy.IndustryTaxRate = 10;
            city.Economy.Budget = 1000;
            city.Economy.UtilityImportPrice = 15;
            city.Economy.UtilityExportPrice = 5;
        });
        Utility.OrderConsumption(city);
        Step(city);

        new Expect("City B of spec 016 with Utilities.Ordered 35 and WASTE, after Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 35)
            .Number("Utilities.Imported", city.Utilities.Imported, 35)
            .Number("Utilities.Ordered", city.Utilities.Ordered, 0)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 0)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 0)
            .Number("Utilities.ExportRevenue", city.Utilities.ExportRevenue, 0)
            .Whole("Industry.Jobs", city.Industry.Jobs, 20)
            .Whole("Commercial.Jobs", city.Commercial.Jobs, 4)
            .Number("Industry.Production", city.Industry.Production, 20)
            .Number("Commercial.Revenue", city.Commercial.Revenue, 3000)
            .Number("Industry.Revenue", city.Industry.Revenue, 2400)
            .Number("Economy.TaxRevenue", city.Economy.TaxRevenue, 780)
            .Number("Economy.Income (restated by spec 048: plus 5 day visitors x 20)", city.Economy.Income, 880)
            .Number("Economy.MaintenanceCost", city.Economy.MaintenanceCost, 180)
            .Number("Economy.Expenses", city.Economy.Expenses, 180)
            .Number("Economy.Budget (restated by spec 048)", city.Economy.Budget, 1700)
            .Number("Commercial.Capacity", city.Commercial.Capacity, 100)
            .Number("Industry.Capacity", city.Industry.Capacity, 100)
            .Number("Health.Capacity", city.Health.Capacity, 100)
            .Check();
    }

    // ---- AC-26, AC-27 (D-114: essential buildings first) ----

    [Fact]
    public void AC26_with_15_of_30_the_hospital_is_served_first_and_the_rest_gets_25_percent()
    {
        var city = Step(Buildings(houses: 20, hospitals: 1, more: city =>
        {
            city.Utilities.SelfSupplied = true;
            city.Utilities.Ordered = 15;
        }));

        new Expect("20 houses and 1 hospital (30), no plants, ordered 15, after Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 30)
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, 100)
            .Number("Utilities.Supply", city.Utilities.Supply, 25)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 15)
            .Number("Health.Capacity", city.Health.Capacity, 100)
            .Number("Commercial.Capacity", city.Commercial.Capacity, 25)
            .Number("Industry.Capacity", city.Industry.Capacity, 25)
            .Check();
    }

    [Fact]
    public void AC27_with_5_of_30_the_hospital_gets_half_and_the_rest_nothing()
    {
        var city = Step(Buildings(houses: 20, hospitals: 1, more: city =>
        {
            city.Utilities.SelfSupplied = true;
            city.Utilities.Ordered = 5;
        }));

        new Expect("20 houses and 1 hospital (30), no plants, ordered 5, after Step")
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, 50)
            .Number("Utilities.Supply", city.Utilities.Supply, 0)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 25)
            .Number("Health.Capacity", city.Health.Capacity, 50)
            .Number("Commercial.Capacity", city.Commercial.Capacity, 0)
            .Number("Industry.Capacity", city.Industry.Capacity, 0)
            .Check();
    }

    /// <summary>D-114 "100 when that divisor is 0": only hospitals, partly served; the others need nothing.</summary>
    [Fact]
    public void AC27_D114_with_only_essential_buildings_short_supply_is_100_and_essential_supply_the_share()
    {
        var city = Step(Buildings(houses: 0, hospitals: 2, more: city =>
        {
            city.Utilities.SelfSupplied = true;
            city.Utilities.Ordered = 5;
        }));

        new Expect("2 hospitals (20), nothing else, ordered 5, after Step")
            .Number("Utilities.Shortage", city.Utilities.Shortage, 15)
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, 25)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Number("Health.Capacity", city.Health.Capacity, 25)
            .Number("Commercial.Capacity", city.Commercial.Capacity, 100)
            .Check();
    }

    // ---- AC-31, AC-32, AC-34 to AC-36 (D-122: bought by itself until the first plant) ----

    private static CityState Ac31City(double ordered, double budget = 10000) => Buildings(houses: 20, hospitals: 1, more: city =>
    {
        city.Utilities.Ordered = ordered;
        city.Economy.UtilityImportPrice = 15;
        city.Economy.Budget = budget;
    });

    [Fact]
    public void AC31_the_cover_buys_exactly_what_is_missing_and_is_paid_in_expenses()
    {
        var covered = Step(Ac31City(ordered: 10));
        var ordered = Step(Ac31City(ordered: 30));

        new Expect("20 houses and 1 hospital (30), no plant, ordered 10, price 15, WASTE, after Step")
            .That("Utilities.SelfSupplied: expected false (no plant yet), got true.", !covered.Utilities.SelfSupplied)
            .Number("Utilities.Imported", covered.Utilities.Imported, 30)
            .Number("Utilities.Shortage", covered.Utilities.Shortage, 0)
            .Number("Utilities.Supply", covered.Utilities.Supply, 100)
            .Number("Utilities.EssentialSupply", covered.Utilities.EssentialSupply, 100)
            .Number("Utilities.Wasted", covered.Utilities.Wasted, 0)
            .Number("Utilities.Exported", covered.Utilities.Exported, 0)
            .Number("Health.Capacity", covered.Health.Capacity, 100)
            .Number("Commercial.Capacity", covered.Commercial.Capacity, 100)
            .Number("Economy.Expenses - the same city with ordered 30 (20 x 15)", covered.Economy.Expenses - ordered.Economy.Expenses, 300)
            .Number("Economy.Budget: the same city with ordered 30, less 300", covered.Economy.Budget, ordered.Economy.Budget - 300)
            .Check();
    }

    /// <summary>The cover is not part of maintenance_cost (D4 adds it to expenses alone).</summary>
    [Fact]
    public void AC31_D4_the_cover_is_in_expenses_not_in_maintenance_cost()
    {
        var covered = Step(Ac31City(ordered: 10));
        var ordered = Step(Ac31City(ordered: 30));

        // 20 houses x 5 + 1 hospital x 100: no plant upkeep, no cover.
        Assert.Equal(200, covered.Economy.MaintenanceCost, Tolerance);
        Assert.Equal(ordered.Economy.MaintenanceCost, covered.Economy.MaintenanceCost, Tolerance);
        Assert.Equal(300, covered.Economy.Expenses - ordered.Economy.Expenses, Tolerance);
    }

    [Fact]
    public void AC32_the_cover_is_paid_even_when_the_budget_goes_below_0()
    {
        var covered = Step(Ac31City(ordered: 0, budget: 0));
        var ordered = Step(Ac31City(ordered: 30, budget: 0));

        new Expect("The city of AC-31 with Economy.Budget 0 and nothing ordered, after Step")
            .Number("Utilities.Imported", covered.Utilities.Imported, 30)
            .Number("Utilities.Supply", covered.Utilities.Supply, 100)
            .Number("Utilities.EssentialSupply", covered.Utilities.EssentialSupply, 100)
            .Number("Utilities.Shortage", covered.Utilities.Shortage, 0)
            .Number("Economy.Expenses - the same city with ordered 30 (30 x 15)", covered.Economy.Expenses - ordered.Economy.Expenses, 450)
            .That($"Economy.Budget: expected below 0, got {covered.Economy.Budget}.", covered.Economy.Budget < 0)
            .Check();
    }

    [Fact]
    public void AC34_a_surplus_from_orders_follows_surplus_mode_and_the_cover_is_0()
    {
        CityState Make(double ordered) => Buildings(houses: 20, more: city =>
        {
            city.Utilities.Ordered = ordered;
            city.Economy.UtilityImportPrice = 15;
            city.Economy.Budget = 1000;
        });

        var city = Step(Make(25));
        var exact = Step(Make(20));

        new Expect("20 houses, no plant, ordered 25, WASTE, price 15, after Step")
            .Number("Utilities.Imported", city.Utilities.Imported, 25)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 5)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Number("Economy.Expenses: the same as with ordered 20", city.Economy.Expenses, exact.Economy.Expenses)
            .Number("Economy.Expenses with ordered 20 (20 houses x 5, no cover)", exact.Economy.Expenses, 100)
            .Check();
    }

    /// <summary>The cover is never sold: with SELL and a short order, nothing is exported.</summary>
    [Fact]
    public void AC34_D122_the_cover_is_never_sold_or_wasted()
    {
        var city = Step(Buildings(houses: 20, more: city =>
        {
            city.Utilities.Ordered = 5;
            city.Utilities.SurplusMode = SurplusMode.Sell;
            city.Economy.UtilityImportPrice = 15;
            city.Economy.UtilityExportPrice = 5;
        }));

        new Expect("20 houses, no plant, ordered 5, SELL, after Step")
            .Number("Utilities.Imported", city.Utilities.Imported, 20)
            .Number("Utilities.Exported", city.Utilities.Exported, 0)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 0)
            .Number("Utilities.ExportRevenue", city.Utilities.ExportRevenue, 0)
            .Number("Economy.Expenses (100 upkeep + 15 x 15 cover)", city.Economy.Expenses, 325)
            .Check();
    }

    [Fact]
    public void AC35_build_plant_turns_self_supplied_true_for_good()
    {
        var city = Buildings(houses: 20, more: city => city.Economy.Budget = 5000);

        UtilitiesScript.Run(city, "AC-35",
                "print(Utilities.build_plant())",
                "print(Utilities.self_supplied)",
                "print(Utilities.remove_plant())",
                "print(Utilities.self_supplied, Utilities.plant_count)")
            .ShouldSucceedPrinting("true", "true", "true", "true 0");

        Step(city);
        new Expect("After a Step with nothing ordered")
            .That("Utilities.SelfSupplied: expected still true, got false.", city.Utilities.SelfSupplied)
            .Number("Utilities.Imported", city.Utilities.Imported, 0)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 20)
            .Number("Utilities.Supply", city.Utilities.Supply, 0)
            .Check();
    }

    [Fact]
    public void AC35_a_plant_count_set_by_the_host_turns_self_supplied_true_at_the_next_Step()
    {
        var city = Buildings(houses: 0, plants: 1);
        Assert.False(city.Utilities.SelfSupplied, "Setup: a new CityState is not self-supplied.");

        Step(city);

        Assert.True(city.Utilities.SelfSupplied, "Utilities.SelfSupplied after one Step with PlantCount 1 set by the host.");
        UtilitiesScript.Run(city, "AC-35 host", "print(Utilities.self_supplied)").ShouldSucceedPrinting("true");
    }

    /// <summary>D-122 "for good": a Step with no plant never turns it back.</summary>
    [Fact]
    public void AC35_D122_a_self_supplied_city_without_plants_stays_self_supplied_after_a_Step()
    {
        var city = Step(Buildings(houses: 20, more: city => city.Utilities.SelfSupplied = true));

        Assert.True(city.Utilities.SelfSupplied, "Utilities.SelfSupplied after a Step with no plant.");
        Assert.Equal(20, city.Utilities.Shortage, Tolerance);
    }

    /// <summary>
    /// Restated by spec 051 (B1, D-178), which supersedes "import price 30 at E": W1 sets the import price before E, so the
    /// cover is paid at the phase's price; in a boom (scheduled) 19.5: 20 x 19.5 = 390. The 30 set by the host is replaced.
    /// </summary>
    [Fact]
    public void AC36_with_import_price_30_at_E_a_cover_of_20_units_adds_600_to_expenses()
    {
        CityState Make(double ordered)
        {
            var city = Buildings(houses: 20, more: city =>
            {
                city.Utilities.Ordered = ordered;
                city.Economy.UtilityImportPrice = 30;
                city.Economy.Budget = 1000;
            });
            CitySimulation.ScheduleWorldEconomy(city, WorldEconomy.Boom);
            return city;
        }

        var covered = Step(Make(0));
        var ordered = Step(Make(20));

        new Expect("20 houses, no plant, nothing ordered, import price 30 set by the host, a boom scheduled, after Step")
            .Number("Utilities.Imported", covered.Utilities.Imported, 20)
            .Number("Economy.Expenses - the same city with ordered 20", covered.Economy.Expenses - ordered.Economy.Expenses, 390)
            .Check();
    }
}
