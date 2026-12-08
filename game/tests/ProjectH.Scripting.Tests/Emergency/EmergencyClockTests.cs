using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Emergency;

// Spec 042 - Emergency on the clock: fires grow, spread and burn houses down while trucks drive to them and put them out.
// The Scripting criteria AC-1 to AC-18 and AC-21 (the note of 2026-11-27) are here, with the edges of sections A to D the
// spec states. The game criteria AC-19 and AC-20 are in Game/EmergencyClockGameTests.cs
// (game/tests/godot/spec042_emergency_clock.gd).
//
// As the spec says: "each criterion starts at the start of a month, before any tick"; "Times are clock seconds passed to
// CitySimulation.Advance". Advance and Step of one criterion go through one CitySimulation, so they share its random
// source; the store of time and the month's tick count live in the city (A2).
//
// City T: City F of spec 041 (100 people, 20 houses on the grid in fill order: (0, 0), (0, -1), (-1, 0), (1, 0), (0, 1),
// ... and the twentieth on (-1, 2); the 21st cell (1, 2) empty) with Emergency.Capacity 100 set by the host, and a random
// source that answers every draw with its upper limit (so no fire spreads: 100 is above 20). City T crewed adds 1 fire
// station synced onto (1, 2) and StaffCount 6 set by the host. Trips from (1, 2): to (1, 0) 0.5 + 0.25 x 2 = 1 s; to
// (0, 0) 0.5 + 0.25 x sqrt(5) = 1.06 s.
//
// Incidents are read through the public contract (EmergencyState.ActiveIncidents, Incident.Stage, Incident.HasTruck) and
// the module's variables through CityModules.ReadText, which runs no dispatch check (spec 041 C1); a script run would run
// one before and after every Emergency method, so scripts are used only where the criterion is about a script.
//
// Earlier tests restated by this spec (its "Note for the qa-agent"):
// - spec 041 AC-10 ("fires stay as they are", EmergencyIncidentTests): removed, replaced by AC-1 to AC-4 here;
// - spec 041 AC-16 (EmergencyMonthStepTests): the spreading draws are answered with 100 and the health draws with 1;
//   91 and 75 hold. AC16_E1 "a fire with a truck still counts" is replaced: the crew puts it out during the Step's ticks,
//   happiness 95 and incidents 0;
// - spec 041 AC-30: the fire on (0, 0) reads stage 3 after the Step; every other value holds;
// - spec 041 AC11_C3 and AC32_C2 (EmergencyIncidentTests, edges of C2 and C3 that relied on nothing happening during a
//   month): restated with Advance and with capacity 0, so the trucks do not put the fires out first;
// - spec 041 AC-27 (EmergencyDescriptionsAndTuningTests.TableG6) and spec 009 DescriptionsTests.TableD: the texts of
//   Emergency and incident_stage (AC-21);
// - spec 041 AC-24's Godot checks (spec041_emergency.gd, Game/EmergencyGameTests.cs): the month check of the markers at
//   scale 1 is removed (AC-19 replaces it), and the check after HousingBuildingCount 19 expects the marker on (0, 0) at
//   scale 2.

/// <summary>Helpers shared by the spec 042 tests.</summary>
internal static class FireClock
{
    /// <summary>Table E, written here from the spec so the tests do not read the values under test.</summary>
    public const double EmergencyTick = 0.5;
    public const double FireStageSeconds = 4;
    public const int FireMaxStage = 3;
    public const int FireSpreadChance = 20;
    public const double FireTurnoutSeconds = 0.5;
    public const double FireTruckSecondsPerCell = 0.25;
    public const double FireFightSeconds = 2;
    public const double HouseLostPenalty = 5;
    public const int HouseLossMonths = 3;

    /// <summary>City T: City F with Emergency.Capacity 100 set by the host (<paramref name="more"/> applied before the grid is synced).</summary>
    public static CityState CityT(Action<CityState>? more = null)
        => EmergencyScript.CityF(city =>
        {
            city.Emergency.Capacity = 100;
            more?.Invoke(city);
        });

    /// <summary>City T crewed: plus 1 fire station synced onto (1, 2) and StaffCount 6 set by the host; Capacity <paramref name="capacity"/>.</summary>
    public static CityState CityTCrewed(double capacity = 100)
    {
        var city = CityT(city =>
        {
            city.Emergency.BuildingCount = 1;
            city.Emergency.StaffCount = 6;
            city.Emergency.Capacity = capacity;
        });
        Assert.True(
            city.Grid.Buildings.Any(building => building.Type == BuildingType.FireStation && building.Cell == new GridCell(1, 2)),
            "Setup: City T crewed has no fire station on (1, 2) after Sync.");
        return city;
    }

    /// <summary>A CitySimulation with <paramref name="random"/>, City T's (every draw its upper limit) when null.</summary>
    public static CitySimulation Simulation(IRandomSource? random = null) => new(random ?? new Draws());

    /// <summary>StartFire, failing the test unless it returns <paramref name="id"/>.</summary>
    public static void Fire(CityState city, int x, int z, int id)
    {
        var got = CitySimulation.StartFire(city, x, z);
        Assert.True(got == id, $"Setup: StartFire on ({x}, {z}) returned {got}; expected {id}.");
    }

    /// <summary>The active incidents in dispatch order: "1@(0, 0) stage 2 truck 2@(1, 0) stage 1".</summary>
    public static string Incidents(CityState city)
        => EmergencyScript.Safe(() => string.Join(" ", city.Emergency.ActiveIncidents.Select(incident =>
            $"{incident.Id}@({incident.X}, {incident.Z}) stage {incident.Stage}{(incident.HasTruck ? " truck" : "")}")));

    /// <summary>The stage of the incident with that id, 0 when none is active (what incident_stage answers).</summary>
    public static string Stage(CityState city, int id)
        => EmergencyScript.Safe(() => city.Emergency.ActiveIncidents.FirstOrDefault(incident => incident.Id == id)?.Stage ?? 0);

    /// <summary>The Emergency variables the clock changes (A5), as a script reads them.</summary>
    public static string Counts(CityState city)
        => string.Join(" ", new[] { "incidents", "fires", "fires_put_out", "houses_lost", "trucks_busy" }
            .Select(name => $"{name} {EmergencyScript.Reads(city, name)}"));

