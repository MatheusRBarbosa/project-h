using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Game;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Emergency;

// Spec 057 - House fires by chance: every house has a small monthly chance of catching fire, so fire crews have regular work.
// Every criterion (AC-1 to AC-15) is here, with the edges of sections A and B the spec states. The flame marker on a chance
// fire in the running game is checked by a person at verify (no Godot check can: every check runs with chance events off).
//
// As the spec says: "City F" is spec 041's: 100 people, 20 houses placed on the grid, a scripted random source answering
// every draw with its upper limit unless said otherwise. "A tick" is CitySimulation.Advance(city, 0.5). Every criterion sets
// CityState.ChanceEventsOn true unless said otherwise (the shared builder EmergencyScript.CityF turns it off for the older
// specs' tests), and City F keeps Utilities.Supply 0 and SelfSupplied false, so each eligible house adds 250 to the
// threshold. The houses of City F in CityGrid.Buildings order: (0, 0), (0, -1), (-1, 0), (1, 0), (0, 1), ..., the twentieth
// on (-1, 2).
//
// The draw (A3): k from 1 to FireDrawMax (1,000,000); a fire starts when k <= round(eligible x chance x FireDrawMax / 100 /
// 20), that is eligible x 250, or eligible x 500 in a utility shortage of a city that has had a plant. The values of table C
// are written here from the spec so the tests do not read the values under test.
//
// Earlier tests restated by this spec (its "Note for the qa-agent"), each marked "Changed by spec 057":
// - EmergencyScript.CityF (spec 041, also City T of spec 042) turns chance events off;
// - spec 042: EmergencyClockTimeTests.Busy (AC-5's city) and AC7_C1_a_cell_outside_the_grid_draws_nothing turn chance
//   events off; A4_the_Steps_ticks_draw_before_the_health_draws now expects no Q3 or I2 draw after the health draws;
// - spec 049: NaturalEvents' Draws records the chance fire draws apart (ChanceFireDraws) and leaves them out of Asked; AC-4
//   and AC-27 count them;
// - the scripted sources that answer the other draws with their lower limit answer the chance fire draw with its upper limit
//   (CitySimulationTests, DemandEasesTests,
//   HealthQueueTests (counted apart, not in Calls), TelecomMonthStepTests, TransportMonthStepTests, LeisureMonthStepTests,
//   SecurityMonthStepTests, EmergencyMonthStepTests, EducationMonthStepTests, EducationFeedsOfficesAndSecurityTests,
//   EnvironmentMonthStepTests (without taking a listed number), TourismMonthStepTests).

/// <summary>Helpers shared by the spec 057 tests.</summary>
internal static class ChanceFire
{
    /// <summary>Table C, written here from the spec.</summary>
    public const double FireChancePerHouse = 0.5;
    public const double FireChancePerHouseShortage = 1;
    public const double FireShortageSupplyBelow = 50;
    public const int FireDrawMax = 1_000_000;

    /// <summary>The chance draw's limits.</summary>
    public static readonly (int, int) Chance = (1, FireDrawMax);

    /// <summary>City F with chance events on (Supply 0, SelfSupplied false); <paramref name="more"/> applied before the grid is synced.</summary>
    public static CityState CityF(Action<CityState>? more = null)
    {
        var city = EmergencyScript.CityF(city =>
        {
            city.ChanceEventsOn = true;
            more?.Invoke(city);
        });
        Assert.True(city.ChanceEventsOn, "Setup: City F has chance events off.");
        Assert.True(Houses(city).Length == 20, $"Setup: City F has {Houses(city).Length} houses on the grid, not 20.");
        return city;
    }

    /// <summary>A city with <paramref name="houses"/> houses placed on the grid (and <paramref name="people"/> people), chance events on.</summary>
    public static CityState WithHouses(int houses, int people = 0, Action<CityState>? more = null)
    {
        var city = EmergencyScript.City(people: people, houses: houses, more: city =>
        {
            city.ChanceEventsOn = true;
            more?.Invoke(city);
        });
        city.Grid.Sync(city);
        Assert.True(Houses(city).Length == houses, $"Setup: {Houses(city).Length} houses on the grid, not {houses}.");
        return city;
    }

    /// <summary>The houses on the grid, in CityGrid.Buildings order.</summary>
    public static GridCell[] Houses(CityState city)
        => city.Grid.Buildings.Where(building => building.Type == BuildingType.Housing).Select(building => building.Cell).ToArray();

    /// <summary>One tick with <paramref name="draws"/>: Advance(city, 0.5).</summary>
    public static void Tick(CityState city, IRandomSource draws) => new CitySimulation(draws).Advance(city, 0.5);

    /// <summary>The active incidents as "id@(x, z) stage s", in the list's order.</summary>
    public static string Incidents(CityState city) => FireClock.Incidents(city);

    /// <summary>A source that answers every draw with its lower limit and records every draw.</summary>
    public sealed class Lowest : IRandomSource
    {
        public List<(int Min, int Max)> Asked { get; } = [];

        public int Next(int minInclusive, int maxInclusive)
        {
            Asked.Add((minInclusive, maxInclusive));
            return minInclusive;
        }
    }

