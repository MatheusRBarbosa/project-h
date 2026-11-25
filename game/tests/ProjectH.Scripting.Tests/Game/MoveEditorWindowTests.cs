using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 028 - Moving the code editor window by its title bar. Nothing in game/Scripting/ changes; every criterion is about
// the Godot side, checked as described in GodotProject.cs.
//
// Where each criterion is checked:
// - AC-1 to AC-8 [Scriptable]: MoveEditorWindowTests below (game/tests/godot/spec028_move_editor_window.gd). Each check
//   opens its own copy of CityStage.tscn (Sandbox.tscn for AC-8) at 1152 x 648 and sends presses, motions and releases
//   through Input.parse_input_event, letting a real frame pass after each. Since spec 029 that window holds a screen of
//   1920 x 1080 game units drawn at 0.6: positions are in game units and events go to the window pixel they are drawn
//   at; the resizes of AC-6 and AC-13 go to 2560 x 1080 ("Changes to earlier specs" of spec 029).
//   The AC-4 checks (what does not drag) end with a title-bar drag on the same copy that must move the window, so a
//   window that never moves cannot pass them. AC-6's first check (a window never dragged stays centred) and the
//   existing spec 014 AC-3 checks hold before the implementation too: they guard M5's first bullet.
// - AC-13 to AC-16 [Scriptable], added after RED with rule M8: in the same script. M8's "resizing during a drag", which
//   no criterion spells out, is AC6_M8_... (AC-6 being the resizing criterion). AC-13's first case ends with a title-bar
//   drag on the same copy, as the AC-4 checks do.
// - AC-9 [Look]: the draw-order part (M7: with the window dragged under the clock bar, a click on %PauseButton still
//   pauses) is AC9_M7_... below. The rest is a person's check, see below.
// - AC-10 [Build]: spec 027 AC-8's tests (CityStageAndCameraTests.AC8_main_scene_is_the_city_stage, spec 003 AC-22's
//   import and headless-run tests in MacosLookAndCaretTests), `dotnet build` and the headless `--build-solutions`.
// - AC-11: the existing checks of specs 011 (SandboxAndEditorWindowTests), 014 (WindowFitTests) and 027
//   (CityStageAndCameraTests, SandboxStillWorksTests), unchanged.
// - AC-12 [Review]: AC12_... below shows the drag comes with the editor window scene itself (on its own in a plain
//   Control, no stage around it). That nothing changed under game/Scripting/, game/UI/ClockBar/ or in the theme's look
//   values is a review of the diff at verification.
//
// What no test here can judge, and stays a person's check in the running game (AC-9):
// - the window follows the mouse smoothly, with no jump at the press, on a real display;
// - near each screen edge the title bar stays visible and a strip of it is graspable;
// - after a drag, clicking into the code and typing puts the text at the caret;
// - maximising and restoring a real game window: a dragged window stays where it was left (clamped if needed), a window
//   never dragged stays centred.

