using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 018 (health queue and happiness), the month step's M2 and M3: AC-1 to AC-10 and AC-14, on the public contract
/// <see cref="CitySimulation"/>, <see cref="HealthState"/> and <see cref="Patient"/>. AC-13 (Tuning) is
/// <see cref="HealthTuningTests"/> below; AC-11 and AC-12 (the script side) are in CityModules/HealthModuleTests.cs; the
/// Godot side (AC-15) and the file guards of AC-18 are in Game/HealthQueueGameTests.cs.
///
/// As the spec says: every criterion calls <c>new CitySimulation(random).Step(city)</c> with a scripted random source that
/// returns the listed numbers in order, records every call's limits, and fails the test if asked for more numbers than
/// listed. Patients are written care/waited; queues are listed front first. Percentages within 0.001.
/// Every city has enough houses, Population.Growth 0, and Commercial and Industry have no buildings; when a criterion
/// steps twice, Population.Count and Growth are set back before the second step. Each test checks only the values its
/// criterion names (rooms are compared by care only where the criterion lists only the care).
/// Restated by spec 037 (C2, D-088): happiness is now clamp(100 − TelecomMaxBonus + Telecom.happiness_bonus − …), and
/// these cities have no telecom tower (bonus 0), so every happiness expected here is 5 lower (TelecomMaxBonus 5) unless
/// it is clamped at 0.
/// Restated by spec 045 (C2, D-096): happiness also subtracts TransportMaxBonus (5) and adds Transport.happiness_bonus, and
/// these cities have no transport line (bonus 0), so every happiness expected here is 5 lower again (90 where it was 95)
/// unless it is clamped at 0, with the crime that follows from it (spec 040).
/// Restated by spec 046 (C2, D-097, its note for the qa-agent): happiness also subtracts LeisureMaxBonus (10) and adds
/// Leisure.happiness_bonus, and these cities have no leisure place (bonus 0), so every happiness expected here is 10 lower
/// again (80 where it was 90) unless it is clamped at 0, with the crime that follows from it.
/// Changed by spec 055 (C1, C3, B1 to B5, its note for the qa-agent): nobody falls ill before the health need appears, so every
/// city here has the health need set by the host with its month count at 6, and Population.Happiness 50, before the Step
/// (<see cref="CityOf"/>); M2 then works exactly as before. Happiness eases half the way from its value before the Step toward
/// a target resting at 50, +5 when nobody waits in the queue (B5), less the wait and queue penalties; crime stays 0 without
/// the security need (D1). Every happiness expected here is worked out again.
/// </summary>
public class HealthQueueTests
{
    private const double Tolerance = 0.001;

    /// <summary>
    /// "A scripted random source: it returns the listed numbers in order, records every call's limits, and fails the test
    /// if asked for more numbers than listed." It also fails when the number it would give is outside the limits asked,
    /// since an <see cref="IRandomSource"/> never gives such a number.
    /// </summary>
    private sealed class ScriptedRandom(params int[] numbers) : IRandomSource
    {
        private int _next;

        public List<(int Min, int Max)> Calls { get; } = [];

        /// <summary>Spec 057: the chance fire draws asked (1 to FireDrawMax, 1,000,000), counted apart from <see cref="Calls"/>.</summary>
        public int ChanceFireDraws { get; private set; }

        public int Next(int minInclusive, int maxInclusive)
        {
            // Changed by spec 057 (its note for the qa-agent): once item T has placed the houses on the grid, every emergency
            // tick asks one chance fire draw. These criteria are about the health draws, so the fire draws are answered with
            // their upper limit (no fire starts), take no listed number and are counted apart, not in Calls.
            if ((minInclusive, maxInclusive) == (1, 1_000_000))
            {
                ChanceFireDraws++;
                return maxInclusive;
            }

            Calls.Add((minInclusive, maxInclusive));
            if (_next >= numbers.Length)
            {
                Assert.Fail($"The random source was asked for number {_next + 1} (limits {minInclusive} to {maxInclusive}), but the criterion lists only {numbers.Length}: {string.Join(", ", numbers)}.");
            }

            var number = numbers[_next++];
            if (number < minInclusive || number > maxInclusive)
            {
                Assert.Fail($"The random source was asked for number {_next} with limits {minInclusive} to {maxInclusive}, but the criterion lists {number} there: the step asked for the wrong limits or at the wrong moment.");
            }

            return number;
        }
    }

