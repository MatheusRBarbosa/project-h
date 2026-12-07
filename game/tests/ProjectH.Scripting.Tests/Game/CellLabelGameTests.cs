using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 038 - The grid cell and the nearest grid corner under the mouse, shown at the lower left of the City stage. The
// City-stage criteria AC-4 to AC-9; the Scripting criteria AC-1 to AC-3 and AC-10 to AC-12 are in World/CellLabelTests.cs.
//
// Where each criterion is checked: AC-4 to AC-9, and the rules A3, A6 and A7 next to the criterion they belong with
// (AC4_A7_, AC6_A3_, AC9_A6_), in CellLabelGameTests below (game/tests/godot/spec038_cell_label.gd; how it reads "a
// frame", "shows", "hidden" and "the text" is at its top). The spec restates no earlier check.
//
// What no test here judges:
// - How the label looks (a person's check on the City stage: a small white card in the lower-left corner, the two lines
//   lined up, the block centred in the card, readable over the ground; it does not jump as the numbers change).
// - A3's "outside the game window" with a real window edge: headless runs have none, so AC6_A3_when_the_mouse_leaves_...
//   sends the engine's WM_MOUSE_EXIT notification instead. A person's check: move the mouse out of the game window over
//   the city; the label hides.
// - A3's right-click menu (the New File dialog is checked; a right-click menu is the same rule): a person's check: open a
//   right-click menu of the editor, the label still shows over the city outside it and hides over the menu.

/// <summary>Spec 038 AC-4 to AC-9. Every test is one check of <c>game/tests/godot/spec038_cell_label.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class CellLabelGameTests
{
    private const string CheckScript = "res://tests/godot/spec038_cell_label.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC4_CellLabel_is_a_scene_unique_Control_under_Interface_Screen() => Check();
    [Fact] public void AC4_CellLabel_is_anchored_to_the_lower_left_corner_12_units_from_the_left_and_bottom_edges() => Check();
    [Fact] public void AC4_CellLabel_is_drawn_before_CodeEditorWindow_and_ClockBar() => Check();
    [Fact] public void AC4_CellLabel_and_every_node_inside_it_ignore_the_mouse_and_take_no_focus() => Check();
    [Fact] public void AC4_A7_CellLabel_has_no_tooltip_and_its_text_cannot_be_selected() => Check();
    [Fact] public void AC4_Sandbox_has_no_CellLabel() => Check();
    [Fact] public void AC5_over_minus_9_0_minus_9_the_label_shows_cell_0_0_and_corner_0_0() => Check();
    [Fact] public void AC5_over_57_0_minus_34_the_label_shows_cell_3_minus_2_and_corner_3_minus_1() => Check();
    [Fact] public void AC6_with_the_editor_window_shown_the_label_is_hidden_with_the_mouse_over_it() => Check();
    [Fact] public void AC6_the_label_is_hidden_with_the_mouse_over_the_clock_bar() => Check();
    [Fact] public void AC6_with_pitch_20_and_the_mouse_at_the_top_edge_above_the_horizon_the_label_is_hidden() => Check();
    [Fact] public void AC6_with_the_focus_at_410_410_the_label_is_hidden_over_ground_beyond_410_on_X() => Check();
    [Fact] public void AC6_A3_with_the_New_File_dialog_open_the_label_is_hidden_over_it_and_shows_over_the_city_outside_it() => Check();
    [Fact] public void AC6_A3_over_the_spot_the_New_File_dialog_covered_the_label_shows_again_once_it_closes() => Check();
    [Fact] public void AC6_A3_right_after_launch_before_any_mouse_event_the_label_is_hidden() => Check();
    [Fact] public void AC6_A3_when_the_mouse_leaves_the_game_window_the_label_hides_and_shows_again_when_it_comes_back() => Check();
    [Fact] public void AC7_holding_D_with_the_clock_paused_changes_the_text_from_one_frame_to_the_next_as_the_camera_pans() => Check();
    [Fact] public void AC7_holding_D_with_the_clock_running_changes_the_text_from_one_frame_to_the_next_as_the_camera_pans() => Check();
    [Fact] public void AC8_a_right_drag_that_starts_over_the_label_pans_the_camera() => Check();
    [Fact] public void AC8_a_wheel_step_over_the_label_zooms() => Check();
    [Fact] public void AC9_the_card_has_the_same_size_for_cell_0_0_and_for_cell_minus_20_minus_20() => Check();
    [Fact] public void AC9_the_text_is_JetBrains_Mono_Regular_13_in_1D1D1F_on_a_FFFFFF_card() => Check();
    [Fact] public void AC9_A6_the_card_has_8_unit_corners_the_card_shadow_and_10_by_4_padding_and_the_lines_are_left_aligned() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(CellLabelGameTests), CheckScript);

    /// <summary>The run prints no script error: a script error would end a check without a clear result.</summary>
    [Fact]
    public void The_cell_label_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
