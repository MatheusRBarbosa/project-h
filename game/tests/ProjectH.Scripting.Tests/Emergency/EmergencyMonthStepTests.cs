using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Emergency;

/// <summary>
/// Spec 041 "Happiness" (AC-16, AC-30), "Money, utility and jobs" (AC-17 to AC-20, AC-A1) and the month-step rules of
/// sections E and F they rest on, on the public contract <see cref="CitySimulation"/>. "Step" is one CitySimulation.Step
/// with a scripted random source. "Enough utility" is <see cref="Utility.OrderConsumption"/> (Utilities.Ordered =
/// consumption, which counts UtilityPerFireStation 5, F5) right before each Step. Every value not named is 0. Money and
/// percentages are compared within 0.001.
///
/// City H (spec 040's): 100 people, 20 houses on the grid, 1 hospital with 5 staff, no towers, enough utility, and a random
/// source that draws 1 for the health demand and 1 for each new patient's care (<see cref="LowestRandom"/>). Its one new
/// patient is treated at once, so with no towers and no crime before the Step its happiness is 95.
///
/// Spec 042 restates the tests here that hold a fire across a Step, since the Step now runs the month's emergency ticks
/// first: the fires grow (to stage 3, not burning down within one month), the spreading draws (1 to 100) are answered
/// with 100 so no fire spreads (<see cref="NoSpreadLowestRandom"/>), and a crewed truck puts its fire out (AC16_E1).
///
/// AC-20's first half ("with no fire station and no incident, every existing month-step test gives its expected values")
/// is the existing month-step suites (Simulation/, Utilities/, Telecom/, Offices/, Security/), none of which changes;
/// AC20_ below is its second half.
///
/// Restated by spec 045 (C2, D-096, its note for the qa-agent): happiness also subtracts TransportMaxBonus (5) and adds
/// Transport.happiness_bonus; these cities have no transport line, so every happiness here is 5 lower than spec 041 states
/// (City H's is 90 with no fire), unless clamped at 0. The tests named after a happiness are renamed with the new value.
///
/// Restated by spec 046 (C2, D-097, its note for the qa-agent): happiness also subtracts LeisureMaxBonus (10) and adds
/// Leisure.happiness_bonus; these cities have no leisure place, so every happiness here is 10 lower again (City H's is 80
/// with no fire), unless clamped at 0. The tests named after a happiness are renamed with the new value.
///
/// Changed by spec 055 (B1, B3, E1, its note for the qa-agent): happiness eases half the way from its value before the Step
/// toward a target resting at 50, and fire stays a penalty (not a need). City H and the other cities whose happiness is read
/// start at Population.Happiness 50 set by the host and have no need, so nobody falls ill: with no fire happiness stays 50,
/// and f burning fires give a target of 50 − min(20, 2 x f), half of which is lost in one Step. Renamed again.
/// </summary>
public class EmergencyMonthStepTests
{
    private const double Tolerance = 0.001;

    /// <summary>
    /// Every draw gets its lower limit (so fires spread: 1 is below FireSpreadChance), except Q3's earthquake chance
    /// (restated by spec 049, its note for the qa-agent): the draw from 1 to 100 that comes after the health demand draw (1 to
    /// 5) is Q3's, answered 100, so no earthquake is forecast. Spreading draws come only from the emergency ticks, which run
    /// before the health draws of a Step or in Advance.
    /// </summary>
    private sealed class LowestRandom : IRandomSource
    {
        private bool _afterHealthDemand;

        public int Next(int minInclusive, int maxInclusive)
        {
            // Changed by spec 057 (its note for the qa-agent): the chance fire draw of every emergency tick (1 to FireDrawMax,
            // 1,000,000) is answered with its upper limit, so no fire starts by chance and every expected value holds.
            if ((minInclusive, maxInclusive) == (1, 1_000_000))
            {
                return maxInclusive;
            }

            if ((minInclusive, maxInclusive) == (1, 5))
            {
                _afterHealthDemand = true;
            }
            else if (_afterHealthDemand && (minInclusive, maxInclusive) == (1, 100))
            {
                _afterHealthDemand = false;
                return 100;
            }

            return minInclusive;
        }
    }