    /// <summary>
    /// A city with enough houses, Growth 0, no Commercial or Industry buildings (the spec's standing conditions). Changed by
    /// spec 055: the health need set by the host with its month count at 6, and Population.Happiness 50.
    /// </summary>
    private static CityState CityOf(int population, int houses, int hospitals = 0, int staff = 0)
        => City.Make(city =>
        {
            city.Population.Count = population;
            city.Population.Growth = 0;
            city.Housing.BuildingCount = houses;
            city.Health.BuildingCount = hospitals;
            city.Health.StaffCount = staff;
            NeedHealth(city);
        });

    /// <summary>Spec 055: the health need with its month count at 6, and Population.Happiness 50.</summary>
    private static CityState NeedHealth(CityState city)
    {
        city.Needs.Health = true;
        city.Needs.HealthMonths = 6;
        city.Population.Happiness = 50;
        return city;
    }

    private static ScriptedRandom Step(CityState city, params int[] numbers)
    {
        // Restated by spec 049 (its note for the qa-agent): one more draw per Step, Q3's earthquake chance (1 to 100) after the
        // health draws, answered with its upper limit, 100: no earthquake, and every expected value holds. Restated by spec 052
        // (its note for the qa-agent): three more, I2's crisis, outbreak and festival draws (1 to 100), each answered 100: no
        // internal event. Changed by spec 058 (its note for the qa-agent): one more, W3's energy crisis draw (1 to 100), the
        // Step's last, answered 100: no energy crisis.
        var random = new ScriptedRandom([.. numbers, 100, 100, 100, 100, 100]);
        Utility.OrderConsumption(city); // Spec 035 AC-18: the city has the utility it needs.
        new CitySimulation(random).Step(city);
        return random;
    }

    private static Patient P(int care, int waited) => new(care, waited);

    private static Patient[] Many(int count, int care, int waited) => Enumerable.Repeat(P(care, waited), count).ToArray();

    private static string Show(IEnumerable<Patient> patients) => "[" + string.Join(", ", patients.Select(p => $"{p.CareNeeded}/{p.MonthsWaited}")) + "]";