    /// <summary>The houses on the city's grid, as cells in the grid's order.</summary>
    public static string Houses(CityState city)
        => string.Join(" ", city.Grid.Buildings.Where(building => building.Type == BuildingType.Housing).Select(building => $"({building.Cell.X}, {building.Cell.Z})"));

    /// <summary>Every variable of every module as a script reads it, the grid and the patient lists: "changes no value" compares the whole.</summary>
    public static string Everything(CityState city)
    {
        var lines = new List<string>();
        foreach (var module in CityModules.All)
        {
            foreach (var variable in module.Variables)
            {
                lines.Add($"{module.Name}.{variable} = {EmergencyScript.Safe(() => CityModules.ReadText(city, module.Name, variable))}");
            }
        }

        lines.Add("grid: " + string.Join(" ", city.Grid.Buildings.Select(building => $"{building.Type}@({building.Cell.X}, {building.Cell.Z})")));
        lines.Add("queue: " + string.Join(" ", city.Health.Queue.Select(patient => $"{patient.CareNeeded}/{patient.MonthsWaited}")));
        lines.Add("rooms: " + string.Join(" ", city.Health.InRooms.Select(patient => $"{patient.CareNeeded}/{patient.MonthsWaited}")));
        lines.Add("incidents: " + Incidents(city));
        return string.Join("\n", lines);
    }

    /// <summary>A Tuning constant read by name; fails the test when it is missing or not a const.</summary>
    public static double Constant(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 042 table E: {value.ToString(CultureInfo.InvariantCulture)}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        return Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// A random source that answers its first draws with <paramref name="first"/> and every later one with its upper limit,
    /// and records every draw as "(min, max)".
    /// </summary>
    public sealed class Draws(params int[] first) : IRandomSource
    {
        public List<(int Min, int Max)> Asked { get; } = [];

        public int Next(int minInclusive, int maxInclusive)
        {
            Asked.Add((minInclusive, maxInclusive));
            return Asked.Count <= first.Length ? first[Asked.Count - 1] : maxInclusive;
        }

        public string Shown => string.Join(" ", Asked.Select(draw => $"({draw.Min}, {draw.Max})"));
    }
}

/// <summary>Spec 042 "Time" (AC-1 to AC-5) and the rules of section A.</summary>
public class EmergencyClockTimeTests
{
    // ---- AC-1: growth ----

    [Fact]
    public void AC1_a_fire_nobody_fights_grows_one_stage_every_4_clock_seconds()
    {
        var city = FireClock.CityT();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 0, 0, 1);

        simulation.Advance(city, 3.9);
        Assert.Equal("1@(0, 0) stage 1", FireClock.Incidents(city));

        simulation.Advance(city, 0.1);
        Assert.Equal("1@(0, 0) stage 2", FireClock.Incidents(city));

