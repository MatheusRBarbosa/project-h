using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.EnvironmentModule;

/// <summary>
/// Spec 047 "Pollution in the month step" and "Sickness": AC-4 to AC-8, AC-10, AC-11, AC-18 and the rules of section B
/// (item N after M1 and before M2, the health demand, M0, utility and upkeep), on the public contract
/// <see cref="CitySimulation"/>. "Step" is one CitySimulation.Step with a scripted random source (unless a criterion scripts
/// the draws, always the lower limit: health demand 1 %, every patient needs 1 care point). As the spec's preamble says,
/// Population.Growth is 0 and there are enough houses, so M1 changes nobody; when a criterion steps more than once, the
/// count and Growth are set back before each Step, and Utilities.Ordered (which a Step spends) is set again. "Supply 100"
/// means Utilities.Ordered set to the month's consumption before the Step. Percentages and money within 0.001.
///
/// Earlier tests restated by this spec (its note for the qa-agent: cities above about 125 people or with workshops now
/// pollute, so more of their people may fall ill): see the "Restated by spec 047" notes in SecurityMonthStepTests (AC9_D5
/// and the cities that follow it) and in any other month-step test the note names; Support/Utility.cs orders the stations'
/// utility too.
/// </summary>
public class EnvironmentMonthStepTests
{
    private const double Tolerance = 0.001;

    /// <summary>
    /// A scripted random source: it returns the listed numbers in order and then the lower limit of every later call, and
    /// records every call's limits.
    /// </summary>
    private sealed class ScriptedRandom(params int[] numbers) : IRandomSource
    {
        private int _next;

        public List<(int Min, int Max)> Calls { get; } = [];

        public int Next(int minInclusive, int maxInclusive)
        {
            Calls.Add((minInclusive, maxInclusive));
            // Changed by spec 057 (its note for the qa-agent): the chance fire draw of every emergency tick (1 to FireDrawMax,
            // 1,000,000) is answered with its upper limit, without taking a listed number, so no fire starts by chance.
            if ((minInclusive, maxInclusive) == (1, 1_000_000))
            {
                return maxInclusive;
            }

            // Restated by spec 049 (its note for the qa-agent): past the listed numbers, Q3's earthquake chance (1 to 100) is
            // answered 100, so no earthquake is forecast; every other draw gets its lower limit. Restated by spec 052 (its note
            // for the qa-agent): I2's crisis, outbreak and festival draws (1 to 100) are answered 100 the same way: no event.
            // Changed by spec 058 (its note for the qa-agent): and W3's energy crisis draw (1 to 100), the Step's last: no crisis.
            return _next < numbers.Length ? numbers[_next++] : (minInclusive, maxInclusive) == (1, 100) ? 100 : minInclusive;
        }
    }

    /// <summary>The spec's standing conditions: Growth 0 and enough houses for the people.</summary>
    private static CityState CityOf(int people, int houses, int workshops = 0, int stations = 0, double budget = 0)
        => City.Make(city =>
        {
            city.Population.Count = people;
            city.Population.Growth = 0;
            city.Housing.BuildingCount = houses;
            city.Industry.BuildingCount = workshops;
            city.Environment.BuildingCount = stations;
            city.Economy.Budget = budget;
        });

    /// <summary>
    /// Spec 055 (C1, C3, its note for the qa-agent): below 150 people nobody falls ill until the host sets the health need
    /// (month count 6); the cities of 100 people whose patients a criterion counts set it.
    /// </summary>
    private static CityState NeedHealth(CityState city)
    {
        city.Needs.Health = true;
        city.Needs.HealthMonths = 6;
        return city;
    }

    /// <summary>One Step with <paramref name="ordered"/> utility bought before it (null: nothing ordered).</summary>
    private static ScriptedRandom Step(CityState city, double? ordered, params int[] draws)
    {
        var people = city.Population.Count;
        city.Population.Growth = 0;
        if (ordered is double units)
        {
            city.Utilities.Ordered = units;
        }

        var random = new ScriptedRandom(draws);
        new CitySimulation(random).Step(city);
        Assert.True(city.Population.Count == people, $"Setup: the Step changed Population.Count from {people} to {city.Population.Count}; the criteria keep it.");
        return random;
    }