    private static string ShowCare(IEnumerable<Patient> patients) => "[" + string.Join(", ", patients.Select(p => p.CareNeeded)) + "]";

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
                _problems.Add($"{what}: expected {expected} (within {Tolerance}), got {actual}.");
            }

            return this;
        }

        public Expectations Patients(string what, IEnumerable<Patient> actual, params Patient[] expected)
        {
            var list = actual.ToArray();
            if (!list.SequenceEqual(expected))
            {
                _problems.Add($"{what} (care/waited, front first): expected {Show(expected)}, got {Show(list)}.");
            }

            return this;
        }

        public Expectations Care(string what, IEnumerable<Patient> actual, params int[] expected)
        {
            var list = actual.ToArray();
            if (!list.Select(p => p.CareNeeded).SequenceEqual(expected))
            {
                _problems.Add($"{what} (care still needed, in admission order): expected [{string.Join(", ", expected)}], got {ShowCare(list)}.");
            }

            return this;
        }

        public Expectations Calls(ScriptedRandom random, params (int Min, int Max)[] expected)
        {
            if (!random.Calls.SequenceEqual(expected))
            {
                _problems.Add($"Random calls (limits): expected [{string.Join(", ", expected)}], got [{string.Join(", ", random.Calls)}].");
            }

            return this;
        }

        public Expectations CallCount(ScriptedRandom random, int expected)
        {
            if (random.Calls.Count != expected)
            {
                _problems.Add($"The random source was asked {random.Calls.Count} times, expected exactly {expected}.");
            }

            return this;
        }

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }

    // ---- AC-1 ----

    [Fact]
    public void AC1_enough_care_for_everyone()
    {
        var city = CityOf(100, 20, hospitals: 1, staff: 5);
        var random = Step(city, 3, 2, 4, 1);

        new Expectations("Population 100, 1 hospital, 5 staff, random 3, 2, 4, 1; after one step")
            .Number("Health.Demand", city.Health.Demand, 3)
            .Whole("Health.Rooms", city.Health.Rooms, 5)
            .Number("Health.TreatmentRate", city.Health.TreatmentRate, 10)
            .Patients("Health.Queue", city.Health.Queue)
            .Patients("Health.InRooms", city.Health.InRooms)
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 0)
            .Number("Health.WaitingTime", city.Health.WaitingTime, 0)
            .Number("Population.Happiness (changed by spec 055: target 50 + 5, nobody waits)", city.Population.Happiness, 52.5)
            .Calls(random, (1, 5), (1, 4), (1, 4), (1, 4), (1, 100), (1, 100), (1, 100), (1, 100), (1, 100)) // restated by spec 049: then Q3's chance; restated by spec 052: then I2's three draws; changed by spec 058: then W3's
            .Check();
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_no_hospital_the_queue_grows_first_month()
    {
        var city = CityOf(100, 20);
        Step(city, 4, 1, 2, 3, 4);

        new Expectations("Population 100, no hospital, random 4, 1, 2, 3, 4; after one step")
            .Patients("Health.Queue", city.Health.Queue, P(1, 1), P(2, 1), P(3, 1), P(4, 1))
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 4)
            .Number("Health.WaitingTime", city.Health.WaitingTime, 1)
            .Whole("Health.Rooms", city.Health.Rooms, 0)
            .Number("Health.TreatmentRate", city.Health.TreatmentRate, 0)
            .Number("Population.Happiness (changed by spec 055: target 50 - 10 x 1 - 2 x 4 = 32)", city.Population.Happiness, 41)
            .Check();
    }

    /// <summary>
    /// Restated by spec 040 (E1, its note for the qa-agent): happiness now loses CrimePenalty (0.2) x the crime of the step
    /// before. After the first step (happiness 77, nobody employed, 100 people) crime is 29: raw = 0.5 x 100 + 0.3 x 23 +
    /// min(20, 100 / 100) = 57.9, target 58, half the gap from 0 is 29. So the second month's happiness is 5.8 lower.
    /// Restated by spec 045 (C2): the first step's happiness is 72, so raw = 50 + 0.3 x 28 + 1 = 59.4, target 59, half the
    /// gap from 0 is 29.5, rounded to 30; the second month's happiness is 90 - 100 / 6 - 12 - 0.2 x 30.
    /// Restated by spec 046 (C2): no leisure place either, so the first step's happiness is 62: raw = 50 + 0.3 x 38 + 1 = 62.4,
    /// target 62, half the gap from 0 is 31; the second month's happiness is 80 - 100 / 6 - 12 - 0.2 x 31.
    /// Changed by spec 055: no security need, so crime stays 0 (D1); the first step's happiness is 41, and the second
    /// month's target is 50 - 100 / 6 - 12, happiness 41 + (that - 41) x 0.5.
    /// </summary>
    [Fact]
    public void AC2_no_hospital_the_queue_grows_second_month()
    {
        var city = CityOf(100, 20);
        Step(city, 4, 1, 2, 3, 4);

        // "When a criterion steps twice, the test sets Population.Count and Growth back before the second step." A new
        // simulation for the second month: the queue lives in HealthState (AC-18), not in the simulation.
        city.Population.Count = 100;
        city.Population.Growth = 0;
        Step(city, 2, 1, 1);

        new Expectations("No hospital, second step with random 2, 1, 1")
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 6)
            .Number("Health.WaitingTime", city.Health.WaitingTime, 10.0 / 6)
            .Number("Population.Happiness", city.Population.Happiness, 41 + (50 - 100.0 / 6 - 12 - 41) * 0.5)
            .Number("Security.Crime (no security need)", city.Security.Crime, 0)
            .Check();
    }

    // ---- AC-3 ----

    [Fact]
    public void AC3_rooms_limit_treatment_first_come_first_served()
    {
        var city = CityOf(100, 20, hospitals: 1, staff: 1);
        city.Health.Queue.AddRange(Many(7, 3, 0));
        Step(city, 1, 1);

        new Expectations("1 hospital, 1 staff, queue of seven 3/0, random 1, 1; after one step")
            .Care("Health.InRooms", city.Health.InRooms, 1, 3, 3, 3, 3)
            .Patients("Health.Queue", city.Health.Queue, P(3, 1), P(3, 1), P(1, 1))
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 3)
            .Number("Health.WaitingTime", city.Health.WaitingTime, 1)
            .Number("Health.TreatmentRate", city.Health.TreatmentRate, 2)
            .Number("Population.Happiness (changed by spec 055: target 50 - 10 x 1 - 2 x 3 = 34)", city.Population.Happiness, 42)
            .Check();
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_care_goes_in_admission_order_and_leftovers_are_lost()
    {
        var city = CityOf(100, 20, hospitals: 1, staff: 2);
        city.Health.InRooms.AddRange([P(3, 0), P(3, 0)]);
        Step(city, 1, 2);

        new Expectations("1 hospital, 2 staff, rooms 3/0, 3/0, random 1, 2; after one step")
            .Care("Health.InRooms", city.Health.InRooms, 2, 2)
            .Patients("Health.Queue", city.Health.Queue)
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 0)
            .Check();
    }

    // ---- AC-5 ----

    [Theory]
    [InlineData(1, 8, 5)]
    [InlineData(0, 2, 0)]
    public void AC5_staff_above_the_hospitals_jobs_leave(int hospitals, int staff, int expected)
    {
        var city = CityOf(100, 20, hospitals, staff);
        Step(city, 1, 1);

        new Expectations($"{hospitals} hospital(s), {staff} staff, random 1, 1; after one step")
            .Whole("Health.StaffCount", city.Health.StaffCount, expected)
            .Check();
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_hospitals_removed_patients_go_back_to_the_queue()
    {
        var city = CityOf(100, 20);
        city.Health.InRooms.AddRange([P(2, 0), P(4, 0), P(1, 0)]);
        city.Health.Queue.Add(P(3, 2));
        Step(city, 1, 1);

        new Expectations("No hospital, rooms 2/0, 4/0, 1/0, queue 3/2, random 1, 1; after one step")
            .Patients("Health.InRooms", city.Health.InRooms)
            .Patients("Health.Queue", city.Health.Queue, P(2, 1), P(4, 1), P(1, 1), P(3, 3), P(1, 1))
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 5)
            .Number("Health.WaitingTime", city.Health.WaitingTime, 1.4)
            .Check();
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_never_more_patients_than_people()
    {
        var city = CityOf(3, 1, hospitals: 1, staff: 0);
        city.Health.InRooms.AddRange([P(5, 0), P(5, 0)]);
        city.Health.Queue.AddRange([P(5, 0), P(5, 0)]);
        var random = Step(city, 5);

        new Expectations("Population 3, 1 hospital, rooms 5/0, 5/0, queue 5/0, 5/0, random 5; after one step")
            .Care("Health.InRooms", city.Health.InRooms, 5, 5, 5)
            .Patients("Health.Queue", city.Health.Queue)
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 0)
            .Number("Population.Happiness (changed by spec 055: target 55, nobody waits)", city.Population.Happiness, 52.5)
            .CallCount(random, 6) // restated by spec 049: and Q3's chance; restated by spec 052: and I2's three draws; changed by spec 058: and W3's
            .Check();
    }

    // ---- AC-8 ----

    [Fact]
    public void AC8_everyone_is_already_ill()
    {
        var city = CityOf(10, 2);
        city.Health.Queue.AddRange(Many(10, 1, 0));
        var random = Step(city, 5);

        new Expectations("Population 10, no hospital, queue of ten 1/0, random 5; after one step")
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 10)
            .Number("Health.WaitingTime", city.Health.WaitingTime, 1)
            .Number("Population.Happiness (changed by spec 055: the target is clamped at 0, half the way from 50)", city.Population.Happiness, 25)
            .CallCount(random, 6) // restated by spec 049: and Q3's chance; restated by spec 052: and I2's three draws; changed by spec 058: and W3's
            .Check();
    }

    // ---- AC-9 ----

    [Fact]
    public void AC9_no_people()
    {
        // Changed by spec 055: the health need and happiness 50 set by the host, so the demand reads the draw (C1, C3).
        var city = NeedHealth(new CityState());
        var random = Step(city, 3);

        new Expectations("new CityState() with the health need, random 3; after one step")
            .Number("Health.Demand", city.Health.Demand, 3)
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 0)
            .Number("Health.WaitingTime", city.Health.WaitingTime, 0)
            .Number("Population.Happiness (target 55, nobody waits)", city.Population.Happiness, 52.5)
            .CallCount(random, 6) // restated by spec 049: and Q3's chance; restated by spec 052: and I2's three draws; changed by spec 058: and W3's
            .Check();
    }

    // ---- AC-10 ----

    [Fact]
    public void AC10_half_a_patient_rounds_up_to_one()
    {
        var city = CityOf(50, 10);
        var random = Step(city, 1, 2);

        new Expectations("Population 50, no hospital, random 1, 2 (round(0.5) = 1); after one step")
            .Patients("Health.Queue", city.Health.Queue, P(2, 1))
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 1)
            .CallCount(random, 7) // restated by spec 049: and Q3's chance; restated by spec 052: and I2's three draws; changed by spec 058: and W3's
            .Check();
    }

    [Fact]
    public void AC10_less_than_half_a_patient_is_none()
    {
        var city = CityOf(49, 10);
        var random = Step(city, 1);

        new Expectations("Population 49, no hospital, random 1 (round(0.49) = 0); after one step")
            .Patients("Health.Queue", city.Health.Queue)
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 0)
            .CallCount(random, 6) // restated by spec 049: and Q3's chance; restated by spec 052: and I2's three draws; changed by spec 058: and W3's
            .Check();
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_a_new_city_has_no_patients()
    {
        var health = new CityState().Health;

        Assert.NotNull(health.Queue);
        Assert.NotNull(health.InRooms);
        Assert.Empty(health.Queue);
        Assert.Empty(health.InRooms);
    }

    [Fact]
    public void AC14_two_cities_do_not_share_their_patients()
    {
        var first = new CityState();
        var second = new CityState();
        first.Health.Queue.Add(P(1, 0));
        first.Health.InRooms.Add(P(1, 0));

        Assert.Empty(second.Health.Queue);
        Assert.Empty(second.Health.InRooms);
    }

    // ---- Rules of the spec that no AC example reaches ----

    /// <summary>
    /// Rule 2: "Patients above the population are removed: back of the queue first, then the last admitted." AC-7 only
    /// removes from the queue; here the queue is empty, so the last admitted leave the rooms.
    /// </summary>
    [Fact]
    public void Rule2_with_the_queue_empty_the_last_admitted_are_removed()
    {
        var city = CityOf(2, 1, hospitals: 1, staff: 0);
        city.Health.InRooms.AddRange([P(4, 1), P(3, 2), P(2, 0)]);
        var random = Step(city, 1);

        new Expectations("Population 2, 1 hospital, no staff, rooms 4/1, 3/2, 2/0, random 1; after one step")
            .Patients("Health.InRooms", city.Health.InRooms, P(4, 1), P(3, 2))
            .Patients("Health.Queue", city.Health.Queue)
            .CallCount(random, 6) // restated by spec 049: and Q3's chance; restated by spec 052: and I2's three draws; changed by spec 058: and W3's
            .Check();
    }

    /// <summary>
    /// Rule 2, added in VERIFY: when the extra patients are more than the queue holds, the whole queue goes first and the
    /// rest come from the last admitted.
    /// </summary>
    [Fact]
    public void Rule2_the_queue_empties_first_then_the_last_admitted_leave()
    {
        var city = CityOf(2, 1, hospitals: 1, staff: 0);
        city.Health.InRooms.AddRange([P(4, 1), P(3, 2), P(2, 0)]);
        city.Health.Queue.Add(P(1, 5));
        var random = Step(city, 1);

        new Expectations("Population 2, 1 hospital, no staff, rooms 4/1, 3/2, 2/0, queue 1/5, random 1; after one step")
            .Patients("Health.InRooms", city.Health.InRooms, P(4, 1), P(3, 2))
            .Patients("Health.Queue", city.Health.Queue)
            .CallCount(random, 6) // restated by spec 049: and Q3's chance; restated by spec 052: and I2's three draws; changed by spec 058: and W3's
            .Check();
    }

    /// <summary>
    /// Rule 3: "Patients in rooms above the rooms go back to the front of the queue in their order, keeping their
    /// remaining care and months waited." AC-6 removes every room; here one hospital keeps 5 rooms and 2 patients go back.
    /// </summary>
    [Fact]
    public void Rule3_only_the_patients_above_the_rooms_go_back_to_the_front_of_the_queue_in_their_order()
    {
        var city = CityOf(100, 20, hospitals: 1, staff: 0);
        city.Health.InRooms.AddRange([P(1, 0), P(1, 0), P(1, 0), P(1, 0), P(1, 0), P(4, 2), P(3, 1)]);
        city.Health.Queue.Add(P(2, 5));
        Step(city, 1, 1);

        new Expectations("1 hospital, no staff, seven in rooms (the last two 4/2, 3/1), queue 2/5, random 1, 1; after one step")
            .Patients("Health.InRooms", city.Health.InRooms, Many(5, 1, 0))
            .Patients("Health.Queue", city.Health.Queue, P(4, 3), P(3, 2), P(2, 6), P(1, 1))
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 4)
            .Number("Health.WaitingTime", city.Health.WaitingTime, 3)
            .Check();
    }

    /// <summary>
    /// "Changes to earlier specs": "Health.unattended_patients set in the inspector no longer means anything to the
    /// simulation: the step overwrites it from the queue." Rule 8 does the same for waiting_time.
    /// Changed by spec 055 (B3): happiness is no longer overwritten but eases from the value set (12) toward its target (55,
    /// nobody waits): 33.5.
    /// </summary>
    [Fact]
    public void Rule8_unattended_patients_and_waiting_time_set_by_hand_are_overwritten_from_the_queue()
    {
        var city = CityOf(100, 20, hospitals: 1, staff: 5);
        city.Health.UnattendedPatients = 7;
        city.Health.WaitingTime = 3.5;
        city.Health.Rooms = 40;
        city.Health.TreatmentRate = 99;
        city.Population.Happiness = 12;
        Step(city, 1, 1);

        new Expectations("1 hospital, 5 staff, UnattendedPatients 7 and WaitingTime 3.5 set by hand, random 1, 1; after one step")
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 0)
            .Number("Health.WaitingTime", city.Health.WaitingTime, 0)
            .Whole("Health.Rooms", city.Health.Rooms, 5)
            .Number("Health.TreatmentRate", city.Health.TreatmentRate, 10)
            .Number("Population.Happiness", city.Population.Happiness, 12 + (55 - 12) * 0.5)
            .Check();
    }

    /// <summary>
    /// Rule 4: the new patients are "at most the population minus the patients already there", and no care is drawn for
    /// those who cannot join. Population 60, 58 already ill, demand 5: round(3) = 3 would fall ill, but only 2 can.
    /// </summary>
    [Fact]
    public void Rule4_new_patients_are_limited_to_the_people_not_yet_ill_and_only_those_draw_care()
    {
        var city = CityOf(60, 12);
        city.Health.Queue.AddRange(Many(58, 1, 0));
        var random = Step(city, 5, 4, 3);

        new Expectations("Population 60, no hospital, 58 already in the queue, random 5, 4, 3 (3 would fall ill, 2 can)")
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 60)
            .Patients("Health.Queue (last two)", city.Health.Queue.Skip(58), P(4, 1), P(3, 1))
            .Calls(random, (1, 5), (1, 4), (1, 4), (1, 100), (1, 100), (1, 100), (1, 100), (1, 100)) // restated by spec 049: then Q3's chance; restated by spec 052: then I2's three draws; changed by spec 058: then W3's
            .Check();
    }

    /// <summary>Rule 9 with a waiting time that is not a whole number and a queue share that is not the queue length.</summary>
    [Fact]
    public void Rule9_happiness_from_waiting_time_and_queue_share()
    {
        var city = CityOf(200, 40);
        city.Health.Queue.AddRange(Many(4, 2, 2));
        Step(city, 1, 1, 1);

        // Queue: four 2/3, then two new 1/1: waiting (12 + 2) / 6, queue share 100 x 6 / 200 = 3.
        new Expectations("Population 200, no hospital, queue of four 2/2, random 1, 1, 1; after one step")
            .Whole("Health.UnattendedPatients", city.Health.UnattendedPatients, 6)
            .Number("Health.WaitingTime", city.Health.WaitingTime, 14.0 / 6)
            .Number("Population.Happiness (changed by spec 055: half the way from 50)", city.Population.Happiness, 50 + (50 - 10 * 14.0 / 6 - 2 * 3 - 50) * 0.5)
            .Check();
    }
}