        simulation.Advance(city, 4.0);
        Assert.Equal("1@(0, 0) stage 3", FireClock.Incidents(city));
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));
    }

    // ---- AC-2: twenty ticks a month ----

    [Fact]
    public void AC2_no_more_than_20_ticks_run_in_a_month_and_the_rest_of_the_time_waits_for_the_next()
    {
        var city = FireClock.CityT();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 0, 0, 1);
        simulation.Advance(city, 3.9);
        simulation.Advance(city, 0.1);
        simulation.Advance(city, 4.0);

        simulation.Advance(city, 5.0); // only 4 more ticks run (16 + 4 = 20)
        Assert.Equal("1@(0, 0) stage 3", FireClock.Incidents(city));
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));

        simulation.Step(city);
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));

        simulation.Advance(city, 0.5); // 3 + 0.5 s wait in the store: the house burns down 4 ticks into the month
        Assert.Equal("incidents 0 fires 0 fires_put_out 0 houses_lost 1 trucks_busy 0", FireClock.Counts(city));
    }

    // ---- AC-3: Step completes the month ----

    [Fact]
    public void AC3_Step_runs_the_ticks_the_month_still_lacks_before_the_month_step()
    {
        var city = FireClock.CityT();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 0, 0, 1);

        simulation.Advance(city, 1.0);
        simulation.Step(city);
        Assert.Equal("3", FireClock.Stage(city, 1));

        simulation.Advance(city, 1.5);
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));

        simulation.Advance(city, 0.5);
        Assert.Equal("0", EmergencyScript.Reads(city, "incidents"));
    }

    // ---- AC-4: burning down ----

    /// <summary>AC-3's city right after its fire burns down, with the values it had right after the Step.</summary>
    private static (CityState City, CitySimulation Simulation, string AfterStep) BurntDown()
    {
        var city = FireClock.CityT();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 0, 0, 1);
        simulation.Advance(city, 1.0);
        simulation.Step(city);
        var afterStep = Kept(city);
        simulation.Advance(city, 1.5);
        Assert.True(EmergencyScript.Reads(city, "incidents") == "1", "Setup: the fire of AC-3 has ended before it burns down.");
        simulation.Advance(city, 0.5);
        return (city, simulation, afterStep);
    }

    /// <summary>The values A5 keeps until the next month step.</summary>
    private static string Kept(CityState city)
        => string.Create(CultureInfo.InvariantCulture,
            $"Population.count {city.Population.Count} Economy.budget {city.Economy.Budget} Housing.capacity {city.Housing.Capacity} Housing.availability {city.Housing.Availability} Population.happiness {city.Population.Happiness} Population.growth {city.Population.Growth} Utilities.consumption {city.Utilities.Consumption} Economy.maintenance_cost {city.Economy.MaintenanceCost}");

    [Fact]
    public void AC4_right_after_the_fire_burns_down_houses_lost_is_1_and_the_house_is_gone_from_the_count_and_the_grid()
    {
        var (city, _, _) = BurntDown();

        Assert.Equal("incidents 0 fires 0 fires_put_out 0 houses_lost 1 trucks_busy 0", FireClock.Counts(city));
        Assert.Equal("19", EmergencyScript.Safe(() => CityModules.ReadText(city, "Housing", "building_count")));
        Assert.Equal(19, city.Grid.Buildings.Count(building => building.Type == BuildingType.Housing));
        Assert.DoesNotContain(city.Grid.Buildings, building => building.Cell == new GridCell(0, 0));
    }

    /// <summary>AC-4, A5 and C2 ("No money back"): count, budget, capacity and availability wait for the next month step.</summary>
    [Fact]
    public void AC4_A5_population_budget_capacity_and_availability_keep_the_values_they_had_after_the_Step()
    {
        var (city, _, afterStep) = BurntDown();

        Assert.Equal(afterStep, Kept(city));
    }

    [Fact]
    public void AC4_C2_CityGrid_Sync_then_removes_no_other_house()
    {
        var (city, _, _) = BurntDown();
        var before = FireClock.Houses(city);
        Assert.Equal(19, city.Grid.Buildings.Count(building => building.Type == BuildingType.Housing));

        city.Grid.Sync(city);

        Assert.Equal(before, FireClock.Houses(city));
        Assert.Contains(city.Grid.Buildings, building => building.Type == BuildingType.Housing && building.Cell == new GridCell(-1, 2));
    }

    [Fact]
    public void AC4_after_the_next_Step_the_population_is_95_and_houses_lost_is_0()
    {
        var (city, simulation, _) = BurntDown();

        simulation.Step(city);

        Assert.Equal(95, city.Population.Count);
        Assert.Equal("0", EmergencyScript.Reads(city, "houses_lost"));
        Assert.Equal("19", EmergencyScript.Safe(() => CityModules.ReadText(city, "Housing", "building_count")));
    }

    /// <summary>C2: "Its upkeep and utility stop counting at the next month step": 19 houses of upkeep 5 and utility 1.</summary>
    [Fact]
    public void AC4_C2_the_lost_house_stops_counting_in_upkeep_and_utility_at_the_next_month_step()
    {
        var (city, simulation, _) = BurntDown();

        simulation.Step(city);

        Assert.Equal(19 * 5, city.Economy.MaintenanceCost, 9);
        Assert.Equal(19, city.Utilities.Consumption, 9);
    }

    /// <summary>C2: "its cell is free for later buildings": the next house synced takes (0, 0), the first free cell in fill order.</summary>
    [Fact]
    public void AC4_C2_the_burnt_house_leaves_its_cell_free_for_the_next_house()
    {
        var (city, _, _) = BurntDown();

        city.Housing.BuildingCount = 20;
        city.Grid.Sync(city);

        Assert.Contains(city.Grid.Buildings, building => building.Type == BuildingType.Housing && building.Cell == new GridCell(0, 0));
        Assert.DoesNotContain(city.Grid.Buildings, building => building.Cell == new GridCell(1, 2));
    }

    // ---- AC-5: nothing without incidents ----

    /// <summary>
    /// A city with a little of everything, after one Step so it has patients, crime and demands. Changed by spec 057 (its note
    /// for the qa-agent: "Spec 042 AC-5 (Advance drew nothing) holds once its city has chance events off"): chance events
    /// off, so no tick asks a chance fire draw.
    /// </summary>
    private static CityState Busy()
    {
        var city = EmergencyScript.City(people: 100, houses: 20, stations: 1, firefighters: 6, budget: 50000, more: city =>
        {
            city.ChanceEventsOn = false;
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 3;
            city.Commercial.BuildingCount = 2;
            city.Industry.BuildingCount = 2;
            city.Emergency.Capacity = 100;
        });
        city.Grid.Sync(city);
        new CitySimulation(new SeededRandom(42)).Step(Utility.OrderConsumption(city));
        return city;
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(3.7)]
    [InlineData(10.0)]
    [InlineData(25.0)]
    public void AC5_with_no_incident_Advance_draws_nothing_and_changes_no_value(double seconds)
    {
        var city = Busy();
        var before = FireClock.Everything(city);
        var draws = new FireClock.Draws();

        new CitySimulation(draws).Advance(city, seconds);

        Assert.Equal("", draws.Shown);
        Assert.Equal(before, FireClock.Everything(city));
    }

    [Fact]
    public void AC5_Advance_on_a_new_CityState_draws_nothing_and_changes_no_value()
    {
        var city = new CityState();
        var before = FireClock.Everything(city);
        var draws = new FireClock.Draws();

        new CitySimulation(draws).Advance(city, 7.5);

        Assert.Equal("", draws.Shown);
        Assert.Equal(before, FireClock.Everything(city));
    }

    /// <summary>AC-5: "every existing month-step test gives its expected values": with no incident, Advance before each Step changes no Step's result.</summary>
    [Fact]
    public void AC5_with_no_incident_months_with_Advance_give_the_same_city_as_Steps_alone()
    {
        var advanced = Busy();
        var stepped = Busy();
        var advancedSimulation = new CitySimulation(new SeededRandom(7));
        var steppedSimulation = new CitySimulation(new SeededRandom(7));

        for (var month = 1; month <= 3; month++)
        {
            advancedSimulation.Advance(advanced, 3.3);
            advancedSimulation.Advance(advanced, 7.9);
            advancedSimulation.Step(Utility.OrderConsumption(advanced));
            steppedSimulation.Step(Utility.OrderConsumption(stepped));

            Assert.True(FireClock.Everything(stepped) == FireClock.Everything(advanced), $"After month {month} the city that was advanced differs from the one only stepped.");
        }
    }

    // ---- Section A edges ----

    [Fact]
    public void A_Advance_of_a_null_city_throws_ArgumentNullException()
        => Assert.Throws<ArgumentNullException>(() => FireClock.Simulation().Advance(null!, 1.0));

    /// <summary>
    /// A2: "a Step that comes early never gives the next month an early first tick": the ticks Step runs take their time
    /// out of the store (never below 0), so the 0.2 s left after Advance(1.2) do not carry on.
    /// </summary>
    [Fact]
    public void A2_the_ticks_an_early_Step_runs_take_their_time_out_of_the_store()
    {
        var city = FireClock.CityT();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 0, 0, 1);

        simulation.Advance(city, 1.2);
        simulation.Step(city);
        Assert.Equal("1@(0, 0) stage 3", FireClock.Incidents(city));

        simulation.Advance(city, 1.9); // 3 ticks: the timer is at 3.5 s of 4
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));

        simulation.Advance(city, 0.1);
        Assert.Equal("0 1", $"{EmergencyScript.Reads(city, "incidents")} {EmergencyScript.Reads(city, "houses_lost")}");
    }

    /// <summary>A2: time beyond the month's 20 ticks waits in the store across several Steps, 20 ticks a month at most.</summary>
    [Fact]
    public void A2_a_long_Advance_runs_20_ticks_and_the_rest_waits_for_the_next_months()
    {
        var city = FireClock.CityT();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 0, 0, 1);

        simulation.Advance(city, 25.0); // 20 ticks, 15 s wait
        Assert.Equal("1@(0, 0) stage 3", FireClock.Incidents(city));

        simulation.Step(city);
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));

        simulation.Advance(city, 0.5); // the 15.5 s in the store run 20 ticks of the new month: the house burns down after 4
        Assert.Equal("0 1", $"{EmergencyScript.Reads(city, "incidents")} {EmergencyScript.Reads(city, "houses_lost")}");
    }

    /// <summary>
    /// A4: "Within Step, the month's last ticks (and their draws) come before the month step's health draws." With no
    /// Advance, the Step's 20 ticks grow the fire twice (4 spreading draws of 1 to 100 each time), then M2 draws.
    /// </summary>
    [Fact]
    public void A4_the_Steps_ticks_draw_before_the_health_draws()
    {
        var city = FireClock.CityT();
        var draws = new FireClock.Draws();
        FireClock.Fire(city, 0, 0, 1);

        new CitySimulation(draws).Step(city);

        var spreading = draws.Asked.TakeWhile(draw => draw == (1, 100)).Count();
        Assert.True(spreading == 8, $"The Step drew {draws.Shown}; expected 8 spreading draws (1, 100) first.");
        // Restated by spec 049 (B7) and spec 052 (B6): with chance events on, Q3's and I2's draws (1 to 100) end the Step.
        // Changed by spec 057 (its note for the qa-agent): City T now has chance events off (EmergencyScript.CityF), so the
        // Step asks no chance fire draw, no Q3 draw and no I2 draw: after the 8 spreading draws come the health draws alone.
        // The order with chance events on (fire draws first, then M2, Q3 and I2) is spec 057 AC-6.
        Assert.True(draws.Asked.Count > 8 && draws.Asked.Skip(8).All(draw => draw != (1, 100)) && draws.Asked[8] == (1, 5),
            $"The Step drew {draws.Shown}; expected the health draws, starting with the demand (1, 5), after the 8 spreading draws, and no more draws from 1 to 100.");
    }

    /// <summary>
    /// A6: frame times that sum a hair short of 4 clock seconds still run the eighth tick; a frame less runs 7.
    /// </summary>
    [Theory]
    [InlineData(240, 1.0 / 60)]
    [InlineData(40, 0.1)]
    [InlineData(80, 0.05)]
    [InlineData(400, 0.01)]
    public void A6_time_thresholds_have_a_tolerance_of_1e9_clock_seconds(int frames, double frame)
    {
        var city = FireClock.CityT();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 0, 0, 1);

        for (var i = 0; i < frames - 1; i++)
        {
            simulation.Advance(city, frame);
        }

        Assert.Equal("1", FireClock.Stage(city, 1));
        simulation.Advance(city, frame);
        Assert.Equal("2", FireClock.Stage(city, 1));
    }

    /// <summary>A6: "3.9 − 3.5 + 0.1" and a month split at its boundary, as the clock bar raises it, run exactly 20 ticks.</summary>
    [Fact]
    public void A6_a_month_of_frames_of_one_sixtieth_runs_20_ticks_and_the_Step_none()
    {
        var city = FireClock.CityT();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 0, 0, 1);

        for (var i = 0; i < 600; i++)
        {
            simulation.Advance(city, 1.0 / 60);
        }

        simulation.Step(city);
        simulation.Advance(city, 1.5);
        Assert.Equal("1@(0, 0) stage 3", FireClock.Incidents(city));
        simulation.Advance(city, 0.5);
        Assert.Equal("0", EmergencyScript.Reads(city, "incidents"));
    }
}

