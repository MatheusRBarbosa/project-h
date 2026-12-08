using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 056 - Service buildings on chosen cells, one coverage rule, and a houses-in-range query. The criteria about the
// game; the Scripting criteria are in Placement/ChosenCellTests.cs, Placement/CoverageRuleTests.cs,
// Placement/HousesInRangeTests.cs and CodeAssistance/ServicePlacementCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-10 (on the City stage with the starting city, a Run of Emergency.expand(5, -3) shows a construction site at
//   (100, 0, -60) and nothing at (20, 0, 40) in the frame the Run ends, the budget 7500 and the 20 houses unchanged, and the
//   fire station model at (100, 0, -60) 4.25 s later): ServicePlacementGameTests below
//   (game/tests/godot/spec056_service_placement.gd).
// - D1's Modules panel (the optional x?, z? of A1's methods and the four houses_in_range, shown as name(parameters)):
//   restated in the Godot checks that list module methods: spec 007 SECTION_TEXTS (and through it the method counts of the
//   per-module sections of specs 033, 035, 037, 040, 041, 043, 045, 046, 047 and 048).
//
// What no test here judges (a person's check): none; A6 is about where the model stands, not its look.

/// <summary>Spec 056 AC-10. Every test is one check of <c>game/tests/godot/spec056_service_placement.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class ServicePlacementGameTests
{
    private const string CheckScript = "res://tests/godot/spec056_service_placement.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC10_in_the_frame_the_Run_ends_a_site_stands_at_100_0_minus60_nothing_at_20_0_40_and_the_budget_is_7500() => Check();
    [Fact] public void AC10_in_the_frame_the_Run_ends_the_20_houses_are_the_same_nodes_on_the_same_cells() => Check();
    [Fact] public void AC10_four_and_a_quarter_seconds_later_the_fire_station_model_stands_at_100_0_minus60_and_nothing_at_20_0_40() => Check();
}