/// <summary>
/// Spec 028. Every test is one check of <c>game/tests/godot/spec028_move_editor_window.gd</c>, with the same name.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class MoveEditorWindowTests
{
    private const string CheckScript = "res://tests/godot/spec028_move_editor_window.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- AC-1: a drag moves the window (M1, M4) ---

    [Fact] public void AC1_a_left_drag_on_the_title_bar_moves_the_window_by_the_mouse_motion_on_every_motion() => Check();
    [Fact] public void AC1_M4_after_the_drag_the_size_the_focus_and_the_code_are_unchanged() => Check();

    // --- AC-2: limits (M2) ---

    [Fact] public void AC2_dragged_far_up_the_window_top_stops_at_0() => Check();
    [Fact] public void AC2_dragged_far_down_the_window_top_stops_at_1052_so_the_title_bar_stays_on_screen() => Check();
    [Fact] public void AC2_dragged_far_right_the_window_left_stops_at_1840() => Check();
    [Fact] public void AC2_dragged_far_left_the_window_right_edge_stops_at_80() => Check();

    // --- AC-3: the grab point comes back (M2) ---

    [Fact] public void AC3_after_stopping_at_the_top_the_window_comes_back_under_the_grab_point() => Check();

    // --- AC-4: what does not drag (M3) ---

    [Fact] public void AC4_a_left_press_in_the_middle_of_the_code_area_and_a_motion_leave_the_window() => Check();
    [Fact] public void AC4_a_left_press_on_each_of_the_three_dots_and_a_motion_leave_the_window() => Check();
    [Fact] public void AC4_a_right_or_a_middle_press_on_the_title_bar_and_a_motion_leave_the_window() => Check();
    [Fact] public void AC4_M3_a_double_click_on_the_title_bar_leaves_the_window_where_and_as_big_as_it_was() => Check();
    [Fact] public void AC4_after_the_release_a_further_motion_leaves_the_window_where_the_drag_left_it() => Check();

    // --- AC-5: camera and city (M4) ---

    [Fact] public void AC5_a_title_bar_drag_leaves_the_camera_and_the_code_area_keeps_the_focus() => Check();

    // --- AC-6: resizing (M5) ---

    [Fact] public void AC6_a_window_never_dragged_stays_centred_at_85_percent_when_the_game_window_grows_to_2560_by_1080() => Check();
    [Fact] public void AC6_a_dragged_window_keeps_its_top_left_and_takes_85_percent_when_the_game_window_grows_to_2560_by_1080() => Check();
    [Fact] public void AC6_a_window_dragged_to_the_right_limit_at_2560_by_1080_is_clamped_to_1840_when_the_game_window_goes_back_to_1920_by_1080() => Check();

    // --- AC-7: hiding keeps the place (M6) ---

    [Fact] public void AC7_ctrl_tab_twice_shows_the_dragged_window_where_it_was_left() => Check();
    [Fact] public void AC7_M6_a_new_copy_of_the_stage_starts_centred_after_another_copy_was_dragged() => Check();

    // --- AC-8: the sandbox ---

    [Fact] public void AC8_on_the_sandbox_a_title_bar_drag_moves_the_window_as_in_AC1() => Check();
    [Fact] public void AC8_on_the_sandbox_dragged_far_up_the_window_top_stops_at_0() => Check();

    // --- Added after RED: M8 (AC-13 to AC-16, and M8's resize during a drag under AC-6) ---

    [Fact] public void AC6_M8_a_resize_during_a_drag_lets_the_drag_carry_on_from_the_press_with_the_new_limits() => Check();
    [Fact] public void AC13_a_press_and_release_with_no_motion_is_not_a_drag_so_a_resize_to_2560_by_1080_centres_the_window() => Check();
    [Fact] public void AC13_a_drag_that_comes_back_to_the_start_counts_so_a_resize_to_2560_by_1080_keeps_the_top_left() => Check();
    [Fact] public void AC14_ctrl_tab_during_a_drag_ends_it_and_after_showing_a_held_button_motion_does_not_move_the_window() => Check();
    [Fact] public void AC15_a_title_bar_drag_closes_the_suggestion_list_and_its_description_and_the_code_area_keeps_the_focus() => Check();
    [Fact] public void AC16_a_left_press_midway_between_the_close_and_minimise_dots_starts_a_drag() => Check();
    [Fact] public void AC17_the_players_spot_comes_back_when_the_screen_grows_again_and_a_new_drag_sets_a_new_spot() => Check();

    // --- AC-9 [Look] and AC-12 [Review]: the parts a running game shows ---

    [Fact] public void AC9_M7_with_the_window_dragged_under_the_clock_bar_a_click_on_pause_still_pauses_the_clock() => Check();
    [Fact] public void AC12_the_editor_window_scene_on_its_own_in_a_plain_screen_moves_when_its_title_bar_is_dragged() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(MoveEditorWindowTests), CheckScript);
}