/// <summary>Spec 042 "Spreading" (AC-6, AC-7) and section C1.</summary>
public class EmergencyClockSpreadingTests
{
    [Fact]
    public void AC6_a_draw_of_20_sets_the_first_neighbour_on_fire_and_21_does_not()
    {
        var city = FireClock.CityT();
        var simulation = FireClock.Simulation(new FireClock.Draws(20, 21, 100, 100));
        FireClock.Fire(city, 0, 0, 1);

        simulation.Advance(city, 4.0);
        Assert.Equal("2", EmergencyScript.Reads(city, "incidents"));
        Assert.Equal("1@(0, 0) stage 2 2@(1, 0) stage 1", FireClock.Incidents(city));
        EmergencyScript.Run(city, "042 AC-6", "print(Emergency.incident_id(1))").ShouldSucceedPrinting("2");

        simulation.Advance(city, 4.0);
        Assert.Equal("1@(0, 0) stage 3 2@(1, 0) stage 2", FireClock.Incidents(city));
        Assert.Equal("2", EmergencyScript.Reads(city, "incidents"));
    }

    /// <summary>B4: "a fire started during a tick begins burning at the next tick": the fire that caught at 4 s grows at 8 s, not at 7.5 s.</summary>
    [Fact]
    public void AC6_B4_a_fire_that_catches_during_a_tick_begins_burning_at_the_next_tick()
    {
        var city = FireClock.CityT();
        var simulation = FireClock.Simulation(new FireClock.Draws(20));
        FireClock.Fire(city, 0, 0, 1);
        simulation.Advance(city, 4.0);
        Assert.Equal("1@(0, 0) stage 2 2@(1, 0) stage 1", FireClock.Incidents(city));

        simulation.Advance(city, 3.5);
        Assert.Equal("1", FireClock.Stage(city, 2));

        simulation.Advance(city, 0.5);
        Assert.Equal("2", FireClock.Stage(city, 2));
    }

