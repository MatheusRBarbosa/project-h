using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 029 - 1080p design size: the whole picture scales to fill the window. Nothing in game/Scripting/ changes; every
// criterion is about the Godot side, checked as described in GodotProject.cs.
//
// Where each criterion is checked:
// - AC-1, AC-3 to AC-8 [Scriptable]: Spec029WindowScalingTests below (game/tests/godot/spec029_1080p_window.gd). Each check
//   lays a fresh copy of CityStage.tscn out in the root window resized to exactly W x H, so the project's stretch applies.
//   AC-3, AC-6 and AC-8 hold before the implementation too: at 1920 x 1080, 2560 x 1080 and 1920 x 1440 the scale R2 gives
//   is 1, the same as no stretch, so they guard those sizes; AC-1, AC-4, AC-5 and AC-7 need the stretch.
// - AC-2 [Scriptable]: WindowFitTests.AC2_R3_once_the_sandbox_is_in_the_tree_its_window_cannot_be_smaller_than_1152_by_648
//   and CityStageAndCameraTests.AC27_while_the_stage_is_in_the_tree_the_window_cannot_be_smaller_than_1152_by_648.
// - AC-10 [Build]: spec 027 AC-8's tests (CityStageAndCameraTests.AC8_main_scene_is_the_city_stage, spec 003 AC-22's import
//   and headless-run tests), `dotnet build` and the headless `--build-solutions`.
// - AC-11: every earlier check, as changed by "Changes to earlier specs": checks.gd (DESIGN_SIZE, to_window, to_game), the
//   setup sizes of specs 011, 012 and 013 (a 1920 x 1080 screen in game units), spec 014 (replaced checks removed, AC-4 in
//   game units), spec 027 (game units, event points in window pixels, R4 replaced by R6) and spec 028 (game-unit numbers,
//   resizes to 2560 x 1080).
// - AC-12 [Review]: its first point is guarded by WindowFitFilesTests.AC10_no_script_scales_nodes_changes_the_content_scale_or_sizes_fonts_by_the_window
//   and its minimum-size point by WindowFitFilesTests.AC10_the_minimum_window_size_is_set_only_by_the_stages. That the
//   opening size is set in one place, at launch, and that nothing changed under game/Scripting/, game/UI/ClockBar/ or in
//   the theme's look values, is a review at verification.
//
// What no test here can judge, and stays a person's check in the running game (AC-9 [Look]):
// - launching on a screen bigger than 1920 x 1080 opens a centred 1920 x 1080 window; on a 1920 x 1080 screen it opens
//   maximised (R4: a headless run has no real screen or taskbar);
// - resizing smaller, larger, wider and taller: the interface keeps its proportions, text stays sharp (R3), the city fills
//   the window with no black bars;
// - dragging a window edge inwards stops at 1152 x 648;
// - the embedded Game tab of the Godot editor, set to fill the tab, shows the game scaled at any tab size.

/// <summary>Spec 029. Every test is one check of <c>game/tests/godot/spec029_1080p_window.gd</c>, with the same name.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class Spec029WindowScalingTests
{
    private const string CheckScript = "res://tests/godot/spec029_1080p_window.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- AC-1: settings ---

    [Fact] public void AC1_the_project_is_designed_for_1920_by_1080_in_a_resizable_window_stretched_as_canvas_items_with_expand() => Check();
    [Fact] public void AC1_the_running_root_window_scales_canvas_items_from_1920_by_1080_with_expand() => Check();

    // --- AC-3 to AC-6: scaling on the City stage ---

    [Fact] public void AC3_at_1920_by_1080_the_scale_is_1_the_screen_1920_by_1080_and_the_editor_window_1632_by_918_centred() => Check();
    [Fact] public void AC3_at_1920_by_1080_the_date_is_14_window_pixels_and_the_clock_bar_is_centred() => Check();
    [Fact] public void AC4_at_1152_by_648_the_scale_is_0_6_and_the_screen_is_1920_by_1080_game_units() => Check();
    [Fact] public void AC4_at_1152_by_648_the_editor_window_is_1632_by_918_game_units_and_979_by_551_on_screen_centred_on_the_window() => Check();
    [Fact] public void AC4_at_1152_by_648_the_clock_bar_is_0_6_as_wide_on_screen_as_at_1920_by_1080() => Check();
    [Fact] public void AC5_at_3840_by_2160_the_scale_is_2_the_screen_1920_by_1080_and_the_editor_window_3264_by_1836_on_screen() => Check();
    [Fact] public void AC6_at_2560_by_1080_the_scale_is_1_the_screen_2560_by_1080_the_editor_window_2176_by_918_centred_and_the_clock_bar_centred() => Check();
    [Fact] public void AC6_at_1920_by_1440_the_scale_is_1_the_screen_1920_by_1440_and_the_editor_window_1632_by_1224_centred() => Check();
    [Fact] public void AC6_at_each_shape_the_3D_view_and_the_interface_cover_the_whole_window() => Check();

    // --- AC-7, AC-8 ---

    [Fact] public void AC7_the_new_file_dialog_is_the_same_size_in_game_units_and_0_6_as_big_on_screen_at_1152_by_648_as_at_1920_by_1080() => Check();
    [Fact] public void AC8_at_1152_by_648_a_wheel_step_left_of_the_editor_window_zooms_toward_the_ground_under_the_mouse() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(Spec029WindowScalingTests), CheckScript);
}