    /// <summary>A source that fails the test on any draw (and throws, so the simulation would stop).</summary>
    public sealed class NoDraws : IRandomSource
    {
        public int Calls { get; private set; }

        public int Next(int minInclusive, int maxInclusive)
        {
            Calls++;
            throw new InvalidOperationException($"The random source was asked a draw from {minInclusive} to {maxInclusive}; none was expected.");
        }
    }

    /// <summary>
    /// Whether one tick of the city <paramref name="make"/> gives starts a chance fire when its chance draw is answered
    /// <paramref name="answer"/> (and the pick with 1). Fails the test when the first draw is not the chance draw.
    /// </summary>
    public static bool FiresAt(Func<CityState> make, int answer)
    {
        var city = make();
        var before = city.Emergency.Incidents;
        var draws = new FireClock.Draws(answer, 1);
        Tick(city, draws);
        Assert.True(draws.Asked.Count >= 1 && draws.Asked[0] == Chance, $"The tick drew {draws.Shown}; spec 057 A1, A3: its first draw must be the chance draw (1, {FireDrawMax}).");
        return city.Emergency.Incidents > before;
    }

    /// <summary>The threshold is exactly <paramref name="threshold"/>: answered with it a fire starts, answered one above, none.</summary>
    public static void ExpectThreshold(string what, Func<CityState> make, int threshold)
    {
        var at = FiresAt(make, threshold);
        var above = FiresAt(make, threshold + 1);
        Assert.True(at && !above,
            $"{what}: the chance draw's threshold must be {threshold.ToString("N0", CultureInfo.InvariantCulture)}; answered {threshold} a fire started: {at}; answered {threshold + 1} a fire started: {above}.");
    }
}

/// <summary>Spec 057 AC-1 to AC-5 and AC-7: the draw, the house, the threshold and the trucks (sections A1 to A4, B1).</summary>
public class ChanceFireTickTests
{
    // ---- AC-1 ----

    [Fact]
    public void AC1_a_tick_of_City_F_asks_exactly_one_draw_from_1_to_1000000_and_answered_1000000_nothing_happens()
    {
        var city = ChanceFire.CityF();
        var draws = new FireClock.Draws();

        ChanceFire.Tick(city, draws);

        Assert.Equal("(1, 1000000)", draws.Shown);
        Assert.Equal("", ChanceFire.Incidents(city));
        Assert.Equal("0", EmergencyScript.Reads(city, "incidents"));
    }