    /// <summary>
    /// B4 and C1: fires are handled in id order, and a house that caught fire earlier in the tick is already on fire, so it
    /// draws nothing again. Fires 1 on (0, 0) and 2 on (1, 1) grow in the same tick; fire 1 draws first, and its first
    /// draw (20) sets (1, 0) on fire as fire 3; fire 2 then draws for (2, 1) and (0, 1) only ((1, 2) is empty, (1, 0) burns).
    /// </summary>
    [Fact]
    public void AC6_C1_fires_grow_in_id_order_and_a_house_already_on_fire_draws_nothing()
    {
        var city = FireClock.CityT();
        var draws = new FireClock.Draws(20);
        var simulation = FireClock.Simulation(draws);
        FireClock.Fire(city, 0, 0, 1);
        FireClock.Fire(city, 1, 1, 2);

        simulation.Advance(city, 4.0);

        Assert.Equal("1@(0, 0) stage 2 2@(1, 1) stage 2 3@(1, 0) stage 1", FireClock.Incidents(city));
        Assert.Equal(6, draws.Asked.Count);
    }

    [Fact]
    public void AC7_only_neighbouring_houses_draw_the_fire_on_minus1_2_draws_twice()
    {
        var city = FireClock.CityT();
        var draws = new FireClock.Draws();
        var simulation = FireClock.Simulation(draws);
        FireClock.Fire(city, -1, 2, 1);

        simulation.Advance(city, 4.0);

        Assert.Equal("(1, 100) (1, 100)", draws.Shown);
        Assert.Equal("1@(-1, 2) stage 2", FireClock.Incidents(city));
    }

    /// <summary>
    /// C1: "Cells ... with a building other than a house draw nothing." A fire on (0, 2) next to the fire station on (1, 2)
    /// (no crew, so no truck): only (-1, 2) and (0, 1) draw; (0, 3) is empty.
    /// </summary>
    [Fact]
    public void AC7_C1_a_neighbouring_fire_station_draws_nothing()
    {
        var city = FireClock.CityT(city => city.Emergency.BuildingCount = 1);
        Assert.Contains(city.Grid.Buildings, building => building.Type == BuildingType.FireStation && building.Cell == new GridCell(1, 2));
        var draws = new FireClock.Draws();
        var simulation = FireClock.Simulation(draws);
        FireClock.Fire(city, 0, 2, 1);

        simulation.Advance(city, 4.0);

        Assert.Equal("(1, 100) (1, 100)", draws.Shown);
    }

    /// <summary>C1: "Cells outside the grid ... draw nothing": a fire on the edge cell (20, 0) of a grid full of houses draws 3 times.</summary>
    [Fact]
    public void AC7_C1_a_cell_outside_the_grid_draws_nothing()
    {
        // Changed by spec 057 (its note for the qa-agent): chance events off, so the ticks ask only the spreading draws.
        var city = EmergencyScript.City(people: 100, houses: CityGrid.DefaultSize * CityGrid.DefaultSize, more: city =>
        {
            city.Emergency.Capacity = 100;
            city.ChanceEventsOn = false;
        });
        city.Grid.Sync(city);
        Assert.True(city.Grid.Buildings.Count == CityGrid.DefaultSize * CityGrid.DefaultSize, "Setup: the grid is not full of houses.");
        var draws = new FireClock.Draws();
        var simulation = FireClock.Simulation(draws);
        FireClock.Fire(city, 20, 0, 1);

        simulation.Advance(city, 4.0);

        Assert.Equal("(1, 100) (1, 100) (1, 100)", draws.Shown);
    }

    /// <summary>C1: "as with StartFire, with the next id": a fire set by spreading gets a truck from the dispatch check like any other.</summary>
    [Fact]
    public void AC6_C1_a_fire_that_spread_gets_a_free_crewed_truck()
    {
        var city = FireClock.CityTCrewed(capacity: 0);
        var simulation = FireClock.Simulation(new FireClock.Draws(20));
        FireClock.Fire(city, 0, 0, 1);
        simulation.Advance(city, 4.0);
        Assert.Equal("1@(0, 0) stage 2 2@(1, 0) stage 1", FireClock.Incidents(city));

        city.Emergency.Capacity = 100;
        simulation.Advance(city, 0.5);

        Assert.Equal("1@(0, 0) stage 2 truck 2@(1, 0) stage 1 truck", FireClock.Incidents(city));
    }

    /// <summary>
    /// Verify pass: B4 "Fires are handled in id order", not in the order trucks are sent. The fires of
    /// AC6_C1_fires_grow_in_id_order... with fire 2 prioritized: fire 1 still grows first, so (1, 0) catches from it (draw
    /// 20) and fire 2 then finds (1, 0) on fire. In dispatch order, fire 2 would grow first and set (2, 1) on fire instead.
    /// </summary>
    [Fact]
    public void B4_fires_grow_in_id_order_even_when_the_dispatch_order_differs()
    {
        var city = FireClock.CityT();
        var draws = new FireClock.Draws(20);
        var simulation = FireClock.Simulation(draws);
        FireClock.Fire(city, 0, 0, 1);
        FireClock.Fire(city, 1, 1, 2);
        EmergencyScript.Run(city, "042 B4 prioritize", "Emergency.prioritize(2)", "print(Emergency.incident_id(0))")
            .ShouldSucceedPrinting("2");

        simulation.Advance(city, 4.0);

        Assert.Equal("2@(1, 1) stage 2 1@(0, 0) stage 2 3@(1, 0) stage 1", FireClock.Incidents(city));
        Assert.Equal(6, draws.Asked.Count);
    }
}

/// <summary>Spec 042 "Trucks" (AC-8 to AC-14) and section B.</summary>
public class EmergencyClockTruckTests
{
    [Fact]
    public void AC8_a_truck_from_2_cells_away_arrives_after_1_second_and_puts_a_stage_1_fire_out_2_seconds_later()
    {
        var city = FireClock.CityTCrewed();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 1, 0, 1);
        Assert.Equal("1", EmergencyScript.Reads(city, "trucks_busy"));

