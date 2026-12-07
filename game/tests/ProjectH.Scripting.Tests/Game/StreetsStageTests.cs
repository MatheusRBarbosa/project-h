using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 053 - Streets: 20 m cells, and grey streets framing every 2 x 2 block that holds a building. The City-stage
// criteria; the Scripting criteria AC-1 to AC-10 and AC-15 are in World/StreetsTests.cs.
//
// Where each criterion is checked:
// - AC-11 to AC-14, AC-16: StreetsStageTests below (game/tests/godot/spec053_streets.gd).
// - Spec 062 B2 replaced the look parts of AC-11 and AC-12 (grey planes centred at y = 0.02, colour #9C9C96): the
//   checks of the flat top and of the colour are restated to spec 062 AC-5 (bottom at y = 0, top at most 0.035) and
//   AC-6 (no PlaneMesh, no untextured #9C9C96), and pieces are read as model instances (box of every mesh under them).
//   Spec 062's own checks: StreetLookGameTests (spec062_street_look.gd).
// - Spec 027's checks restated with 20 m cells (ground -430 to 430, camera start 170, one wheel step in to 144.5, houses
//   on (20X, 0, 20Z)): CityStageAndCameraTests (spec027_city_stage_and_camera.gd), changed by this spec.
//
// What no test here judges:
// - The look: run the game; the 20 starting houses stand in 2 x 2 blocks framed by flat warm-grey streets that meet in
//   square crossings with no gaps, the grass joints inside each block stay green, the streets lie under the buildings'
//   bases and over the ground's faint cell lines, and the starting city fills the view about as before.
// - "No reaction to the mouse" beyond having no collision: a click, wheel step or drag over a street does what it does
//   over the ground (spec 027 K3 to K6).

/// <summary>Spec 053. Every test is one check of <c>game/tests/godot/spec053_streets.gd</c>, with the same name.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class StreetsStageTests
{
    private const string CheckScript = "res://tests/godot/spec053_streets.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC11_by_the_first_frame_Streets_holds_exactly_44_strips_and_15_squares_and_nothing_else() => Check();
    [Fact] public void AC11_E1_the_strips_and_squares_are_those_of_the_20_houses_blocks() => Check();
    [Fact] public void AC11_every_piece_lies_on_the_ground_with_its_top_at_most_0_035() => Check();
    [Fact] public void AC11_the_strip_of_segment_0_0_to_1_0_is_centred_on_0_minus_10_and_is_20_by_7() => Check();
    [Fact] public void AC11_the_square_of_corner_0_0_is_centred_on_minus_10_minus_10_and_is_7_by_7() => Check();
    [Fact] public void AC11_no_piece_is_a_grey_plane_any_more() => Check();
    [Fact] public void AC11_E1_streets_have_no_collision() => Check();
    [Fact] public void AC12_25_houses_give_48_strips_and_16_squares_within_one_frame_with_a_square_at_70_70() => Check();
    [Fact] public void AC12_back_to_20_houses_gives_44_strips_and_15_squares_within_one_frame() => Check();
    [Fact] public void AC12_the_strips_and_squares_that_stay_keep_their_nodes() => Check();
    [Fact] public void AC12_E2_a_block_emptied_by_contract_loses_its_streets_by_the_time_the_clock_step_returns() => Check();
    [Fact] public void AC13_with_the_starting_city_the_house_of_cell_minus_1_2_is_at_minus_20_0_40_and_that_of_2_1_at_40_0_20() => Check();
    [Fact] public void AC13_A1_every_starting_house_stands_at_20X_0_20Z() => Check();
    [Fact] public void AC13_after_a_Run_of_Housing_expand_the_new_house_is_at_20_0_40() => Check();
    [Fact] public void AC14_the_ground_covers_minus_430_to_430_on_X_and_Z() => Check();
    [Fact] public void AC14_the_ground_lines_lie_on_every_cell_border_from_minus_410_to_410() => Check();
    [Fact] public void AC14_the_camera_starts_at_focus_0_0_yaw_45_pitch_50_distance_170() => Check();
    [Fact] public void AC14_zooming_out_stops_at_700() => Check();
    [Fact] public void AC16_the_sandbox_has_no_Streets_node() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(StreetsStageTests), CheckScript);

    /// <summary>The run of the streets checks prints no error: a script error would end a check without a clear result.</summary>
    [Fact]
    public void The_streets_checks_print_no_script_error()
    {
        var checks = GodotChecks.Of(CheckScript);
        var scriptErrors = checks.Output.Where(line => line.Contains("SCRIPT ERROR", StringComparison.Ordinal)).ToArray();
        Assert.True(scriptErrors.Length == 0, $"{CheckScript} printed script errors:\n  {string.Join("\n  ", scriptErrors)}\n\n{checks.Describe()}");
    }
}
