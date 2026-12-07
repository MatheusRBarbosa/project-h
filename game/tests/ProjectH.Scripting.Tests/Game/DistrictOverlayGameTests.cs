using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 034 - Districts on the ground: each district shows as a soft tint over its cells with its name. The City-stage
// criteria AC-4 to AC-11; the Scripting criteria AC-1 to AC-3 are in World/DistrictLayoutTests.cs.
//
// Where each criterion is checked: AC-4 to AC-11, and the rules B2, B4, C1, C2 and D1 next to the criterion they belong
// with (AC5_B4_, AC6_B2_, AC6_C1_, AC7_C2_, AC9_D1_), in DistrictOverlayGameTests below
// (game/tests/godot/spec034_district_overlay.gd; how it reads "tint", "strip", "label" and "within one frame" is at its
// top). The spec restates no earlier check.
//
// What no test here judges: how the overlay looks (a person's check on the City stage after AC-5 and AC-6's Runs: a soft
// yellow, then pink, square under the streets and houses around the centre and a violet strip to the east, thin darker
// borders with no darker corners, the names readable from the default camera and from any angle, never hidden by a
// building, and no flicker between tint, border and streets while the camera moves).

/// <summary>Spec 034 AC-4 to AC-11. Every test is one check of <c>game/tests/godot/spec034_district_overlay.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class DistrictOverlayGameTests
{
    private const string CheckScript = "res://tests/godot/spec034_district_overlay.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC4_right_after_launch_DistrictOverlay_exists_and_is_empty() => Check();
    [Fact] public void AC4_after_the_first_frame_DistrictOverlay_is_still_empty() => Check();
    [Fact] public void AC5_within_one_frame_DistrictOverlay_holds_exactly_one_tint_four_border_strips_and_one_label() => Check();
    [Fact] public void AC5_the_tint_is_100_by_100_m_centred_at_0_0_01_0_colour_F2C14E_at_opacity_0_2() => Check();
    [Fact] public void AC5_the_border_strips_are_0_6_m_wide_inside_the_area_top_at_0_011_colour_F2C14E_at_opacity_0_7() => Check();
    [Fact] public void AC5_the_strips_along_X_are_100_m_long_on_the_minus_Z_and_plus_Z_edges_and_those_along_Z_98_8_m_between_them() => Check();
    [Fact] public void AC5_the_label_reads_Centro_at_0_12_0_with_text_size_5_m() => Check();
    [Fact] public void AC5_the_label_faces_the_camera_and_is_drawn_over_buildings() => Check();
    [Fact] public void AC5_B4_the_label_is_Inter_SemiBold_white_with_a_1D1D1F_outline() => Check();
    [Fact] public void AC5_the_20_houses_and_the_streets_are_the_same_nodes_as_before_the_Run() => Check();
    [Fact] public void AC6_a_second_tint_40_by_20_m_centred_at_210_0_01_0_colour_A47CC9_at_opacity_0_2() => Check();
    [Fact] public void AC6_B2_Fabricas_has_four_strips_the_two_along_X_40_m_long_and_the_two_along_Z_18_8_m() => Check();
    [Fact] public void AC6_a_label_Fabricas_at_210_12_0() => Check();
    [Fact] public void AC6_after_set_zones_Centro_tint_and_border_are_E68FAC_within_one_frame() => Check();
    [Fact] public void AC6_after_set_zones_Centro_tint_border_and_label_are_the_same_nodes_as_before() => Check();
    [Fact] public void AC6_C1_after_set_zones_Fabricas_keeps_its_colour_and_its_nodes() => Check();
    [Fact] public void AC7_a_create_district_that_returns_false_adds_nothing_to_DistrictOverlay() => Check();
    [Fact] public void AC7_C2_a_create_district_that_is_an_error_adds_nothing_to_DistrictOverlay() => Check();
    [Fact] public void AC8_a_district_named_Fabricas_Norte_with_its_accent_shows_a_label_reading_exactly_that() => Check();
    [Fact] public void AC9_the_tint_top_is_at_0_01_and_the_border_top_at_0_011() => Check();
    [Fact] public void AC9_every_horizontal_face_above_the_ground_of_every_mesh_under_Streets_lies_higher_than_0_011() => Check();
    [Fact] public void AC9_a_left_click_on_a_tinted_cell_takes_the_focus_from_the_editor() => Check();
    [Fact] public void AC9_a_left_click_on_a_tinted_cell_creates_or_changes_nothing() => Check();
    [Fact] public void AC9_D1_nothing_under_DistrictOverlay_collides_or_takes_the_mouse() => Check();
    [Fact] public void AC10_after_a_relaunch_DistrictOverlay_is_empty_again() => Check();
    [Fact] public void AC11_Sandbox_has_no_DistrictOverlay_node() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(DistrictOverlayGameTests), CheckScript);

    /// <summary>The run prints no script error: a script error would end a check without a clear result.</summary>
    [Fact]
    public void The_district_overlay_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