        simulation.Advance(city, 2.5);
        Assert.Equal("1@(1, 0) stage 1 truck", FireClock.Incidents(city));
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));

        simulation.Advance(city, 0.5);
        Assert.Equal("incidents 0 fires 0 fires_put_out 1 houses_lost 0 trucks_busy 0", FireClock.Counts(city));
        Assert.Contains(city.Grid.Buildings, building => building.Type == BuildingType.Housing && building.Cell == new GridCell(1, 0));
        Assert.Equal(20, city.Housing.BuildingCount);
    }

    /// <summary>
    /// B: "A truck is free again the moment its incident ends: it does not drive back", and its next trip is counted from
    /// its station: to (0, 0) it takes 1.06 s from (1, 2), not 0.75 s from (1, 0), so the second fire is out at 6.5 s.
    /// One crewed truck only (StaffCount 3), so the second fire gets the truck that put the first out.
    /// </summary>
    [Fact]
    public void AC8_B_a_freed_truck_takes_its_next_trip_from_its_station()
    {
        var city = FireClock.CityT(city =>
        {
            city.Emergency.BuildingCount = 1;
            city.Emergency.StaffCount = 3;
        });
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 1, 0, 1);
        simulation.Advance(city, 3.0);
        Assert.Equal("0", EmergencyScript.Reads(city, "incidents"));

        FireClock.Fire(city, 0, 0, 2);
        Assert.Equal("2@(0, 0) stage 1 truck", FireClock.Incidents(city));

        simulation.Advance(city, 3.0);
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));
        simulation.Advance(city, 0.5);
        Assert.Equal("0 2", $"{EmergencyScript.Reads(city, "incidents")} {EmergencyScript.Reads(city, "fires_put_out")}");
    }

    /// <summary>AC-8 and B: a script reads the fire being fought, then put out (incident_stage 0 and incident_has_truck false once over).</summary>
    [Fact]
    public void AC8_a_script_reads_the_fire_while_it_is_fought_and_after_it_is_out()
    {
        var city = FireClock.CityTCrewed();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 1, 0, 1);

        simulation.Advance(city, 2.5);
        EmergencyScript.Run(city, "042 AC-8 fought",
                "print(Emergency.incidents, Emergency.incident_stage(1), Emergency.incident_has_truck(1), Emergency.trucks_busy)")
            .ShouldSucceedPrinting("1 1 true 1");

        simulation.Advance(city, 0.5);
        EmergencyScript.Run(city, "042 AC-8 out",
                "print(Emergency.incidents, Emergency.incident_stage(1), Emergency.incident_has_truck(1), Emergency.fires_put_out, Emergency.trucks_busy)")
            .ShouldSucceedPrinting("0 0 false 1 0");
    }

    [Fact]
    public void AC9_at_half_capacity_the_fight_takes_twice_as_long()
    {
        var city = FireClock.CityTCrewed(capacity: 50);
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 1, 0, 1);

        simulation.Advance(city, 4.5);
        Assert.Equal("1@(1, 0) stage 1 truck", FireClock.Incidents(city));

        simulation.Advance(city, 0.5);
        Assert.Equal("incidents 0 fires 0 fires_put_out 1 houses_lost 0 trucks_busy 0", FireClock.Counts(city));
    }

    [Fact]
    public void AC10_at_capacity_0_the_truck_arrives_but_does_not_fight_and_the_fire_keeps_growing()
    {
        var city = FireClock.CityTCrewed();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 1, 0, 1);
        city.Emergency.Capacity = 0;

        simulation.Advance(city, 4.0);

        Assert.Equal("1@(1, 0) stage 2 truck", FireClock.Incidents(city));
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));
    }

    [Fact]
    public void AC11_a_crew_hired_late_reaches_a_stage_2_fire_and_needs_4_seconds_to_put_it_out()
    {
        var city = FireClock.CityT(city => city.Emergency.BuildingCount = 1);
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 0, 0, 1);

        simulation.Advance(city, 4.0);
        Assert.Equal("1@(0, 0) stage 2", FireClock.Incidents(city));

        EmergencyScript.Run(city, "042 AC-11",
                "for i in range(0, 6):",
                "    Emergency.hire_staff()",
                "print(Emergency.incident_has_truck(1))")
            .ShouldSucceedPrinting("true");

        simulation.Advance(city, 5.0);
        Assert.Equal("1@(0, 0) stage 2 truck", FireClock.Incidents(city));

        simulation.Advance(city, 0.5);
        Assert.Equal("incidents 0 fires 0 fires_put_out 1 houses_lost 0 trucks_busy 0", FireClock.Counts(city));
    }

    /// <summary>AC-12: 100 people, 20 houses, 2 fire stations synced onto (1, 2) and (-2, -2), Capacity 100, StaffCount <paramref name="firefighters"/>.</summary>
    private static CityState TwoStations(int firefighters)
    {
        var city = EmergencyScript.CityF(city =>
        {
            city.Emergency.BuildingCount = 2;
            city.Emergency.StaffCount = firefighters;
            city.Emergency.Capacity = 100;
        });
        var stations = city.Grid.Buildings.Where(building => building.Type == BuildingType.FireStation).Select(building => building.Cell).ToArray();
        Assert.True(stations.SequenceEqual([new GridCell(1, 2), new GridCell(-2, -2)]), $"Setup: the fire stations stand on {string.Join(", ", stations)}; expected (1, 2) then (-2, -2).");
        return city;
    }

    [Fact]
    public void AC12_the_truck_comes_from_the_nearest_station_with_a_free_crewed_truck()
    {
        var city = TwoStations(firefighters: 12);
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, -1, -1, 1);

        simulation.Advance(city, 3.0);

        Assert.Equal("incidents 0 fires 0 fires_put_out 1 houses_lost 0 trucks_busy 0", FireClock.Counts(city));
    }

    [Fact]
    public void AC12_with_6_firefighters_only_the_first_stations_trucks_are_crewed_and_the_truck_comes_from_further_away()
    {
        var city = TwoStations(firefighters: 6);
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, -1, -1, 1);

        simulation.Advance(city, 3.0);
        Assert.Equal("1@(-1, -1) stage 1 truck", FireClock.Incidents(city));

        simulation.Advance(city, 0.5);
        Assert.Equal("0", EmergencyScript.Reads(city, "incidents"));
    }

    /// <summary>
    /// B: "Crews go to stations in the order the stations were placed, TrucksPerStation each": with 9 firefighters the first
    /// station has 2 crewed trucks and the second 1. Two fires near (1, 2) take its two trucks; a third near (-2, -2) gets
    /// that station's one truck, which puts it out at 3 s.
    /// </summary>
    [Fact]
    public void AC12_B_crews_fill_the_stations_in_the_order_they_were_placed()
    {
        var city = TwoStations(firefighters: 9);
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 1, 1, 1);
        FireClock.Fire(city, 0, 1, 2);
        FireClock.Fire(city, -1, -1, 3);
        Assert.Equal("3", EmergencyScript.Reads(city, "trucks_busy"));

        simulation.Advance(city, 3.0);

        Assert.Equal("0 3", $"{EmergencyScript.Reads(city, "incidents")} {EmergencyScript.Reads(city, "fires_put_out")}");
    }

    [Fact]
    public void AC13_a_recalled_truck_loses_the_fights_progress_and_the_fire_keeps_its_stage_and_timer()
    {
        var city = FireClock.CityTCrewed();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 1, 0, 1);
        simulation.Advance(city, 2.0);
        city.Emergency.StaffCount = 0;

        simulation.Advance(city, 0.5);
        Assert.Equal("0", EmergencyScript.Reads(city, "trucks_busy"));
        Assert.Equal("1@(1, 0) stage 1", FireClock.Incidents(city));

        simulation.Advance(city, 2.5); // the timer kept its 1 s: 3.5 of 4
        Assert.Equal("1", FireClock.Stage(city, 1));

        simulation.Advance(city, 0.5);
        Assert.Equal("2", FireClock.Stage(city, 1));
    }

    /// <summary>
    /// B1: "loses the fight's progress": after the recall the crew comes back, the truck is sent again at the end of the
    /// next tick and needs the whole 2 seconds of fighting again (out at 6 s, not at 5 s).
    /// </summary>
    [Fact]
    public void AC13_B1_a_truck_sent_again_after_a_recall_starts_the_fight_from_0()
    {
        var city = FireClock.CityTCrewed();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 1, 0, 1);
        simulation.Advance(city, 2.0);
        city.Emergency.StaffCount = 0;
        simulation.Advance(city, 0.5);
        Assert.Equal("1@(1, 0) stage 1", FireClock.Incidents(city));
        city.Emergency.StaffCount = 6;

        simulation.Advance(city, 0.5);
        Assert.Equal("1@(1, 0) stage 1 truck", FireClock.Incidents(city));

        simulation.Advance(city, 2.5);
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));

        simulation.Advance(city, 0.5);
        Assert.Equal("0 1", $"{EmergencyScript.Reads(city, "incidents")} {EmergencyScript.Reads(city, "fires_put_out")}");
    }

    [Fact]
    public void AC14_a_fire_whose_house_is_gone_ends_at_the_next_tick_with_no_damage()
    {
        var city = FireClock.CityT();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, -1, 2, 1);
        city.Housing.BuildingCount = 19;
        city.Grid.Sync(city);

        simulation.Advance(city, 0.5);

        Assert.Equal("incidents 0 fires 0 fires_put_out 0 houses_lost 0 trucks_busy 0", FireClock.Counts(city));
        Assert.Equal(19, city.Housing.BuildingCount);
        Assert.Equal(19, city.Grid.Buildings.Count(building => building.Type == BuildingType.Housing));
    }

    /// <summary>
    /// C2 and B: "The incident ends" when its house burns down, and its truck is free again the moment it ends. Capacity 0
    /// (a self-supplied city with no utility keeps it at 0 through the Step), so the truck arrives but cannot fight.
    /// </summary>
    [Fact]
    public void AC14_C2_a_house_that_burns_down_frees_the_truck_that_stood_by()
    {
        var city = FireClock.CityTCrewed();
        city.Utilities.SelfSupplied = true;
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 1, 0, 1);
        city.Emergency.Capacity = 0;

        simulation.Advance(city, 10.0);
        simulation.Step(city);
        Assert.Equal("0", EmergencyScript.Reads(city, "capacity"));
        simulation.Advance(city, 1.5);
        Assert.Equal("1@(1, 0) stage 3 truck", FireClock.Incidents(city));

        simulation.Advance(city, 0.5);
        Assert.Equal("incidents 0 fires 0 fires_put_out 0 houses_lost 1 trucks_busy 0", FireClock.Counts(city));
    }

    /// <summary>
    /// Verify pass: B "straight-line distance in cells". From (1, 2) to (-1, 0) is sqrt(8) = 2.83 cells, a trip of
    /// 0.5 + 0.25 x 2.83 = 1.21 s: the truck arrives at the third tick (1.5 s) and the fire is out after 4 ticks of fighting,
    /// at 3.5 s. (The largest of the two axis distances, 2, would give a 1-second trip and put the fire out at 3.0 s; the
    /// sum of the two, 4, is ruled out by AC-12.)
    /// </summary>
    [Fact]
    public void B_the_trip_is_measured_in_a_straight_line()
    {
        var city = FireClock.CityTCrewed();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, -1, 0, 1);

        simulation.Advance(city, 3.0);
        Assert.Equal("1@(-1, 0) stage 1 truck", FireClock.Incidents(city));

        simulation.Advance(city, 0.5);
        Assert.Equal("incidents 0 fires 0 fires_put_out 1 houses_lost 0 trucks_busy 0", FireClock.Counts(city));
    }
}