    private sealed class HighestRandom : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => maxInclusive;
    }

    /// <summary>
    /// Spec 042's note for AC-16: "Answer the spreading draws with 100 and the health draws with 1". Spreading draws are the
    /// only draws from 1 to 100 (spec 042 C1); every other draw gets its lower limit, as City H's.
    /// </summary>
    private sealed class NoSpreadLowestRandom : IRandomSource
    {
        // Changed by spec 057 (its note for the qa-agent): the chance fire draw of every emergency tick (1 to FireDrawMax,
        // 1,000,000) is answered with its upper limit, so no fire starts by chance and every expected value holds.
        public int Next(int minInclusive, int maxInclusive)
            => (minInclusive, maxInclusive) is (1, 100) or (1, 1_000_000) ? maxInclusive : minInclusive;
    }

    private static CityState Step(CityState city, IRandomSource? random = null)
    {
        new CitySimulation(random ?? new LowestRandom()).Step(city);
        return city;
    }

    /// <summary>"Enough utility", then a Step.</summary>
    private static CityState StepWithEnoughUtility(CityState city) => Step(Utility.OrderConsumption(city));

    /// <summary>"Enough utility", then a Step whose fires do not spread (spec 042's note for AC-16).</summary>
    private static CityState StepWithoutSpreading(CityState city) => Step(Utility.OrderConsumption(city), new NoSpreadLowestRandom());

    /// <summary>City H, its houses (and hospital) synced onto the city's grid, with <paramref name="more"/> applied first.</summary>
    private static CityState CityH(Action<CityState>? more = null)
    {
        var city = EmergencyScript.City(people: 100, houses: 20, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            city.Population.Happiness = 50; // spec 055 (its note for the qa-agent): a known start
            more?.Invoke(city);
        });
        city.Grid.Sync(city);
        return city;
    }

    /// <summary>Collects every mismatch of one criterion and fails once, listing them all.</summary>
    private sealed class Expect(string when)
    {
        private readonly List<string> _problems = [];

        public Expect Number(string what, double actual, double expected)
        {
            if (!(Math.Abs(actual - expected) <= Tolerance))
            {
                _problems.Add($"{what}: expected {expected.ToString(CultureInfo.InvariantCulture)} (within {Tolerance}), got {actual.ToString(CultureInfo.InvariantCulture)}.");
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

        /// <summary>What a script reads: CityModules.ReadText(city, module, name).</summary>
        public Expect Reads(CityState city, string module, string name, string expected)
            => Text($"ReadText(\"{module}\", \"{name}\")", EmergencyScript.Safe(() => CityModules.ReadText(city, module, name)), expected);

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }

    // ---- AC-16: fires lower happiness ----

    [Fact]
    public void AC16_city_H_with_no_fire_has_happiness_50_changed_by_055()
    {
        var city = CityH();

        StepWithEnoughUtility(city);

        new Expect("City H, no fire, no need, happiness 50, after one Step")
            .Number("Population.Happiness (spec 055: rests at 50)", city.Population.Happiness, 50)
            .Reads(city, "Emergency", "fires", "0")
            .Check();
    }

    [Fact]
    public void AC16_city_H_with_two_fires_has_happiness_48_changed_by_055()
    {
        var city = CityH();
        Assert.Equal(1, EmergencyScript.Fire(city, 0, 0));
        Assert.Equal(2, EmergencyScript.Fire(city, 0, -1));

        StepWithoutSpreading(city);

        new Expect("City H with fires on (0, 0) and (0, -1), after one Step (target 50 − 2 x 2 = 46)")
            .Number("Population.Happiness", city.Population.Happiness, 48)
            .Reads(city, "Emergency", "fires", "2")
            .Check();
    }

    [Fact]
    public void AC16_city_H_with_twelve_fires_has_happiness_40_the_penalty_capped_at_20_changed_by_055()
    {
        var city = CityH();
        var cells = CityGrid.FillOrder(CityGrid.DefaultSize).Take(12).ToArray();
        var ids = cells.Select(cell => EmergencyScript.Fire(city, cell.X, cell.Z)).ToArray();
        Assert.Equal(Enumerable.Range(1, 12), ids);

        StepWithoutSpreading(city);

        new Expect("City H with fires on its first 12 houses, after one Step (target 50 − min(20, 2 x 12) = 30)")
            .Number("Population.Happiness", city.Population.Happiness, 40)
            .Reads(city, "Emergency", "fires", "12")
            .Check();
    }

    /// <summary>
    /// E1: fire_penalty = min(FirePenaltyMax, FireBurningPenalty x fires): 10 fires reach the cap exactly, 11 add nothing more.
    /// Restated by spec 045 (C2): from 90, not 95. Restated by spec 046 (C2): from 80, not 90. Changed by spec 055 (B3): the
    /// target is 50 − the penalty, and happiness moves half the way there from 50: 50 − min(10, f).
    /// </summary>
    [Theory]
    [InlineData(1, 49)]
    [InlineData(5, 45)]
    [InlineData(10, 40)]
    [InlineData(11, 40)]
    public void AC16_E1_each_burning_fire_costs_2_points_up_to_20(int fires, double happiness)
    {
        var city = CityH();
        foreach (var cell in CityGrid.FillOrder(CityGrid.DefaultSize).Take(fires))
        {
            Assert.True(EmergencyScript.Fire(city, cell.X, cell.Z) > 0, $"Setup: StartFire on ({cell.X}, {cell.Z}) returned 0.");
        }

        StepWithoutSpreading(city);

        Assert.Equal(happiness, city.Population.Happiness, 3);
    }

    /// <summary>
    /// E1, restated by spec 042 (its note for the qa-agent): the crewed truck puts the fire out during the Step's ticks, so
    /// it no longer counts at M3: happiness 95 and incidents 0 after the Step. City H's fire station stands on (-2, -2)
    /// (the hospital takes (1, 2)): a 1.2 s trip to (0, 0), out at 3.5 s, before the fire grows. Restated by spec 045 (C2):
    /// happiness 90 (no transport line). Changed by spec 055 (B1): happiness 50, the resting point.
    /// </summary>
    [Fact]
    public void AC16_E1_a_fire_a_crew_puts_out_during_the_Steps_ticks_no_longer_counts()
    {
        var city = CityH(city =>
        {
            city.Emergency.BuildingCount = 1;
            city.Emergency.StaffCount = 6;
            city.Emergency.Capacity = 100;
        });
        Assert.Equal(1, EmergencyScript.Fire(city, 0, 0));
        Assert.Equal("1", EmergencyScript.WithTruck(city));

        StepWithoutSpreading(city);

        new Expect("City H with a crewed fire station and a fire on (0, 0), after one Step")
            .Number("Population.Happiness (spec 055: 50)", city.Population.Happiness, 50)
            .Reads(city, "Emergency", "incidents", "0")
            .Reads(city, "Emergency", "fires_put_out", "0")
            .Check();
    }

    // ---- AC-30: a fire whose house is gone carries no penalty ----

    [Fact]
    public void AC30_a_fire_whose_house_is_gone_when_M3_runs_counts_for_nothing_and_ends_at_item_F()
    {
        var city = EmergencyScript.City(houses: 20, more: city => city.Population.Happiness = 50); // spec 055: a known start
        city.Grid.Sync(city);
        Assert.Equal(1, EmergencyScript.Fire(city, 0, 0));
        Assert.Equal(2, EmergencyScript.Fire(city, -1, 2));
        city.Housing.BuildingCount = 19; // not synced: item T syncs the grid before M3

        Step(city, new HighestRandom());

        new Expect("0 people, 20 houses, fires on (0, 0) and (-1, 2), Housing.BuildingCount 19 before the Step")
            .Number("Population.Happiness (spec 055: target 50 − 2, only the fire on (0, 0) counts)", city.Population.Happiness, 49)
            .Reads(city, "Emergency", "incidents", "1")
            .Text("ActiveIncidents", EmergencyScript.Order(city), "1")
            .Text("stage of incident 1 (spec 042: it grows during the Step's ticks)", EmergencyScript.Safe(() => city.Emergency.ActiveIncidents.Single().Stage), "3")
            .Check();
    }

    /// <summary>
    /// E3: "A city with no fires has a fire penalty of 0": a fire that ended before the Step leaves nothing behind. Restated
    /// by spec 045 (C2): happiness 90 (no transport line).
    /// </summary>
    [Fact]
    public void AC30_E3_after_the_only_fire_has_ended_the_next_Step_has_no_penalty()
    {
        var city = EmergencyScript.City(houses: 20, more: city => city.Population.Happiness = 50); // spec 055: a known start
        city.Grid.Sync(city);
        Assert.Equal(1, EmergencyScript.Fire(city, -1, 2));
        city.Housing.BuildingCount = 19;

        Step(city, new HighestRandom());
        // Changed by spec 055 (B6): the host keeps the city empty, since the 5 newcomers forecast at the first Step would
        // bring their education (spec 055 AC-7) and its bonus.
        city.Population.Growth = 0;
        Step(city, new HighestRandom());

        Assert.Equal(50, city.Population.Happiness, 3); // changed by spec 055 (B1): it rests at 50
        Assert.Equal("0", EmergencyScript.Reads(city, "incidents"));
    }

    // ---- AC-17: utility and upkeep ----

    [Fact]
    public void AC17_a_fire_station_uses_5_units_and_costs_60_a_month()
    {
        var city = EmergencyScript.City(houses: 20, stations: 1, budget: 10000);

        Step(city);

        // Restated by spec 051 (AC-18, D-178): a bare CityState pays its utility cover at 15 a unit from its first Step:
        // 25 x 15 = 375 on top of the upkeep.
        new Expect("Budget 10000, 20 houses, nobody, 1 fire station, nothing ordered, after a Step")
            .Number("Utilities.Consumption (20 + 5)", city.Utilities.Consumption, 25)
            .Number("Economy.MaintenanceCost (20 x 5 + 60)", city.Economy.MaintenanceCost, 160)
            .Number("Economy.Expenses (160 + 25 x 15)", city.Economy.Expenses, 535)
            .Number("Economy.Budget", city.Economy.Budget, 9465)
            .Check();
    }

    // ---- AC-18: salaries ----

    [Fact]
    public void AC18_three_firefighters_cost_300_and_expenses_are_370()
    {
        var city = EmergencyScript.City(people: 10, houses: 2, stations: 1, firefighters: 3);

        StepWithEnoughUtility(city);

        new Expect("10 people, 2 houses, 1 fire station, 3 firefighters, enough utility (7), after a Step")
            .Number("Utilities.Consumption (2 + 5)", city.Utilities.Consumption, 7)
            .Reads(city, "Emergency", "operational_cost", "300")
            .Number("Economy.Expenses (2 x 5 + 60 + 300)", city.Economy.Expenses, 370)
            .Number("Emergency.StaffCount", city.Emergency.StaffCount, 3)
            .Check();
    }

    /// <summary>F3, F4: firefighters are employed (M8) and their pay is in the housing tax base like other employed people.</summary>
    [Fact]
    public void AC18_F4_firefighters_count_in_the_employment_rate_and_the_housing_tax_base()
    {
        var city = EmergencyScript.City(people: 10, houses: 2, stations: 1, firefighters: 3, more: city => city.Economy.HousingTaxRate = 10);

        StepWithEnoughUtility(city);

        new Expect("10 people, 3 firefighters, housing tax 10 %, after a Step")
            .Number("Population.EmploymentRate (3 of the 8 adults; changed by spec 061, B3: was 3 of 10)", city.Population.EmploymentRate, 37.5)
            .Number("Economy.TaxRevenue (10 % of 3 x 100)", city.Economy.TaxRevenue, 30)
            .Check();
    }

    // ---- AC-19: firefighters are let go after officers ----

    [Fact]
    public void AC19_when_people_leave_officers_go_before_firefighters()
    {
        var city = EmergencyScript.City(people: 10, houses: 2, stations: 1, firefighters: 6, more: city =>
        {
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 2;
        });
        city.Housing.BuildingCount = 1;

        Step(city);

        new Expect("10 people, 1 police station with 2 officers, 1 fire station with 6 firefighters, Housing.BuildingCount 1, after a Step")
            .Number("Population.Count", city.Population.Count, 5)
            .Number("Security.StaffCount", city.Security.StaffCount, 0)
            .Number("Emergency.StaffCount (changed by spec 061, B2: 1 of the 5 is a child, so 4 adults; was 5)", city.Emergency.StaffCount, 4)
            .Check();
    }

    /// <summary>F3 step 2: "... firefighters, and offices last": health staff go before firefighters too.</summary>
    [Fact]
    public void AC19_F3_health_staff_go_before_firefighters()
    {
        var city = EmergencyScript.City(people: 8, houses: 2, stations: 1, firefighters: 6, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 2;
        });
        city.Housing.BuildingCount = 1;

        Step(city);

        new Expect("8 people, 2 health staff, 6 firefighters, Housing.BuildingCount 1, after a Step")
            .Number("Population.Count", city.Population.Count, 5)
            .Number("Health.StaffCount", city.Health.StaffCount, 0)
            .Number("Emergency.StaffCount (changed by spec 061, B2: 1 of the 5 is a child, so 4 adults; was 5)", city.Emergency.StaffCount, 4)
            .Check();
    }

    /// <summary>F3 step 1: "firefighters above building_count x TrucksPerStation x FirefightersPerTruck leave".</summary>
    [Fact]
    public void AC19_F3_firefighters_above_the_stations_jobs_leave_at_the_Step()
    {
        var city = EmergencyScript.City(people: 20, houses: 4, stations: 1, firefighters: 9);

        StepWithEnoughUtility(city);

        Assert.Equal(6, city.Emergency.StaffCount);
    }

    // ---- AC-20: no incident, no change ----

    [Fact]
    public void AC20_a_city_with_stations_and_firefighters_but_no_incident_keeps_0_incidents_and_no_fire_penalty()
    {
        var city = CityH(city =>
        {
            city.Emergency.BuildingCount = 1;
            city.Emergency.StaffCount = 6;
        });

        for (var month = 1; month <= 3; month++)
        {
            StepWithEnoughUtility(city);
            var expect = new Expect($"City H with 1 fire station and 6 firefighters, no incident, after Step {month}")
                .Reads(city, "Emergency", "incidents", "0")
                .Reads(city, "Emergency", "fires", "0")
                .Reads(city, "Emergency", "trucks_busy", "0")
                .Reads(city, "Emergency", "capacity", "100")
                .Text("ActiveIncidents", EmergencyScript.Order(city), "");
            if (month == 1)
            {
                expect.Number("Population.Happiness (spec 055: 50, no fire penalty, no need)", city.Population.Happiness, 50);
            }

            expect.Check();
        }
    }

    /// <summary>
    /// E3, AC-20: the fire penalty is 0 with no fires, so happiness is what it is with no fire service at all, Step after
    /// Step: 20 houses and nobody, with 2 fire stations or none, give the same happiness.
    /// </summary>
    [Fact]
    public void AC20_E3_with_no_fires_happiness_is_that_of_a_city_without_a_fire_service()
    {
        var withStation = EmergencyScript.City(houses: 20, stations: 2, more: city => city.Grid.Sync(city));
        var without = EmergencyScript.City(houses: 20, more: city => city.Grid.Sync(city));

        for (var month = 1; month <= 3; month++)
        {
            StepWithEnoughUtility(withStation);
            StepWithEnoughUtility(without);
            Assert.Equal(without.Population.Happiness, withStation.Population.Happiness, 9);
            Assert.Equal("0 0", $"{EmergencyScript.Reads(withStation, "fires")} {EmergencyScript.Reads(withStation, "incidents")}");
        }
    }

    // ---- AC-A1: capacity follows the essential supply ----

    [Theory]
    [InlineData(5, 100, 0, 100)]
    [InlineData(2.5, 50, 0, 50)]
    public void ACA1_capacity_follows_the_essential_supply_on_a_self_supplied_city(double ordered, double essentialSupply, double supply, double capacity)
    {
        var city = EmergencyScript.City(houses: 20, stations: 1, more: city =>
        {
            city.Utilities.SelfSupplied = true;
            city.Utilities.Ordered = ordered;
        });

        Step(city);

        new Expect($"Self-supplied, 20 houses and 1 fire station (consumption 25, essential need 5), Ordered {ordered}, after a Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 25)
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, essentialSupply)
            .Number("Utilities.Supply", city.Utilities.Supply, supply)
            .Number("Emergency.Capacity", city.Emergency.Capacity, capacity)
            .Reads(city, "Emergency", "capacity", capacity.ToString(CultureInfo.InvariantCulture))
            .Check();
    }

    /// <summary>F2 (D-114): with a hospital and a police station too, the essential need is 10 + 5 + 5 and they share it alike.</summary>
    [Fact]
    public void ACA1_F2_fire_stations_share_the_essential_supply_with_hospitals_and_police()
    {
        var city = EmergencyScript.City(houses: 20, stations: 1, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Security.BuildingCount = 1;
            city.Utilities.SelfSupplied = true;
            city.Utilities.Ordered = 10;
        });

        Step(city);

        new Expect("Self-supplied, 20 houses, 1 hospital, 1 police station, 1 fire station, Ordered 10, after a Step")
            .Number("Utilities.Consumption (20 + 10 + 5 + 5)", city.Utilities.Consumption, 40)
            .Number("Utilities.EssentialSupply (10 of 20)", city.Utilities.EssentialSupply, 50)
            .Number("Health.Capacity", city.Health.Capacity, 50)
            .Number("Security.Capacity", city.Security.Capacity, 50)
            .Number("Emergency.Capacity", city.Emergency.Capacity, 50)
            .Check();
    }

    // ---- F1: item F ----

    /// <summary>F1: "fires_put_out and houses_lost start again at 0" at each month step; incidents carry on.</summary>
    [Fact]
    public void F1_item_F_sets_fires_put_out_and_houses_lost_back_to_0_and_incidents_carry_on()
    {
        var city = EmergencyScript.CityF(city =>
        {
            city.Emergency.FiresPutOut = 3;
            city.Emergency.HousesLost = 2;
        });
        Assert.Equal(1, EmergencyScript.Fire(city, 0, 0));

        StepWithoutSpreading(city); // spec 042: the fire grows during the Step's ticks; it must not spread

        new Expect("City F with FiresPutOut 3, HousesLost 2 and a fire, after a Step")
            .Number("Emergency.FiresPutOut", city.Emergency.FiresPutOut, 0)
            .Number("Emergency.HousesLost", city.Emergency.HousesLost, 0)
            .Reads(city, "Emergency", "incidents", "1")
            .Check();
    }

    /// <summary>F1: item F runs the dispatch check, so a station built by the host since the last check sends its truck at the Step.</summary>
    [Fact]
    public void F1_item_F_sends_a_truck_the_host_crewed_since_the_last_check()
    {
        var city = EmergencyScript.CityF();
        Assert.Equal(1, EmergencyScript.Fire(city, 0, 0));
        city.Emergency.BuildingCount = 1;
        city.Emergency.StaffCount = 3;
        Assert.Equal("", EmergencyScript.WithTruck(city));

        StepWithoutSpreading(city);

        Assert.Equal("1", EmergencyScript.WithTruck(city));
        Assert.Equal("1", EmergencyScript.Reads(city, "trucks_busy"));
    }
}