    /// <summary>A1: one draw at the end of every tick, in a tick with no incident too: Advance(city, 10) runs 20 ticks, 20 draws.</summary>
    [Fact]
    public void AC1_A1_every_tick_of_the_month_asks_one_chance_draw()
    {
        var city = ChanceFire.CityF();
        var draws = new FireClock.Draws();

        new CitySimulation(draws).Advance(city, 10);

        Assert.Equal(Enumerable.Repeat(ChanceFire.Chance, 20).ToArray(), draws.Asked.ToArray());
        Assert.Equal("0", EmergencyScript.Reads(city, "incidents"));
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_answered_5000_a_fire_starts_and_the_pick_answered_1_sets_the_first_house_on_fire_at_stage_1()
    {
        var city = ChanceFire.CityF();
        var draws = new FireClock.Draws(5000, 1);

        ChanceFire.Tick(city, draws);

        Assert.Equal("(1, 1000000) (1, 20)", draws.Shown);
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));
        Assert.Equal("1@(0, 0) stage 1", ChanceFire.Incidents(city));
        Assert.Equal(new GridCell(0, 0), ChanceFire.Houses(city)[0]);
    }

    [Fact]
    public void AC2_answered_5001_no_fire_starts_and_no_second_draw_is_asked()
    {
        var city = ChanceFire.CityF();
        var draws = new FireClock.Draws(5001, 1);

        ChanceFire.Tick(city, draws);

        Assert.Equal("(1, 1000000)", draws.Shown);
        Assert.Equal("", ChanceFire.Incidents(city));
    }

    /// <summary>A4: the pick takes the k-th eligible house in CityGrid.Buildings order: 2 is (0, -1), 20 the twentieth, (-1, 2).</summary>
    [Theory]
    [InlineData(2, 0, -1)]
    [InlineData(20, -1, 2)]
    public void AC2_A4_the_pick_takes_the_kth_house_in_grid_order(int pick, int x, int z)
    {
        var city = ChanceFire.CityF();
        Assert.Equal(new GridCell(x, z), ChanceFire.Houses(city)[pick - 1]);

        ChanceFire.Tick(city, new FireClock.Draws(1, pick));

        Assert.Equal($"1@({x}, {z}) stage 1", ChanceFire.Incidents(city));
    }

    /// <summary>A4: "next incident id, stage 1": after the host's fire 1, a chance fire is incident 2.</summary>
    [Fact]
    public void AC2_A4_a_chance_fire_takes_the_next_incident_id()
    {
        var city = ChanceFire.CityF();
        FireClock.Fire(city, 1, 0, 1);

        ChanceFire.Tick(city, new FireClock.Draws(1, 1));

        Assert.Equal("1@(1, 0) stage 1 2@(0, 0) stage 1", ChanceFire.Incidents(city));
    }

    /// <summary>A4: growing follows spec 042 unchanged: a chance fire nobody fights reaches stage 2 four clock seconds later.</summary>
    [Fact]
    public void AC2_A4_a_chance_fire_grows_as_any_other()
    {
        var city = ChanceFire.CityF();
        var simulation = new CitySimulation(new FireClock.Draws(1, 1));

        simulation.Advance(city, 0.5);
        simulation.Advance(city, 3.5);
        Assert.Equal("1@(0, 0) stage 1", ChanceFire.Incidents(city));

        simulation.Advance(city, 0.5);
        Assert.Equal("1@(0, 0) stage 2", ChanceFire.Incidents(city));
    }

    // ---- AC-3 ----

    [Fact]
    public void AC3_a_burning_house_is_not_eligible_the_threshold_is_4750_and_the_pick_is_from_1_to_19()
    {
        var city = ChanceFire.CityF();
        FireClock.Fire(city, 0, 0, 1);
        var draws = new FireClock.Draws(4750, 1);

        ChanceFire.Tick(city, draws);

        Assert.Equal("(1, 1000000) (1, 19)", draws.Shown);
        Assert.Equal("1@(0, 0) stage 1 2@(0, -1) stage 1", ChanceFire.Incidents(city));
    }

    [Fact]
    public void AC3_with_a_house_on_fire_4751_starts_no_fire()
    {
        var city = ChanceFire.CityF();
        FireClock.Fire(city, 0, 0, 1);
        var draws = new FireClock.Draws(4751);

        ChanceFire.Tick(city, draws);

        Assert.Equal("(1, 1000000)", draws.Shown);
        Assert.Equal("1@(0, 0) stage 1", ChanceFire.Incidents(city));
    }

    /// <summary>
    /// AC-3 and B1: "after spec 042's draws": the eighth tick grows the host's fire to stage 2, its four spreading draws (1 to
    /// 100, answered 100) come first, then the tick's chance draw; the seven ticks before ask the chance draw alone.
    /// </summary>
    [Fact]
    public void AC3_B1_within_a_tick_the_spreading_draws_come_before_the_chance_draw()
    {
        var city = ChanceFire.CityF();
        FireClock.Fire(city, 0, 0, 1);
        var draws = new FireClock.Draws();

        new CitySimulation(draws).Advance(city, 4.0);

        var expected = Enumerable.Repeat(ChanceFire.Chance, 7).Concat(Enumerable.Repeat((1, 100), 4)).Append(ChanceFire.Chance).ToArray();
        Assert.Equal(expected, draws.Asked.ToArray());
        Assert.Equal("1@(0, 0) stage 2", ChanceFire.Incidents(city));
    }

    /// <summary>
    /// A2 and B1: a house that caught fire by spreading earlier in the same tick is not eligible: the spreading draw of (1, 0)
    /// answered 20 sets it on fire, so the chance draw's threshold is 18 x 250 = 4500 and the pick is from 1 to 18; answered 1
    /// it takes (0, -1), the first house not on fire.
    /// </summary>
    [Fact]
    public void AC3_A2_a_house_set_on_fire_by_spreading_in_the_same_tick_is_not_eligible()
    {
        var city = ChanceFire.CityF();
        FireClock.Fire(city, 0, 0, 1);
        int[] seven = [.. Enumerable.Repeat(ChanceFire.FireDrawMax, 7)];
        var draws = new FireClock.Draws([.. seven, 20, 100, 100, 100, 4500, 1]);

        new CitySimulation(draws).Advance(city, 4.0);

        Assert.Equal(
            [.. Enumerable.Repeat(ChanceFire.Chance, 7), (1, 100), (1, 100), (1, 100), (1, 100), ChanceFire.Chance, (1, 18)],
            draws.Asked.ToArray());
        Assert.Equal("1@(0, 0) stage 2 2@(1, 0) stage 1 3@(0, -1) stage 1", ChanceFire.Incidents(city));
    }

    [Fact]
    public void AC3_A2_with_a_fire_spread_in_the_same_tick_4501_starts_no_fire()
    {
        var city = ChanceFire.CityF();
        FireClock.Fire(city, 0, 0, 1);
        int[] seven = [.. Enumerable.Repeat(ChanceFire.FireDrawMax, 7)];
        var draws = new FireClock.Draws([.. seven, 20, 100, 100, 100, 4501]);

        new CitySimulation(draws).Advance(city, 4.0);

        Assert.Equal("1@(0, 0) stage 2 2@(1, 0) stage 1", ChanceFire.Incidents(city));
        Assert.Equal(12, draws.Asked.Count);
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_a_city_with_no_houses_asks_no_draw_over_Advance_10()
    {
        var city = new CityState { ChanceEventsOn = true };
        var draws = new FireClock.Draws();

        new CitySimulation(draws).Advance(city, 10);

        Assert.Equal("", draws.Shown);
        Assert.Equal("", ChanceFire.Incidents(city));
    }

    /// <summary>A2: only houses are eligible: shops, workshops and a fire station on the grid, but no house, ask no draw.</summary>
    [Fact]
    public void AC4_A2_other_buildings_on_the_grid_but_no_house_ask_no_draw()
    {
        var city = EmergencyScript.City(stations: 1, firefighters: 6, more: city =>
        {
            city.ChanceEventsOn = true;
            city.Commercial.BuildingCount = 3;
            city.Industry.BuildingCount = 2;
        });
        city.Grid.Sync(city);
        Assert.True(city.Grid.Buildings.Count == 6 && ChanceFire.Houses(city).Length == 0, "Setup: the grid must hold 6 buildings and no house.");
        var draws = new FireClock.Draws();

        new CitySimulation(draws).Advance(city, 10);

        Assert.Equal("", draws.Shown);
    }

    /// <summary>A2: "houses standing on the grid": houses the host counts but never placed (no Sync) ask no draw.</summary>
    [Fact]
    public void AC4_A2_houses_not_placed_on_the_grid_ask_no_draw()
    {
        var city = EmergencyScript.City(people: 100, houses: 20, more: city => city.ChanceEventsOn = true);
        var draws = new FireClock.Draws();

        new CitySimulation(draws).Advance(city, 10);

        Assert.Equal("", draws.Shown);
    }

    /// <summary>A2: "With none, nothing is drawn": the only house already burns, so the tick asks no chance draw.</summary>
    [Fact]
    public void AC4_A2_when_every_house_is_on_fire_no_draw_is_asked()
    {
        var city = ChanceFire.WithHouses(1, people: 5);
        FireClock.Fire(city, 0, 0, 1);
        var draws = new FireClock.Draws();

        ChanceFire.Tick(city, draws);

        Assert.Equal("", draws.Shown);
        Assert.Equal("1@(0, 0) stage 1", ChanceFire.Incidents(city));
    }

    // ---- AC-5 ----

    [Fact]
    public void AC5_with_100_placed_houses_the_threshold_is_25000()
    {
        ChanceFire.ExpectThreshold("100 houses", () => ChanceFire.WithHouses(100, people: 500), 25_000);

        var city = ChanceFire.WithHouses(100, people: 500);
        var draws = new FireClock.Draws(25_000, 100);
        ChanceFire.Tick(city, draws);
        Assert.Equal("(1, 1000000) (1, 100)", draws.Shown);
        var last = ChanceFire.Houses(city)[99];
        Assert.Equal($"1@({last.X}, {last.Z}) stage 1", ChanceFire.Incidents(city));
    }

    [Fact]
    public void AC5_with_the_grid_full_of_1681_houses_the_threshold_is_420250()
    {
        var full = CityGrid.DefaultSize * CityGrid.DefaultSize;
        Assert.Equal(1681, full);

        ChanceFire.ExpectThreshold("1681 houses", () => ChanceFire.WithHouses(full), 420_250);

        var city = ChanceFire.WithHouses(full);
        var draws = new FireClock.Draws(420_250, 1);
        ChanceFire.Tick(city, draws);
        Assert.Equal("(1, 1000000) (1, 1681)", draws.Shown);
    }

    /// <summary>A3: the threshold follows the eligible houses: 1 house gives 250, 4 give 1000.</summary>
    [Theory]
    [InlineData(1, 250)]
    [InlineData(4, 1000)]
    public void AC5_A3_the_threshold_is_250_per_eligible_house(int houses, int threshold)
        => ChanceFire.ExpectThreshold($"{houses} houses", () => ChanceFire.WithHouses(houses, people: 5 * houses), threshold);

    // ---- AC-7 ----

    [Fact]
    public void AC7_City_F_crewed_a_chance_fire_answered_1_and_1_gets_a_truck_right_after_the_tick()
    {
        var city = EmergencyScript.CityFCrewed();
        city.ChanceEventsOn = true;
        Assert.True(city.Grid.Buildings.Any(building => building.Type == BuildingType.FireStation), "Setup: City F crewed has no fire station on the grid.");
        var draws = new FireClock.Draws(1, 1);

        ChanceFire.Tick(city, draws);

        Assert.Equal("(1, 1000000) (1, 20)", draws.Shown);
        Assert.Equal("1", EmergencyScript.Reads(city, "trucks_busy"));
        Assert.Equal("1@(0, 0) stage 1 truck", ChanceFire.Incidents(city));
    }
}

