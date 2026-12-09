using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Security;

/// <summary>
/// Spec 040 "Crime" (AC-8 to AC-13), "Arrests and prisons" (AC-14 to AC-20), "Money and utility" (AC-21 to AC-23) and
/// "Prisoners and houses" (AC-34 to AC-36), with the rules of sections B to F they rest on, on the public contract
/// <see cref="CitySimulation"/>. "Step" is one CitySimulation.Step with a scripted random source that always gives the lower
/// limit: 1 for the health demand and 1 for each new patient's care, as City H asks. "Enough utility" is
/// <see cref="Utility.OrderConsumption"/> (Utilities.Ordered = consumption, which counts UtilityPerStation 5 and
/// UtilityPerPrison 8, F2) right before each Step. Every value not named is 0. Money and percentages are compared within
/// 0.001.
///
/// City H (the spec's): 100 people, 20 houses, 1 hospital with 5 staff, no towers, enough utility and draws of 1. Its one
/// new patient is treated at once, so with no towers happiness is 95 − 0.2 × crime before the Step; it has 5 employed and,
/// with no officers, 95 unemployed; its count stays 100.
///
/// AC-20 (nobody is educated, so low_education_share is 1) is every expected value below, which the spec works out with
/// share 1, and SecurityModuleTests.AC20_*. Restated by spec 044 (B1, B3): the share is now (uneducated + basic_educated) /
/// count; every city below leaves the levels unset, so item D puts everyone at NONE and the share is still 1. Cities with
/// other levels are in Education/EducationFeedsOfficesAndSecurityTests.cs. AC-23 ("with no station, no prison and no people every existing month-step test
/// gives its expected values") is the existing month-step suites (Simulation/, Utilities/UtilitiesMonthStepTests.cs,
/// Telecom/TelecomMonthStepTests.cs, Offices/OfficesMonthStepTests.cs), of which only
/// HealthQueueTests.AC2_no_hospital_the_queue_grows_second_month changes (restated), plus AC23_ below.
///
/// Restated by spec 045 (C2, D-096, its note for the qa-agent): happiness also subtracts TransportMaxBonus (5) and adds
/// Transport.happiness_bonus, and these cities have no transport line, so City H's happiness is 90 − 0.2 × crime before
/// the Step, 5 lower than spec 040 states, and the crime that follows from the larger unhappiness term (0.3 × (100 −
/// happiness)) is worked out again: AC-8, AC-9, AC-10, AC-12's last row, AC-13, AC-14 and AC-23 below.
///
/// Restated by spec 046 (C2, D-097, its note for the qa-agent): happiness also subtracts LeisureMaxBonus (10) and adds
/// Leisure.happiness_bonus, and these cities have no leisure place, so City H's happiness is 80 − 0.2 × crime before the
/// Step, 10 lower again, and the crime that follows is worked out again: AC-8, AC-9 (both), AC-10, AC-12's first and last
/// rows, AC-13, AC-14, AC-15, AC-16 and AC-23 below. Tests named after a value are renamed with the new one.
///
/// Changed by spec 055 (D1 to D3, B1 to B5, its note for the qa-agent): crime has a target only once the security need has
/// appeared, and its unhappiness term counts only below 50 (0.3 x max(0, 50 - happiness)); happiness eases half the way from
/// its value before the Step toward a target resting at 50, with +5 when health is a need and nobody waits, and +5 when
/// security is a need and last month's crime is below 10. City H (100 people, below both thresholds) gets needs H and S with
/// their month counts at 6 (<see cref="Needs"/>) and Population.Happiness 50 before the first Step, as spec 055 AC-16 does;
/// so do the other cities whose crime target is read. AC-8, AC-9, AC-11 to AC-16 and AC-23 are worked out again.
/// </summary>
public class SecurityMonthStepTests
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

    /// <summary>Spec 055: needs H and S set by the host with month counts 6, and Population.Happiness 50.</summary>
    private static CityState Needs(CityState city)
    {
        city.Needs.Health = true;
        city.Needs.HealthMonths = 6;
        city.Needs.Security = true;
        city.Needs.SecurityMonths = 6;
        city.Population.Happiness = 50;
        return city;
    }

    /// <summary>"Enough utility", then a Step.</summary>
    private static CityState StepWithEnoughUtility(CityState city) => Step(Utility.OrderConsumption(city));

    /// <summary>City H, with needs H and S (changed by spec 055), and <paramref name="more"/> applied after it.</summary>
    private static CityState CityH(Action<CityState>? more = null)
        => SecurityScript.City(people: 100, houses: 20, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            Needs(city);
            more?.Invoke(city);
        });

    /// <summary>City H plus 1 station with 6 officers (AC-11), and <paramref name="prisons"/> prisons.</summary>
    private static CityState CityHWithPolice(int prisons = 0, Action<CityState>? more = null)
        => CityH(city =>
        {
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 6;
            city.Security.PrisonCount = prisons;
            more?.Invoke(city);
        });

    private static Prisoner[] Prisoners(int count, int monthsLeft) => Enumerable.Range(0, count).Select(_ => new Prisoner(monthsLeft)).ToArray();

    private static string Months(CityState city) => "[" + string.Join(", ", city.Security.Inmates.Select(prisoner => prisoner.MonthsLeft)) + "]";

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

        /// <summary>What a script reads: CityModules.ReadText(city, module, name).</summary>
        public Expect Reads(CityState city, string module, string name, string expected)
        {
            string actual;
            try
            {
                actual = CityModules.ReadText(city, module, name);
            }
            catch (Exception exception)
            {
                actual = $"{exception.GetType().Name}: {exception.Message}";
            }

            return Text($"ReadText(\"{module}\", \"{name}\")", actual, expected);
        }

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }

    // ---- AC-8: causes ----

    /// <summary>
    /// Restated by spec 045 (C2): with no line City H's happiness is 90 after the first Step, so raw = 0.5 x 95 + 0.3 x 10 + 1
    /// = 51.5, target 52, crime 26; after the second, happiness 90 − 0.2 x 26 = 84.8, raw = 47.5 + 0.3 x 15.2 + 1 = 53.06,
    /// target 53, crime 26 + 13.5 = 39.5, rounded to 40.
    /// Restated by spec 046 (C2): with no leisure place either, happiness is 80 after the first Step, so raw = 0.5 x 95 + 0.3 x
    /// 20 + 1 = 54.5, target 55, crime 27.5 rounded to 28; after the second, happiness 80 − 0.2 x 28 = 74.4, raw = 47.5 + 0.3 x
    /// 25.6 + 1 = 56.18, target 56, crime 28 + 14 = 42.
    /// Changed by spec 055 (as its AC-16): needs H and S, happiness 50. After the first Step happiness 55 (target 60: health
    /// +5, security +5 with last month's crime 0) and raw = 0.5 x 95 + 0.3 x max(0, 50 - 55) + 1 = 48.5, target 49, crime 25;
    /// after the second, happiness 52.5 (target 50: health +5, crime 25 gives no security bonus and costs 5), raw 48.5,
    /// crime 25 + 12 = 37.
    /// Changed by spec 061 (B1): 20 of the 100 are children, so 75 unemployed: raw = 0.5 x 75 + 0 + 1 = 38.5, target 39, crime
    /// 20; after the second Step happiness 53 (target 50 + 5 - 0.2 x 20 = 51), raw 38.5, crime 20 + 10 = 30. Renamed after them.
    /// </summary>
    [Fact]
    public void AC8_city_H_without_police_crime_20_after_one_Step_then_happiness_53_and_crime_30_changed_by_061()
    {
        var city = CityH();

        StepWithEnoughUtility(city);

        new Expect("City H, needs H and S, no Security buildings, after one Step (raw = 0.5 x 75 + 0 + 1 = 38.5)")
            .Number("Security.Crime", city.Security.Crime, 20)
            .Number("Population.Happiness (50 + (60 - 50) x 0.5)", city.Population.Happiness, 55)
            .Number("Population.Count", city.Population.Count, 100)
            .Reads(city, "Security", "crime", "20")
            .Check();

        StepWithEnoughUtility(city);

        new Expect("City H after a second Step (raw 38.5, target 39)")
            .Number("Population.Happiness (55 + (51 - 55) x 0.5)", city.Population.Happiness, 53)
            .Number("Security.Crime", city.Security.Crime, 30)
            .Number("Population.Count", city.Population.Count, 100)
            .Check();
    }

    // ---- AC-9: city size ----

    [Fact]
    public void AC9_200_people_give_crime_21_after_one_Step_changed_by_061()
    {
        var city = SecurityScript.City(people: 200, houses: 40, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            Needs(city);
        });

        StepWithEnoughUtility(city);

        // Restated by spec 045 (C2): happiness 90, so raw = 0.5 x 97.5 + 0.3 x 10 + 2 = 53.75, target 54, crime 27.
        // Restated by spec 046 (C2): happiness 80, so raw = 0.5 x 97.5 + 0.3 x 20 + 2 = 56.75, target 57, crime 28.5 rounded to 29.
        // Changed by spec 055: needs H and S, happiness 50: both patients are cured, so happiness 55 (target 60), and
        // raw = 0.5 x 97.5 + 0 + 2 = 50.75, target 51, crime 25.5 rounded to 26 (City H's 100 people give 25).
        // Changed by spec 061 (B1): 40 of the 200 are children, so 155 unemployed: raw = 0.5 x 77.5 + 0 + 2 = 40.75, target 41,
        // crime 20.5 rounded to 21 (City H's 100 people give 20). Renamed after 21.
        new Expect("200 people, 40 houses, 1 hospital with 5 staff, needs H and S, after one Step (raw = 0.5 x 77.5 + 0 + 2 = 40.75)")
            .Number("Utilities.Consumption (40 + 10)", city.Utilities.Consumption, 50)
            .Number("Population.Happiness", city.Population.Happiness, 55)
            .Number("Security.Crime", city.Security.Crime, 21)
            .Check();
    }

    /// <summary>D5: city size adds at most CrimeSizeMax (20): 5000 people add 20, not 50.</summary>
    [Fact]
    public void AC9_D5_city_size_adds_at_most_20_points()
    {
        // 5000 people in 1000 houses, no jobs (unemployed_share 100) and no hospital: 5000 x 1 % = 50 new patients wait.
        var city = Needs(SecurityScript.City(people: 5000, houses: 1000));

        StepWithEnoughUtility(city);

        // Health: 50 new patients, no room, all wait 1 month: happiness = 95 − 10 x 1 − 2 x 1 = 83.
        // raw = clamp(0.5 x 100 + 0.3 x 17 + min(20, 50), 0, 100) = 75.1, target 75, half from 0: 38 (37.5 away from zero).
        // Restated by spec 045 (C2): no line, so happiness 90 − 10 − 2 = 78; raw = 50 + 0.3 x 22 + 20 = 76.6, target 77,
        // half from 0: 39 (38.5 away from zero).
        // Restated by spec 046 (C2): no leisure either, so happiness 80 − 10 − 2 = 68; raw = 50 + 0.3 x 32 + 20 = 79.6, target
        // 80, half from 0: 40.
        // Restated by spec 047 (its note for the qa-agent): 5000 people pollute the ground water (5000 x 0.04 = 200, target
        // clamped to 100, half the gap: water quality 50), so sickness_bonus is 1 and 5000 x 2 % = 100 new patients wait:
        // happiness 80 − 10 − 2 x 2 = 66; raw = 50 + 0.3 x 34 + 20 = 80.2, target 80, crime still 40.
        // Changed by spec 055: needs H and S, happiness 50. 5000 people pass every threshold, so transport, telecom and leisure
        // appear at this Step (A2) with their month count at 1 (A5): with nothing served they cost a sixth of 10, 10 and 20.
        // No health bonus (100 wait), security +5 (crime was 0): target 50 + 5 − 10/6 − 10/6 − 20/6 − 10 − 4 = 34.33...,
        // happiness 42.17; raw = 50 + 0.3 x 7.83 + min(20, 50) = 72.35, target 72, crime 36 (without the cap, 50 points of size
        // would clamp raw at 100 and give 50).
        // Changed by spec 061 (B1): 1000 of the 5000 are children, so 4000 unemployed (share 80): raw = 0.5 x 80 + 0.3 x 7.83 +
        // min(20, 50) = 62.35, target 62, crime 31 (without the cap raw 92.35 would give 46).
        new Expect("5000 people, 1000 houses, no jobs, no hospital, needs H and S, after one Step")
            .Number("Population.Happiness", city.Population.Happiness, 50 + (50 + 5 - 40.0 / 6 - 14 - 50) * 0.5)
            .Number("Security.Crime", city.Security.Crime, 31)
            .Check();
    }

    // ---- AC-10: crime lowers happiness ----

    /// <summary>
    /// Restated by spec 045 (C2): no line, so happiness is 90 − 0.2 x crime. Restated by spec 046 (C2): no leisure either, 80 −
    /// 0.2 x crime. Changed by spec 055 (B1, B3, D1): no need, happiness 50 before the Step: the target is 50 − 0.2 x crime and
    /// happiness eases half the way there.
    /// </summary>
    [Theory]
    [InlineData(50, 45, 25)]
    [InlineData(100, 40, 50)]
    public void AC10_crime_set_by_the_host_lowers_happiness_and_eases_toward_0_with_no_people(double crime, double happiness, double crimeAfter)
    {
        var city = SecurityScript.City(houses: 20, more: city =>
        {
            city.Security.Crime = crime;
            city.Population.Happiness = 50;
        });

        StepWithEnoughUtility(city);

        new Expect($"0 people, 20 houses, Security.Crime {crime} set by the host, after a Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 20)
            .Number("Population.Happiness (spec 055: 50 + (50 − 0.2 x crime − 50) x 0.5)", city.Population.Happiness, happiness)
            .Number("Security.Crime (no people: target 0)", city.Security.Crime, crimeAfter)
            .Check();
    }

    /// <summary>E1: happiness is clamped to 0 to 100: crime 100 with a long health queue does not go below 0.</summary>
    [Fact]
    public void AC10_E1_happiness_never_goes_below_0()
    {
        var city = SecurityScript.City(people: 100, houses: 20, more: city =>
        {
            city.Security.Crime = 100;
            city.Health.Queue.AddRange(Enumerable.Range(0, 50).Select(_ => new Patient(4, 8)));
        });

        StepWithEnoughUtility(city);

        Assert.Equal(0, city.Population.Happiness);
    }

    // ---- AC-11: police ----

    [Fact]
    public void AC11_one_station_with_6_officers_brings_crime_to_4_after_one_Step()
    {
        var city = CityHWithPolice();

        StepWithEnoughUtility(city);

        // Changed by spec 055: needs H and S; happiness 55, so raw = 0.5 x 89 + 0 + 1 = 45.5, target 9.1, crime 5 as before.
        // Changed by spec 061 (B1, B3): 20 children, so 69 unemployed: raw = 0.5 x 69 + 0 + 1 = 35.5, target 7.1 rounded to 7,
        // crime 3.5 rounded to 4; the 11 workers are 13.75 % of the 80 adults. Renamed after 4.
        new Expect("City H plus 1 station with 6 officers, needs H and S, after one Step (raw 35.5, coverage 1, police 0.8, target 7.1)")
            .Number("Utilities.Consumption (20 + 10 + 5)", city.Utilities.Consumption, 35)
            .Number("Security.Arrests (crime was 0)", city.Security.Arrests, 0)
            .Number("Security.Crime", city.Security.Crime, 4)
            .Number("Population.EmploymentRate (5 health staff and 6 officers of 80 adults)", city.Population.EmploymentRate, 13.75)
            .Number("Security.StaffCount", city.Security.StaffCount, 6)
            .Number("Security.Capacity", city.Security.Capacity, 100)
            .Reads(city, "Security", "arrests", "0")
            .Reads(city, "Security", "crime", "4")
            .Reads(city, "Security", "cars_on_duty", "3")
            .Check();
    }

    /// <summary>B1: "Officers are never hired automatically": a station with jobs free and 95 unemployed stays without officers.</summary>
    [Fact]
    public void AC11_B1_officers_are_never_hired_by_the_month_step()
    {
        var city = CityH(city => city.Security.BuildingCount = 1);

        StepWithEnoughUtility(city);
        StepWithEnoughUtility(city);

        Assert.Equal(0, city.Security.StaffCount);
    }

    // ---- AC-12: capacity follows the essential supply ----

    [Theory]
    // Restated by spec 046 (C2): happiness 80 makes raw 0.5 x 89 + 0.3 x 20 + 1 = 51.5; at half capacity police is 0.6, target
    // 20.6 rounded to 21, crime 10.5 rounded to 11 (it was 10); at full capacity target 10.3, crime 5 as before.
    // Changed by spec 055: needs H and S, happiness 55 after the Step (the patient has a room, so no one waits), so raw =
    // 0.5 x 89 + 0 + 1 = 45.5; at half capacity police 0.6, target 18.2 rounded to 18, crime 9; at full capacity target 9.1,
    // crime 5; with no police at work target 45.5 rounded to 46, crime 23.
    // Changed by spec 061 (B1): 69 unemployed adults, raw = 0.5 x 69 + 0 + 1 = 35.5: at half capacity target 14.2 rounded to
    // 14, crime 7; at full capacity target 7.1, crime 4; with no police at work target 36, crime 18.
    [InlineData(7.5, 50, 0, 50, 7)]
    [InlineData(17.5, 100, 12.5, 100, 4)]
    // Restated by spec 045 (C2): with no police at work, happiness 90 makes raw 0.5 x 89 + 0.3 x 10 + 1 = 48.5, target 49,
    // crime 25 (it was 24). Restated by spec 046 (C2): raw 51.5, target 52, crime 26.
    [InlineData(0, 0, 0, 0, 18)]
    public void AC12_on_a_self_supplied_city_capacity_follows_the_essential_supply(
        double ordered, double essentialSupply, double supply, double capacity, double crime)
    {
        var city = CityHWithPolice(more: city => city.Utilities.SelfSupplied = true);
        city.Utilities.Ordered = ordered;

        Step(city);

        new Expect($"The city of AC-11, self-supplied, Utilities.Ordered {ordered} before the Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 35)
            .Number("Utilities.EssentialSupply (essential need 15: the hospital's 10 and the station's 5)", city.Utilities.EssentialSupply, essentialSupply)
            .Number("Utilities.Supply", city.Utilities.Supply, supply)
            .Number("Security.Capacity", city.Security.Capacity, capacity)
            .Number("Security.Crime", city.Security.Crime, crime)
            .Reads(city, "Security", "capacity", capacity.ToString(CultureInfo.InvariantCulture))
            .Check();
    }

    // ---- AC-13: the loop settles ----

    /// <summary>
    /// Restated by spec 045 (C2): with no line, happiness is 90 − 0.2 x crime, so the loop settles higher: raw = 47.5 +
    /// 0.3 x (10 + 0.2 x crime) + 1 reaches 55 once crime is 53 or more, and crime settles at 55, happiness 90 − 11 = 79.
    /// Restated by spec 046 (C2): with no leisure place either, happiness is 80 − 0.2 x crime, so raw = 47.5 + 0.3 x (20 + 0.2 x
    /// crime) + 1 rounds to 58 once crime is 50 or more, and crime settles at 58, happiness 80 − 11.6 = 68.4.
    /// Changed by spec 055 (B, D2): needs H and S, happiness 50 before the first Step. Once crime is 10 or more the target is
    /// 55 − 0.2 x crime (health +5), and the unhappiness term counts only below 50: crime settles at 50 and happiness at its
    /// target 45 (it eases 55, 52.5, 50.05, 48.225, ... and snaps to 45 within HappinessSnap at the tenth Step).
    /// Changed by spec 061 (B1): 75 unemployed adults, so raw = 37.5 + 0.3 x max(0, 50 - happiness) + 1: crime settles at 39
    /// (raw 38.5 + 0.3 x 2.8 = 39.34) and happiness at its target 55 - 0.2 x 39 = 47.2. Renamed after them.
    /// </summary>
    [Fact]
    public void AC13_city_H_without_police_settles_at_crime_39_and_happiness_47_2_changed_by_061()
    {
        var city = CityH();
        var crimes = new List<double>();

        for (var month = 0; month < 12; month++)
        {
            StepWithEnoughUtility(city);
            crimes.Add(city.Security.Crime);
        }

        Assert.Equal([20, 30, 35, 37, 38, 39, 39, 39, 39, 39, 39, 39], crimes.ToArray());
        new Expect("City H after 12 Steps")
            .Number("Population.Happiness (55 − 0.2 x 39)", city.Population.Happiness, 47.2)
            .Number("Population.Count", city.Population.Count, 100)
            .Check();
    }

    // ---- AC-14 to AC-16: arrests and prisons ----

    [Fact]
    public void AC14_arrests_go_to_prison()
    {
        var city = CityHWithPolice(prisons: 1, more: city => city.Security.Crime = 50);

        StepWithEnoughUtility(city);

        // Changed by spec 055: needs H and S, happiness 50: target 50 + 5 − 10 = 45 (no security bonus at crime 50), happiness
        // 47.5; raw = 0.5 x 86 + 0.3 x 2.5 + 1 = 44.75, target 8.95 rounded to 9, crime 50 − 20.5 rounded away from zero = 29.
        // Changed by spec 061 (B1): 20 children, so 66 unemployed after the 3 arrests: raw = 0.5 x 66 + 0.3 x 2.5 + 1 = 34.75,
        // target 6.95 rounded to 7, crime 50 − 21.5 rounded away from zero = 28.
        new Expect("City H plus 1 station with 6 officers and 1 prison, crime 50, needs H and S, after the Step (raw 34.75, target 7)")
            .Number("Utilities.Consumption (20 + 10 + 5 + 8)", city.Utilities.Consumption, 43)
            .Number("Population.Happiness (50 + (45 − 50) x 0.5)", city.Population.Happiness, 47.5)
            .Number("Security.Arrests", city.Security.Arrests, 3)
            .Number("Security.Prisoners", () => city.Security.Prisoners, 3)
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 3)
            .Number("Security.LetGo", city.Security.LetGo, 0)
            .Number("Security.Crime", city.Security.Crime, 28)
            .Number("Population.Count", city.Population.Count, 100)
            .Text("the new prisoners' months left", Months(city), "[6, 6, 6]")
            .Reads(city, "Security", "arrests", "3")
            .Reads(city, "Security", "prisoners", "3")
            .Reads(city, "Security", "let_go", "0")
            .Check();
    }

    [Fact]
    public void AC15_with_no_prison_the_arrests_are_let_go_and_police_keeps_only_its_deterrence()
    {
        var city = CityHWithPolice(more: city => city.Security.Crime = 50);

        StepWithEnoughUtility(city);

        // Restated by spec 046 (C2): happiness 80 − 0.2 x 50 = 70, raw 0.5 x 89 + 0.3 x 30 + 1 = 54.5, target 32.7 rounded to 33,
        // crime 50 − 8.5 rounded away from zero = 41 (it was 40).
        // Changed by spec 055: needs H and S: happiness 47.5, raw 0.5 x 89 + 0.3 x 2.5 + 1 = 46.25, target 27.75 rounded to 28,
        // crime 50 − 11 = 39.
        // Changed by spec 061 (B1, B3): 69 unemployed adults, raw 0.5 x 69 + 0.3 x 2.5 + 1 = 36.25, target 21.75 rounded to 22,
        // crime 50 − 14 = 36; the 11 workers are 13.75 % of the 80 adults.
        new Expect("City H plus 1 station with 6 officers, no prison, crime 50, needs H and S, after the Step (raw 36.25, police 0.4, target 22)")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 35)
            .Number("Security.Arrests", city.Security.Arrests, 3)
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 0)
            .Number("Security.LetGo", city.Security.LetGo, 3)
            .Number("Security.Crime", city.Security.Crime, 36)
            .Number("Population.EmploymentRate (the let-go stay unemployed)", city.Population.EmploymentRate, 13.75)
            .Reads(city, "Security", "let_go", "3")
            .Check();
    }

    [Fact]
    public void AC16_a_full_prison_jails_one_and_lets_two_go()
    {
        var city = CityHWithPolice(prisons: 1, more: city =>
        {
            city.Security.Crime = 50;
            city.Security.Inmates.AddRange(Prisoners(19, 6));
        });

        StepWithEnoughUtility(city);

        // Restated by spec 046 (C2): happiness 70, raw 0.5 x 69 + 0.3 x 30 + 1 = 44.5, police 0.8 x (0.5 + 0.5 / 3), target 20.77
        // rounded to 21, crime 50 − 14.5 rounded away from zero = 35 (it was 34).
        // Changed by spec 055: needs H and S: happiness 47.5, raw 0.5 x 69 + 0.3 x 2.5 + 1 = 36.25, target 16.92 rounded to 17,
        // crime 50 − 16.5 rounded away from zero = 33.
        // Changed by spec 061 (B1): 20 children, so 49 unemployed after the arrests: raw 0.5 x 49 + 0.3 x 2.5 + 1 = 26.25, target
        // 12.25 rounded to 12, crime 50 − 19 = 31.
        new Expect("The city of AC-14 with 19 prisoners (6 months left), needs H and S, after the Step (unemployed 49 after the arrest, raw 26.25, jail share 1/3, target 12)")
            .Number("Security.Arrests", city.Security.Arrests, 3)
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 20)
            .Number("Security.LetGo", city.Security.LetGo, 2)
            .Number("Security.Crime", city.Security.Crime, 31)
            .Number("Population.Count", city.Population.Count, 100)
            .Text("months left, in admission order (19 served one month, then the one jailed)", Months(city), "[" + string.Join(", ", Enumerable.Repeat(5, 19).Append(6)) + "]")
            .Check();
    }

    /// <summary>
    /// D3: arrests are at most the low-educated unemployed (today all the unemployed): 4 of 10 people, not 6.
    /// Changed by spec 061 (B1, C1): 2 of the 10 are children, so the unemployed are the 2 other adults: 2 arrests, not 6.
    /// </summary>
    [Fact]
    public void AC16_D3_arrests_are_at_most_the_unemployed()
    {
        var city = SecurityScript.City(people: 10, houses: 2, stations: 1, officers: 6, prisons: 1, more: city => city.Security.Crime = 100);

        StepWithEnoughUtility(city);

        new Expect("10 people, 6 of them officers, 1 station, 1 prison, crime 100, after the Step (patrol could arrest 6)")
            .Number("Security.Arrests", city.Security.Arrests, 2)
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 2)
            .Number("Security.LetGo", city.Security.LetGo, 0)
            .Number("Security.StaffCount (officers are not arrested)", city.Security.StaffCount, 6)
            .Number("Population.Count (prisoners still count)", city.Population.Count, 10)
            .Check();
    }

    // ---- AC-17 and AC-18: sentences end, removed prisons release ----

    [Fact]
    public void AC17_a_sentence_of_2_months_ends_after_the_second_Step()
    {
        var city = SecurityScript.City(people: 10, houses: 2, prisons: 1, more: city => city.Security.Inmates.Add(new Prisoner(2)));

        StepWithEnoughUtility(city);
        new Expect("10 people, 2 houses, 1 prison, 1 prisoner with 2 months left, after one Step")
            .Number("Utilities.Consumption (2 + 8)", city.Utilities.Consumption, 10)
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 1)
            .Text("months left", Months(city), "[1]")
            .Check();

        StepWithEnoughUtility(city);
        new Expect("The same city after a second Step")
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 0)
            .Number("Security.Prisoners", () => city.Security.Prisoners, 0)
            .Check();
    }

    [Fact]
    public void AC18_with_one_prison_25_prisoners_become_20()
    {
        var city = SecurityScript.City(people: 30, houses: 6, prisons: 1, prisoners: 25, monthsLeft: 6);

        StepWithEnoughUtility(city);

        new Expect("30 people, 6 houses, 1 prison, 25 prisoners with 6 months left, after a Step")
            .Number("Utilities.Consumption (6 + 8)", city.Utilities.Consumption, 14)
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 20)
            .Number("Population.Count (the released go home: 25 free places)", city.Population.Count, 30)
            .Check();
    }

    /// <summary>
    /// AC-18 "the 5 most recently admitted are the ones gone": the first 20 admitted have 6 months left and the last 5 have
    /// 3, so after the Step every prisoner left has 5 months (a 2 would be one of the last five).
    /// </summary>
    [Fact]
    public void AC18_the_5_most_recently_admitted_are_the_ones_released()
    {
        var city = SecurityScript.City(people: 30, houses: 6, prisons: 1, more: city =>
        {
            city.Security.Inmates.AddRange(Prisoners(20, 6));
            city.Security.Inmates.AddRange(Prisoners(5, 3));
        });

        StepWithEnoughUtility(city);

        Assert.Equal("[" + string.Join(", ", Enumerable.Repeat(5, 20)) + "]", Months(city));
    }

    [Fact]
    public void AC18_with_no_prison_5_prisoners_are_all_released()
    {
        var city = SecurityScript.City(people: 30, houses: 6, prisons: 0, prisoners: 5, monthsLeft: 6);

        StepWithEnoughUtility(city);

        new Expect("30 people, 6 houses, no prison, 5 prisoners, after a Step")
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 0)
            .Number("Population.Count", city.Population.Count, 30)
            .Check();
    }

    // ---- AC-19: officers leave with their station ----

    [Fact]
    public void AC19_officers_leave_with_their_station()
    {
        var city = CityHWithPolice(more: city => city.Security.BuildingCount = 0);

        StepWithEnoughUtility(city);

        new Expect("The city of AC-11 with Security.BuildingCount 0 set by the host before the Step")
            .Number("Security.StaffCount", city.Security.StaffCount, 0)
            .Number("Security.Arrests", city.Security.Arrests, 0)
            .Number("Population.EmploymentRate (5 health staff of the 80 adults; changed by spec 061, B3: was 5)", city.Population.EmploymentRate, 6.25)
            .Check();
    }

    // ---- C2: the jobs step ----

    /// <summary>
    /// C2 step 2: more workers than count − prisoners: 10 people of whom 4 in prison, 5 health staff and 3 officers: 2 must go,
    /// from health staff first (no shops, no industry), so officers stay.
    /// Changed by spec 061 (B2): 2 of the 10 are children, so 2 prisoners (not 4) leave the same 6 free to work.
    /// </summary>
    [Fact]
    public void AC19_C2_workers_above_the_people_free_to_work_go_health_staff_before_officers()
    {
        var city = SecurityScript.City(people: 10, houses: 2, stations: 1, officers: 3, prisons: 1, prisoners: 2, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
        });

        StepWithEnoughUtility(city);

        new Expect("10 people, 2 children, 2 prisoners, 5 health staff, 3 officers, after a Step")
            .Number("Health.StaffCount", city.Health.StaffCount, 3)
            .Number("Security.StaffCount", city.Security.StaffCount, 3)
            .Number("Population.EmploymentRate (6 of the 8 adults: prisoners lower it, C1; spec 061 B3)", city.Population.EmploymentRate, 75)
            .Check();
    }

    /// <summary>C2 step 2: officers go after health staff: 4 people left for 3 health staff and 6 officers keeps 4 officers.</summary>
    [Fact]
    public void AC19_C2_officers_are_let_go_after_health_staff()
    {
        var city = SecurityScript.City(people: 10, houses: 2, stations: 1, officers: 6, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 3;
            city.Population.Growth = -6;
        });

        StepWithEnoughUtility(city);

        new Expect("10 people, growth −6, 3 health staff, 6 officers, after a Step")
            .Number("Population.Count", city.Population.Count, 4)
            .Number("Health.StaffCount", city.Health.StaffCount, 0)
            .Number("Security.StaffCount", city.Security.StaffCount, 4)
            .Check();
    }

    /// <summary>
    /// C2 step 0: more prisoners than people after M1: the most recently admitted go until they are equal. 10 people, growth
    /// −7, 5 prisoners (the last 2 admitted with 3 months left): 3 people, so the 3 first admitted stay, each now with 5.
    /// </summary>
    [Fact]
    public void AC19_C2_more_prisoners_than_people_the_most_recently_admitted_are_removed()
    {
        var city = SecurityScript.City(people: 10, houses: 2, prisons: 1, more: city =>
        {
            city.Security.Inmates.AddRange(Prisoners(3, 6));
            city.Security.Inmates.AddRange(Prisoners(2, 3));
            city.Population.Growth = -7;
        });

        StepWithEnoughUtility(city);

        new Expect("10 people, growth −7, 5 prisoners, after a Step")
            .Number("Population.Count", city.Population.Count, 3)
            .Text("months left of the prisoners kept", Months(city), "[5, 5, 5]")
            .Check();
    }

    // ---- AC-21 and AC-22: costs and salaries ----

    [Fact]
    public void AC21_stations_and_prisons_use_utility_and_cost_upkeep()
    {
        var city = SecurityScript.City(houses: 20, stations: 1, prisons: 1, budget: 10000);

        Step(city);

        // Restated by spec 051 (AC-18, D-178): W1 sets the import price to 15 before E, so the 33 units bought by themselves
        // cost 495 on top of the upkeep.
        new Expect("Budget 10000, 20 houses, nobody living there, 1 station, 1 prison, nothing ordered, not self-supplied")
            .Number("Utilities.Consumption (20 + 5 + 8)", city.Utilities.Consumption, 33)
            .Number("Economy.MaintenanceCost (20 x 5 + 60 + 120)", city.Economy.MaintenanceCost, 280)
            .Number("Economy.Expenses (280 + 33 x 15)", city.Economy.Expenses, 775)
            .Number("Economy.Budget", city.Economy.Budget, 9225)
            .Check();
    }

    [Fact]
    public void AC22_officers_salaries_are_in_expenses()
    {
        var city = SecurityScript.City(people: 10, houses: 2, stations: 1, officers: 3);

        StepWithEnoughUtility(city);

        new Expect("10 people, 2 houses, 1 station and 3 officers, after a Step")
            .Number("Utilities.Consumption (2 + 5)", city.Utilities.Consumption, 7)
            .Number("Security.OperationalCost", () => city.Security.OperationalCost, 300)
            .Number("Economy.Expenses (2 x 5 + 60 + 300)", city.Economy.Expenses, 370)
            .Reads(city, "Security", "operational_cost", "300")
            .Check();
    }

    /// <summary>F1: officers count as employed, so their pay is in the housing tax base (employed x Salary).</summary>
    [Fact]
    public void AC22_F1_officers_pay_is_in_the_housing_tax_base()
    {
        var city = SecurityScript.City(people: 10, houses: 2, stations: 1, officers: 6, more: city => city.Economy.HousingTaxRate = 10);

        StepWithEnoughUtility(city);

        new Expect("10 people, 6 officers, housing tax 10 %, after a Step")
            .Number("Economy.TaxRevenue (10 % of 6 x 100)", city.Economy.TaxRevenue, 60)
            .Number("Population.EmploymentRate (6 of the 8 adults; changed by spec 061, B3: was 60)", city.Population.EmploymentRate, 75)
            .Check();
    }

    /// <summary>F3: prisons are unaffected by any shortage: places and prisoners stay with no utility at all.</summary>
    [Fact]
    public void AC22_F3_prisons_keep_their_places_and_prisoners_in_a_shortage()
    {
        var city = SecurityScript.City(people: 10, houses: 2, prisons: 1, prisoners: 3, monthsLeft: 6, more: city => city.Utilities.SelfSupplied = true);

        Step(city);

        new Expect("Self-supplied, nothing ordered, 1 prison with 3 prisoners, after a Step")
            .Number("Utilities.Supply", city.Utilities.Supply, 0)
            .Number("Security.PrisonPlaces", () => city.Security.PrisonPlaces, 20)
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 3)
            .Text("months left", Months(city), "[5, 5, 5]")
            .Check();
    }

    // ---- AC-23 ----

    /// <summary>
    /// "With no station, no prison and no people": nothing of Security moves, and happiness stays as before (95). Restated by
    /// spec 045 (C2): no transport line either, so happiness is 90. Restated by spec 046 (C2): no leisure place either, 80.
    /// </summary>
    [Fact]
    public void AC23_with_no_station_no_prison_and_no_people_nothing_of_Security_moves()
    {
        // Changed by spec 055 (B1): happiness set to 50 by the host; with no need it rests there.
        var city = SecurityScript.City(houses: 4, more: city => city.Population.Happiness = 50);

        for (var month = 0; month < 3; month++)
        {
            // Growth is reset so the city stays without people.
            city.Population.Growth = 0;
            StepWithEnoughUtility(city);
        }

        new Expect("No people, no station, no prison, after 3 Steps")
            .Number("Security.Crime", city.Security.Crime, 0)
            .Number("Security.Arrests", city.Security.Arrests, 0)
            .Number("Security.LetGo", city.Security.LetGo, 0)
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 0)
            .Number("Security.StaffCount", city.Security.StaffCount, 0)
            .Number("Population.Happiness", city.Population.Happiness, 50)
            .Number("Economy.Expenses (4 houses x 5)", city.Economy.Expenses, 20)
            .Check();
    }

    // ---- AC-34 to AC-36: prisoners and houses ----

    [Fact]
    public void AC34_a_prisoner_frees_a_house_place()
    {
        var city = SecurityScript.City(people: 20, houses: 4, prisons: 1, prisoners: 5, monthsLeft: 6, more: city => city.Population.Growth = 3);

        StepWithEnoughUtility(city);

        new Expect("20 people, 4 houses, 1 prison, 5 prisoners, growth 3, after a Step")
            .Number("Population.Count", city.Population.Count, 23)
            .Number("Housing.Capacity (18 residents in 20 places)", city.Housing.Capacity, 90)
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 5)
            .Check();
    }

    /// <summary>C3: the housing demand target counts residents: the 3 newcomers find room (15 residents in 20 places), so 0.</summary>
    [Fact]
    public void AC34_C3_the_housing_demand_target_counts_residents()
    {
        var city = SecurityScript.City(people: 20, houses: 4, prisons: 1, prisoners: 5, monthsLeft: 6, more: city =>
        {
            city.Population.Growth = 3;
            city.Housing.Demand = 0;
        });

        StepWithEnoughUtility(city);

        Assert.Equal(0, city.Housing.Demand);
    }

    /// <summary>C3 / M1: the count is clamped to places + prisoners: 4 houses (20 places) and 5 prisoners hold 25 at most.</summary>
    [Fact]
    public void AC34_C3_the_count_is_clamped_to_places_plus_prisoners()
    {
        var city = SecurityScript.City(people: 20, houses: 4, prisons: 1, prisoners: 5, monthsLeft: 6, more: city => city.Population.Growth = 9);

        StepWithEnoughUtility(city);

        new Expect("20 people, 4 houses, 5 prisoners, growth 9, after a Step")
            .Number("Population.Count", city.Population.Count, 25)
            .Number("Housing.Capacity (20 residents in 20 places)", city.Housing.Capacity, 100)
            .Check();
    }

    [Fact]
    public void AC35_a_released_prisoner_with_a_free_place_goes_home()
    {
        var city = SecurityScript.City(people: 10, houses: 2, prisons: 1, more: city => city.Security.Inmates.Add(new Prisoner(1)));

        StepWithEnoughUtility(city);

        new Expect("10 people, 2 houses, 1 prison, 1 prisoner with 1 month left, growth 0, after the Step")
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 0)
            .Number("Population.Count", city.Population.Count, 10)
            .Check();
    }

    [Fact]
    public void AC36_a_released_prisoner_with_no_free_place_leaves_the_city()
    {
        var city = SecurityScript.City(people: 11, houses: 2, prisons: 1, more: city => city.Security.Inmates.Add(new Prisoner(1)));

        StepWithEnoughUtility(city);

        new Expect("11 people, 2 houses (10 places), 1 prison, 1 prisoner with 1 month left, growth 0, after the Step")
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 0)
            .Number("Population.Count (the released prisoner left)", city.Population.Count, 10)
            .Number("Housing.Capacity (D step 1: later items read the lowered count, 10 in 10 places)", city.Housing.Capacity, 100)
            .Check();
    }

    // ---- Added at VERIFY ----

    /// <summary>
    /// C1 and C2 steps 3 to 5: the jobs step hires only from the unemployed, and prisoners are not unemployed. 10 people,
    /// 2 houses, 1 shop (10 jobs, 4 hires a month), 1 prison holding 8: only 2 people are free to work, so the shop hires 2.
    /// Changed by spec 061 (B1): 2 of the 10 are children, so the prison holds 6 (not 8) and the same 2 are free to work.
    /// </summary>
    [Fact]
    public void AC6_C2_the_jobs_step_does_not_hire_prisoners()
    {
        var city = SecurityScript.City(people: 10, houses: 2, prisons: 1, prisoners: 6, monthsLeft: 6, more: city => city.Commercial.BuildingCount = 1);

        StepWithEnoughUtility(city);

        new Expect("10 people, 2 children, 6 prisoners, 1 shop, after a Step")
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 6)
            .Number("Commercial.Jobs", city.Commercial.Jobs, 2)
            .Check();
    }

    /// <summary>
    /// D step 2 (D-130): prisoners released for want of room go home while free places last; the others leave. 12 people,
    /// 2 houses (10 places), no prison, 3 prisoners with 6 months left: free = 10 − (12 − 3) = 1, so 1 goes home and 2 leave.
    /// </summary>
    [Fact]
    public void AC18_D2_prisoners_released_for_want_of_room_leave_when_no_place_is_free()
    {
        var city = SecurityScript.City(people: 12, houses: 2, prisoners: 3, monthsLeft: 6);

        StepWithEnoughUtility(city);

        new Expect("12 people, 2 houses, no prison, 3 prisoners, after a Step")
            .Number("Security.Inmates.Count", city.Security.Inmates.Count, 0)
            .Number("Population.Count (1 went home, 2 left)", city.Population.Count, 10)
            .Check();
    }
}
