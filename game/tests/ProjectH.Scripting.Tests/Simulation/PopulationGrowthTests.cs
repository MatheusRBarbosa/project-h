using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 019 (population growth and housing), the month step's M1, M9, M10 and the Housing part of M11: AC-1 to AC-9 on
/// the public contract <see cref="CitySimulation"/> and <see cref="HousingState.Availability"/>; AC-11 (Tuning) is
/// <see cref="PopulationGrowthTuningTests"/> below. AC-10 (the script side) is in CityModules/HousingAvailabilityTests.cs;
/// the Godot side (AC-12) and the file guards of AC-15 are in Game/PopulationGrowthGameTests.cs.
///
/// As the spec says: every criterion calls <c>new CitySimulation(random).Step(city)</c> with a scripted random source that
/// always returns the lower limit it is given (so health demand is 1 % and every patient needs 1 care point). Every value
/// not named is 0. Percentages within 0.001. Each test checks only the values its criterion names.
/// The "Rule_" tests check rules the spec and docs/modules.md 4.1, 4.3 and section 3 state, with numbers no criterion uses.
/// Restated by spec 037 (C2, D-088): happiness is clamp(100 − TelecomMaxBonus + Telecom.happiness_bonus − …) and these
/// cities have no telecom tower, so every happiness here is 5 lower unless clamped at 0, and the growth that follows is
/// worked out again from it (AC-1, AC-6, AC-7). AC-7's two halves no longer come out as halves with happiness 95, so the
/// "Rule037_" tests below keep a positive and a negative half with other cities.
/// Restated by spec 045 (C2, D-096): happiness also subtracts TransportMaxBonus (5) and adds Transport.happiness_bonus, and
/// these cities have no transport line, so every happiness here is 5 lower again (90 where it was 95) unless clamped at 0;
/// the growth that follows is worked out again from it (it stays the same in AC-1, AC-6 and AC-7; the "Rule037_" tests get
/// new numbers that still end on a half).
/// Restated by spec 046 (C2, D-097): happiness also subtracts LeisureMaxBonus (10) and adds Leisure.happiness_bonus, and these
/// cities have no leisure place, so every happiness here is 10 lower again (80 where it was 90) unless clamped at 0; the
/// growth that follows is worked out again from it (AC-1 and AC-6 grow one less; the positive half takes 9 staff).
/// Changed by spec 055 (B1 to B3, C1, A2, its note for the qa-agent): happiness eases half the way from its value before the
/// Step toward a target resting at 50; every city here starts at Population.Happiness 50 set by the host (<see cref="CityOf"/>)
/// and has no need unless it says so, so nobody falls ill below 150 people. With nothing wrong happiness stays 50, and the
/// growth that follows is worked out again (M10 still reads happiness as before, B4); the halves get new cities.
/// </summary>
public class PopulationGrowthTests
{
    private const double Tolerance = 0.001;