/// <summary>Spec 042 "Happiness" (AC-15, AC-16) and section D.</summary>
/// <summary>
/// Restated by spec 045 (C2, D-096): happiness also subtracts TransportMaxBonus (5) and adds Transport.happiness_bonus;
/// these cities have no transport line, so every happiness here is 5 lower than spec 042 states (90 with no fire).
/// Restated by spec 046 (C2, D-097): happiness also subtracts LeisureMaxBonus (10) and adds Leisure.happiness_bonus; these
/// cities have no leisure place, so every happiness here is 10 lower again (80 with no fire).
/// Changed by spec 055 (B1, B3, E1): the city starts at Population.Happiness 50 set by the host and has no need; the fire
/// penalty lowers the target from 50, and happiness moves half the way to it each Step.
/// </summary>
public class EmergencyClockHappinessTests
{
    /// <summary>AC-15's city: 0 people, 20 houses on the grid, no station, no towers; happiness 50 (spec 055).</summary>
    private static CityState Empty()
    {
        var city = EmergencyScript.City(houses: 20, more: city => city.Population.Happiness = 50);
        city.Grid.Sync(city);
        return city;
    }

    /// <summary>"kept at 0 by the host, which sets Population.Growth to 0 right before every Step".</summary>
    private static void Step(CitySimulation simulation, CityState city)
    {
        city.Population.Growth = 0;
        simulation.Step(city);
    }