/// <summary>Spec 057 AC-6, AC-12, AC-13 and AC-15: the Step, the switch, a failed city and the game's source.</summary>
public class ChanceFireStepTests
{
    private static readonly (int, int) HealthDemand = (1, 5);
    private static readonly (int, int) Percent = (1, 100);

    // ---- AC-6 ----

    [Fact]
    public void AC6_the_first_Step_of_City_F_asks_exactly_26_draws_20_chance_draws_first_then_M2_Q3_I2_and_W3()
    {
        var city = ChanceFire.CityF();
        var draws = new FireClock.Draws();

        new CitySimulation(draws).Step(city);

        (int, int)[] expected = [.. Enumerable.Repeat(ChanceFire.Chance, 20), HealthDemand, Percent, Percent, Percent, Percent, Percent]; // changed by spec 058 (A2): W3's draw last
        Assert.Equal(expected, draws.Asked.ToArray());
    }

    [Fact]
    public void AC6_with_ChanceEventsOn_false_the_same_Step_asks_only_M2s_draw()
    {
        var city = ChanceFire.CityF();
        city.ChanceEventsOn = false;
        var draws = new FireClock.Draws();

        new CitySimulation(draws).Step(city);

        Assert.Equal([HealthDemand], draws.Asked.ToArray());
    }

