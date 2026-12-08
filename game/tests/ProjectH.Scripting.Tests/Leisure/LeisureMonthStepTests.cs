using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Leisure;

/// <summary>
/// Spec 046 "The month step": AC-20 to AC-25 and the rules of section C (item L after T and R and before M3, the new term of
/// M3, growth, utility and upkeep), on the public contract <see cref="CitySimulation"/>. "Step" is one CitySimulation.Step
/// with a scripted random source (here always the lower limit: health demand 1 %, every patient needs 1 care point). Places
/// are built by script (<see cref="LeisureScript.Build"/>) before the Step; every value not named is 0. Money and
/// percentages are compared within 0.001. Happiness is the value the spec gives "when spec 045 is built too", since it is:
/// these cities have no telecom tower and no transport line, so they also lose TelecomMaxBonus (5) and TransportMaxBonus (5).
/// </summary>
public class LeisureMonthStepTests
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

    /// <summary>A city with 20 houses, budget 10000 and these places built by script.</summary>
    private static CityState TwentyHousesWith(params (string Type, int X, int Z)[] places)
    {
        var city = LeisureScript.City(houses: 20, budget: 10000);
        if (places.Length > 0)
        {
            LeisureScript.Build(city, places);
        }

        return city;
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

    // ---- AC-20 ----

    [Fact]
    public void AC20_coverage_keeps_its_value_until_the_Step_then_is_worked_out_from_the_grid()
    {
        var city = TwentyHousesWith(("PARK", 6, 0));
        Assert.Equal(20, city.Leisure.Coverage, Tolerance);

        city.Housing.BuildingCount = 0;
        Assert.Equal(20, city.Leisure.Coverage, Tolerance);
        Assert.Equal("20", LeisureScript.Reads(city, "coverage"));

        Step(city);

        new Expect("20 houses, a park on (6, 0), the host sets Housing.BuildingCount 0, after the Step")
            .Number("Leisure.CoveredHouses", () => city.Leisure.CoveredHouses, 0)
            .Number("Leisure.Coverage", () => city.Leisure.Coverage, 0)
            .Check();
    }

    /// <summary>C1 "the grid is synced": houses the host adds before the Step are placed and counted by it.</summary>
    [Fact]
    public void AC20_C1_houses_added_by_the_host_are_placed_and_counted_at_the_Step()
    {
        // Houses 21 to 25 stand on (1, 2), (-2, -2), (2, -2), (-2, 2), (2, 2); the park on (6, 0) reaches (2, -2) and (2, 2).
        var city = TwentyHousesWith(("PARK", 6, 0));
        city.Housing.BuildingCount = 25;

        Step(city);

        new Expect("20 houses, a park on (6, 0), the host sets Housing.BuildingCount 25, after the Step")
            .Number("Leisure.CoveredHouses", () => city.Leisure.CoveredHouses, 6)
            .Number("Leisure.Coverage (100 x 6 / 25)", () => city.Leisure.Coverage, 24)
            .Check();
    }

    /// <summary>B6: the Step keeps the places.</summary>
    [Fact]
    public void AC20_B6_the_Step_keeps_the_places()
    {
        var city = TwentyHousesWith(("PARK", 6, 0), ("PLAZA", -6, 0));

        Step(city);
        Step(city);

        Assert.Equal("[(Park, (6, 0)), (Plaza, (-6, 0))]", LeisureScript.Items(city));
    }

    // ---- AC-21 ----

    [Fact]
    public void AC21_the_bonus_is_in_proportion_to_coverage()
    {
        var city = TwentyHousesWith(("PARK", 6, 0));
        city.Utilities.Ordered = 23;

        Step(city);

        new Expect("0 people, 20 houses, a park on (6, 0), ordered 23, after the Step")
            .Number("Utilities.Consumption (setup: 20 + 3)", () => city.Utilities.Consumption, 23)
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 100)
            .Number("Leisure.Coverage (setup)", () => city.Leisure.Coverage, 20)
            .Number("Leisure.HappinessBonus (10 x 20 / 100 x 100 / 100)", () => city.Leisure.HappinessBonus, 2)
            .Number("Population.Happiness (100 - 5 - 5 - 10 + 2: no tower, no line)", () => city.Population.Happiness, 82)
            .Text("ReadText(\"Leisure\", \"happiness_bonus\")", LeisureScript.Reads(city, "happiness_bonus"), "2")
            .Check();
    }

    // ---- AC-22 ----

    [Theory]
    [InlineData(14.5, 50, 5, 85)]
    [InlineData(29, 100, 10, 90)]
    public void AC22_the_bonus_is_in_proportion_to_supply(double ordered, double supply, double bonus, double happiness)
    {
        var city = TwentyHousesWith(("PARK", 1, 2), ("SPORTS_COURT", -5, -5), ("PLAZA", 5, 5));
        city.Utilities.SelfSupplied = true;
        city.Utilities.Ordered = ordered;

        Step(city);

        new Expect($"0 people, 20 houses, a park on (1, 2), a court on (-5, -5), a plaza on (5, 5), self-supplied, ordered {ordered}, after the Step")
            .Number("Utilities.Consumption (setup: 20 + 3 + 3 + 3)", () => city.Utilities.Consumption, 29)
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, supply)
            .Number("Leisure.Coverage (setup)", () => city.Leisure.Coverage, 100)
            .Number($"Leisure.HappinessBonus (10 x 100 / 100 x {supply} / 100)", () => city.Leisure.HappinessBonus, bonus)
            .Number($"Population.Happiness (100 - 5 - 5 - 10 + {bonus})", () => city.Population.Happiness, happiness)
            .Check();
    }

    // ---- AC-23 ----

    [Fact]
    public void AC23_with_no_leisure_the_bonus_is_0_and_happiness_80()
    {
        var city = TwentyHousesWith();
        city.Utilities.Ordered = 20;

        Step(city);

        new Expect("0 people, 20 houses, no leisure place, ordered 20, after the Step")
            .Number("Leisure.HappinessBonus", () => city.Leisure.HappinessBonus, 0)
            .Number("Population.Happiness (100 - 5 - 5 - 10)", () => city.Population.Happiness, 80)
            .Check();
    }

    /// <summary>C2: full signal, full transit and full leisure give back every point: happiness 100.</summary>
    [Fact]
    public void AC23_C2_full_signal_full_transit_and_full_leisure_give_happiness_100()
    {
        var city = TwentyHousesWith(("PARK", 2, 2));
        Script.Run(
                Script.Listing(
                    "import Telecom",
                    "import Transport",
                    "print(Telecom.build_tower(1, 2))",
                    "print(Transport.create_line(\"Azul\", TransportMode.BUS))",
                    "print(Transport.add_stop(\"Azul\", 0, 0), Transport.add_stop(\"Azul\", 1, 0))"),
                City.Options(city),
                "046 C2 tower and line")
            .ShouldSucceedPrinting("true", "true", "true true");
        city.Utilities.Ordered = 20 + 3 + 2 + 2;

        Step(city);

        new Expect("0 people, 20 houses, a park on (2, 2), a tower on (1, 2), a bus line on (0, 0) and (1, 0), ordered 27, after the Step")
            .Number("Leisure.HappinessBonus", () => city.Leisure.HappinessBonus, 10)
            .Number("Population.Happiness (100 - 5 + 5 - 5 + 5 - 10 + 10)", () => city.Population.Happiness, 100)
            .Check();
    }

    /// <summary>C2: "the clamp still holds at 0 and 100": health penalties beyond 100 leave happiness at 0 with the full bonus.</summary>
    [Fact]
    public void AC23_C2_the_clamp_at_0_still_holds_with_the_leisure_bonus()
    {
        var city = TwentyHousesWith(("PARK", 1, 2));
        city.Population.Count = 100;
        city.Health.Queue.AddRange(Enumerable.Repeat(new Patient(1, 20), 50));
        city.Utilities.Ordered = 23;

        Step(city);

        new Expect("100 people, 20 houses, full leisure, a queue of 50 who waited 20 months, after the Step")
            .Number("Leisure.HappinessBonus (setup)", () => city.Leisure.HappinessBonus, 10)
            .Number("Population.Happiness", () => city.Population.Happiness, 0)
            .Check();
    }

    /// <summary>C2 and C6: health penalties and the bonus add up in the same month (L before M3).</summary>
    [Fact]
    public void AC23_C2_C6_the_bonus_and_the_health_penalties_add_up_in_the_same_month()
    {
        // 100 people, no hospital: one new patient (1 %), waiting 1 month, queue share 1 %; coverage 20 with supply 100:
        // 100 - 5 - 5 - 10 + 2 - 10 - 2 = 70.
        var city = TwentyHousesWith(("PARK", 6, 0));
        city.Population.Count = 100;
        city.Utilities.Ordered = 23;

        Step(city);

        new Expect("100 people, 20 houses, a park on (6, 0), ordered 23, no hospital, after the Step")
            .Number("Health.WaitingTime (setup)", () => city.Health.WaitingTime, 1)
            .Number("Leisure.HappinessBonus", () => city.Leisure.HappinessBonus, 2)
            .Number("Population.Happiness (100 - 5 - 5 - 10 + 2 - 10 x 1 - 2 x 1)", () => city.Population.Happiness, 70)
            .Check();
    }

    /// <summary>
    /// C3 and C6: growth (M10) reads this month's happiness, so leisure nudges growth. 100 people in 20 houses, 1 hospital
    /// with 5 staff (the one new patient is cured), employment 5 %. Without leisure: happiness 80, growth = 5 + round(100 x
    /// 0.1 x (30 - 45) / 100) = 5 + round(-1.5) = 3. With a park on (2, 2) reaching every house: happiness 90, growth =
    /// 5 + round(-0.5) = 4.
    /// </summary>
    [Fact]
    public void AC23_C3_leisure_nudges_growth()
    {
        CityState Make(bool park)
        {
            var city = park ? TwentyHousesWith(("PARK", 2, 2)) : TwentyHousesWith();
            city.Population.Count = 100;
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            city.Utilities.Ordered = 20 + 10 + (park ? 3 : 0);
            return Step(city);
        }

        var without = Make(park: false);
        var with = Make(park: true);

        new Expect("100 people, 20 houses, 1 hospital, 5 staff, after the Step")
            .Number("Population.Happiness without leisure", () => without.Population.Happiness, 80)
            .Number("Population.Happiness with full coverage", () => with.Population.Happiness, 90)
            .Number("Population.EmploymentRate (setup)", () => with.Population.EmploymentRate, 5)
            .Number("Population.Growth without leisure", () => without.Population.Growth, 3)
            .Number("Population.Growth with full coverage", () => with.Population.Growth, 4)
            .Check();
    }

    // ---- AC-24 ----

    [Fact]
    public void AC24_every_place_costs_utility_and_upkeep()
    {
        var city = TwentyHousesWith(("PARK", 1, 2), ("SPORTS_COURT", -5, -5), ("PLAZA", 5, 5));

        Step(city);

        new Expect("20 houses, nobody living there, nothing ordered, a park, a court and a plaza, after the Step")
            .Number("Utilities.Consumption (20 + 3 + 3 + 3)", () => city.Utilities.Consumption, 29)
            .Number("Economy.MaintenanceCost (20 x 5 + 20 + 20 + 20)", () => city.Economy.MaintenanceCost, 160)
            .Check();
    }

    /// <summary>C4 and C5 for one place alone of each type, so a wrong factor cannot hide behind the houses.</summary>
    [Theory]
    [InlineData("PARK")]
    [InlineData("SPORTS_COURT")]
    [InlineData("PLAZA")]
    public void AC24_C4_C5_one_place_alone_uses_3_units_and_costs_20(string type)
    {
        var city = LeisureScript.City(budget: 1500);
        LeisureScript.Build(city, (type, 0, 0));

        Step(city);

        new Expect($"no building, one {type} on (0, 0), after the Step")
            .Number("Utilities.Consumption", () => city.Utilities.Consumption, 3)
            .Number("Economy.MaintenanceCost", () => city.Economy.MaintenanceCost, 20)
            .Number("Leisure.Coverage (no houses)", () => city.Leisure.Coverage, 0)
            .Number("Leisure.HappinessBonus (no houses)", () => city.Leisure.HappinessBonus, 0)
            .Check();
    }

    /// <summary>C4: "A shortage lowers the bonus in proportion to the supply; places do not otherwise close": coverage stays.</summary>
    [Fact]
    public void AC24_C4_with_no_supply_the_bonus_is_0_and_coverage_stays()
    {
        var city = TwentyHousesWith(("PARK", 1, 2));
        city.Utilities.SelfSupplied = true;

        Step(city);

        new Expect("20 houses, full leisure, self-supplied with no plant and nothing ordered, after the Step")
            .Number("Utilities.Supply (setup)", () => city.Utilities.Supply, 0)
            .Number("Leisure.Coverage", () => city.Leisure.Coverage, 100)
            .Number("Leisure.HappinessBonus", () => city.Leisure.HappinessBonus, 0)
            .Number("Population.Happiness (100 - 5 - 5 - 10 + 0)", () => city.Population.Happiness, 80)
            .Check();
    }

    // ---- AC-25 ----

    [Fact]
    public void AC25_the_bonus_changes_only_at_the_step()
    {
        var city = TwentyHousesWith(("PARK", 6, 0));
        city.Utilities.Ordered = 23;
        Step(city);
        Assert.Equal(2, city.Leisure.HappinessBonus, Tolerance);

        LeisureScript.Run(city, "AC-25", "print(Leisure.remove(6, 0))", "print(Leisure.coverage, Leisure.happiness_bonus)")
            .ShouldSucceedPrinting("true", "0 2");

        city.Utilities.Ordered = 20;
        Step(city);

        new Expect("After AC-21's Step and remove(6, 0), after the next Step")
            .Number("Leisure.HappinessBonus", () => city.Leisure.HappinessBonus, 0)
            .Number("Leisure.Coverage", () => city.Leisure.Coverage, 0)
            .Check();
    }
}