    [Fact]
    public void AC15_a_burnt_house_costs_5_points_of_happiness_for_three_month_steps()
    {
        var city = Empty();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 0, 0, 1);

        simulation.Advance(city, 1.0);
        Step(simulation, city);
        Assert.Equal(49, city.Population.Happiness, 3); // changed by spec 055: target 48

        simulation.Advance(city, 2.0);
        Assert.Equal("0 1", $"{EmergencyScript.Reads(city, "incidents")} {EmergencyScript.Reads(city, "houses_lost")}");

        var happiness = new List<double>();
        for (var month = 0; month < 4; month++)
        {
            Step(simulation, city);
            happiness.Add(Math.Round(city.Population.Happiness, 3));
        }

        // Changed by spec 055: targets 45, 45, 45, then 50, from 49.
        Assert.Equal([47.0, 46.0, 45.5, 47.75], happiness);
    }

    [Fact]
    public void AC16_burning_fires_and_lost_houses_share_the_cap_of_20()
    {
        var city = Empty();
        var simulation = FireClock.Simulation();
        var id = 1;
        foreach (var (x, z) in new[] { (0, 0), (0, -1), (-1, 0), (1, 0), (0, 1) })
        {
            FireClock.Fire(city, x, z, id++);
        }

        simulation.Advance(city, 1.0);
        Step(simulation, city);
        Assert.Equal(45, city.Population.Happiness, 3); // changed by spec 055: target 50 − 10
        simulation.Advance(city, 2.0);
        Assert.Equal("0 5", $"{EmergencyScript.Reads(city, "incidents")} {EmergencyScript.Reads(city, "houses_lost")}");
        FireClock.Fire(city, 1, 1, 6);

        Step(simulation, city);

        Assert.Equal(37.5, city.Population.Happiness, 3); // changed by spec 055: target 50 − min(20, 25 + 2) = 30, from 45
        Assert.Equal("1", EmergencyScript.Reads(city, "fires"));
    }

    /// <summary>D1: burning fires and recent losses add up below the cap: 1 fire burning and 1 house lost cost 2 + 5.</summary>
    [Fact]
    public void AC16_D1_one_fire_burning_and_one_house_lost_cost_7_points()
    {
        var city = Empty();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 0, 0, 1);
        simulation.Advance(city, 1.0);
        Step(simulation, city);
        simulation.Advance(city, 2.0);
        Assert.Equal("1", EmergencyScript.Reads(city, "houses_lost"));
        FireClock.Fire(city, 1, 1, 2);

        Step(simulation, city);

        Assert.Equal(46, city.Population.Happiness, 3); // changed by spec 055: 49, then target 50 − 7 = 43
    }

    /// <summary>D3: item F puts the month's houses_lost into the history before it resets it, so a value the host set counts too.</summary>
    [Fact]
    public void AC16_D3_item_F_keeps_the_months_houses_lost_in_the_history_for_three_month_steps()
    {
        var city = Empty();
        var simulation = FireClock.Simulation();
        city.Emergency.HousesLost = 2;

        var happiness = new List<double>();
        for (var month = 0; month < 4; month++)
        {
            Step(simulation, city);
            happiness.Add(Math.Round(city.Population.Happiness, 3));
        }

        Assert.Equal([45.0, 42.5, 41.25, 45.625], happiness); // changed by spec 055: targets 40, 40, 40, then 50, from 50
    }
}

/// <summary>Spec 042 "Scripts" (AC-17, AC-18) and the descriptions of the note of 2026-11-27 (AC-21).</summary>
public class EmergencyClockScriptTests
{
    private static RunOutcome PrintCounts(CityState city, string label)
        => Script.Run(
            Script.Listing("import Emergency", "import Housing", "print(Emergency.fires, Emergency.houses_lost, Housing.building_count)"),
            City.Options(city),
            label);

    [Fact]
    public void AC17_a_script_reads_the_fire_then_the_lost_house()
    {
        var city = FireClock.CityT();
        var simulation = FireClock.Simulation();
        FireClock.Fire(city, 0, 0, 1);
        PrintCounts(city, "042 AC-17 before").ShouldSucceedPrinting("1 0 20");

        simulation.Advance(city, 1.0);
        simulation.Step(city);
        simulation.Advance(city, 2.0);

        PrintCounts(city, "042 AC-17 after").ShouldSucceedPrinting("0 1 19");
    }

    public static TheoryData<string, double> TableE() => new()
    {
        { "EmergencyTick", 0.5 },
        { "FireStageSeconds", 4 },
        { "FireMaxStage", 3 },
        { "FireSpreadChance", 20 },
        { "FireTurnoutSeconds", 0.5 },
        { "FireTruckSecondsPerCell", 0.25 },
        { "FireFightSeconds", 2 },
        { "HouseLostPenalty", 5 },
        { "HouseLossMonths", 3 },
    };

    [Theory]
    [MemberData(nameof(TableE))]
    public void AC18_Tuning_has_the_constant_with_the_value_of_table_E(string name, double value)
        => Assert.Equal(value, FireClock.Constant(name, value));

    [Theory]
    [InlineData("", "The city's fire service: fire stations with crewed fire trucks. A fire left to burn grows and destroys its house.")]
    [InlineData("incident_stage", "How big a fire is, from 1 to 3. Returns 0 if the emergency is over.")]
    public void AC21_Describe_returns_the_new_texts_of_Emergency_and_incident_stage(string member, string text)
    {
        var actual = EmergencyScript.Safe(() => member == "" ? CityModules.Describe("Emergency") : CityModules.Describe("Emergency", member));

        Assert.Equal(text, actual);
        Assert.True(text.Length <= 120, $"The spec's text has {text.Length} characters; spec 009 allows 120.");
    }
}
