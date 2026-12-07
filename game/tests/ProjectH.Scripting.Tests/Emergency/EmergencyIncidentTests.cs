using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Emergency;

/// <summary>
/// Spec 041 "Incidents" (AC-7 to AC-9; AC-10 is replaced by spec 042's AC-1 to AC-4), "Sending trucks and the priority order" (AC-11 to AC-15) and the edges AC-29 and
/// AC-32, with the rules of sections B to D they rest on, on the public contract: <see cref="CitySimulation.StartFire"/>,
/// <see cref="EmergencyState.ActiveIncidents"/> and the script methods of the Emergency module.
///
/// City F (the spec's): 100 people, 20 houses placed on the city's grid with CityGrid.Sync (no districts), nothing else,
/// and a random source that answers every draw with its upper limit (<see cref="HighestRandom"/>, used by every Step here).
/// City F crewed: plus 1 fire station (on (1, 2) after Sync), StaffCount 6 and Capacity 100 set by the host
/// (<see cref="EmergencyScript.CityFCrewed"/>). "Enough utility" for City F crewed is 25 (20 houses + 5).
///
/// C1, as these tests read it: the dispatch check runs right after the host starts a fire, right before and right after
/// every Emergency method, and at the month step (item F); reading a variable runs none. Within one print line the
/// arguments are read left to right, so a value read after a method call on the same line sees what the call did.
/// </summary>
public class EmergencyIncidentTests
{
    private sealed class HighestRandom : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => maxInclusive;
    }

    private static CityState Step(CityState city)
    {
        new CitySimulation(new HighestRandom()).Step(city);
        return city;
    }

    private static string Cells(CityState city)
        => EmergencyScript.Safe(() => string.Join(" ", city.Emergency.ActiveIncidents.Select(incident => $"{incident.Id}:{incident.Kind}@({incident.X}, {incident.Z}) stage {incident.Stage}")));

    // ---- AC-7: starting fires ----

    [Fact]
    public void AC7_StartFire_returns_1_then_2_then_0_for_a_house_on_fire_and_0_for_an_empty_cell()
    {
        var city = EmergencyScript.CityF();

        var ids = new[]
        {
            EmergencyScript.Fire(city, 0, 0),
            EmergencyScript.Fire(city, 0, -1),
            EmergencyScript.Fire(city, 0, 0),
            EmergencyScript.Fire(city, 5, 5),
        };

        Assert.Equal([1, 2, 0, 0], ids);
        Assert.Equal("2 2", $"{EmergencyScript.Reads(city, "incidents")} {EmergencyScript.Reads(city, "fires")}");
        Assert.Equal("1 2", EmergencyScript.Order(city));
    }

    [Fact]
    public void AC7_StartFire_on_the_cell_of_a_fire_station_returns_0()
    {
        var city = EmergencyScript.CityF(city => city.Emergency.BuildingCount = 1);
        Assert.Contains(city.Grid.Buildings, building => building.Type == BuildingType.FireStation && building.Cell == new GridCell(1, 2));

        Assert.Equal(0, EmergencyScript.Fire(city, 1, 2));
        Assert.Equal("0", EmergencyScript.Reads(city, "incidents"));
    }

    /// <summary>B2: "0 and changes nothing when the cell holds no house": not a hospital either, nor a cell outside the grid.</summary>
    [Fact]
    public void AC7_B2_StartFire_on_another_building_or_outside_the_grid_returns_0_and_changes_nothing()
    {
        var city = EmergencyScript.CityF(city => city.Health.BuildingCount = 1);
        Assert.Contains(city.Grid.Buildings, building => building.Type == BuildingType.Health && building.Cell == new GridCell(1, 2));

        var ids = new[] { EmergencyScript.Fire(city, 1, 2), EmergencyScript.Fire(city, 21, 0), EmergencyScript.Fire(city, 0, -500) };

        Assert.Equal([0, 0, 0], ids);
        Assert.Equal("", EmergencyScript.Order(city));
        Assert.Equal(1, EmergencyScript.Fire(city, 0, 0));
    }

    /// <summary>B2: "It reads the city's grid as last synced and does not sync it."</summary>
    [Fact]
    public void AC7_B2_StartFire_reads_the_grid_as_last_synced_and_does_not_sync_it()
    {
        var city = EmergencyScript.CityF();
        city.Housing.BuildingCount = 21; // the 21st house would go on (1, 2), but the grid is not synced

        Assert.Equal(0, EmergencyScript.Fire(city, 1, 2));
        Assert.Equal(20, city.Grid.PlacedCount(BuildingType.Housing));

        city.Housing.BuildingCount = 19; // the house on (-1, 2) would go, but the grid still holds it
        Assert.Equal(1, EmergencyScript.Fire(city, -1, 2));
        Assert.Equal(20, city.Grid.PlacedCount(BuildingType.Housing));
        Assert.Equal("1", EmergencyScript.Reads(city, "incidents"));
    }

    // ---- AC-8: reading incidents ----

    [Fact]
    public void AC8_a_script_reads_the_three_fires_one_at_a_time()
    {
        var city = EmergencyScript.CityF();
        EmergencyScript.ThreeFires(city);

        EmergencyScript.Run(city, "AC-8",
                "print(Emergency.incident_id(0), Emergency.incident_id(1), Emergency.incident_id(2), Emergency.incident_id(3), Emergency.incident_id(-1))",
                "print(Emergency.incident_stage(2), Emergency.incident_stage(4), Emergency.incident_stage(0))",
                "print(Emergency.incident_has_truck(1), Emergency.incident_has_truck(9))")
            .ShouldSucceedPrinting("1 2 3 0 0", "1 0 0", "false false");
    }

    [Fact]
    public void AC8_ActiveIncidents_holds_them_in_order_with_their_cells_and_kind_Fire()
    {
        var city = EmergencyScript.CityF();
        EmergencyScript.ThreeFires(city);

        Assert.Equal("1:Fire@(0, 0) stage 1 2:Fire@(0, -1) stage 1 3:Fire@(-1, 0) stage 1", Cells(city));
        Assert.Equal("", EmergencyScript.WithTruck(city));
    }

    // ---- AC-9: gone, and ids are never reused ----

    [Fact]
    public void AC9_a_fire_whose_house_is_gone_ends_at_the_Step_and_its_id_is_not_reused()
    {
        var city = EmergencyScript.CityF();
        Assert.Equal(1, EmergencyScript.Fire(city, -1, 2));
        city.Housing.BuildingCount = 19;
        city.Grid.Sync(city);
        Assert.DoesNotContain(city.Grid.Buildings, building => building.Cell == new GridCell(-1, 2));

        Step(city);

        Assert.Equal("0", EmergencyScript.Reads(city, "incidents"));
        Assert.Equal("", EmergencyScript.Order(city));
        Assert.Equal(2, EmergencyScript.Fire(city, 0, 0));
    }

    /// <summary>C1 step 1: "ends with no damage": the houses and the counts of fires put out and houses lost stay as they were.</summary>
    [Fact]
    public void AC9_C1_a_gone_incident_ends_with_no_damage()
    {
        var city = EmergencyScript.CityF();
        Assert.Equal(1, EmergencyScript.Fire(city, -1, 2));
        city.Housing.BuildingCount = 19;
        city.Grid.Sync(city);

        EmergencyScript.Run(city, "C1 gone", "print(Emergency.incident_stage(1), Emergency.incidents, Emergency.fires_put_out, Emergency.houses_lost)")
            .ShouldSucceedPrinting("0 0 0 0");

        Assert.Equal(19, city.Housing.BuildingCount);
    }

    // ---- AC-10: removed by spec 042 ----
    // "Fires stay as they are" is wrong by design since spec 042 puts fires on the clock: a Step now runs the month's
    // ticks, so the fire grows and burns down. Spec 042's AC-1 to AC-4 (EmergencyClockTimeTests) replace it.

    // ---- AC-11: trucks go out by themselves ----

    [Fact]
    public void AC11_with_two_crewed_trucks_the_first_two_fires_get_a_truck_and_the_third_waits()
    {
        var city = EmergencyScript.CityFCrewed();
        EmergencyScript.ThreeFires(city);

        Assert.Equal("2", EmergencyScript.Reads(city, "trucks_busy"));
        Assert.Equal("1 2", EmergencyScript.WithTruck(city));
        EmergencyScript.Run(city, "AC-11",
                "print(Emergency.trucks_busy, Emergency.incident_has_truck(1), Emergency.incident_has_truck(2), Emergency.incident_has_truck(3))")
            .ShouldSucceedPrinting("2 true true false");
    }

    /// <summary>C1: "right after the host starts a fire": the first fire gets a truck at once, before any method or Step.</summary>
    [Fact]
    public void AC11_C1_a_fire_started_by_the_host_gets_a_free_truck_at_once()
    {
        var city = EmergencyScript.CityFCrewed();

        Assert.Equal(1, EmergencyScript.Fire(city, 0, 0));

        Assert.Equal("1", EmergencyScript.WithTruck(city));
        Assert.Equal("1", EmergencyScript.Reads(city, "trucks_busy"));
    }

    /// <summary>
    /// C3: a truck stays with its incident; a fire started later does not take it away. Restated by spec 042: Steps now run
    /// the month's ticks and the crews put the fires out, so the incidents are kept on the clock for one second (the trucks
    /// are on their way or have just arrived) and a fourth fire is started then.
    /// </summary>
    [Fact]
    public void AC11_C3_a_sent_truck_stays_with_its_incident_while_later_fires_wait()
    {
        var city = EmergencyScript.CityFCrewed();
        EmergencyScript.ThreeFires(city);

        new CitySimulation(new HighestRandom()).Advance(city, 1.0);
        Assert.Equal(4, EmergencyScript.Fire(city, 1, 0));

        Assert.Equal("1 2", EmergencyScript.WithTruck(city));
        Assert.Equal("1 2 3 4", EmergencyScript.Order(city));
    }

    // ---- AC-12: the priority order ----

    [Fact]
    public void AC12_prioritize_puts_incidents_first_and_hired_crews_follow_the_order()
    {
        var city = EmergencyScript.CityF(city =>
        {
            city.Emergency.BuildingCount = 1;
            city.Emergency.Capacity = 100;
        });
        EmergencyScript.ThreeFires(city);

        EmergencyScript.Run(city, "AC-12",
                "print(Emergency.prioritize(3), Emergency.prioritize(2), Emergency.incident_id(0), Emergency.incident_id(1), Emergency.incident_id(2))",
                "print(Emergency.prioritize(9), Emergency.incident_id(0), Emergency.incident_id(1), Emergency.incident_id(2))",
                "for i in range(0, 3):",
                "    Emergency.hire_staff()",
                "print(Emergency.incident_has_truck(1), Emergency.incident_has_truck(2), Emergency.incident_has_truck(3), Emergency.trucks_busy)",
                "for i in range(0, 3):",
                "    Emergency.hire_staff()",
                "print(Emergency.incident_has_truck(1), Emergency.incident_has_truck(2), Emergency.incident_has_truck(3), Emergency.trucks_busy)",
                "print(Emergency.prioritize(1), Emergency.incident_id(0), Emergency.incident_id(1), Emergency.incident_id(2), Emergency.incident_has_truck(1))")
            .ShouldSucceedPrinting("true true 2 3 1", "false 2 3 1", "false true false 1", "false true true 2", "true 1 2 3 false");

        Assert.Equal("1 2 3", EmergencyScript.Order(city));
        Assert.Equal("2 3", EmergencyScript.WithTruck(city));
        Assert.Equal(6, city.Emergency.StaffCount);
    }

    /// <summary>D2: "calling it again on the same id moves it to the front again".</summary>
    [Fact]
    public void AC12_D2_prioritize_again_moves_the_incident_to_the_front_again()
    {
        var city = EmergencyScript.CityF();
        EmergencyScript.ThreeFires(city);

        EmergencyScript.Run(city, "D2 again",
                "print(Emergency.prioritize(3), Emergency.prioritize(2), Emergency.prioritize(3))",
                "print(Emergency.incident_id(0), Emergency.incident_id(1), Emergency.incident_id(2))")
            .ShouldSucceedPrinting("true true true", "3 2 1");

        Assert.Equal("3 2 1", EmergencyScript.Order(city));
    }

    /// <summary>D1: "the incidents the code has prioritised ... then the others, oldest first"; B2: "a new fire ... comes last in the default order".</summary>
    [Fact]
    public void AC12_D1_a_new_fire_comes_after_the_prioritised_ones_and_after_the_older_ones()
    {
        var city = EmergencyScript.CityF();
        EmergencyScript.ThreeFires(city);
        EmergencyScript.Run(city, "D1 prioritize 2", "print(Emergency.prioritize(2))").ShouldSucceedPrinting("true");

        Assert.Equal(4, EmergencyScript.Fire(city, 1, 0));

        Assert.Equal("2 1 3 4", EmergencyScript.Order(city));
    }

    /// <summary>D2: "If no active incident has that id ... it returns false and changes nothing; this is not an error."</summary>
    [Fact]
    public void AC12_D2_prioritize_of_an_ended_incident_returns_false_and_changes_nothing()
    {
        var city = EmergencyScript.CityF();
        Assert.Equal(1, EmergencyScript.Fire(city, -1, 2));
        Assert.Equal(2, EmergencyScript.Fire(city, 0, 0));
        Assert.Equal(3, EmergencyScript.Fire(city, 0, -1));
        city.Housing.BuildingCount = 19;
        city.Grid.Sync(city);
        Step(Utility.OrderConsumption(city));
        Assert.Equal("2 3", EmergencyScript.Order(city));

        EmergencyScript.Run(city, "D2 ended", "print(Emergency.prioritize(1), Emergency.incident_id(0), Emergency.incident_id(1))")
            .ShouldSucceedPrinting("false 2 3");
    }

    /// <summary>C1 step 3: "one truck per incident": more free crewed trucks than incidents leave the extra trucks free.</summary>
    [Fact]
    public void AC12_C1_one_truck_per_incident()
    {
        var city = EmergencyScript.CityFCrewed();
        Assert.Equal(1, EmergencyScript.Fire(city, 0, 0));

        Assert.Equal("1", EmergencyScript.Reads(city, "trucks_busy"));
        Assert.Equal("2", EmergencyScript.Reads(city, "trucks_on_duty"));
        Assert.Equal("1", EmergencyScript.WithTruck(city));
    }

    // ---- AC-13: recall ----

    [Fact]
    public void AC13_fire_staff_recalls_the_truck_sent_last_and_contract_recalls_the_other()
    {
        var city = EmergencyScript.CityFCrewed();
        city.Economy.Budget = 100;
        EmergencyScript.ThreeFires(city);

        EmergencyScript.Run(city, "AC-13",
                "print(Emergency.fire_staff(), Emergency.trucks_on_duty, Emergency.trucks_busy, Emergency.incident_has_truck(1), Emergency.incident_has_truck(2))",
                "print(Emergency.contract(), Emergency.trucks_busy, Emergency.incident_has_truck(1), Emergency.incident_has_truck(2), Emergency.incident_has_truck(3))",
                "print(Emergency.incident_id(0), Emergency.incident_id(1), Emergency.incident_id(2))")
            .ShouldSucceedPrinting("true 1 1 true false", "true 0 false false false", "1 2 3");

        Assert.Equal("", EmergencyScript.WithTruck(city));
        Assert.Equal("1 2 3", EmergencyScript.Order(city));
    }

    /// <summary>
    /// C1 step 2: "the most recently sent truck goes back, and its incident waits again in its place in the order": the
    /// truck sent last is the one recalled, even when it went to an incident placed first by prioritize.
    /// </summary>
    [Fact]
    public void AC13_C1_recall_takes_back_the_most_recently_sent_truck_not_the_last_in_the_order()
    {
        var city = EmergencyScript.CityF(city =>
        {
            city.Emergency.BuildingCount = 1;
            city.Emergency.StaffCount = 3;
            city.Emergency.Capacity = 100;
        });
        EmergencyScript.ThreeFires(city); // the one crewed truck goes to 1

        EmergencyScript.Run(city, "C1 recall order",
                "print(Emergency.prioritize(3))",
                "for i in range(0, 3):",
                "    Emergency.hire_staff()", // the second truck goes to 3, the first in the order without a truck
                "print(Emergency.incident_has_truck(1), Emergency.incident_has_truck(3))",
                "print(Emergency.fire_staff())", // the truck sent last (to 3) goes back
                "print(Emergency.incident_has_truck(1), Emergency.incident_has_truck(3), Emergency.incident_id(0))")
            .ShouldSucceedPrinting("true", "true true", "true", "true false 3");
    }

    /// <summary>
    /// A3: "trucks above the crewed ones are recalled at once (C1 step 2)", and once a crew is back the truck goes out again
    /// to the first incident in the order without one.
    /// </summary>
    [Fact]
    public void AC13_A3_a_crew_hired_again_sends_its_truck_to_the_first_waiting_incident()
    {
        var city = EmergencyScript.CityFCrewed();
        EmergencyScript.ThreeFires(city);

        EmergencyScript.Run(city, "A3 rehire",
                "print(Emergency.fire_staff(), Emergency.hire_staff())",
                "print(Emergency.trucks_busy, Emergency.incident_has_truck(1), Emergency.incident_has_truck(2), Emergency.incident_has_truck(3))")
            .ShouldSucceedPrinting("true true", "2 true true false");
    }

    // ---- AC-14: capacity ----

    [Fact]
    public void AC14_at_capacity_0_no_truck_is_sent_and_after_a_Step_with_enough_utility_both_go_out()
    {
        var city = EmergencyScript.CityFCrewed(capacity: 0);
        EmergencyScript.ThreeFires(city);
        Assert.Equal("0", EmergencyScript.Reads(city, "trucks_busy"));

        city.Utilities.Ordered = 25;
        Step(city);

        Assert.Equal("100", EmergencyScript.Reads(city, "capacity"));
        Assert.Equal("2", EmergencyScript.Reads(city, "trucks_busy"));
        Assert.Equal("1 2", EmergencyScript.WithTruck(city));
    }

    // ---- AC-15: firefighters leave with their station ----

    [Fact]
    public void AC15_with_no_station_left_the_Step_lets_the_firefighters_go_and_recalls_the_trucks()
    {
        var city = EmergencyScript.CityFCrewed();
        EmergencyScript.ThreeFires(city);
        city.Emergency.BuildingCount = 0;

        Step(Utility.OrderConsumption(city));

        Assert.Equal(
            "staff_count 0 trucks_busy 0 incidents 3",
            $"staff_count {city.Emergency.StaffCount} trucks_busy {EmergencyScript.Reads(city, "trucks_busy")} incidents {EmergencyScript.Reads(city, "incidents")}");
        Assert.Equal("", EmergencyScript.WithTruck(city));
    }

    // ---- AC-29: methods answer for the grid as last synced ----

    [Fact]
    public void AC29_a_method_ends_an_incident_whose_house_is_gone_before_it_answers_and_reading_runs_no_check()
    {
        var city = EmergencyScript.CityF();
        Assert.Equal(1, EmergencyScript.Fire(city, -1, 2));
        Assert.Equal(2, EmergencyScript.Fire(city, 0, 0));
        city.Housing.BuildingCount = 19;
        city.Grid.Sync(city);

        EmergencyScript.Run(city, "AC-29",
                "print(Emergency.incidents, Emergency.incident_stage(1), Emergency.incidents, Emergency.prioritize(1), Emergency.incident_id(0))")
            .ShouldSucceedPrinting("2 0 1 false 2");

        Assert.Equal("2", EmergencyScript.Order(city));
    }

    /// <summary>C1, "right before ... every call of an Emergency method": a gone incident frees its truck before the method answers.</summary>
    [Fact]
    public void AC29_C1_the_truck_of_a_gone_incident_is_free_before_the_method_answers()
    {
        var city = EmergencyScript.CityFCrewed();
        Assert.Equal(1, EmergencyScript.Fire(city, -1, 2));
        Assert.Equal(2, EmergencyScript.Fire(city, 0, 0));
        Assert.Equal(3, EmergencyScript.Fire(city, 0, -1));
        Assert.Equal("1 2", EmergencyScript.WithTruck(city));
        city.Housing.BuildingCount = 19;
        city.Grid.Sync(city);

        EmergencyScript.Run(city, "C1 before",
                "print(Emergency.trucks_busy, Emergency.incident_has_truck(3), Emergency.trucks_busy, Emergency.incidents)")
            .ShouldSucceedPrinting("2 true 2 2");

        Assert.Equal("2 3", EmergencyScript.WithTruck(city));
    }

    // ---- AC-32: recall at capacity 0 ----

    [Fact]
    public void AC32_at_capacity_0_recall_still_runs_but_no_truck_is_sent()
    {
        var city = EmergencyScript.CityFCrewed();
        EmergencyScript.ThreeFires(city);
        Assert.Equal("2", EmergencyScript.Reads(city, "trucks_busy"));
        city.Emergency.Capacity = 0;

        EmergencyScript.Run(city, "AC-32",
                "print(Emergency.fire_staff(), Emergency.trucks_busy, Emergency.incident_has_truck(1), Emergency.incident_has_truck(2))",
                "print(Emergency.hire_staff(), Emergency.trucks_on_duty, Emergency.trucks_busy)")
            .ShouldSucceedPrinting("true 1 true false", "true 2 1");

        Assert.Equal("1", EmergencyScript.WithTruck(city));
    }

    /// <summary>
    /// C2: "trucks already sent stay with their incident unless their crew is gone", across a Step at capacity 0 too.
    /// Restated by spec 042: the host sets capacity 0 right after the trucks are sent, so during the Step's ticks they
    /// arrive but do not fight (spec 042 B2) and the fires are still burning when item F runs.
    /// </summary>
    [Fact]
    public void AC32_C2_at_capacity_0_trucks_already_sent_stay_through_a_Step_without_utility()
    {
        var city = EmergencyScript.CityFCrewed();
        EmergencyScript.ThreeFires(city);
        city.Emergency.Capacity = 0;
        city.Utilities.SelfSupplied = true; // nothing ordered and nothing bought by itself: essential supply 0, so capacity 0

        Step(city);

        Assert.Equal("0", EmergencyScript.Reads(city, "capacity"));
        Assert.Equal("1 2", EmergencyScript.WithTruck(city));
        Assert.Equal("2", EmergencyScript.Reads(city, "trucks_busy"));
    }
}