    /// <summary>A1, B2: the Step runs only the ticks the month still lacks: after Advance(city, 3) (6 ticks), 14 chance draws come first.</summary>
    [Fact]
    public void AC6_B2_after_six_ticks_the_Step_asks_14_chance_draws_first()
    {
        var city = ChanceFire.CityF();
        var advance = new FireClock.Draws();
        new CitySimulation(advance).Advance(city, 3);
        Assert.Equal(Enumerable.Repeat(ChanceFire.Chance, 6).ToArray(), advance.Asked.ToArray());

        var step = new FireClock.Draws();
        new CitySimulation(step).Step(city);

        (int, int)[] expected = [.. Enumerable.Repeat(ChanceFire.Chance, 14), HealthDemand, Percent, Percent, Percent, Percent, Percent]; // changed by spec 058 (A2): W3's draw last
        Assert.Equal(expected, step.Asked.ToArray());
    }

    /// <summary>A1: a chance fire can start in the ticks a Step completes: answered 1 and 1 at the first, it burns after the Step.</summary>
    [Fact]
    public void AC6_A1_a_chance_fire_can_start_in_the_ticks_a_Step_completes()
    {
        var city = ChanceFire.CityF();
        var draws = new FireClock.Draws(1, 1);

        new CitySimulation(draws).Step(city);

        Assert.Equal([ChanceFire.Chance, (1, 20)], draws.Asked.Take(2).ToArray());
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));
        Assert.Equal(1, city.Emergency.ActiveIncidents.Count(incident => incident.X == 0 && incident.Z == 0));
    }

    // ---- AC-12 ----

    [Fact]
    public void AC12_with_ChanceEventsOn_false_and_every_draw_answered_1_Advance_10_asks_no_draw_and_starts_no_fire()
    {
        var city = ChanceFire.CityF();
        city.ChanceEventsOn = false;
        var draws = new ChanceFire.Lowest();

        new CitySimulation(draws).Advance(city, 10);

        Assert.Empty(draws.Asked);
        Assert.Equal("", ChanceFire.Incidents(city));
    }

    [Fact]
    public void AC12_with_ChanceEventsOn_false_a_host_fire_still_asks_its_four_spreading_draws_and_no_chance_draw()
    {
        var city = ChanceFire.CityF();
        city.ChanceEventsOn = false;
        FireClock.Fire(city, 0, 0, 1);
        var draws = new FireClock.Draws();

        new CitySimulation(draws).Advance(city, 4);

        Assert.Equal([Percent, Percent, Percent, Percent], draws.Asked.ToArray());
        Assert.Equal("1@(0, 0) stage 2", ChanceFire.Incidents(city));
    }

    // ---- AC-13 ----

    [Fact]
    public void AC13_a_failed_city_asks_no_draw_over_Advance_10_and_a_Step_and_starts_no_fire()
    {
        var city = ChanceFire.CityF(city => city.Economy.Failed = true);
        var random = new ChanceFire.NoDraws();
        var simulation = new CitySimulation(random);

        var advance = Record.Exception(() => simulation.Advance(city, 10));
        var step = Record.Exception(() => simulation.Step(city));

        Assert.Null(advance);
        Assert.Null(step);
        Assert.Equal(0, random.Calls);
        Assert.Equal("", ChanceFire.Incidents(city));
    }

    [Fact]
    public void AC13_A9_the_Step_that_makes_the_city_fail_asks_its_20_chance_draws_first_and_a_later_Advance_asks_none()
    {
        var city = ChanceFire.CityF(city =>
        {
            city.Economy.Budget = -1_000_000;
            city.Economy.DebtMonths = 5;
        });
        var draws = new FireClock.Draws();

        new CitySimulation(draws).Step(city);

        Assert.True(city.Economy.Failed, $"Setup: the Step did not make the city fail (DebtMonths {city.Economy.DebtMonths}, budget {city.Economy.Budget}).");
        Assert.True(draws.Asked.Count > 20, $"The failing Step drew {draws.Shown}; expected its 20 chance draws, then the month step's own.");
        Assert.Equal(Enumerable.Repeat(ChanceFire.Chance, 20).ToArray(), draws.Asked.Take(20).ToArray());
        Assert.DoesNotContain(ChanceFire.Chance, draws.Asked.Skip(20));

        var later = new FireClock.Draws();
        new CitySimulation(later).Advance(city, 10);

        Assert.Equal("", later.Shown);
    }

    // ---- AC-15 ----

    /// <summary>
    /// AC-15: a city with nobody living there, 100 houses on the grid, no fire station, a SeededRandom(57), 24 months of
    /// Advance(city, 10) then a Step: incidents + houses_lost read after the Advance is above 0 in at least one month; with
    /// chance events off it is 0 in every month.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AC15_fires_come_by_chance_with_the_games_seeded_source(bool chanceEventsOn)
    {
        var city = ChanceFire.WithHouses(100, more: city => city.ChanceEventsOn = chanceEventsOn);
        city.ChanceEventsOn = chanceEventsOn;
        var simulation = new CitySimulation(new SeededRandom(57));
        var months = new List<int>();

        for (var month = 1; month <= 24; month++)
        {
            simulation.Advance(city, 10);
            months.Add(city.Emergency.Incidents + city.Emergency.HousesLost);
            simulation.Step(city);
        }

        var shown = string.Join(" ", months);
        if (chanceEventsOn)
        {
            Assert.True(months.Any(value => value > 0), $"With chance events on, incidents + houses_lost after each month's Advance were {shown}; at least one must be above 0.");
        }
        else
        {
            Assert.True(months.All(value => value == 0), $"With chance events off, incidents + houses_lost after each month's Advance were {shown}; every one must be 0.");
        }
    }
}

