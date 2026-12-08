using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 065 - Ruins and dust: a collapsed building leaves a rubble pile under a passing dust cloud, a burnt house a charred
// house, and a ruin keeps its block's streets until a new building takes its cell. The criteria about the game; the
// Scripting criteria are in World/RuinsTests.cs.
//
// Where each criterion is checked:
// - AC-12 to AC-18 (on the City stage: %Ruins and %Dust, Node3D, empty at launch; a burnt house's charred house in the frame
//   it leaves %Buildings, with no dust and no flame; a collapse's rubble pile and dust cloud in the frame of the month step,
//   the dust playing "Scene" once from its start; the dust gone between 1.9 and 2.1 real seconds at 1x, 4x and paused, the
//   time scale 1; a new house's site replacing the pile; a lowered count leaving no ruin; no collision, nothing else under
//   the two nodes), with R10, R11 and R13: RuinsAndDustGameTests below (game/tests/godot/spec065_ruins_and_dust.gd), and
//   R10's "a new Node3D in CityStage.tscn" read from the scene file.
//
// Earlier Godot checks restated by this spec: none of their assertions. Spec 042's AC-19 (the burnt house gone from
// %Buildings with its marker) and spec 049's AC-20 (%Buildings follows the counts after a collapse) hold: a ruin stands
// under %Ruins, never in %Buildings (R10). Their "what no test judges" notes (an empty lot, no rubble model) are restated
// in Game/EmergencyClockGameTests.cs and Game/NaturalEventsGameTests.cs.
//
// What no test here judges (a person's check):
// - The look: the rubble pile and the charred house read as what is left of a building, inside their streets; the dust
//   rises as a cloud over the pile and settles in about 2 seconds, drawn over the pile from its first frame (R11).
// - R12: with a full grid (1681 buildings) and a house waiting for a cell, a strength-1 earthquake: the cell the waiting
//   house takes in that month step shows its site, with no rubble pile and no dust in any frame; every other collapsed cell
//   shows its pile and its dust. Its grid part is RuinsTests.AC8_R12_.

/// <summary>Spec 065 AC-12 to AC-18. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec065_ruins_and_dust.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class RuinsAndDustGameTests
{
    private const string CheckScript = "res://tests/godot/spec065_ruins_and_dust.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC12_right_after_Ready_Ruins_and_Dust_exist_as_Node3D_and_have_no_children() => Check();
    [Fact] public void AC12_right_after_Ready_Buildings_has_20_children_and_Streets_59() => Check();
    [Fact] public void AC12_R13_the_sandbox_has_no_Ruins_or_Dust_node() => Check();
    [Fact] public void AC13_in_the_frame_the_burnt_house_leaves_Buildings_Ruins_holds_one_charred_house_at_0_0_0_facing_its_street_scale_1() => Check();
    [Fact] public void AC13_in_that_frame_Dust_and_Fires_have_no_child_and_Streets_still_has_12_pieces() => Check();
    [Fact] public void AC13_R10_the_charred_house_keeps_its_node_through_the_next_month_step() => Check();
    [Fact] public void AC14_in_the_frame_of_the_collapse_Buildings_has_no_child_and_Ruins_holds_one_rubble_pile_at_0_0_0_facing_its_street_scale_1() => Check();
    [Fact] public void AC14_in_that_frame_Dust_holds_one_dust_cloud_at_0_0_0_not_turned_scale_1() => Check();
    [Fact] public void AC14_in_that_frame_the_dust_clouds_AnimationPlayer_plays_Scene_from_its_start_with_loop_mode_none() => Check();
    [Fact] public void AC14_in_that_frame_Streets_still_has_12_pieces() => Check();
    [Fact] public void AC14_R11_the_dust_plays_the_2_042_s_Scene_animation_at_normal_speed_at_4x() => Check();
    [Fact] public void AC14_R11_two_collapses_in_one_month_step_give_two_rubble_piles_and_a_dust_cloud_on_each() => Check();
    [Fact] public void AC15_at_1x_the_dust_is_there_1_9_s_after_it_appeared_and_gone_2_1_s_after_while_the_rubble_stays() => Check();
    [Fact] public void AC15_at_4x_the_dust_is_there_1_9_s_after_it_appeared_and_gone_2_1_s_after_while_the_rubble_stays() => Check();
    [Fact] public void AC15_with_the_clock_paused_right_after_it_appeared_the_dust_is_there_1_9_s_after_and_gone_2_1_s_after() => Check();
    [Fact] public void AC16_after_the_collapse_HousingBuildingCount_1_empties_Ruins_and_shows_a_site_at_0_0_0_within_one_frame() => Check();
    [Fact] public void AC16_R6_the_new_house_removed_while_still_a_site_leaves_Buildings_and_Ruins_empty() => Check();
    [Fact] public void AC17_from_launch_HousingBuildingCount_19_leaves_Ruins_and_Dust_empty_and_Streets_54_pieces_within_one_frame() => Check();
    [Fact] public void AC18_while_a_rubble_pile_a_charred_house_and_a_dust_cloud_stand_no_CollisionObject3D_is_under_Ruins_or_Dust() => Check();
    [Fact] public void AC18_every_child_of_Ruins_is_one_of_the_two_ruin_models_and_every_child_of_Dust_the_dust_model() => Check();
    [Fact] public void AC18_R10_every_ruin_drawn_stands_on_the_ground_inside_its_13_m_lot() => Check();

    /// <summary>R10, R11: "A new node %Ruins (a Node3D in CityStage.tscn)" and "%Dust" likewise: scene-unique nodes saved in the scene.</summary>
    [Theory]
    [InlineData("Ruins")]
    [InlineData("Dust")]
    public void AC12_R10_R11_CityStage_tscn_saves_the_node_as_a_scene_unique_Node3D(string name)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf("Stages/City/CityStage.tscn"));
        var start = Array.FindIndex(lines, line => line.StartsWith($"[node name=\"{name}\" ", StringComparison.Ordinal));
        Assert.True(start >= 0, $"Stages/City/CityStage.tscn has no node named {name}.");
        Assert.Contains("type=\"Node3D\"", lines[start], StringComparison.Ordinal);
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();
        Assert.Contains("unique_name_in_owner = true", section);
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(RuinsAndDustGameTests), CheckScript);

    [Fact]
    public void The_ruins_and_dust_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
