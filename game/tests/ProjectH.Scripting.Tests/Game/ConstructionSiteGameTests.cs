using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 064 - Construction site: a new building's cell shows a site with a swinging crane for a few seconds before the
// building appears. The City-stage criteria; the Scripting criteria AC-1 to AC-6, AC-18 and AC-19 are in
// World/ConstructionSitesTests.cs.
//
// Where each criterion is checked:
// - AC-7 to AC-16: ConstructionSiteGameTests below (game/tests/godot/spec064_construction_site.gd). Checks named
//   AC9_B2, AC12_B7 and AC12_B8 check rules B2, B7 and B8 next to the criterion they belong with.
// - Earlier checks restated by this spec (a building placed after launch now shows a site first, B1, B5): spec 027's
//   AC12 (expand() in the routine) and AC14 (two shops set on City) in spec027_city_stage_and_camera.gd, and spec 053's
//   AC13 (a Run of Housing.expand()) in spec053_streets.gd. Each now expects sites where the new buildings stand by the
//   time the update returns, and the building's own model once 4 s of frames have passed.
//
// What no test here judges:
// - AC-17 [Look]: two screenshots of a site among the starting houses, at distance 40 focused on it, 1 s apart, taken by
//   the qa-agent at verify and judged by the user: fenced scaffolding with a Sun tower crane, on its cell inside its
//   streets like a building, the jib at a different angle in each. Only the model starting inside its 13 x 13 m lot and
//   standing on the ground at every point of its swing is checked here (AC17_ check).
// - A1's "a building beyond the full grid taking a cell that freed up" gets a site: the City stage cannot tell it from
//   any other placement (the grid's buildings change, ConstructionSites.Track sees a new building); not run here, as
//   filling the 1,681 cells is spec 027's overflow run.

/// <summary>Spec 064. Every test is one check of <c>game/tests/godot/spec064_construction_site.gd</c>, with the same name.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class ConstructionSiteGameTests
{
    private const string CheckScript = "res://tests/godot/spec064_construction_site.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC7_with_the_starting_city_Buildings_has_20_children_all_houses_and_none_is_a_site() => Check();
    [Fact] public void AC8_count_21_gives_Housing_building_count_21_and_21_children_within_one_frame() => Check();
    [Fact] public void AC8_the_new_house_is_a_site_at_its_cell_centre_on_y_0_facing_its_street_at_scale_1() => Check();
    [Fact] public void AC8_the_other_20_children_are_the_same_house_nodes_as_before() => Check();
    [Fact] public void AC8_the_new_houses_block_streets_are_in_Streets_in_that_same_frame() => Check();
    [Fact] public void AC9_the_sites_AnimationPlayer_is_playing_Scene_from_its_start() => Check();
    [Fact] public void AC9_the_animation_loops_5_s_later_with_the_clock_paused_it_is_still_playing() => Check();
    [Fact] public void AC9_the_animation_loops_5_s_of_animation_with_the_clock_running_it_is_still_playing() => Check();
    [Fact] public void AC9_B2_the_Scene_animation_is_about_4_04_s_long() => Check();
    [Fact] public void AC9_B2_the_crane_plays_at_normal_speed_at_4x_too() => Check();
    [Fact] public void AC10_at_1x_the_site_stands_after_3_5_s_and_is_a_house_after_4_s() => Check();
    [Fact] public void AC10_at_4x_the_site_stands_after_3_5_s_and_is_a_house_after_4_s() => Check();
    [Fact] public void AC11_paused_the_site_still_stands_after_6_s_with_its_animation_playing() => Check();
    [Fact] public void AC11_on_resuming_the_house_appears_after_4_s_more() => Check();
    [Fact] public void AC11_a_site_started_1_s_before_a_5_s_pause_becomes_a_house_3_s_after_resuming() => Check();
    [Fact] public void AC12_count_back_to_20_one_second_later_leaves_20_houses_and_nothing_at_the_new_cell_within_one_frame() => Check();
    [Fact] public void AC12_after_5_s_more_nothing_has_appeared_at_the_new_cell() => Check();
    [Fact] public void AC12_B7_a_shop_placed_on_the_cell_of_a_removed_house_site_gets_a_new_site_from_zero() => Check();
    [Fact] public void AC12_B8_a_site_removed_and_put_back_between_two_frames_keeps_its_node_and_its_countdown() => Check();
    [Fact] public void AC12_B8_a_finished_house_removed_and_put_back_between_two_frames_keeps_its_node() => Check();
    [Fact] public void AC13_raising_the_count_from_20_to_23_in_one_frame_gives_three_sites() => Check();
    [Fact] public void AC13_the_three_sites_all_become_houses_in_the_same_frame() => Check();
    [Fact] public void AC14_a_Run_of_Housing_expand_counts_the_house_and_its_cost_at_once_and_shows_a_site() => Check();
    [Fact] public void AC14_four_seconds_after_the_Run_the_new_house_is_a_house() => Check();
    [Fact] public void AC15_a_shop_gets_a_site_that_becomes_building_shop_small() => Check();
    [Fact] public void AC15_a_hospital_gets_a_site_that_becomes_building_hospital_small() => Check();
    [Fact] public void AC16_no_CollisionObject3D_under_Buildings_while_a_site_stands() => Check();
    [Fact] public void AC17_the_site_model_starts_inside_its_lot_and_stands_on_the_ground_at_every_point_of_its_swing() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(ConstructionSiteGameTests), CheckScript);

    /// <summary>The run of the construction-site checks prints no script error: a script error would end a check without a clear result.</summary>
    [Fact]
    public void The_construction_site_checks_print_no_script_error()
    {
        var checks = GodotChecks.Of(CheckScript);
        var scriptErrors = checks.Output.Where(line => line.Contains("SCRIPT ERROR", StringComparison.Ordinal)).ToArray();
        Assert.True(scriptErrors.Length == 0, $"{CheckScript} printed script errors:\n  {string.Join("\n  ", scriptErrors)}\n\n{checks.Describe()}");
    }
}