    /// <summary>Collects every mismatch of one criterion and fails once, listing them all.</summary>
    private sealed class Expect(string when)
    {
        private readonly List<string> _problems = [];

        public Expect Number(string what, Func<double> actual, double expected)
        {
            double value;
            try
            {
                value = actual();
            }
            catch (Exception exception)
            {
                _problems.Add($"{what}: expected {expected}, got {exception.GetType().Name}.");
                return this;
            }

            if (!(Math.Abs(value - expected) <= Tolerance))
            {
                _problems.Add($"{what}: expected {expected} (within {Tolerance}), got {value}.");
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

    private static string Reads(CityState city, string name) => EnvironmentScript.Reads(city, name);

    /// <summary>The city of AC-6: 500 people, 100 houses, 10 workshops, no station.</summary>
    private static CityState Ac6City(int stations = 0) => CityOf(people: 500, houses: 100, workshops: 10, stations: stations);

    // ---- AC-4 ----

    [Fact]
    public void AC4_two_stations_use_12_units_of_utility_and_cost_80_a_month()
    {
        var city = CityOf(people: 0, houses: 0, stations: 2);

        Step(city, ordered: null);

        new Expect("2 stations, 0 people, no other building, nothing ordered, after the Step")
            .Number("Utilities.Consumption (2 x 6)", () => city.Utilities.Consumption, 12)
            .Number("Economy.MaintenanceCost (2 x 40)", () => city.Economy.MaintenanceCost, 80)
            .Text("ReadText(\"Utilities\", \"consumption\")", EnvironmentScript.Safe(() => CityModules.ReadText(city, "Utilities", "consumption")), "12")
            .Text("ReadText(\"Economy\", \"maintenance_cost\")", EnvironmentScript.Safe(() => CityModules.ReadText(city, "Economy", "maintenance_cost")), "80")
            .Check();
    }

    /// <summary>B4, B5: the stations' terms add to what the other buildings use and cost.</summary>
    [Fact]
    public void AC4_B4_B5_the_stations_add_to_the_other_buildings_consumption_and_upkeep()
    {
        var city = CityOf(people: 0, houses: 20, workshops: 1, stations: 3);

        Step(city, ordered: null);

        new Expect("20 houses, 1 workshop, 3 stations, 0 people, after the Step")
            .Number("Utilities.Consumption (20 x 1 + 6 + 3 x 6)", () => city.Utilities.Consumption, 44)
            .Number("Economy.MaintenanceCost (20 x 5 + 30 + 3 x 40)", () => city.Economy.MaintenanceCost, 250)
            .Check();
    }

    // ---- AC-5 ----

    [Fact]
    public void AC5_a_small_city_stays_clean()
    {
        var city = CityOf(people: 100, houses: 20);

        Step(city, ordered: 20);

        new Expect("100 people, 20 houses, 0 workshops, supply 100, after the Step")
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 100)
            .Number("Environment.AirEmissions", () => city.Environment.AirEmissions, 0)
            .Number("Environment.WaterEmissions (100 x 0.04)", () => city.Environment.WaterEmissions, 4)
            .Number("Environment.AirQuality", () => city.Environment.AirQuality, 100)
            .Number("Environment.WaterQuality (target 4 - 5, clamped to 0)", () => city.Environment.WaterQuality, 100)
            .Number("Environment.SicknessBonus", () => city.Environment.SicknessBonus, 0)
            .Text("ReadText air_emissions", Reads(city, "air_emissions"), "0")
            .Text("ReadText water_emissions", Reads(city, "water_emissions"), "4")
            .Text("ReadText air_quality", Reads(city, "air_quality"), "100")
            .Text("ReadText water_quality", Reads(city, "water_quality"), "100")
            .Text("ReadText sickness_bonus", Reads(city, "sickness_bonus"), "0")
            .Check();
    }

    [Fact]
    public void AC5_three_workshops_and_300_people_move_half_the_gap()
    {
        var city = CityOf(people: 300, houses: 60, workshops: 3);

        Step(city, ordered: 78);

        new Expect("3 workshops, 300 people, 60 houses, ordered 78 (supply 100), after the Step")
            .Number("Utilities.Consumption (setup: 60 + 18)", () => city.Utilities.Consumption, 78)
            .Number("Industry.Capacity (setup)", () => city.Industry.Capacity, 100)
            .Number("Environment.AirEmissions (3 x 5)", () => city.Environment.AirEmissions, 15)
            .Number("Environment.WaterEmissions (3 x 4 + 300 x 0.04)", () => city.Environment.WaterEmissions, 24)
            .Number("Environment.AirPollution (target 10, moved 5)", () => city.Environment.AirPollution, 5)
            .Number("Environment.WaterPollution (target 19, moved round(9.5) = 10)", () => city.Environment.WaterPollution, 10)
            .Number("Environment.AirQuality", () => city.Environment.AirQuality, 95)
            .Number("Environment.WaterQuality", () => city.Environment.WaterQuality, 90)
            .Number("Environment.SicknessBonus (5 x 0.02 + 10 x 0.02)", () => city.Environment.SicknessBonus, 0.3)
            .Text("ReadText air_quality", Reads(city, "air_quality"), "95")
            .Text("ReadText water_quality", Reads(city, "water_quality"), "90")
            .Text("ReadText water_emissions", Reads(city, "water_emissions"), "24")
            .Check();
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_half_the_gap_each_month()
    {
        var city = Ac6City();

        Step(city, ordered: 160);

        new Expect("500 people, 100 houses, 10 workshops, no station, ordered 160, after the first Step")
            .Number("Environment.AirEmissions", () => city.Environment.AirEmissions, 50)
            .Number("Environment.WaterEmissions (40 + 20)", () => city.Environment.WaterEmissions, 60)
            .Number("Environment.AirQuality (target 45, moved round(22.5) = 23)", () => city.Environment.AirQuality, 77)
            .Number("Environment.WaterQuality (target 55, moved round(27.5) = 28)", () => city.Environment.WaterQuality, 72)
            .Number("Environment.SicknessBonus (23 x 0.02 + 28 x 0.02)", () => city.Environment.SicknessBonus, 1.02)
            .Number("Environment.Cleaning", () => city.Environment.Cleaning, 0)
            .Number("Environment.LeisureCleaning", () => city.Environment.LeisureCleaning, 0)
            .Text("ReadText sickness_bonus", Reads(city, "sickness_bonus"), "1.02")
            .Text("ReadText air_emissions", Reads(city, "air_emissions"), "50")
            .Text("ReadText water_emissions", Reads(city, "water_emissions"), "60")
            .Check();

        Step(city, ordered: 160);

        new Expect("The same city, ordered 160 again, after a second Step")
            .Number("Environment.AirQuality (pollution 23, target 45, moved 11)", () => city.Environment.AirQuality, 66)
            .Number("Environment.WaterQuality (pollution 28, target 55, moved round(13.5) = 14)", () => city.Environment.WaterQuality, 58)
            .Number("Environment.SicknessBonus (34 x 0.02 + 42 x 0.02)", () => city.Environment.SicknessBonus, 1.52)
            .Check();
    }

    /// <summary>B1: "from this month's counts (after M1)": newcomers who move in this month already pollute.</summary>
    [Fact]
    public void AC6_B1_emissions_count_the_people_after_M1()
    {
        var city = CityOf(people: 400, houses: 100);
        city.Population.Growth = 100;
        city.Utilities.Ordered = 100;

        new CitySimulation(new ScriptedRandom()).Step(city);

        new Expect("400 people, Growth 100, 100 houses, ordered 100, after the Step")
            .Number("Population.Count (setup: M1 moves the 100 in)", () => city.Population.Count, 500)
            .Number("Environment.WaterEmissions (500 x 0.04)", () => city.Environment.WaterEmissions, 20)
            .Number("Environment.WaterQuality (target 15, moved round(7.5) = 8)", () => city.Environment.WaterQuality, 92)
            .Check();
    }

    /// <summary>B1 step 3, by the rule of section 3.1: at least 1 point toward the target when they differ.</summary>
    [Fact]
    public void AC6_B1_pollution_moves_at_least_1_point_toward_its_target()
    {
        var city = CityOf(people: 150, houses: 30);
        city.Environment.WaterPollution = 0;

        Step(city, ordered: 30);

        new Expect("150 people, 30 houses, ordered 30, after the Step")
            .Number("Environment.WaterEmissions (150 x 0.04)", () => city.Environment.WaterEmissions, 6)
            .Number("Environment.WaterPollution (target 1, moved round(0.5) = 1)", () => city.Environment.WaterPollution, 1)
            .Number("Environment.WaterQuality", () => city.Environment.WaterQuality, 99)
            .Check();

        city.Population.Count = 140;
        Step(city, ordered: 30);

        new Expect("140 people now (target 0.6, rounded 1), after a second Step")
            .Number("Environment.WaterPollution (already at the rounded target)", () => city.Environment.WaterPollution, 1)
            .Check();
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_stations_clean_at_full_supply()
    {
        var city = Ac6City(stations: 2);

        Step(city, ordered: 172);

        new Expect("The city of AC-6 with 2 stations, ordered 172 (supply 100), after the first Step")
            .Number("Utilities.Consumption (100 + 60 + 12)", () => city.Utilities.Consumption, 172)
            .Number("Environment.Capacity", () => city.Environment.Capacity, 100)
            .Number("Environment.Cleaning (2 x 15)", () => city.Environment.Cleaning, 30)
            .Number("Environment.AirQuality (target 15, moved round(7.5) = 8)", () => city.Environment.AirQuality, 92)
            .Number("Environment.WaterQuality (target 25, moved round(12.5) = 13)", () => city.Environment.WaterQuality, 87)
            .Text("ReadText capacity", Reads(city, "capacity"), "100")
            .Text("ReadText cleaning", Reads(city, "cleaning"), "30")
            .Check();
    }

    [Fact]
    public void AC7_B3_at_supply_50_workshops_and_stations_work_at_half()
    {
        var city = Ac6City(stations: 2);
        city.Utilities.SelfSupplied = true;

        Step(city, ordered: 86);

        new Expect("The city of AC-6 with 2 stations, self-supplied, ordered 86 (supply 50), after the first Step")
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 50)
            .Number("Industry.Capacity", () => city.Industry.Capacity, 50)
            .Number("Environment.Capacity (100 x 50 / 100)", () => city.Environment.Capacity, 50)
            .Number("Environment.AirEmissions (10 x 5 x 50 / 100)", () => city.Environment.AirEmissions, 25)
            .Number("Environment.WaterEmissions (20 + 20)", () => city.Environment.WaterEmissions, 40)
            .Number("Environment.Cleaning (2 x 15 x 50 / 100)", () => city.Environment.Cleaning, 15)
            .Number("Environment.AirQuality (target 5, moved round(2.5) = 3)", () => city.Environment.AirQuality, 97)
            .Number("Environment.WaterQuality (target 20, moved 10)", () => city.Environment.WaterQuality, 90)
            .Text("ReadText capacity", Reads(city, "capacity"), "50")
            .Check();
    }

    // ---- AC-8 ----

    [Fact]
    public void AC8_clamped_at_100_then_back_to_50_without_workshops()
    {
        var city = CityOf(people: 0, houses: 0, workshops: 40);

        Step(city, ordered: 240);

        new Expect("0 people, 0 houses, 40 workshops, ordered 240, after one Step")
            .Number("Environment.AirEmissions (40 x 5)", () => city.Environment.AirEmissions, 200)
            .Number("Environment.WaterEmissions (40 x 4)", () => city.Environment.WaterEmissions, 160)
            .Number("Environment.AirQuality (target clamped to 100, moved 50)", () => city.Environment.AirQuality, 50)
            .Number("Environment.WaterQuality (target clamped to 100, moved 50)", () => city.Environment.WaterQuality, 50)
            .Check();

        for (var step = 2; step <= 7; step++)
        {
            Step(city, ordered: 240);
        }

        new Expect("The same city after 7 Steps (pollution 50, 75, 88, 94, 97, 99, 100)")
            .Number("Environment.AirQuality", () => city.Environment.AirQuality, 0)
            .Number("Environment.WaterQuality", () => city.Environment.WaterQuality, 0)
            .Number("Environment.SicknessBonus (100 x 0.02 + 100 x 0.02)", () => city.Environment.SicknessBonus, 4)
            .Text("ReadText sickness_bonus", Reads(city, "sickness_bonus"), "4")
            .Check();

        city.Industry.BuildingCount = 0;
        Step(city, ordered: 0);

        new Expect("Then Industry.BuildingCount 0, after one more Step")
            .Number("Environment.AirEmissions", () => city.Environment.AirEmissions, 0)
            .Number("Environment.AirQuality (target 0, moved 50)", () => city.Environment.AirQuality, 50)
            .Number("Environment.WaterQuality (target 0, moved 50)", () => city.Environment.WaterQuality, 50)
            .Check();
    }

    [Fact]
    public void AC8_B6_with_supply_0_workshops_do_not_pollute()
    {
        var city = CityOf(people: 0, houses: 0, workshops: 40);
        city.Utilities.SelfSupplied = true;

        Step(city, ordered: null);

        new Expect("40 workshops on a self-supplied new city, nothing ordered, after the Step")
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 0)
            .Number("Industry.Capacity", () => city.Industry.Capacity, 0)
            .Number("Environment.AirEmissions", () => city.Environment.AirEmissions, 0)
            .Number("Environment.WaterEmissions", () => city.Environment.WaterEmissions, 0)
            .Number("Environment.AirQuality", () => city.Environment.AirQuality, 100)
            .Number("Environment.WaterQuality", () => city.Environment.WaterQuality, 100)
            .Check();
    }

    /// <summary>B6: "as much when empty as when full": workshops pollute by capacity, not by jobs or production.</summary>
    [Fact]
    public void AC8_B6_workshops_with_no_worker_pollute_as_much_as_full_ones()
    {
        var city = CityOf(people: 0, houses: 0, workshops: 4);

        Step(city, ordered: 24);

        new Expect("4 workshops, nobody to work in them, ordered 24, after the Step")
            .Number("Industry.Jobs (setup)", () => city.Industry.Jobs, 0)
            .Number("Environment.AirEmissions (4 x 5)", () => city.Environment.AirEmissions, 20)
            .Number("Environment.WaterEmissions (4 x 4)", () => city.Environment.WaterEmissions, 16)
            .Number("Environment.AirQuality (target 15, moved round(7.5) = 8)", () => city.Environment.AirQuality, 92)
            .Number("Environment.WaterQuality (target 11, moved round(5.5) = 6)", () => city.Environment.WaterQuality, 94)
            .Check();
    }

    // ---- AC-10 ----

    [Fact]
    public void AC10_pollution_adds_its_bonus_to_the_drawn_demand()
    {
        var city = Ac6City();

        var random = Step(city, ordered: 160, 3);

        new Expect("The city of AC-6, ordered 160, demand draw 3, after the first Step")
            .Number("Environment.SicknessBonus (setup)", () => city.Environment.SicknessBonus, 1.02)
            .Number("Health.Demand (3 + 1.02)", () => city.Health.Demand, 4.02)
            .Number("Health.Queue (round(500 x 4.02 / 100) = round(20.1))", () => city.Health.Queue.Count, 20)
            .Number("random draws (1 demand + 20 care + Q3's chance, restated by spec 049; + I2's crisis, outbreak and festival draws, restated by spec 052; + W3's energy crisis draw, changed by spec 058)", () => random.Calls.Count, 26)
            .Text("the first draw's limits (the demand)", $"{random.Calls[0]}", "(1, 5)")
            .Text("the other draws' limits (the care of each new patient)",
                string.Join(" ", random.Calls.Skip(1).Distinct()), "(1, 4) (1, 100)") // restated by spec 049: then Q3's chance
            .Text("ReadText(\"Health\", \"demand\")", EnvironmentScript.Safe(() => CityModules.ReadText(city, "Health", "demand")), "4.02")
            .Check();
    }

    [Fact]
    public void AC10_without_workshops_only_the_water_adds_to_the_demand()
    {
        var city = Ac6City();
        city.Industry.BuildingCount = 0;

        var random = Step(city, ordered: 100, 3);

        new Expect("The city of AC-6 with no workshop, ordered 100, demand draw 3, after the first Step")
            .Number("Environment.AirEmissions", () => city.Environment.AirEmissions, 0)
            .Number("Environment.WaterEmissions", () => city.Environment.WaterEmissions, 20)
            .Number("Environment.AirQuality", () => city.Environment.AirQuality, 100)
            .Number("Environment.WaterQuality (target 15, moved round(7.5) = 8)", () => city.Environment.WaterQuality, 92)
            .Number("Health.Demand (3 + 8 x 0.02)", () => city.Health.Demand, 3.16)
            .Number("Health.Queue (round(15.8))", () => city.Health.Queue.Count, 16)
            .Number("random draws (1 demand + 16 care + Q3's chance, restated by spec 049; + I2's crisis, outbreak and festival draws, restated by spec 052; + W3's energy crisis draw, changed by spec 058)", () => random.Calls.Count, 22)
            .Check();
    }

    /// <summary>B2: "With clean air and water the bonus is 0 and health works exactly as today": the draw alone.</summary>
    [Fact]
    public void AC10_B2_with_clean_air_and_water_the_demand_is_the_draw()
    {
        var city = NeedHealth(CityOf(people: 100, houses: 20)); // changed by spec 055: the health need

        var random = Step(city, ordered: 20, 4);

        new Expect("100 people, 20 houses, ordered 20, demand draw 4, after the Step")
            .Number("Environment.SicknessBonus", () => city.Environment.SicknessBonus, 0)
            .Number("Health.Demand", () => city.Health.Demand, 4)
            .Number("Health.Queue", () => city.Health.Queue.Count, 4)
            .Number("random draws (1 demand + 4 care + Q3's chance, restated by spec 049; + I2's crisis, outbreak and festival draws, restated by spec 052; + W3's energy crisis draw, changed by spec 058)", () => random.Calls.Count, 10)
            .Check();
    }

    /// <summary>B1: "this month's sickness reads this month's pollution": the bonus of polluted air set by the host is the one after N.</summary>
    [Fact]
    public void AC10_B1_the_bonus_is_worked_out_from_the_new_qualities()
    {
        var city = NeedHealth(CityOf(people: 100, houses: 20)); // changed by spec 055: the health need
        city.Environment.AirPollution = 60;

        Step(city, ordered: 20, 1);

        new Expect("100 people, 20 houses, air pollution 60 set by the host, ordered 20, demand draw 1, after the Step")
            .Number("Environment.AirQuality (target 0, moved 30)", () => city.Environment.AirQuality, 70)
            .Number("Environment.SicknessBonus (30 x 0.02)", () => city.Environment.SicknessBonus, 0.6)
            .Number("Health.Demand (1 + 0.6)", () => city.Health.Demand, 1.6)
            .Number("Health.Queue (round(1.6))", () => city.Health.Queue.Count, 2)
            .Check();
    }

    // ---- AC-11 ----

    [Fact]
    public void AC11_the_limit_still_holds()
    {
        var city = NeedHealth(CityOf(people: 100, houses: 20, workshops: 40)); // changed by spec 055: the health need
        city.Environment.AirPollution = 100;
        city.Environment.WaterPollution = 100;
        city.Health.Queue.AddRange(Enumerable.Repeat(new Patient(1, 0), 98));

        var random = Step(city, ordered: 260, 5);

        new Expect("100 people, 20 houses, 40 workshops, ordered 260, pollution 100 and 100, 98 waiting, demand draw 5, after the Step")
            .Number("Environment.AirQuality", () => city.Environment.AirQuality, 0)
            .Number("Environment.WaterQuality", () => city.Environment.WaterQuality, 0)
            .Number("Health.Demand (5 + 4)", () => city.Health.Demand, 9)
            .Number("Health.Queue (98 + only 2 new)", () => city.Health.Queue.Count, 100)
            .Number("random draws (1 demand + 2 care + Q3's chance, restated by spec 049; + I2's crisis, outbreak and festival draws, restated by spec 052; + W3's energy crisis draw, changed by spec 058)", () => random.Calls.Count, 8)
            .Check();
    }

    // ---- AC-18 ----

    [Fact]
    public void AC18_leisure_cleans_the_air_only()
    {
        var city = Ac6City();
        city.Economy.Budget = 7500;
        Script.Run(
                Script.Listing(
                    "import Leisure",
                    "print(Leisure.build(LeisureType.PARK, 15, 15))",
                    "print(Leisure.build(LeisureType.SPORTS_COURT, 16, 15))",
                    "print(Leisure.build(LeisureType.PLAZA, 17, 15))",
                    "print(Leisure.build(LeisureType.PARK, 18, 15))",
                    "print(Leisure.build(LeisureType.PLAZA, 19, 15))"),
                City.Options(city),
                "047 AC-18 five places")
            .ShouldSucceedPrinting("true", "true", "true", "true", "true");

        Step(city, ordered: 175);

        new Expect("The city of AC-6 with 5 leisure places, ordered 175, after the first Step")
            .Number("Utilities.Consumption (setup: 160 + 5 x 3)", () => city.Utilities.Consumption, 175)
            .Number("Environment.LeisureCleaning (5 x 2)", () => city.Environment.LeisureCleaning, 10)
            .Number("Environment.Cleaning", () => city.Environment.Cleaning, 0)
            .Number("Environment.AirQuality (target 35, moved round(17.5) = 18)", () => city.Environment.AirQuality, 82)
            .Number("Environment.WaterQuality (as in AC-6)", () => city.Environment.WaterQuality, 72)
            .Text("ReadText leisure_cleaning", Reads(city, "leisure_cleaning"), "10")
            .Check();

        Script.Run(
                Script.Listing(
                    "import Leisure",
                    "print(Leisure.remove(15, 15), Leisure.remove(16, 15), Leisure.remove(17, 15), Leisure.remove(18, 15), Leisure.remove(19, 15))"),
                City.Options(city),
                "047 AC-18 remove")
            .ShouldSucceedPrinting("true true true true true");
        Step(city, ordered: 160);

        new Expect("After Leisure.remove of all five and another Step")
            .Number("Environment.LeisureCleaning", () => city.Environment.LeisureCleaning, 0)
            .Check();
    }

    /// <summary>A3, D-121: leisure cleaning does not follow the utility supply.</summary>
    [Fact]
    public void AC18_A3_leisure_cleaning_is_the_same_at_any_supply()
    {
        var city = CityOf(people: 0, houses: 0, budget: 3000);
        Script.Run(
                Script.Listing("import Leisure", "print(Leisure.build(LeisureType.PARK, 5, 5), Leisure.build(LeisureType.PLAZA, -5, -5))"),
                City.Options(city),
                "047 A3 two places")
            .ShouldSucceedPrinting("true true");
        city.Utilities.SelfSupplied = true;

        Step(city, ordered: null);

        new Expect("Two leisure places, self-supplied, nothing ordered (supply 0), after the Step")
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 0)
            .Number("Environment.LeisureCleaning (2 x 2)", () => city.Environment.LeisureCleaning, 4)
            .Check();
    }

    // ---- B6 ----

    /// <summary>B6: pollution has no direct happiness term: a city of nobody, as polluted as can be, is as happy as a clean one.</summary>
    [Fact]
    public void B6_pollution_does_not_lower_happiness_by_itself()
    {
        var clean = CityOf(people: 0, houses: 20);
        var polluted = CityOf(people: 0, houses: 20);
        polluted.Environment.AirPollution = 100;
        polluted.Environment.WaterPollution = 100;

        Step(clean, ordered: 20);
        Step(polluted, ordered: 20);

        new Expect("0 people, 20 houses, ordered 20, one city clean and one with pollution 100 and 100, after the Step")
            .Number("polluted Environment.SicknessBonus (setup: air and water 50)", () => polluted.Environment.SicknessBonus, 2)
            .Number("polluted Population.Happiness (the clean city's)", () => polluted.Population.Happiness, clean.Population.Happiness)
            .Check();
    }
}
