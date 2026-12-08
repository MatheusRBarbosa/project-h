using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Telecom;

/// <summary>
/// Spec 037 "The month step": AC-18 to AC-22 and the rules of section C (T between M2 and M3, the new happiness of M3,
/// growth, utility and upkeep), on the public contract <see cref="CitySimulation"/>. "Step" is one CitySimulation.Step with
/// a scripted random source (here always the lower limit: health demand 1 %, every patient needs 1 care point). Towers are
/// built by script (<see cref="TelecomScript.BuildTowers"/>) before the Step; every value not named is 0. Money and
/// percentages are compared within 0.001.
/// Restated by spec 045 (C2, D-096, its note for the qa-agent): happiness also subtracts TransportMaxBonus (5) and adds
/// Transport.happiness_bonus; these cities have no transport line, so every happiness here is 5 lower (96 → 91,
/// 97.5 → 92.5, 95 → 90, 100 → 95, 84 → 79) unless clamped at 0. The C3 growth test gets a bus line on corners (0, 0) and
/// (1, 0) in both of its cities (coverage 100, 2 more units of utility ordered), so it shows signal changing growth with
/// the same numbers as before spec 045.
/// Restated by spec 046 (C2, D-097, its note for the qa-agent): happiness also subtracts LeisureMaxBonus (10) and adds
/// Leisure.happiness_bonus; these cities have no leisure place, so every happiness here is 10 lower again (91 → 81,
/// 92.5 → 82.5, 90 → 80, 95 → 85, 79 → 69) unless clamped at 0. The C3 growth test also gets a park on (2, 2) in both of its
/// cities (it reaches all 20 houses: leisure coverage 100, its 3 units of utility ordered), so it shows signal changing
/// growth with the same numbers as before. The tests named after a happiness are renamed.
/// </summary>
public class TelecomMonthStepTests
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

    /// <summary>A city with <paramref name="houses"/> houses, budget 10000 and towers built on <paramref name="towers"/> by script.</summary>
    private static CityState WithTowers(int houses, params GridCell[] towers)
    {
        var city = TelecomScript.City(houses: houses, budget: 10000);
        if (towers.Length > 0)
        {
            TelecomScript.BuildTowers(city, towers);
        }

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
                _problems.Add($"{what}: expected {expected} (within {Tolerance}), got {actual}.");
            }

            return this;
        }

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }

    // ---- AC-18 ----

    [Fact]
    public void AC18_coverage_keeps_its_value_until_the_Step_then_is_worked_out_from_the_grid()
    {
        var city = WithTowers(20, new GridCell(6, 0));
        Assert.Equal(20, city.Telecom.Coverage, Tolerance);

        city.Housing.BuildingCount = 0;
        Assert.Equal(20, city.Telecom.Coverage, Tolerance);
        Assert.Equal(4, city.Telecom.CoveredHouses);
        Assert.Equal("20", CityModules.ReadText(city, "Telecom", "coverage"));

        Step(city);

        new Expect("20 houses, a tower on (6, 0), the host sets Housing.BuildingCount 0, after Step")
            .Number("Telecom.CoveredHouses", city.Telecom.CoveredHouses, 0)
            .Number("Telecom.Coverage", city.Telecom.Coverage, 0)
            .Check();
    }

    /// <summary>C1 "the grid is synced": houses the host adds before the Step are placed and counted by it.</summary>
    [Fact]
    public void AC18_C1_houses_added_by_the_host_are_placed_and_counted_at_the_Step()
    {
        // Houses 21 to 25 stand on (1, 2), (-2, -2), (2, -2), (-2, 2), (2, 2); the tower on (6, 0) reaches (2, -2) and (2, 2).
        var city = WithTowers(20, new GridCell(6, 0));
        city.Housing.BuildingCount = 25;

        Step(city);

        new Expect("20 houses, a tower on (6, 0), the host sets Housing.BuildingCount 25, after Step")
            .Number("Telecom.CoveredHouses", city.Telecom.CoveredHouses, 6)
            .Number("Telecom.Coverage (100 x 6 / 25)", city.Telecom.Coverage, 24)
            .Check();
    }

    // ---- AC-19 ----

    [Fact]
    public void AC19_the_bonus_is_in_proportion_to_coverage()
    {
        var city = WithTowers(20, new GridCell(6, 0));
        city.Utilities.Ordered = 22;

        Step(city);

        new Expect("0 people, 20 houses, a tower on (6, 0), ordered 22, after Step")
            .Number("Utilities.Supply (setup)", city.Utilities.Supply, 100)
            .Number("Telecom.Coverage (setup)", city.Telecom.Coverage, 20)
            .Number("Telecom.HappinessBonus (5 x 20 / 100 x 100 / 100)", city.Telecom.HappinessBonus, 1)
            .Number("Population.Happiness (100 - 5 + 1 - 5 - 10, spec 045: no line, spec 046: no leisure)", city.Population.Happiness, 81)
            .Check();
        Assert.Equal("1", CityModules.ReadText(city, "Telecom", "happiness_bonus"));
    }

    // ---- AC-20 ----

    [Fact]
    public void AC20_the_bonus_is_in_proportion_to_supply()
    {
        var city = WithTowers(20, new GridCell(1, 2));
        city.Utilities.SelfSupplied = true;
        city.Utilities.Ordered = 11;

        Step(city);

        new Expect("0 people, 20 houses, a tower on (1, 2), self-supplied, ordered 11, after Step")
            .Number("Utilities.Consumption (setup: 20 + 2)", city.Utilities.Consumption, 22)
            .Number("Utilities.Supply (setup)", city.Utilities.Supply, 50)
            .Number("Telecom.Coverage (setup)", city.Telecom.Coverage, 100)
            .Number("Telecom.HappinessBonus (5 x 100 / 100 x 50 / 100)", city.Telecom.HappinessBonus, 2.5)
            .Number("Population.Happiness (100 - 5 + 2.5 - 5 - 10, spec 045: no line, spec 046: no leisure)", city.Population.Happiness, 82.5)
            .Check();
    }

    // ---- AC-21 ----

    [Fact]
    public void AC21_with_no_tower_the_bonus_is_0_and_happiness_80_restated_by_046()
    {
        var city = WithTowers(20);
        city.Utilities.Ordered = 20;

        Step(city);

        new Expect("0 people, 20 houses, no tower, ordered 20, after Step")
            .Number("Telecom.HappinessBonus", city.Telecom.HappinessBonus, 0)
            .Number("Population.Happiness (100 - 5 - 5 - 10, spec 045: no line, spec 046: no leisure)", city.Population.Happiness, 80)
            .Check();
    }

    [Fact]
    public void AC21_with_full_coverage_and_supply_100_happiness_is_85_restated_by_046()
    {
        var city = WithTowers(20, new GridCell(1, 2));
        city.Utilities.Ordered = 22;

        Step(city);

        new Expect("0 people, 20 houses, a tower on (1, 2), ordered 22, after Step")
            .Number("Telecom.HappinessBonus", city.Telecom.HappinessBonus, 5)
            .Number("Population.Happiness (100 - 5 + 5 - 5 - 10, spec 045: no line, spec 046: no leisure)", city.Population.Happiness, 85)
            .Check();
    }

    /// <summary>C2: the clamp still holds: health penalties beyond 100 leave happiness at 0 even with the full bonus.</summary>
    [Fact]
    public void AC21_C2_the_clamp_at_0_still_holds_with_a_bonus()
    {
        var city = WithTowers(20, new GridCell(1, 2));
        city.Population.Count = 100;
        city.Health.Queue.AddRange(Enumerable.Repeat(new Patient(1, 20), 50));
        city.Utilities.Ordered = 22;

        Step(city);

        new Expect("100 people, 20 houses, full coverage, a queue of 50 who waited 20 months, after Step")
            .Number("Telecom.HappinessBonus (setup)", city.Telecom.HappinessBonus, 5)
            .Number("Population.Happiness", city.Population.Happiness, 0)
            .Check();
    }

    /// <summary>C2 and C6: health penalties and the bonus add up in the same month (T before M3).</summary>
    [Fact]
    public void AC21_C2_the_bonus_and_the_health_penalties_add_up()
    {
        // 100 people, no hospital: one new patient (1 %), waiting 1 month, queue share 1 %: 100 - 5 + 1 - 10 - 2 = 84.
        // Restated by spec 045 (C2): no transport line, so 5 lower: 79. Restated by spec 046 (C2): no leisure, 10 lower: 69.
        var city = WithTowers(20, new GridCell(6, 0));
        city.Population.Count = 100;
        city.Utilities.Ordered = 22;

        Step(city);

        new Expect("100 people, 20 houses, a tower on (6, 0), ordered 22, no hospital, after Step")
            .Number("Health.WaitingTime (setup)", city.Health.WaitingTime, 1)
            .Number("Health.UnattendedPatients (setup)", city.Health.UnattendedPatients, 1)
            .Number("Telecom.HappinessBonus", city.Telecom.HappinessBonus, 1)
            .Number("Population.Happiness (100 - 5 + 1 - 5 - 10 - 10 x 1 - 2 x 1)", city.Population.Happiness, 69)
            .Check();
    }

    /// <summary>
    /// C3 and C6: growth (M10) reads this month's happiness, so signal nudges growth. Restated by spec 045 (its note for the
    /// qa-agent): both cities get a bus line on corners (0, 0) and (1, 0) (coverage 100, its 2 units of utility ordered), so
    /// the transport bonus gives back the 5 points spec 045 C2 takes and the numbers are those of before spec 045.
    /// Restated by spec 046 (its note for the qa-agent): both cities also get a park on (2, 2), which reaches all 20 houses
    /// (leisure coverage 100, its 3 units of utility ordered), so the leisure bonus gives back the 10 points spec 046 C2
    /// takes and the numbers are again those of before.
    /// </summary>
    [Fact]
    public void AC21_C3_signal_nudges_growth()
    {
        // 100 people in 20 houses, 1 hospital with 5 staff (the one new patient is cured), employment 5 %.
        // Without a tower: happiness 95, growth = 5 + round(100 x 0.1 x (45 - 45) / 100) = 5.
        // With full coverage: happiness 100, growth = 5 + round(100 x 0.1 x (50 - 45) / 100) = 5 + round(0.5) = 6.
        CityState Make(bool tower)
        {
            var city = tower ? WithTowers(20, new GridCell(1, 2)) : WithTowers(20);
            Script.Run(
                    Script.Listing(
                        "import Transport",
                        "print(Transport.create_line(\"Azul\", TransportMode.BUS))",
                        "print(Transport.add_stop(\"Azul\", 0, 0), Transport.add_stop(\"Azul\", 1, 0), Transport.coverage)"),
                    Tests.City.Options(city),
                    "045 restates 037 C3: a bus line on (0, 0) and (1, 0)")
                .ShouldSucceedPrinting("true", "true true 100");
            Script.Run(
                    Script.Listing("import Leisure", "print(Leisure.build(LeisureType.PARK, 2, 2), Leisure.coverage)"),
                    Tests.City.Options(city),
                    "046 restates 037 C3: a park on (2, 2)")
                .ShouldSucceedPrinting("true 100");
            city.Population.Count = 100;
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            city.Utilities.Ordered = 20 + 10 + 2 + 3 + (tower ? 2 : 0);
            return Step(city);
        }

        var without = Make(tower: false);
        var with = Make(tower: true);

        new Expect("100 people, 20 houses, 1 hospital, 5 staff, after Step")
            .Number("Population.Happiness without a tower", without.Population.Happiness, 95)
            .Number("Population.Happiness with full coverage", with.Population.Happiness, 100)
            .Number("Population.EmploymentRate (setup)", with.Population.EmploymentRate, 5)
            .Number("Population.Growth without a tower", without.Population.Growth, 5)
            .Number("Population.Growth with full coverage", with.Population.Growth, 6)
            .Check();
    }

    // ---- AC-22 ----

    [Fact]
    public void AC22_towers_cost_utility_and_upkeep()
    {
        var city = WithTowers(20, new GridCell(6, 0), new GridCell(-6, 0));

        Step(city);

        new Expect("20 houses, nobody living there, towers on (6, 0) and (-6, 0), nothing ordered, after Step")
            .Number("Utilities.Consumption (20 x 1 + 2 x 2)", city.Utilities.Consumption, 24)
            .Number("Economy.MaintenanceCost (20 x 5 + 2 x 10)", city.Economy.MaintenanceCost, 120)
            .Check();
    }

    /// <summary>C4 and C5 for one tower alone, so a wrong factor cannot hide behind the houses.</summary>
    [Fact]
    public void AC22_C4_C5_one_tower_alone_uses_2_units_and_costs_10()
    {
        var city = WithTowers(0, new GridCell(0, 0));

        Step(city);

        new Expect("no building, one tower on (0, 0), after Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 2)
            .Number("Economy.MaintenanceCost", city.Economy.MaintenanceCost, 10)
            .Number("Telecom.Coverage (no houses)", city.Telecom.Coverage, 0)
            .Number("Telecom.HappinessBonus (no houses)", city.Telecom.HappinessBonus, 0)
            .Check();
    }
}