/// <summary>Spec 057 AC-8 and AC-9: pure chance, no warning, nobody hurt (A5 to A7).</summary>
public class ChanceFireRulesTests
{
    private static CityState Hundred(Action<CityState>? more = null) => ChanceFire.WithHouses(100, people: 500, more: more);

    // ---- AC-8 ----

    public static TheoryData<string> PureChanceCases() =>
    [
        "Supply 0, SelfSupplied false",
        "Supply 40, SelfSupplied false",
        "Crime 100",
        "a crewed fire station",
        "no need set",
        "all five needs set",
    ];

    private static void Apply(CityState city, string what)
    {
        switch (what)
        {
            case "Supply 0, SelfSupplied false":
                city.Utilities.Supply = 0;
                city.Utilities.SelfSupplied = false;
                break;
            case "Supply 40, SelfSupplied false":
                city.Utilities.Supply = 40;
                city.Utilities.SelfSupplied = false;
                break;
            case "Crime 100":
                city.Security.Crime = 100;
                break;
            case "a crewed fire station":
                city.Emergency.BuildingCount = 1;
                city.Emergency.StaffCount = 6;
                city.Emergency.Capacity = 100;
                break;
            case "no need set":
                break;
            case "all five needs set":
                city.Needs.Health = city.Needs.Security = city.Needs.Transport = city.Needs.Telecom = city.Needs.Leisure = true;
                city.Needs.HealthMonths = city.Needs.SecurityMonths = city.Needs.TransportMonths = city.Needs.TelecomMonths = city.Needs.LeisureMonths = 6;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(what), what, "Unknown case.");
        }
    }

    [Theory]
    [MemberData(nameof(PureChanceCases))]
    public void AC8_with_100_houses_the_threshold_is_25000_whatever_the_city(string what)
    {
        var made = Hundred(city => Apply(city, what));
        Assert.Equal(100, ChanceFire.Houses(made).Length);
        if (what == "a crewed fire station")
        {
            Assert.Contains(made.Grid.Buildings, building => building.Type == BuildingType.FireStation);
        }

        ChanceFire.ExpectThreshold($"100 houses, {what}", () => Hundred(city => Apply(city, what)), 25_000);
    }

    [Theory]
    [InlineData(49.9, 50_000)]
    [InlineData(40, 50_000)]
    [InlineData(0, 50_000)]
    [InlineData(50, 25_000)]
    [InlineData(100, 25_000)]
    public void AC8_A3_a_city_that_has_had_a_plant_and_is_short_of_utility_has_twice_the_threshold(double supply, int threshold)
        => ChanceFire.ExpectThreshold(
            $"100 houses, SelfSupplied true, Supply {supply.ToString(CultureInfo.InvariantCulture)}",
            () => Hundred(city =>
            {
                city.Utilities.SelfSupplied = true;
                city.Utilities.Supply = supply;
            }),
            threshold);

    /// <summary>The amendments' AC-A1 and AC-A3 on City F: SelfSupplied true and Supply 40 gives 10000, Supply 50 gives 5000; SelfSupplied false and Supply 40 gives 5000.</summary>
    [Theory]
    [InlineData(true, 40, 10_000)]
    [InlineData(true, 50, 5_000)]
    [InlineData(false, 40, 5_000)]
    public void AC8_City_F_short_of_utility_after_a_plant_has_threshold_10000(bool selfSupplied, double supply, int threshold)
        => ChanceFire.ExpectThreshold(
            $"City F, SelfSupplied {selfSupplied}, Supply {supply.ToString(CultureInfo.InvariantCulture)}",
            () => ChanceFire.CityF(city =>
            {
                city.Utilities.SelfSupplied = selfSupplied;
                city.Utilities.Supply = supply;
            }),
            threshold);

    // ---- AC-9 ----

    /// <summary>
    /// AC-9 and A6: "CityModules.All is unchanged by this spec": no new variable or method. Emergency keeps the variables and
    /// methods of specs 041 and 056 (EmergencyScript's lists); no module is about fire or events beyond those that exist, and
    /// no variable or method anywhere speaks of chance.
    /// </summary>
    [Fact]
    public void AC9_A6_no_module_variable_or_method_is_added()
    {
        var emergency = CityModules.All.Single(module => module.Name == "Emergency");
        // Changed by spec 059 (AC-2): Emergency's variables end with budget and budget_bonus, which are not about chance fires.
        Assert.Equal([.. EmergencyScript.Variables, "budget", "budget_bonus"], emergency.Variables.ToArray());
        Assert.Equal(EmergencyScript.Methods, emergency.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());

        Assert.DoesNotContain(CityModules.All, module => module.Name.Contains("Fire", StringComparison.OrdinalIgnoreCase));
        var chance = CityModules.All
            .SelectMany(module => module.Variables.Select(variable => $"{module.Name}.{variable}")
                .Concat(module.Methods.Select(method => $"{module.Name}.{method.Name}()")))
            .Where(name => name.Contains("chance", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        Assert.True(chance.Length == 0, "A6: no variable or method announces chance fires: " + string.Join(", ", chance));
    }

    [Fact]
    public void AC9_A7_a_chance_fire_hurts_nobody_unattended_patients_is_unchanged()
    {
        var city = ChanceFire.CityF(city => city.Health.Queue.Add(new Patient(2, 0)));
        var before = CityModules.ReadText(city, "Health", "unattended_patients");
        var queue = string.Join(" ", city.Health.Queue.Select(patient => $"{patient.CareNeeded}/{patient.MonthsWaited}"));

        ChanceFire.Tick(city, new FireClock.Draws(5000, 1));

        Assert.Equal("1@(0, 0) stage 1", ChanceFire.Incidents(city));
        Assert.Equal(before, CityModules.ReadText(city, "Health", "unattended_patients"));
        Assert.Equal(queue, string.Join(" ", city.Health.Queue.Select(patient => $"{patient.CareNeeded}/{patient.MonthsWaited}")));
    }
}

/// <summary>Spec 057 AC-10, AC-11 and AC-14: the constants, the Godot side's wiring and no number written in code (D1, D2).</summary>
public class ChanceFireCodeTests
{
    // ---- AC-10 ----

    [Theory]
    [InlineData("FireChancePerHouse", 0.5)]
    [InlineData("FireChancePerHouseShortage", 1.0)]
    [InlineData("FireShortageSupplyBelow", 50.0)]
    [InlineData("FireDrawMax", 1_000_000.0)]
    public void AC10_the_constants_of_table_C(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 057 table C: {value.ToString(CultureInfo.InvariantCulture)}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual.ToString(CultureInfo.InvariantCulture)}; spec 057 table C gives {value.ToString(CultureInfo.InvariantCulture)}.");
    }

    /// <summary>Contract: FireChancePerHouse, FireChancePerHouseShortage and FireShortageSupplyBelow are double, FireDrawMax int.</summary>
    [Theory]
    [InlineData("FireChancePerHouse", typeof(double))]
    [InlineData("FireChancePerHouseShortage", typeof(double))]
    [InlineData("FireShortageSupplyBelow", typeof(double))]
    [InlineData("FireDrawMax", typeof(int))]
    public void AC10_the_constants_have_the_contracts_types(string name, Type type)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);
        Assert.True(field is not null, $"Tuning has no public static field {name}.");
        Assert.Equal(type, field!.FieldType);
    }

    // ---- AC-11 ----

    [Theory]
    [InlineData("Stages/City/CityStage.cs")]
    [InlineData("Stages/Sandbox/Sandbox.cs")]
    public void AC11_each_stage_makes_its_CitySimulation_with_a_SeededRandom_and_calls_Advance_on_Ticked(string file)
    {
        Assert.True(File.Exists(GameFiles.PathOf(file)), $"{file} does not exist.");
        var code = string.Join("\n", Code(file).Select(line => line.Code));

        Assert.Matches(new Regex(@"CitySimulation\b[^;]*=\s*new\s*(CitySimulation\s*)?\(\s*new\s+SeededRandom\s*\("), code);
        Assert.Matches(new Regex(@"\bTicked\s*\+=[\s\S]{0,400}?\b\w*[sS]imulation\w*\s*\.\s*Advance\s*\("), code);
    }

    [Fact]
    public void AC11_nothing_on_the_Godot_side_writes_ChanceEventsOn_except_the_City_nodes_SetChanceEventsOn_and_nothing_calls_it()
    {
        var writes = new Regex(@"\bChanceEventsOn\s*=(?!=)");
        var problems = new List<string>();
        var declarations = 0;
        foreach (var file in GodotSideFiles())
        {
            foreach (var (number, code) in Code(file))
            {
                var declares = Regex.IsMatch(code, @"\bvoid\s+SetChanceEventsOn\s*\(");
                if (declares)
                {
                    declarations++;
                    if (!file.StartsWith("Entities/", StringComparison.Ordinal))
                    {
                        problems.Add($"  {file}:{number} declares SetChanceEventsOn outside the City node: {code.Trim()}");
                    }

                    continue;
                }

                if (writes.IsMatch(code))
                {
                    problems.Add($"  {file}:{number} writes ChanceEventsOn: {code.Trim()}");
                }

                if (Regex.IsMatch(code, @"\bSetChanceEventsOn\b"))
                {
                    problems.Add($"  {file}:{number} calls SetChanceEventsOn: {code.Trim()}");
                }
            }
        }

        Assert.True(declarations == 1, $"The City node must declare SetChanceEventsOn(on) once under game/Entities/; found {declarations} declarations.");
        Assert.True(problems.Count == 0, "The game must never turn chance events off (A8):\n" + string.Join("\n", problems));
    }

    // ---- AC-14 ----

    /// <summary>The numbers of the rule (D1), in any digit grouping: 0.5, 20, 50, 250, 500, 10000 and 1000000.</summary>
    private static readonly Regex Banned = new(
        @"(?<![\w.])(0?\.5|2_?0|5_?0|2_?5_?0|5_?0_?0|1_?0_?0_?0_?0|1_?0_?0_?0_?0_?0_?0|1(\.0*)?[eE]\+?0*[46])(\.0*)?([eE][+-]?\d+)?[dDmMfFlLuU]*(?![\w.])");

    [Theory]
    [InlineData("Scripting/Simulation/CitySimulation.cs")]
    [InlineData("Scripting/API/EmergencyState.cs")]
    public void AC14_D1_the_simulation_and_the_emergency_module_write_no_number_of_the_rule(string file)
    {
        Assert.True(File.Exists(GameFiles.PathOf(file)), $"{file} does not exist.");
        var found = Code(file)
            .Where(line => Banned.IsMatch(line.Code))
            .Select(line => $"  line {line.Number}: {line.Code.Trim()}")
            .ToArray();

        Assert.True(found.Length == 0,
            $"{file} writes 0.5, 20, 50, 250, 500, 10000 or 1000000 instead of reading table C through Tuning (and the ticks from the existing count):\n" + string.Join("\n", found));
    }

    /// <summary>
    /// AC-14 names game/Scripting/API/Emergency.cs; the Emergency module lives in EmergencyState.cs (above). Any other file
    /// under game/Scripting/ named Emergency*.cs is held to the same rule.
    /// </summary>
    [Fact]
    public void AC14_D1_no_Emergency_file_of_Scripting_writes_a_number_of_the_rule()
    {
        var files = GameFiles.FilesUnder("Scripting")
            .Where(path => Regex.IsMatch(Path.GetFileName(path), @"^Emergency.*\.cs$") && !path.Contains("/obj/", StringComparison.Ordinal) && !path.Contains("/bin/", StringComparison.Ordinal))
            .ToArray();
        Assert.NotEmpty(files);

        var found = files
            .SelectMany(file => Code(file).Where(line => Banned.IsMatch(line.Code)).Select(line => $"  {file}:{line.Number}: {line.Code.Trim()}"))
            .ToArray();

        Assert.True(found.Length == 0, "An Emergency file writes a number of spec 057's rule:\n" + string.Join("\n", found));
    }

    [Fact]
    public void AC14_the_Godot_side_names_no_constant_of_table_C()
    {
        var names = new Regex(@"\b(FireChancePerHouse|FireChancePerHouseShortage|FireShortageSupplyBelow|FireDrawMax)\b");
        var found = GodotSideFiles()
            .Where(file => names.IsMatch(File.ReadAllText(GameFiles.PathOf(file))))
            .ToArray();

        Assert.True(found.Length == 0, "These files name a constant of spec 057 table C: " + string.Join(", ", found));
    }

    /// <summary>The .cs files under game/UI/, game/Entities/ and game/Stages/.</summary>
    private static IEnumerable<string> GodotSideFiles()
        => new[] { "UI", "Entities", "Stages" }
            .SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal));

    /// <summary>The lines of a file under game/ that are code: comment lines left out, line-end comments cut off, string and char literals blanked.</summary>
    private static IEnumerable<(int Number, string Code)> Code(string relative)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(relative));
        var inBlock = false;
        for (var index = 0; index < lines.Length; index++)
        {
            var text = lines[index].TrimStart();
            if (inBlock)
            {
                if (text.Contains("*/", StringComparison.Ordinal))
                {
                    inBlock = false;
                }

                continue;
            }

            if (text.StartsWith("/*", StringComparison.Ordinal))
            {
                inBlock = !text.Contains("*/", StringComparison.Ordinal);
                continue;
            }

            if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith('#'))
            {
                continue;
            }

            var code = Regex.Replace(lines[index], "\\$?@?\"(?:[^\"\\\\]|\\\\.)*\"", "\"\"");
            code = Regex.Replace(code, "'(?:[^'\\\\]|\\\\.)'", "''");
            var comment = code.IndexOf("//", StringComparison.Ordinal);
            if (comment >= 0)
            {
                code = code[..comment];
            }

            yield return (index + 1, code);
        }
    }
}