    /// <summary>The spec's random source: "always returns the lower limit it is given".</summary>
    /// <remarks>
    /// Every draw gets its lower limit, except Q3's earthquake chance (restated by spec 049, its note for the qa-agent: the
    /// one draw from 1 to 100 these cities ask, after the health draws, is answered 100, so no earthquake is forecast).
    /// </remarks>
    private sealed class LowestRandom : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => (minInclusive, maxInclusive) == (1, 100) ? 100 : minInclusive;
    }

    // Spec 035 AC-18: the city has the utility it needs.
    private static void Step(CityState city) => new CitySimulation(new LowestRandom()).Step(Utility.OrderConsumption(city));

    /// <summary>Changed by spec 055: Population.Happiness 50 set by the host before <paramref name="more"/>.</summary>
    private static CityState CityOf(int count, int growth, int houses, Action<CityState>? more = null)
        => City.Make(city =>
        {
            city.Population.Count = count;
            city.Population.Growth = growth;
            city.Housing.BuildingCount = houses;
            city.Population.Happiness = 50;
            more?.Invoke(city);
        });

    private static Patient[] Many(int count, int care, int waited) => Enumerable.Repeat(new Patient(care, waited), count).ToArray();

    /// <summary>Collects every mismatch of one criterion and fails once, listing them all.</summary>
    private sealed class Expectations(string when)
    {
        private readonly List<string> _problems = [];

        public Expectations Whole(string what, int actual, int expected)
        {
            if (actual != expected)
            {
                _problems.Add($"{what}: expected {expected}, got {actual}.");
            }

            return this;
        }

        public Expectations Number(string what, double actual, double expected)
        {
            if (!(Math.Abs(actual - expected) <= Tolerance))
            {
                _problems.Add($"{what}: expected {expected} (within {Tolerance}), got {actual.ToString("R", CultureInfo.InvariantCulture)}.");
            }

            return this;
        }

        public void Verify() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }

    // ---- AC-1 ----

    [Fact]
    public void AC1_newcomers_move_in_and_next_months_forecast_is_made()
    {
        var city = CityOf(count: 30, growth: 10, houses: 10);

        Step(city);

        new Expectations("AC-1: Count 30, Growth 10, Housing 10, after one step")
            .Whole("Population.Count", city.Population.Count, 40)
            .Whole("Housing.Availability", city.Housing.Availability, 2)
            .Number("Housing.Capacity", city.Housing.Capacity, 80)
            // Spec 055 (B6): the 10 newcomers arrive with the levels of D-128's cycle (3 BASIC, 1 MIDDLE, 1 ADVANCED), so the
            // education level is 100 x 8 / (3 x 40) = 6.67 and education adds 0.67: target 50.67, happiness 50.33.
            .Number("Population.Happiness (spec 055: 50 + 0.1 x 6.67 x 0.5)", city.Population.Happiness, 50 + 0.1 * (100.0 * 8 / 120) * 0.5)
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 0)
            .Whole("Population.Growth (spec 055: 5 + round(40 x 0.1 x (0.33 - 50) / 100) = 5 + round(-1.99))", city.Population.Growth, 3)
            .Number("Housing.Demand (spec 023: all 10 newcomers housed, target 0)", city.Housing.Demand, 0)
            .Number("Economy.Budget (upkeep of 10 houses; restated by spec 048: plus 2 day visitors x 20, floor(40 x 0.05))", city.Economy.Budget, -10)
            .Verify();
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_houses_limit_newcomers()
    {
        var city = CityOf(count: 8, growth: 5, houses: 2);

        Step(city);

        new Expectations("AC-2: Count 8, Growth 5, Housing 2, after one step")
            .Whole("Population.Count", city.Population.Count, 10)
            .Whole("Housing.Availability", city.Housing.Availability, 0)
            .Number("Housing.Capacity", city.Housing.Capacity, 100)
            // Changed by spec 055 (B6): the 2 newcomers are NONE and BASIC, education level 3.33 adds 0.33: happiness 50.17,
            // growth = 5 + round(10 x 0.1 x (0.17 - 50) / 100) = 5 + round(-0.498) = 5.
            .Whole("Population.Growth (changed by spec 055: 5 + round(-0.498))", city.Population.Growth, 5)
            .Number("Housing.Demand (spec 023: 3 of 5 turned away, target 60, eased from 0)", city.Housing.Demand, 30)
            .Verify();
    }

    // ---- AC-3 ----

    [Fact]
    public void AC3_people_without_a_home_leave()
    {
        var city = CityOf(count: 12, growth: 0, houses: 1);

        Step(city);

        new Expectations("AC-3: Count 12, Growth 0, Housing 1, after one step")
            .Whole("Population.Count", city.Population.Count, 5)
            .Whole("Housing.Availability", city.Housing.Availability, 0)
            .Number("Housing.Capacity", city.Housing.Capacity, 100)
            .Verify();
    }

    /// <summary>Rules, M1: "People above the places leave, even when growth is 0 or negative." AC-3 with a negative growth.</summary>
    [Fact]
    public void AC3_rule_people_above_the_places_leave_when_growth_is_negative_too()
    {
        var city = CityOf(count: 12, growth: -3, houses: 1);

        Step(city);

        new Expectations("M1: Count 12, Growth -3, Housing 1, after one step")
            .Whole("Population.Count (clamp(12 - 3, 0, 5))", city.Population.Count, 5)
            .Verify();
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_the_population_never_goes_below_0()
    {
        var city = CityOf(count: 3, growth: -10, houses: 1);

        Step(city);

        new Expectations("AC-4: Count 3, Growth -10, Housing 1, after one step")
            .Whole("Population.Count", city.Population.Count, 0)
            .Number("Housing.Capacity", city.Housing.Capacity, 0)
            .Whole("Housing.Availability", city.Housing.Availability, 1)
            .Whole("Population.Growth", city.Population.Growth, 5)
            .Number("Housing.Demand (spec 023: growth was negative, target 0)", city.Housing.Demand, 0)
            .Verify();
    }

    // ---- AC-5 ----

    [Fact]
    public void AC5_an_empty_city_forecasts_settlers_but_nobody_can_move_in_without_houses()
    {
        var city = new CityState();

        Step(city);

        new Expectations("AC-5: new CityState(), after one step")
            .Whole("Population.Count", city.Population.Count, 0)
            .Whole("Population.Growth", city.Population.Growth, 5)
            .Number("Housing.Demand (spec 023: growth was 0, target 0)", city.Housing.Demand, 0)
            .Whole("Housing.Availability", city.Housing.Availability, 0)
            .Number("Housing.Capacity", city.Housing.Capacity, 0)
            .Verify();

        Step(city);

        new Expectations("AC-5: new CityState(), after a second step (no houses)")
            .Whole("Population.Count", city.Population.Count, 0)
            .Number("Housing.Demand (spec 023: all 5 settlers turned away, target 100, eased from 0)", city.Housing.Demand, 50)
            .Verify();
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_jobs_attract_people()
    {
        var city = CityOf(count: 40, growth: 0, houses: 10, city =>
        {
            city.Industry.BuildingCount = 2;
            city.Industry.Jobs = 0;
        });

        Step(city);

        // Changed by spec 061 (B3): the 20 workers are 62.5 % of the 32 adults, so growth = 5 + round(40 x 0.1 x (0 + 12.5) /
        // 100) = 5 + round(0.5) = 6 (was 50 % and 5).
        new Expectations("AC-6: Count 40, Growth 0, Housing 10, Industry 2 buildings, after one step")
            .Whole("Industry.Jobs", city.Industry.Jobs, 20)
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 62.5)
            .Number("Population.Happiness (spec 055: rests at 50)", city.Population.Happiness, 50)
            .Whole("Population.Growth (spec 061: 5 + round(40 x 0.1 x (0 + 12.5) / 100); AC-1's city without jobs gives 3)", city.Population.Growth, 6)
            .Number("Housing.Demand (spec 023: growth was 0, target 0)", city.Housing.Demand, 0)
            .Whole("Housing.Availability", city.Housing.Availability, 2)
            .Number("Housing.Capacity", city.Housing.Capacity, 80)
            .Verify();
    }

    // ---- AC-7 ----

    /// <summary>
    /// Restated by spec 037 (C2): happiness 95, so growth = 5 + round(10 x 0.1 x ((95 - 50) + (50 - 50)) / 100) =
    /// 5 + round(0.45) = 5. The half this criterion was written for is kept by
    /// <see cref="Rule037_a_positive_half_is_still_rounded_away_from_zero"/>.
    /// Restated by spec 045 (C2): happiness 90, so growth = 5 + round(10 x 0.1 x (40 + 0) / 100) = 5 + round(0.4) = 5.
    /// Restated by spec 046 (C2): happiness 80, so growth = 5 + round(10 x 0.1 x (30 + 0) / 100) = 5 + round(0.3) = 5.
    /// Changed by spec 055 (B1): happiness 50 (no need: nobody falls ill), so growth = 5 + round(0) = 5.
    /// Changed by spec 061 (B3): 2 of the 10 people are children, so 4 staff (not 5) keep employment at 50 % of the 8 adults.
    /// </summary>
    [Fact]
    public void AC7_restated_happiness_50_and_employment_50_give_growth_5_changed_by_055()
    {
        var city = CityOf(count: 10, growth: 0, houses: 10, city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 4;
        });

        Step(city);

        new Expectations("AC-7: Count 10, Growth 0, Housing 10, Health 1 building and 5 staff, after one step")
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 50)
            .Number("Population.Happiness (spec 055: rests at 50)", city.Population.Happiness, 50)
            .Whole("Population.Growth (spec 055: 5 + round(0))", city.Population.Growth, 5)
            .Number("Housing.Demand (spec 023: growth was 0, target 0)", city.Housing.Demand, 0)
            .Whole("Housing.Availability", city.Housing.Availability, 8)
            .Verify();
    }

    /// <summary>
    /// Rules, M10: "halves rounded away from zero", and docs/modules.md 1.7: "−2.5 → −3". AC-7 shows a positive half; here
    /// the half is negative. Count 50, Housing 20, no hospital, a queue of nine patients 1/0: the step adds one new patient
    /// (round(50 × 1 %) = 1), so the queue is ten patients who waited 1 month: waiting time 1, queue share 20 %, happiness
    /// 100 − 10 − 40 = 50. With nobody employed, growth = 5 + round(50 × 0.1 × (0 − 50) / 100) = 5 + round(−2.5) = 2.
    /// Spec 023 R2 replaces M11's housing demand: growth was 0 before the step, so the target and the demand are 0.
    /// Restated by spec 037 (C2): happiness 95 − 10 − 40 = 45, so growth = 5 + round(50 × 0.1 × (−5 − 50) / 100) =
    /// 5 + round(−2.75) = 2. The negative half is kept by <see cref="Rule037_a_negative_half_is_still_rounded_away_from_zero"/>.
    /// Restated by spec 045 (C2): happiness 90 − 10 − 40 = 40, so growth = 5 + round(50 × 0.1 × (−10 − 50) / 100) =
    /// 5 + round(−3) = 2.
    /// Restated by spec 046 (C2): happiness 80 − 10 − 40 = 30, so growth = 5 + round(50 × 0.1 × (−20 − 50) / 100) =
    /// 5 + round(−3.5) = 1, a negative half again.
    /// Changed by spec 055 (C1, B3): with no health need nobody new falls ill, so the queue is five patients 1/1 set by the
    /// host: they wait 2 months, queue share 10 %, target 50 − 20 − 20 = 10 and happiness 50 + (10 − 50) × 0.5 = 30; growth =
    /// 5 + round(50 × 0.1 × (−20 − 50) / 100) = 5 + round(−3.5) = 1, a negative half.
    /// </summary>
    [Fact]
    public void AC7_rule_a_negative_change_is_rounded_too()
    {
        var city = CityOf(count: 50, growth: 0, houses: 20, city => city.Health.Queue.AddRange(Many(5, care: 1, waited: 1)));

        Step(city);

        new Expectations("M10: Count 50, Growth 0, Housing 20, queue five 1/1, no need, after one step")
            .Whole("Health.UnattendedPatients (setup)", city.Health.UnattendedPatients, 5)
            .Number("Population.Happiness (setup; spec 055: 50 + (10 - 50) x 0.5)", city.Population.Happiness, 30)
            .Number("Population.EmploymentRate (setup)", city.Population.EmploymentRate, 0)
            .Whole("Population.Growth (spec 055: 5 + round(-3.5) = 5 - 4)", city.Population.Growth, 1)
            .Number("Housing.Demand (spec 023: growth was 0, target 0)", city.Housing.Demand, 0)
            .Verify();
    }

    /// <summary>
    /// Spec 037 restates AC-7: M10's "halves rounded away from zero" with a city of happiness 95 (no tower). Count 20,
    /// Housing 10, 2 hospitals with 6 staff: nobody falls ill (round(20 × 1 %) = 0), so happiness is 95; employment 30 %;
    /// growth = 5 + round(20 × 0.1 × ((95 − 50) + (30 − 50)) / 100) = 5 + round(0.5) = 6.
    /// Restated by spec 045 (C2): with no line happiness is 90, so 6 staff no longer give a half; 7 staff do: employment 35 %,
    /// growth = 5 + round(20 × 0.1 × ((90 − 50) + (35 − 50)) / 100) = 5 + round(0.5) = 6.
    /// Restated by spec 046 (C2): with no leisure happiness is 80, so 9 staff give the half: employment 45 %,
    /// growth = 5 + round(20 × 0.1 × ((80 − 50) + (45 − 50)) / 100) = 5 + round(0.5) = 6.
    /// Changed by spec 055 (B1): happiness rests at 50, so employment must give the half: Count 10, Housing 10, 2 hospitals
    /// with 10 staff, employment 100 %, growth = 5 + round(10 × 0.1 × ((50 − 50) + (100 − 50)) / 100) = 5 + round(0.5) = 6.
    /// </summary>
    [Fact]
    public void Rule037_a_positive_half_is_still_rounded_away_from_zero()
    {
        var city = CityOf(count: 10, growth: 0, houses: 10, city =>
        {
            city.Health.BuildingCount = 2;
            city.Health.StaffCount = 10;
        });

        Step(city);

        new Expectations("Spec 037 / M10, changed by spec 055: Count 10, Growth 0, Housing 10, 2 hospitals and 10 staff, after one step")
            .Number("Population.Happiness (setup)", city.Population.Happiness, 50)
            .Number("Population.EmploymentRate (setup)", city.Population.EmploymentRate, 100)
            .Whole("Population.Growth (5 + round(0.5))", city.Population.Growth, 6)
            .Verify();
    }

    /// <summary>
    /// Spec 037 restates AC-7's rule: a negative half, with happiness 95. Count 200, Housing 50, 1 hospital with 5 staff:
    /// the 2 new patients (round(200 × 1 %)) are admitted and cured, so happiness is 95; employment 2.5 %;
    /// growth = 5 + round(200 × 0.1 × ((95 − 50) + (2.5 − 50)) / 100) = 5 + round(−0.5) = 4.
    /// Restated by spec 045 (C2): happiness 90, so growth = 5 + round(200 × 0.1 × ((90 − 50) + (2.5 − 50)) / 100) =
    /// 5 + round(−1.5) = 3, still a negative half.
    /// Restated by spec 046 (C2): happiness 80, so growth = 5 + round(200 × 0.1 × ((80 − 50) + (2.5 − 50)) / 100) =
    /// 5 + round(−3.5) = 1, still a negative half.
    /// Changed by spec 055 (B1, A2): 200 people would bring the health need; Count 100 (below every threshold), Housing 20,
    /// 1 hospital with 5 staff: happiness rests at 50, employment 5 %, growth = 5 + round(100 × 0.1 × (0 − 45) / 100) =
    /// 5 + round(−4.5) = 0.
    /// Changed by spec 061 (B3): the rate is over the 80 adults, so 4 staff (not 5) give employment 5 % and the same half.
    /// </summary>
    [Fact]
    public void Rule037_a_negative_half_is_still_rounded_away_from_zero()
    {
        var city = CityOf(count: 100, growth: 0, houses: 20, city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 4;
        });

        Step(city);

        new Expectations("Spec 037 / M10, changed by spec 055 and 061: Count 100, Growth 0, Housing 20, 1 hospital and 4 staff, after one step")
            .Whole("Health.UnattendedPatients (setup)", city.Health.UnattendedPatients, 0)
            .Number("Population.Happiness (setup)", city.Population.Happiness, 50)
            .Number("Population.EmploymentRate (setup)", city.Population.EmploymentRate, 5)
            .Whole("Population.Growth (spec 055: 5 + round(-4.5) = 5 - 5)", city.Population.Growth, 0)
            .Verify();
    }

    // ---- AC-8 ----

    /// <summary>
    /// Changed by spec 055 (A2, A5, B3): 200 people bring the health need at this Step, so the 2 new patients join the queue
    /// as before (102). Happiness eases from 50 to 25 (target clamped at 0), so growth = 5 + round(200 × 0.1 × (−25 − 50) /
    /// 100) = 5 − 15 = −10 (it was −15 at happiness 0), and the second step leaves 190.
    /// </summary>
    [Fact]
    public void AC8_an_unhappy_city_without_jobs_shrinks()
    {
        var city = CityOf(count: 200, growth: 0, houses: 40, city =>
        {
            city.Health.BuildingCount = 0;
            city.Health.Queue.AddRange(Many(100, care: 1, waited: 3));
        });

        Step(city);

        new Expectations("AC-8: Count 200, Growth 0, Housing 40, no hospital, queue one hundred 1/3, after one step")
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 102)
            .Number("Population.Happiness", city.Population.Happiness, 25)
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 0)
            .Whole("Population.Growth", city.Population.Growth, -10)
            .Number("Housing.Demand", city.Housing.Demand, 0)
            .Verify();

        // The second step applies the forecast: nothing is set back.
        Step(city);

        new Expectations("AC-8: after a second step")
            .Whole("Population.Count", city.Population.Count, 190)
            .Verify();
    }

    /// <summary>
    /// Rules, M11: "0 when growth ≤ 0" holds for a growth of exactly 0 even when no place is free (where a positive growth
    /// gives 100). Count 50, Housing 10 (full), no hospital, a queue of fifty patients 1/3: no one more can fall ill, the
    /// queue waits 4 months, happiness 0, nobody employed: growth = 5 + round(50 × 0.1 × (−100) / 100) = 0.
    /// Changed by spec 055 (B3): happiness eases toward its target, so the host sets it to 0 before the step; the target is 0
    /// too, so it stays 0 and growth is still exactly 0.
    /// </summary>
    [Fact]
    public void AC8_rule_a_growth_of_exactly_0_gives_housing_demand_0_even_with_no_place_free()
    {
        var city = CityOf(count: 50, growth: 0, houses: 10, city =>
        {
            city.Health.Queue.AddRange(Many(50, care: 1, waited: 3));
            city.Population.Happiness = 0;
        });

        Step(city);

        new Expectations("M11: Count 50, Growth 0, Housing 10, queue fifty 1/3, after one step")
            .Whole("Population.Count (setup)", city.Population.Count, 50)
            .Number("Population.Happiness (setup)", city.Population.Happiness, 0)
            .Whole("Population.Growth", city.Population.Growth, 0)
            .Number("Housing.Demand", city.Housing.Demand, 0)
            .Whole("Housing.Availability", city.Housing.Availability, 0)
            .Number("Housing.Capacity", city.Housing.Capacity, 100)
            .Verify();
    }

    // ---- AC-9 ----

    [Fact]
    public void AC9_removing_houses_moves_people_out_at_the_next_month_not_at_once()
    {
        var city = CityOf(count: 10, growth: 0, houses: 2, city => city.Economy.Budget = 0);

        Script.Run(Script.Listing("import Housing", "import Population", "Housing.contract()", "print(Population.count)"),
                City.Options(city), "019 AC-9")
            .ShouldSucceedPrinting("10");
        Assert.Equal(10, city.Population.Count);
        Assert.Equal(1, city.Housing.BuildingCount);

        Step(city);

        new Expectations("AC-9: after Housing.contract() and one step")
            .Whole("Population.Count", city.Population.Count, 5)
            .Verify();
    }

    // ---- Rules the spec states, beyond the criteria' numbers ----

    /// <summary>
    /// Rules, M9: availability = houses − ceil(count / 5). Count 11 in 4 houses fills 3 of them (the third partly), so 1
    /// stands empty; capacity 100 × 11 / 20 = 55.
    /// </summary>
    [Fact]
    public void Rule_M9_a_partly_filled_house_is_not_available()
    {
        var city = CityOf(count: 11, growth: 0, houses: 4);

        Step(city);

        new Expectations("M9: Count 11, Growth 0, Housing 4, after one step")
            .Whole("Population.Count (setup)", city.Population.Count, 11)
            .Whole("Housing.Availability (4 - ceil(11 / 5))", city.Housing.Availability, 1)
            .Number("Housing.Capacity", city.Housing.Capacity, 55)
            .Verify();
    }

    /// <summary>
    /// Rules, M11: "min(100, 100 × growth / free places)". Count 9 in 2 houses: 1 free place, growth 5, so 500 is cut to
    /// 100. Availability 2 − ceil(9 / 5) = 0; capacity 90.
    /// Spec 023 R2 replaces this formula: the target uses the growth before the step (0 here), so the demand is 0. The cap
    /// itself is checked by spec 023's tests (a target is a share, at most 100).
    /// </summary>
    [Fact]
    public void Rule_M11_housing_demand_is_at_most_100()
    {
        var city = CityOf(count: 9, growth: 0, houses: 2);

        Step(city);

        new Expectations("M11: Count 9, Growth 0, Housing 2, after one step")
            .Whole("Population.Growth (setup)", city.Population.Growth, 5)
            .Number("Housing.Demand (spec 023: growth was 0, target 0)", city.Housing.Demand, 0)
            .Whole("Housing.Availability", city.Housing.Availability, 0)
            .Number("Housing.Capacity", city.Housing.Capacity, 90)
            .Verify();
    }

    /// <summary>
    /// docs/modules.md section 3: M1 comes before the health step (M2) and the jobs (M4), so they work on the count after
    /// people left. Count 12 in 1 house becomes 5: the queue of eight is trimmed to 5 patients (M2 step 2), and the 20
    /// industry workers are let go down to 5 (M4 step 2), so the employment rate is 100.
    /// Changed by spec 061 (B2): 1 of the 5 is a child, so the workers are let go down to the 4 adults (was 5).
    /// </summary>
    [Fact]
    public void Rule_the_rest_of_the_step_works_on_the_count_after_M1()
    {
        var city = CityOf(count: 12, growth: 0, houses: 1, city =>
        {
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 20;
            city.Health.Queue.AddRange(Many(8, care: 2, waited: 0));
        });

        Step(city);

        new Expectations("Section 3: Count 12, Growth 0, Housing 1, Industry 1 building with 20 jobs, queue eight 2/0, after one step")
            .Whole("Population.Count", city.Population.Count, 5)
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 5)
            .Whole("Industry.Jobs", city.Industry.Jobs, 4)
            .Number("Population.EmploymentRate", city.Population.EmploymentRate, 100)
            .Verify();
    }
}

/// <summary>
/// Spec 019 AC-11: "Tuning. PeoplePerHouse 5, Settlers 5, MaxGrowthRate 0.1." Read by name, as spec 016's TuningTests do,
/// so the test compiles before the constants exist and names the missing ones.
/// </summary>
public class PopulationGrowthTuningTests
{
    [Theory]
    [InlineData("PeoplePerHouse", 5)]
    [InlineData("Settlers", 5)]
    [InlineData("MaxGrowthRate", 0.1)]
    public void AC11_Tuning_has_the_constant_with_the_value_of_section_8(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (docs/modules.md section 8: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; docs/modules.md section 8 gives {value}.");
    }
}
