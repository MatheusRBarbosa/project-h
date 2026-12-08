using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Utilities;

/// <summary>
/// Spec 036 B, "The month (E)": AC-5 to AC-12, AC-14, AC-19 (carried from spec 035's AC-33) and AC-22, on the public
/// contract <see cref="CitySimulation"/>.
///
/// As the spec says: "Step" is one <c>CitySimulation.Step</c>; spec 035's constants and table E apply; the host may set
/// <c>Stored</c> and <c>StorageCount</c>; every criterion runs with <c>CityState.ChanceEventsOn</c> false (D-171), with any
/// random source. Here the random source answers every draw with its lower limit, except a draw from 1 to 100, answered
/// 100 (as spec 035's month-step tests do). Every value not named is a new CityState's (0, WASTE, SelfSupplied false,
/// prices 0). Units are compared within 0.001.
/// </summary>
public class StorageMonthStepTests
{
    private const double Tolerance = 0.001;

    private sealed class LowestRandom : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => (minInclusive, maxInclusive) == (1, 100) ? 100 : minInclusive;
    }

    /// <summary>Counts the draws, so AC-preamble's "storage itself draws nothing" can be compared.</summary>
    private sealed class CountingRandom : IRandomSource
    {
        public int Draws { get; private set; }

        public int Next(int minInclusive, int maxInclusive)
        {
            Draws++;
            return (minInclusive, maxInclusive) == (1, 100) ? 100 : minInclusive;
        }
    }

    private static CityState Step(CityState city)
    {
        new CitySimulation(new LowestRandom()).Step(city);
        return city;
    }

    private static CityState City(int houses, int plants = 0, int storages = 0, double stored = 0, SurplusMode mode = SurplusMode.Waste,
        int hospitals = 0, Action<CityState>? more = null)
        => StorageScript.Make(city =>
        {
            city.Housing.BuildingCount = houses;
            city.Health.BuildingCount = hospitals;
            city.Utilities.PlantCount = plants;
            city.Utilities.StorageCount = storages;
            city.Utilities.Stored = stored;
            city.Utilities.SurplusMode = mode;
            more?.Invoke(city);
        });

    /// <summary>
    /// "The code can read how much a storage holds" (D-083, A1): scripts read the values a Step left. Criteria whose
    /// numbers equal what a city without storage gives (AC-10, AC-11, AC-12, a full or empty storage, a failed city) end
    /// with it, so they also check that the storage they describe is the one scripts see.
    /// </summary>
    private static void ScriptsSee(CityState city)
        => StorageScript.Run(city, "scripts see the storage", "print(Utilities.stored, Utilities.drawn, Utilities.surplus_mode)")
            .ShouldSucceedPrinting($"{Text(city.Utilities.Stored)} {Text(city.Utilities.Drawn)} SurplusMode.{city.Utilities.SurplusMode.ToString().ToUpperInvariant()}");

    private static string Text(double value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);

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

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }

    // ---- AC-5 ----

    [Fact]
    public void AC5_with_20_houses_2_plants_1_storage_and_STORE_the_surplus_of_20_is_stored()
    {
        var city = Step(City(houses: 20, plants: 2, storages: 1, mode: SurplusMode.Store));

        new Expect("20 houses, 2 plants, 1 storage, STORE, after Step")
            .Number("Utilities.Stored", city.Utilities.Stored, 20)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 0)
            .Number("Utilities.Exported", city.Utilities.Exported, 0)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Number("Utilities.Drawn", city.Utilities.Drawn, 0)
            .Number("Utilities.ExportRevenue", city.Utilities.ExportRevenue, 0)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 0)
            .Check();
    }

    /// <summary>B5 over several months: 20 more each month until the room is used up, then the rest is wasted.</summary>
    [Fact]
    public void AC5_B5_stored_grows_by_20_a_month_up_to_the_capacity()
    {
        var city = City(houses: 20, plants: 2, storages: 1, mode: SurplusMode.Store);
        var seen = new List<(double Stored, double Wasted)>();
        for (var month = 0; month < 6; month++)
        {
            Step(city);
            seen.Add((city.Utilities.Stored, city.Utilities.Wasted));
        }

        Assert.Equal([(20.0, 0.0), (40, 0), (60, 0), (80, 0), (100, 0), (100, 20)], seen);
    }

    /// <summary>B5 with a fraction of room: min(surplus, capacity - stored) is kept.</summary>
    [Fact]
    public void AC5_B5_part_of_the_surplus_fits()
    {
        var city = Step(City(houses: 20, plants: 2, storages: 1, stored: 87.5, mode: SurplusMode.Store));

        new Expect("20 houses, 2 plants, 1 storage, stored 87.5, STORE, after Step")
            .Number("Utilities.Stored", city.Utilities.Stored, 100)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 7.5)
            .Number("Utilities.Exported", city.Utilities.Exported, 0)
            .Check();
    }

    /// <summary>A3, B5: capacity is storage_count x 100: two storages hold 200.</summary>
    [Fact]
    public void AC5_B5_two_storages_take_the_surplus_up_to_200()
    {
        var city = Step(City(houses: 20, plants: 2, storages: 2, stored: 190, mode: SurplusMode.Store));

        new Expect("20 houses, 2 plants, 2 storages, stored 190, STORE, after Step")
            .Number("Utilities.Stored", city.Utilities.Stored, 200)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 10)
            .Check();
    }

    /// <summary>A3: a storage built by the script counts at the next Step at once (D-142: it counts in the rules at once).</summary>
    [Fact]
    public void AC5_A3_a_storage_built_by_the_script_stores_at_the_next_Step()
    {
        var city = City(houses: 20, plants: 2, more: city => city.Economy.Budget = 5000);
        StorageScript.Run(city, "A3 build then step", "Utilities.build_storage()", "Utilities.set_surplus(SurplusMode.STORE)").ShouldSucceed();

        Step(city);

        Assert.Equal(20, city.Utilities.Stored, Tolerance);
        Assert.Equal(0, city.Utilities.Wasted, Tolerance);
    }

    /// <summary>B5 with orders: what arrives counts in the surplus like production.</summary>
    [Fact]
    public void AC5_B5_a_surplus_from_orders_is_stored_too()
    {
        var city = Step(City(houses: 20, storages: 1, mode: SurplusMode.Store, more: city => city.Utilities.Ordered = 35));

        new Expect("20 houses, no plant, 1 storage, ordered 35, STORE, after Step")
            .Number("Utilities.Imported", city.Utilities.Imported, 35)
            .Number("Utilities.Stored", city.Utilities.Stored, 15)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 0)
            .Number("Utilities.Drawn", city.Utilities.Drawn, 0)
            .Check();
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_the_same_city_with_stored_90_fills_to_100_and_wastes_10()
    {
        var city = Step(City(houses: 20, plants: 2, storages: 1, stored: 90, mode: SurplusMode.Store));

        new Expect("20 houses, 2 plants, 1 storage, stored 90, STORE, after Step")
            .Number("Utilities.Stored", city.Utilities.Stored, 100)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 10)
            .Number("Utilities.Exported", city.Utilities.Exported, 0)
            .Number("Utilities.Drawn", city.Utilities.Drawn, 0)
            .Check();
    }

    /// <summary>B5: "With STORE and no room, everything left over is wasted".</summary>
    [Fact]
    public void AC6_B5_with_the_storage_full_everything_left_over_is_wasted()
    {
        var city = Step(City(houses: 20, plants: 2, storages: 1, stored: 100, mode: SurplusMode.Store));

        new Expect("20 houses, 2 plants, 1 storage, stored 100, STORE, after Step")
            .Number("Utilities.Stored", city.Utilities.Stored, 100)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 20)
            .Number("Utilities.Exported", city.Utilities.Exported, 0)
            .Check();

        ScriptsSee(city);
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_with_no_plant_and_nothing_ordered_20_are_drawn_by_themselves()
    {
        var city = Step(City(houses: 20, storages: 1, stored: 50));

        new Expect("20 houses, 1 storage, stored 50, no plants, nothing ordered, WASTE, after Step")
            .Number("Utilities.Drawn", city.Utilities.Drawn, 20)
            .Number("Utilities.Stored", city.Utilities.Stored, 30)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 0)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Number("Utilities.Imported (the cover buys nothing: storage covered it)", city.Utilities.Imported, 0)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 0)
            .Check();
    }

    /// <summary>B2: "This happens in every surplus mode."</summary>
    [Theory]
    [InlineData(SurplusMode.Waste)]
    [InlineData(SurplusMode.Sell)]
    [InlineData(SurplusMode.Store)]
    public void AC7_B2_storage_is_drawn_in_every_surplus_mode(SurplusMode mode)
    {
        var city = Step(City(houses: 20, storages: 1, stored: 50, mode: mode));

        new Expect($"20 houses, 1 storage, stored 50, no plants, {mode}, after Step")
            .Number("Utilities.Drawn", city.Utilities.Drawn, 20)
            .Number("Utilities.Stored", city.Utilities.Stored, 30)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Check();
    }

    /// <summary>B: drawn is this month's: a month with no shortage sets it back to 0.</summary>
    [Fact]
    public void AC7_B2_drawn_is_0_again_in_a_month_with_enough()
    {
        var city = Step(City(houses: 20, storages: 1, stored: 50));
        Assert.Equal(20, city.Utilities.Drawn, Tolerance);

        city.Utilities.Ordered = 20;
        Step(city);

        Assert.Equal(0, city.Utilities.Drawn, Tolerance);
        Assert.Equal(30, city.Utilities.Stored, Tolerance);
    }

    /// <summary>B: "Utility put into storage at a month step can first be drawn at the next one."</summary>
    [Fact]
    public void AC7_B_what_is_stored_at_one_Step_is_drawn_at_the_next()
    {
        var city = City(houses: 20, plants: 2, storages: 1, mode: SurplusMode.Store);
        Step(city);
        Assert.Equal(20, city.Utilities.Stored, Tolerance);

        city.Utilities.PlantCount = 0;
        Step(city);

        new Expect("Stored 20 at a first Step, then no plant (self-supplied), after a second Step")
            .Number("Utilities.Drawn", city.Utilities.Drawn, 20)
            .Number("Utilities.Stored", city.Utilities.Stored, 0)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 0)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Check();
    }

    // ---- AC-8 ----

    [Fact]
    public void AC8_after_imports_only_the_missing_5_are_drawn()
    {
        var city = Step(City(houses: 20, storages: 1, stored: 50, more: city => city.Utilities.Ordered = 15));

        new Expect("20 houses, 1 storage, stored 50, ordered 15, after Step")
            .Number("Utilities.Imported", city.Utilities.Imported, 15)
            .Number("Utilities.Drawn", city.Utilities.Drawn, 5)
            .Number("Utilities.Stored", city.Utilities.Stored, 45)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 0)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Number("Utilities.Ordered", city.Utilities.Ordered, 0)
            .Check();
    }

    /// <summary>B1, B2: production counts before storage too: 1 plant (20) for 30 units draws 10.</summary>
    [Fact]
    public void AC8_B2_after_production_only_the_missing_10_are_drawn()
    {
        var city = Step(City(houses: 20, hospitals: 1, plants: 1, storages: 1, stored: 50));

        new Expect("20 houses and 1 hospital (30), 1 plant, 1 storage, stored 50, after Step")
            .Number("Utilities.Production", city.Utilities.Production, 20)
            .Number("Utilities.Drawn", city.Utilities.Drawn, 10)
            .Number("Utilities.Stored", city.Utilities.Stored, 40)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 0)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, 100)
            .Check();
    }

    // ---- AC-9 ----

    [Fact]
    public void AC9_not_enough_stored_draws_all_15_and_essential_buildings_are_served_first()
    {
        var city = Step(City(houses: 20, hospitals: 1, storages: 1, stored: 15, more: city => city.Utilities.SelfSupplied = true));

        new Expect("20 houses and 1 hospital (30), 1 storage, stored 15, SelfSupplied true, nothing else, after Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 30)
            .Number("Utilities.Drawn", city.Utilities.Drawn, 15)
            .Number("Utilities.Stored", city.Utilities.Stored, 0)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 15)
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, 100)
            .Number("Utilities.Supply", city.Utilities.Supply, 25)
            .Number("Utilities.Imported", city.Utilities.Imported, 0)
            .Check();
    }

    /// <summary>B6: what was drawn is shared like any other utility: storage alone below the essential need.</summary>
    [Fact]
    public void AC9_B6_a_draw_below_the_essential_need_gives_the_essential_buildings_what_there_is()
    {
        var city = Step(City(houses: 20, hospitals: 1, storages: 1, stored: 4, more: city => city.Utilities.SelfSupplied = true));

        new Expect("20 houses and 1 hospital (30), 1 storage, stored 4, SelfSupplied true, after Step")
            .Number("Utilities.Drawn", city.Utilities.Drawn, 4)
            .Number("Utilities.Stored", city.Utilities.Stored, 0)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 26)
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, 40)
            .Number("Utilities.Supply", city.Utilities.Supply, 0)
            .Check();
    }

    /// <summary>B2 with nothing stored: drawn is 0 and the shortage is as before.</summary>
    [Fact]
    public void AC9_B2_an_empty_storage_draws_0()
    {
        var city = Step(City(houses: 20, storages: 1, more: city => city.Utilities.SelfSupplied = true));

        new Expect("20 houses, 1 empty storage, SelfSupplied true, after Step")
            .Number("Utilities.Drawn", city.Utilities.Drawn, 0)
            .Number("Utilities.Stored", city.Utilities.Stored, 0)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 20)
            .Number("Utilities.Supply", city.Utilities.Supply, 0)
            .Check();

        ScriptsSee(city);
    }

    // ---- AC-10 ----

    [Fact]
    public void AC10_with_SELL_the_surplus_is_sold_and_storage_is_never_sold()
    {
        var city = Step(City(houses: 20, plants: 2, storages: 1, stored: 50, mode: SurplusMode.Sell));

        new Expect("20 houses, 2 plants, 1 storage, stored 50, SELL, after Step")
            .Number("Utilities.Exported", city.Utilities.Exported, 20)
            .Number("Utilities.Drawn", city.Utilities.Drawn, 0)
            .Number("Utilities.Stored", city.Utilities.Stored, 50)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 0)
            .Check();

        ScriptsSee(city);
    }

    [Fact]
    public void AC10_with_WASTE_the_surplus_is_wasted_and_storage_is_kept()
    {
        var city = Step(City(houses: 20, plants: 2, storages: 1, stored: 50, mode: SurplusMode.Waste));

        new Expect("20 houses, 2 plants, 1 storage, stored 50, WASTE, after Step")
            .Number("Utilities.Wasted", city.Utilities.Wasted, 20)
            .Number("Utilities.Stored", city.Utilities.Stored, 50)
            .Number("Utilities.Exported", city.Utilities.Exported, 0)
            .Number("Utilities.Drawn", city.Utilities.Drawn, 0)
            .Check();

        ScriptsSee(city);
    }

    /// <summary>B "never sold, in any mode": with a price, the revenue is the surplus's alone (20 x 5).</summary>
    [Fact]
    public void AC10_B_with_SELL_and_price_5_the_revenue_is_that_of_the_surplus_only()
    {
        var city = Step(City(houses: 20, plants: 2, storages: 1, stored: 50, mode: SurplusMode.Sell,
            more: city => city.Economy.UtilityExportPrice = 5));

        Assert.Equal(100, city.Utilities.ExportRevenue, Tolerance);
        Assert.Equal(50, city.Utilities.Stored, Tolerance);

        ScriptsSee(city);
    }

    // ---- AC-11 ----

    [Fact]
    public void AC11_stored_never_decays_over_3_Steps()
    {
        var city = City(houses: 20, storages: 1, stored: 50);
        var seen = new List<double>();
        for (var month = 0; month < 3; month++)
        {
            city.Utilities.Ordered = 20;
            Step(city);
            seen.Add(city.Utilities.Stored);
        }

        Assert.Equal([50.0, 50, 50], seen);

        ScriptsSee(city);
    }

    /// <summary>B: no decay in STORE either, with a full storage and nothing to add.</summary>
    [Fact]
    public void AC11_B_a_full_storage_stays_full_over_3_Steps_with_STORE()
    {
        var city = City(houses: 20, storages: 1, stored: 100, mode: SurplusMode.Store);
        for (var month = 0; month < 3; month++)
        {
            city.Utilities.Ordered = 20;
            Step(city);
            Assert.Equal(100, city.Utilities.Stored, Tolerance);
        }

        ScriptsSee(city);
    }

    // ---- AC-12 ----

    [Fact]
    public void AC12_STORE_with_no_storage_wastes_the_surplus()
    {
        var city = Step(City(houses: 20, plants: 2, mode: SurplusMode.Store));

        new Expect("20 houses, 2 plants, no storage, STORE, after Step")
            .Number("Utilities.Wasted", city.Utilities.Wasted, 20)
            .Number("Utilities.Stored", city.Utilities.Stored, 0)
            .Number("Utilities.Exported", city.Utilities.Exported, 0)
            .Check();

        ScriptsSee(city);
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_a_city_with_only_1_storage_has_maintenance_cost_15_and_consumption_0()
    {
        var city = Step(City(houses: 0, storages: 1));

        new Expect("A city with only 1 storage building, after Step")
            .Number("Economy.MaintenanceCost", city.Economy.MaintenanceCost, 15)
            .Number("Utilities.Consumption", city.Utilities.Consumption, 0)
            .Check();
    }

    /// <summary>B7: storage_count x StorageUpkeep is added to the rest: 20 houses (100), 2 plants (40), 3 storages (45).</summary>
    [Fact]
    public void AC14_B7_the_upkeep_of_each_storage_adds_to_maintenance_cost()
    {
        var with = Step(City(houses: 20, plants: 2, storages: 3));
        var without = Step(City(houses: 20, plants: 2));

        Assert.Equal(45, with.Economy.MaintenanceCost - without.Economy.MaintenanceCost, Tolerance);
        Assert.Equal(without.Utilities.Consumption, with.Utilities.Consumption, Tolerance);
    }

    /// <summary>A3: the upkeep is paid in expenses like every other upkeep: the budget drops by 15 more.</summary>
    [Fact]
    public void AC14_A3_the_upkeep_is_paid_from_the_budget()
    {
        var with = Step(City(houses: 0, storages: 1, more: city => city.Economy.Budget = 1000));
        var without = Step(City(houses: 0, more: city => city.Economy.Budget = 1000));

        Assert.Equal(15, without.Economy.Budget - with.Economy.Budget, Tolerance);
        Assert.Equal(15, with.Economy.Expenses - without.Economy.Expenses, Tolerance);
    }

    // ---- AC-19 (spec 035's AC-33) ----

    [Fact]
    public void AC19_storage_is_drawn_before_the_cover_and_the_cover_buys_the_remaining_5()
    {
        var city = Step(City(houses: 20, storages: 1, stored: 15));

        new Expect("20 houses, 1 storage, stored 15, no plant, SelfSupplied false, nothing ordered, after Step")
            .Number("Utilities.Drawn", city.Utilities.Drawn, 15)
            .Number("Utilities.Stored", city.Utilities.Stored, 0)
            .Number("Utilities.Imported", city.Utilities.Imported, 5)
            .Number("Utilities.Shortage", city.Utilities.Shortage, 0)
            .Number("Utilities.Supply", city.Utilities.Supply, 100)
            .Check();
    }

    /// <summary>B4 (D-122): the cover is paid at the import price for the 5 units only.</summary>
    [Fact]
    public void AC19_B4_only_the_5_units_of_the_cover_are_paid()
    {
        CityState Make(double stored) => City(houses: 20, storages: 1, stored: stored, more: city =>
        {
            city.Economy.UtilityImportPrice = 15;
            city.Economy.Budget = 1000;
        });

        var partly = Step(Make(15));
        var fully = Step(Make(20));

        Assert.Equal(0, fully.Utilities.Imported, Tolerance);
        Assert.Equal(75, partly.Economy.Expenses - fully.Economy.Expenses, Tolerance);
    }

    // ---- AC-22 ----

    [Fact]
    public void AC22_a_count_lowered_by_the_host_leaves_stored_150_and_E_neither_adds_nor_trims()
    {
        var city = City(houses: 20, plants: 2, storages: 2, stored: 150, mode: SurplusMode.Store);
        city.Utilities.StorageCount = 1;
        Assert.Equal(150, city.Utilities.Stored);
        Assert.Equal(100, city.Utilities.StorageCapacity);

        Step(city);

        new Expect("20 houses, 2 plants, StorageCount 2 then 1, Stored 150, STORE, after Step")
            .Number("Utilities.Stored", city.Utilities.Stored, 150)
            .Number("Utilities.Wasted", city.Utilities.Wasted, 20)
            .Number("Utilities.Drawn", city.Utilities.Drawn, 0)
            .Number("Utilities.StorageCapacity", city.Utilities.StorageCapacity, 100)
            .Check();
    }

    /// <summary>A2: "E ... draws from it as usual" while stored is above the capacity.</summary>
    [Fact]
    public void AC22_A2_stored_above_the_capacity_is_drawn_as_usual()
    {
        var city = City(houses: 20, storages: 2, stored: 150);
        city.Utilities.StorageCount = 1;

        Step(city);

        Assert.Equal(20, city.Utilities.Drawn, Tolerance);
        Assert.Equal(130, city.Utilities.Stored, Tolerance);
    }

    // ---- The AC preamble and B: what storage leaves alone ----

    /// <summary>"storage itself draws nothing": a city with storage asks the random source as often as the same city without.</summary>
    [Fact]
    public void Preamble_storage_asks_no_draw()
    {
        var withStorage = new CountingRandom();
        var without = new CountingRandom();
        var a = City(houses: 20, hospitals: 1, plants: 1, storages: 2, stored: 60, mode: SurplusMode.Store);
        var b = City(houses: 20, hospitals: 1, plants: 1, mode: SurplusMode.Store);

        new CitySimulation(withStorage).Step(a);
        new CitySimulation(without).Step(b);

        Assert.True(withStorage.Draws == without.Draws, $"With storage the Step drew {withStorage.Draws} times; without, {without.Draws}.");
        Assert.Equal(10, a.Utilities.Drawn, Tolerance);
    }

    /// <summary>B: "A failed city (spec 068) runs no month step, so nothing is stored or drawn."</summary>
    [Fact]
    public void B_a_failed_city_stores_and_draws_nothing()
    {
        var stores = City(houses: 20, plants: 2, storages: 1, stored: 40, mode: SurplusMode.Store, more: city => city.Economy.Failed = true);
        var draws = City(houses: 20, storages: 1, stored: 40, more: city =>
        {
            city.Economy.Failed = true;
            city.Utilities.Drawn = 3;
        });

        Step(stores);
        Step(draws);

        Assert.Equal(40, stores.Utilities.Stored);
        Assert.Equal(40, draws.Utilities.Stored);
        Assert.Equal(3, draws.Utilities.Drawn);

        ScriptsSee(stores);
        ScriptsSee(draws);
    }

    /// <summary>
    /// Only meaningful once storage is built: the setup of the failed-city check stores when the city has not failed.
    /// </summary>
    [Fact]
    public void B_the_same_cities_store_and_draw_when_not_failed()
    {
        var stores = Step(City(houses: 20, plants: 2, storages: 1, stored: 40, mode: SurplusMode.Store));
        var draws = Step(City(houses: 20, storages: 1, stored: 40));

        Assert.Equal(60, stores.Utilities.Stored, Tolerance);
        Assert.Equal(20, draws.Utilities.Stored, Tolerance);
    }

    /// <summary>Note for the qa-agent: "With no storage and SurplusMode WASTE or SELL every other result is unchanged."</summary>
    [Theory]
    [InlineData(SurplusMode.Waste)]
    [InlineData(SurplusMode.Sell)]
    public void Note_a_storage_with_nothing_in_it_and_no_shortage_changes_no_utility_result(SurplusMode mode)
    {
        var with = Step(City(houses: 20, plants: 2, mode: mode, more: city => city.Utilities.StorageCount = 1));
        var without = Step(City(houses: 20, plants: 2, mode: mode));

        new Expect($"20 houses, 2 plants, {mode}, with an empty storage, compared with the same city without")
            .Number("Utilities.Wasted", with.Utilities.Wasted, without.Utilities.Wasted)
            .Number("Utilities.Exported", with.Utilities.Exported, without.Utilities.Exported)
            .Number("Utilities.Supply", with.Utilities.Supply, without.Utilities.Supply)
            .Number("Utilities.Stored", with.Utilities.Stored, 0)
            .Number("Utilities.Drawn", with.Utilities.Drawn, 0)
            .Number("Economy.MaintenanceCost (less the storage's 15)", with.Economy.MaintenanceCost - 15, without.Economy.MaintenanceCost)
            .Check();
    }
}
