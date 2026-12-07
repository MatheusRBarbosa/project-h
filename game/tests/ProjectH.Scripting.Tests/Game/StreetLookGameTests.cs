using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 062 - Street look: Anchor asphalt, Cream sidewalks, a dashed centre line and zebra crossings, from the street
// models. Look only: nothing in game/Scripting/ changes, so every criterion is a City-stage check.
//
// Where each criterion is checked:
// - AC-1 to AC-8, and the A4 / "Assets needed" check that each crossing covers the segment ends under it by at least
//   1 mm (no flicker, part of AC-9): StreetLookGameTests below (game/tests/godot/spec062_street_look.gd).
// - The model files themselves: AC1_the_two_street_models_exist_under_assets_models_streets below.
// - Spec 053's look checks (AC-11, AC-12: grey planes at y = 0.02, colour #9C9C96) are restated to this spec's AC-5 and
//   AC-6 in StreetsStageTests (spec053_streets.gd), as spec 062 B2 says.
//
// What no test here judges (AC-9, checked by the user): screenshots of the starting city at the starting camera (focus
// (0, 0), yaw 45, pitch 50, distance 170) and closer (distance 40, focus (-10, -10)), saved by the qa-agent at verify.
// In them the streets read as Anchor asphalt with Cream sidewalks on both sides, a dashed Cream centre line and zebra
// stripes on the four sides of every crossing; pieces meet with no gap; nothing flickers where segments run under a
// crossing; the buildings stand clear of the streets.

/// <summary>Spec 062. Every Godot test is one check of <c>game/tests/godot/spec062_street_look.gd</c>, with the same name.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class StreetLookGameTests
{
    private const string CheckScript = "res://tests/godot/spec062_street_look.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    /// <summary>A1, Contract: the two models the pieces are drawn from (3D 09, 3D 10).</summary>
    [Theory]
    [InlineData("assets/models/streets/street_segment.glb")]
    [InlineData("assets/models/streets/street_crossing.glb")]
    public void AC1_the_two_street_models_exist_under_assets_models_streets(string model)
        => Assert.True(File.Exists(GameFiles.PathOf(model)), $"game/{model} does not exist (spec 062 Contract: res://{model}).");

    [Fact] public void AC1_the_two_street_models_load_as_scenes() => Check();
    [Fact] public void AC1_by_the_first_frame_Streets_has_exactly_44_segment_and_15_crossing_instances_and_nothing_else() => Check();
    [Fact] public void AC2_the_segment_pieces_stand_on_the_midpoints_of_the_segments_one_each() => Check();
    [Fact] public void AC2_the_crossing_pieces_stand_on_the_corner_points_of_the_crossings_one_each() => Check();
    [Fact] public void AC2_every_piece_is_at_y_0_with_scale_1_and_upright() => Check();
    [Fact] public void AC2_no_crossing_piece_is_turned() => Check();
    [Fact] public void AC3_segment_0_0_to_1_0_is_a_piece_at_0_0_minus_10_not_turned_20_along_X_and_7_along_Z() => Check();
    [Fact] public void AC3_segment_0_0_to_0_1_is_a_piece_at_minus_10_0_0_turned_90_7_along_X_and_20_along_Z() => Check();
    [Fact] public void AC3_every_segment_along_X_is_not_turned_and_every_segment_along_Z_is_turned_90() => Check();
    [Fact] public void AC4_crossing_0_0_is_a_piece_at_minus_10_0_minus_10_whose_box_is_7_by_7() => Check();
    [Fact] public void AC4_every_crossing_box_is_7_by_7_centred_on_its_corner() => Check();
    [Fact] public void AC5_every_piece_has_its_bottom_at_y_0_and_its_top_at_most_0_035() => Check();
    [Fact] public void AC5_every_segment_top_is_at_least_0_02() => Check();
    [Fact] public void AC5_every_crossing_top_is_higher_than_every_segment_top() => Check();
    [Fact] public void AC6_no_mesh_under_Streets_is_a_PlaneMesh_or_an_untextured_9C9C96_material() => Check();
    [Fact] public void AC6_every_mesh_under_Streets_comes_from_one_of_the_two_street_models() => Check();
    [Fact] public void AC6_A1_the_game_adds_no_material_override_or_tint_to_any_street_mesh() => Check();
    [Fact] public void AC7_25_houses_give_48_segment_and_16_crossing_pieces_within_one_frame_one_crossing_at_70_0_70() => Check();
    [Fact] public void AC7_back_to_20_gives_44_and_15_within_one_frame_and_the_pieces_that_stayed_are_the_same_nodes() => Check();
    [Fact] public void AC8_no_CollisionObject3D_anywhere_under_Streets() => Check();
    [Fact] public void AC9_A4_every_crossing_top_face_lies_at_least_1_mm_above_every_segment_end_that_runs_under_it() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(StreetLookGameTests), CheckScript);

    /// <summary>The run of the street-look checks prints no script error: a script error would end a check without a clear result.</summary>
    [Fact]
    public void The_street_look_checks_print_no_script_error()
    {
        var checks = GodotChecks.Of(CheckScript);
        var scriptErrors = checks.Output.Where(line => line.Contains("SCRIPT ERROR", StringComparison.Ordinal)).ToArray();
        Assert.True(scriptErrors.Length == 0, $"{CheckScript} printed script errors:\n  {string.Join("\n  ", scriptErrors)}\n\n{checks.Describe()}");
    }
}