/// <summary>
/// Spec 018 AC-13: the health constants of docs/modules.md section 8 exist on <see cref="Tuning"/>, as public const fields
/// of the Contract's types with the table's values. Read by name, so the test compiles before the constants exist.
/// </summary>
public class HealthTuningTests
{
    public static TheoryData<string, double, Type> Spec018Constants() => new()
    {
        { "StaffPerHospital", 5, typeof(int) },
        { "RoomsPerHospital", 5, typeof(int) },
        { "CarePerStaff", 2, typeof(double) },
        { "CareNeededMin", 1, typeof(int) },
        { "CareNeededMax", 4, typeof(int) },
        { "HealthDemandMin", 1, typeof(int) },
        { "HealthDemandMax", 5, typeof(int) },
        { "WaitPenalty", 10, typeof(double) },
        { "QueuePenalty", 2, typeof(double) },
    };

    [Theory]
    [MemberData(nameof(Spec018Constants))]
    public void AC13_Tuning_has_the_health_constant_with_the_value_of_section_8(string name, double value, Type type)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 018 Contract, docs/modules.md section 8: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        Assert.True(field.FieldType == type, $"Tuning.{name} is a {field.FieldType.Name}; the Contract declares it {type.Name}.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; docs/modules.md section 8 gives {value}.");
    }
}
