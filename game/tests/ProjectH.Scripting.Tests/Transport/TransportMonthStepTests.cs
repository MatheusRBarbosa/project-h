using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Transport;

/// <summary>
/// Spec 045 "The month step": AC-20 to AC-24 and the rules of section C (item R right after T and before M3, the new term of
/// M3, growth, utility and upkeep), on the public contract <see cref="CitySimulation"/>. "Step" is one CitySimulation.Step
/// with a scripted random source (here always the lower limit: health demand 1 %, every patient needs 1 care point). Lines
/// are built by script (<see cref="TransportScript.Line"/>) before the Step; every value not named is 0. Money and
/// percentages are compared within 0.001.
/// Restated by spec 046 (C2, D-097, its note for the qa-agent): happiness also subtracts LeisureMaxBonus (10) and adds
/// Leisure.happiness_bonus; these cities have no leisure place, so every happiness here is 10 lower (93.5 → 83.5,
/// 91.75 → 81.75, 90 → 80, 95 → 85, 100 → 90, 79.75 → 69.75) unless clamped at 0, and the growth that follows from it in the C3
/// test is worked out again (it still shows transit nudging growth). The tests named after a happiness are renamed.
/// Changed by spec 055 (B1 to B3, A5, its note for the qa-agent): happiness eases half the way from its value before the
/// Step toward a target resting at 50, and transit's term is signed and counts only once the transport need has appeared:
/// TransportMaxBonus (now 10) x (s - (1 - s)), s = coverage / 100 x supply / 100. The tests of AC-21 to AC-24 that read the
/// bonus set the transport need with its month count at 6 (<see cref="NeedTransport"/>) and Population.Happiness 50 before
/// the Step; the patients of C2 need the health need as well (C1). The tests named after a happiness are renamed again.
/// </summary>
public class TransportMonthStepTests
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

    private static CityState Step(CityState city)
    {
        new CitySimulation(new LowestRandom()).Step(city);
        return city;
    }

    /// <summary>
    /// Spec 055: the transport need (and the others named) set by the host with month count 6, and Population.Happiness 50.
    /// </summary>
    private static CityState NeedTransport(CityState city, bool telecom = false, bool health = false)
    {
        city.Needs.Transport = true;
        city.Needs.TransportMonths = 6;
        if (telecom)
        {
            city.Needs.Telecom = true;
            city.Needs.TelecomMonths = 6;
        }

        if (health)
        {
            city.Needs.Health = true;
            city.Needs.HealthMonths = 6;
        }

        city.Population.Happiness = 50;
        return city;
    }

    private static double Read(CityState city, string variable)
        => double.Parse(TransportScript.Reads(city, variable), CultureInfo.InvariantCulture);

    /// <summary>AC-17's lines on a city of 20 houses: bus Azul on (4, 0) and (10, 0), metro Verde on (-6, 0) and (-20, -20).</summary>
    private static CityState Ac17City()
    {
        var city = TransportScript.City(houses: 20, budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (4, 0), (10, 0));
        TransportScript.Line(city, "Verde", "METRO", (-6, 0), (-20, -20));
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

        /// <summary>A read that throws (a stub at RED) is a mismatch, not a crash, so the other values are still listed.</summary>
        public Expect Number(string what, Func<double> actual, double expected)
        {
            double value;
            try
            {
                value = actual();
            }
            catch (Exception exception)
            {
                _problems.Add($"{what}: expected {expected.ToString(CultureInfo.InvariantCulture)}, but reading it threw {exception.GetType().Name}.");
                return this;
            }

            return Number(what, value, expected);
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

    // ---- AC-20 ----

    [Fact]
    public void AC20_coverage_keeps_its_value_until_the_Step_then_is_worked_out_from_the_grid()
    {
        var city = TransportScript.City(houses: 20, budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (4, 0), (10, 0));

        city.Housing.BuildingCount = 0;
        new Expect("20 houses, line Azul of AC-16, the host sets Housing.BuildingCount 0, before the Step")
            .Number("Transport.Coverage", () => city.Transport.Coverage, 35)
            .Text("ReadText(\"Transport\", \"coverage\")", TransportScript.Reads(city, "coverage"), "35")
            .Check();

        Step(city);

        new Expect("after the Step")
            .Number("Transport.CoveredHouses", () => city.Transport.CoveredHouses, 0)
            .Number("Transport.Coverage", () => city.Transport.Coverage, 0)
            .Text("ReadText(\"Transport\", \"covered_houses\")", TransportScript.Reads(city, "covered_houses"), "0")
            .Check();
    }

    /// <summary>C1 "the grid is synced": houses the host adds before the Step are placed and counted by it.</summary>
    [Fact]
    public void AC20_C1_houses_added_by_the_host_are_placed_and_counted_at_the_Step()
    {
        // A bus line on (0, 0) and (1, 0) reaches the 20 houses; houses 21 to 25 stand on (1, 2), (-2, -2), (2, -2), (-2, 2),
        // (2, 2), and of those it reaches (1, 2), (-2, -2) (from (0, 0): (-1.5, -1.5)) and (2, -2) (from (1, 0): (1.5, -1.5)),
        // (-2, 2) (from (0, 0): (-1.5, 2.5): 8.5) and (2, 2) (from (1, 0): (1.5, 2.5): 8.5): all 25.
        var city = TransportScript.City(houses: 20, budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (1, 0));
        city.Housing.BuildingCount = 25;
        city.Utilities.Ordered = 27;

        Step(city);

        new Expect("20 houses, a bus line on (0, 0) and (1, 0), the host sets Housing.BuildingCount 25, after the Step")
            .Number("Transport.CoveredHouses", () => city.Transport.CoveredHouses, 25)
            .Number("Transport.Coverage", () => city.Transport.Coverage, 100)
            .Check();
    }

    /// <summary>B7: the month step keeps the lines: Run, Apply's passes and Stop keep them, and so does the Step.</summary>
    [Fact]
    public void AC20_B7_the_Step_keeps_the_lines_and_their_stops()
    {
        var city = Ac17City();

        Step(city);

        Assert.Equal("[(4, 0), (10, 0)] [(-6, 0), (-20, -20)]", $"{TransportScript.Stops(city, "Azul")} {TransportScript.Stops(city, "Verde")}");
        Assert.Equal("2 4", TransportScript.Calls(city, "line_count", "stop_count"));
    }

    // ---- AC-21 ----

    [Fact]
    public void AC21_the_bonus_is_in_proportion_to_coverage()
    {
        // Changed by spec 055 (B2): need R; s = 0.7, bonus 10 x (0.7 - 0.3) = 4, target 54, happiness 52.
        var city = NeedTransport(Ac17City());
        city.Utilities.Ordered = 32;

        Step(city);

        new Expect("0 people, 20 houses, the lines of AC-17, ordered 32, need R, happiness 50, after the Step")
            .Number("Utilities.Consumption (setup: 20 + 2 x 1 + 2 x 5)", city.Utilities.Consumption, 32)
            .Number("Utilities.Supply (setup)", city.Utilities.Supply, 100)
            .Number("Transport.Coverage (setup)", () => city.Transport.Coverage, 70)
            .Number("Transport.HappinessBonus (10 x (0.7 - 0.3))", () => city.Transport.HappinessBonus, 4)
            .Number("Population.Happiness (50 + (54 - 50) x 0.5)", city.Population.Happiness, 52)
            .Number("ReadText(\"Transport\", \"happiness_bonus\") as a number", () => Read(city, "happiness_bonus"), 4)
            .Check();
    }

    // ---- AC-22 ----

    [Fact]
    public void AC22_the_bonus_is_in_proportion_to_supply()
    {
        // Changed by spec 055 (B2): need R; s = 0.7 x 0.5 = 0.35, bonus 10 x (0.35 - 0.65) = -3, target 47, happiness 48.5.
        var city = NeedTransport(Ac17City());
        city.Utilities.SelfSupplied = true;
        city.Utilities.Ordered = 16;

        Step(city);

        new Expect("0 people, 20 houses, the lines of AC-17, self-supplied with no plant, ordered 16, need R, happiness 50, after the Step")
            .Number("Utilities.Consumption (setup)", city.Utilities.Consumption, 32)
            .Number("Utilities.Supply (setup)", city.Utilities.Supply, 50)
            .Number("Transport.HappinessBonus (10 x (0.35 - 0.65))", () => city.Transport.HappinessBonus, -3)
            .Number("Population.Happiness (50 + (47 - 50) x 0.5)", city.Population.Happiness, 48.5)
            .Check();
    }

    // ---- AC-23 ----

    [Fact]
    public void AC23_with_no_line_the_bonus_is_minus_10_and_happiness_45_changed_by_055()
    {
        // Changed by spec 055 (B2, its AC-7): need R and nothing served: the whole weight is lost, target 40.
        var city = NeedTransport(TransportScript.City(houses: 20));
        city.Utilities.Ordered = 20;

        Step(city);

        new Expect("0 people, 20 houses, no line, ordered 20, need R, happiness 50, after the Step")
            .Number("Transport.HappinessBonus", () => city.Transport.HappinessBonus, -10)
            .Number("Population.Happiness (50 + (40 - 50) x 0.5)", city.Population.Happiness, 45)
            .Check();
    }

    [Fact]
    public void AC23_with_a_bus_line_on_0_0_and_1_0_coverage_100_bonus_10_and_happiness_55_changed_by_055()
    {
        var city = NeedTransport(TransportScript.City(houses: 20, budget: 400));
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (1, 0));
        city.Utilities.Ordered = 22;

        Step(city);

        new Expect("0 people, 20 houses, a bus line on (0, 0) and (1, 0), ordered 22, need R, happiness 50, after the Step")
            .Number("Transport.Coverage", () => city.Transport.Coverage, 100)
            .Number("Transport.HappinessBonus", () => city.Transport.HappinessBonus, 10)
            .Number("Population.Happiness (50 + (60 - 50) x 0.5)", city.Population.Happiness, 55)
            .Check();
    }

    /// <summary>
    /// C2 with spec 037: the telecom and transport bonuses add up; full signal and full transit give 100. Restated by spec 046
    /// (C2): with no leisure place, 90. Changed by spec 055 (B1): needs R and T, target 50 + 10 + 10 = 70, happiness 60.
    /// </summary>
    [Fact]
    public void AC23_C2_full_signal_and_full_transit_give_happiness_60_changed_by_055()
    {
        var city = NeedTransport(TransportScript.City(houses: 20, budget: 10000), telecom: true);
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (1, 0));
        TelecomBuild(city, 1, 2);
        city.Utilities.Ordered = 20 + 2 + 2;

        Step(city);

        new Expect("0 people, 20 houses, a bus line on (0, 0) and (1, 0), a tower on (1, 2), ordered 24, needs R and T, happiness 50, after the Step")
            .Number("Telecom.HappinessBonus (setup)", city.Telecom.HappinessBonus, 10)
            .Number("Transport.HappinessBonus", () => city.Transport.HappinessBonus, 10)
            .Number("Population.Happiness (50 + (70 - 50) x 0.5)", city.Population.Happiness, 60)
            .Check();
    }

    /// <summary>C2: "the clamp still holds at 0 and 100": health penalties beyond 100 leave happiness at 0 with the full bonus.</summary>
    [Fact]
    public void AC23_C2_the_clamp_at_0_still_holds_with_the_transport_bonus()
    {
        // Changed by spec 055 (B1, B3): the target is clamped at 0 and happiness eases half the way there, 25.
        var city = NeedTransport(TransportScript.City(houses: 20, budget: 400));
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (1, 0));
        city.Population.Count = 100;
        city.Health.Queue.AddRange(Enumerable.Repeat(new Patient(1, 20), 50));
        city.Utilities.Ordered = 22;

        Step(city);

        new Expect("100 people, 20 houses, full transit, need R, happiness 50, a queue of 50 who waited 20 months, after the Step")
            .Number("Transport.HappinessBonus (setup)", () => city.Transport.HappinessBonus, 10)
            .Number("Population.Happiness (50 + (0 - 50) x 0.5)", city.Population.Happiness, 25)
            .Check();
    }

    /// <summary>C2 and C6: health penalties and the bonus add up in the same month (R before M3).</summary>
    [Fact]
    public void AC23_C2_C6_the_bonus_and_the_health_penalties_add_up_in_the_same_month()
    {
        // 100 people, no hospital: one new patient (1 %), waiting 1 month, queue share 1 %; coverage 35 with supply 100:
        // 100 - 5 - 5 + 1.75 - 10 - 2 = 79.75. Restated by spec 046 (C2): no leisure place, so 10 lower: 69.75.
        // Changed by spec 055: needs H and R; s = 0.35, bonus -3; the queue is not empty, so no health bonus:
        // target 50 - 3 - 10 - 2 = 35, happiness 42.5.
        var city = NeedTransport(TransportScript.City(houses: 20, budget: 10000), health: true);
        TransportScript.Line(city, "Azul", "BUS", (4, 0), (10, 0));
        city.Population.Count = 100;
        city.Utilities.Ordered = 22;

        Step(city);

        new Expect("100 people, 20 houses, line Azul of AC-16, ordered 22, no hospital, after the Step")
            .Number("Health.WaitingTime (setup)", city.Health.WaitingTime, 1)
            .Number("Transport.HappinessBonus (10 x (0.35 - 0.65))", () => city.Transport.HappinessBonus, -3)
            .Number("Population.Happiness (50 + (35 - 50) x 0.5)", city.Population.Happiness, 42.5)
            .Check();
    }

    /// <summary>
    /// C3 and C6: growth (M10) reads this month's happiness, so transit nudges growth. 100 people in 20 houses, 1 hospital
    /// with 5 staff (the one new patient is cured), employment 5 %. Without a line: happiness 90, growth = 5 + round(100 x
    /// 0.1 x (40 - 45) / 100) = 5 + round(-0.5) = 4. With full coverage: happiness 95, growth = 5 + round(0) = 5.
    /// Restated by spec 046 (C2): no leisure place, so without a line happiness 80, growth = 5 + round(100 x 0.1 x (30 - 45)
    /// / 100) = 5 + round(-1.5) = 3; with full coverage happiness 85, growth = 5 + round(-1) = 4.
    /// Changed by spec 055 (B1 to B3): need R only, happiness 50 before the Step, nobody falls ill. Without a line: target 40,
    /// happiness 45, growth = 5 + round(100 x 0.1 x ((45 - 50) + (5 - 50)) / 100) = 5 - 5 = 0; with full coverage: target 60,
    /// happiness 55, growth = 5 + round(-4) = 1.
    /// </summary>
    [Fact]
    public void AC23_C3_transit_nudges_growth()
    {
        CityState Make(bool line)
        {
            var city = TransportScript.City(houses: 20, budget: 400);
            if (line)
            {
                TransportScript.Line(city, "Azul", "BUS", (0, 0), (1, 0));
            }

            city.Population.Count = 100;
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 4; // changed by spec 061 (B3): 4 staff of the 80 adults keep employment at 5 %
            city.Utilities.Ordered = 20 + 10 + (line ? 2 : 0);
            NeedTransport(city);
            return Step(city);
        }

        var without = Make(line: false);
        var with = Make(line: true);

        new Expect("100 people, 20 houses, 1 hospital, 4 staff (spec 061), after the Step")
            .Number("Population.Happiness without a line", without.Population.Happiness, 45)
            .Number("Population.Happiness with full coverage", with.Population.Happiness, 55)
            .Number("Population.EmploymentRate (setup)", with.Population.EmploymentRate, 5)
            .Number("Population.Growth without a line", without.Population.Growth, 0)
            .Number("Population.Growth with full coverage", with.Population.Growth, 1)
            .Check();
    }

    /// <summary>B8: "happiness_bonus changes only at the month step": a stop method changes coverage, not the bonus.</summary>
    [Fact]
    public void AC23_B8_happiness_bonus_changes_only_at_the_month_step()
    {
        // Changed by spec 055 (B2): with need R the bonus is +10 with the line and -10 once it is gone.
        var city = NeedTransport(TransportScript.City(houses: 20, budget: 10000));
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (1, 0));
        city.Utilities.Ordered = 22;
        Step(city);
        Assert.Equal("10", TransportScript.Reads(city, "happiness_bonus"));

        TransportScript.Run(city, "B8 remove", "print(Transport.remove_line(\"Azul\"), Transport.coverage, Transport.happiness_bonus)")
            .ShouldSucceedPrinting("true 0 10");

        city.Utilities.Ordered = 20;
        Step(city);
        Assert.Equal("-10", TransportScript.Reads(city, "happiness_bonus"));
    }

    // ---- AC-24 ----

    [Fact]
    public void AC24_every_stop_costs_utility_and_upkeep_also_on_a_line_with_one_stop()
    {
        var city = TransportScript.City(houses: 20, budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (4, 0), (10, 0));
        TransportScript.Line(city, "Verde", "METRO", (-6, 0));

        Step(city);

        new Expect("20 houses, nobody living there, bus Azul on (4, 0) and (10, 0), metro Verde on (-6, 0), nothing ordered, after the Step")
            .Number("Utilities.Consumption (20 + 2 + 5)", city.Utilities.Consumption, 27)
            .Number("Economy.MaintenanceCost (20 x 5 + 2 x 5 + 40)", city.Economy.MaintenanceCost, 150)
            .Number("Transport.Coverage (Verde, with one stop, serves nobody)", () => city.Transport.Coverage, 35)
            .Check();
    }

    /// <summary>C4 and C5 for one metro station alone, so a wrong factor cannot hide behind the houses.</summary>
    [Fact]
    public void AC24_C4_C5_one_metro_station_alone_uses_5_units_and_costs_40()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Verde", "METRO", (0, 0));

        Step(city);

        new Expect("no building, one metro station on (0, 0), after the Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 5)
            .Number("Economy.MaintenanceCost", city.Economy.MaintenanceCost, 40)
            .Number("Transport.Coverage (no houses)", () => city.Transport.Coverage, 0)
            .Number("Transport.HappinessBonus (no houses)", () => city.Transport.HappinessBonus, 0)
            .Check();
    }

    /// <summary>C4 and C5 for three bus stops alone: 3 units, 15 a month.</summary>
    [Fact]
    public void AC24_C4_C5_three_bus_stops_alone_use_3_units_and_cost_15()
    {
        var city = TransportScript.City(budget: 10000);
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (1, 0));
        TransportScript.Line(city, "Rosa", "BUS", (0, 0));

        Step(city);

        new Expect("no building, bus stops (0, 0) and (1, 0) of Azul and (0, 0) of Rosa, after the Step")
            .Number("Utilities.Consumption (each stop counted, one corner twice)", city.Utilities.Consumption, 3)
            .Number("Economy.MaintenanceCost", city.Economy.MaintenanceCost, 15)
            .Check();
    }

    /// <summary>C4: "A shortage lowers the bonus in proportion to the supply ... lines do not otherwise stop": coverage stays.</summary>
    [Fact]
    public void AC24_C4_with_no_supply_the_bonus_is_minus_10_and_coverage_stays_changed_by_055()
    {
        // Changed by spec 055 (B2): with need R and supply 0 nobody is served (s = 0): the bonus is -10, target 40.
        var city = NeedTransport(TransportScript.City(houses: 20, budget: 400));
        TransportScript.Line(city, "Azul", "BUS", (0, 0), (1, 0));
        city.Utilities.SelfSupplied = true;

        Step(city);

        new Expect("20 houses, full transit, self-supplied with no plant and nothing ordered, need R, happiness 50, after the Step")
            .Number("Utilities.Supply (setup)", city.Utilities.Supply, 0)
            .Number("Transport.Coverage", () => city.Transport.Coverage, 100)
            .Number("Transport.HappinessBonus", () => city.Transport.HappinessBonus, -10)
            .Number("Population.Happiness (50 + (40 - 50) x 0.5)", city.Population.Happiness, 45)
            .Check();
    }

    /// <summary>Builds a telecom tower on (x, z) by script; it must return true.</summary>
    private static void TelecomBuild(CityState city, int x, int z)
        => Script.Run(Script.Listing("import Telecom", $"print(Telecom.build_tower({x}, {z}))"), Tests.City.Options(city), "045 setup: tower")
            .ShouldSucceedPrinting("true");
}
