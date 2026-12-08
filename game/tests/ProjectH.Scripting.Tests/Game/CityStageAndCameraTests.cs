using System.Reflection;
using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 027 - The city stage: buildings on the grid and a city-builder camera. The [Unit] criteria AC-1 to AC-7 are in
// World/CityLayoutAndCameraRigTests.cs.
//
// Where each criterion is checked:
// - AC-8 [Build]: AC8_main_scene_is_the_city_stage below and the main-scene tests of specs 003 and 011 (changed by this
//   spec: AC22_main_scene_is_the_city_stage in MacosLookAndCaretTests, AC1_main_scene_is_the_city_stage and
//   AC1_main_scene_in_project_godot_is_the_city_stage in SandboxAndEditorWindowTests). `dotnet build`, `dotnet test`,
//   the headless import and the headless run of the main scene (`--quit-after 60`) are spec 003 AC-22's tests in
//   MacosLookAndCaretTests (AC22_headless_import_prints_no_errors, AC22_headless_run_prints_no_errors), which run the
//   City stage once it is the main scene; the headless `--build-solutions` is run by hand, as for every spec.
// - AC-9, AC-11 to AC-14, AC-16 to AC-27, AC-31 to AC-33: CityStageAndCameraTests below (game/tests/godot/spec027_city_stage_and_camera.gd).
// - AC-15: CityStageOverflowTests (spec027_overflow.gd), a run of its own so that its printed errors can be told apart.
// - AC-28: SandboxStillWorksTests (spec027_sandbox_alone.gd), likewise, plus the existing checks of specs 011 to 025 that
//   load Sandbox.tscn, unchanged.
//
// What no test here judges:
// - AC-10 [Review]: the values saved on City in CityStage.tscn equal those in Sandbox.tscn. Checked once, by reading both
//   files, at verification (D-044: not a lasting check).
// - AC-29 [Look]: run the game, hide the editor with Ctrl+Tab. The 20 starting houses stand as a compact, roughly round
//   patch in the middle of the screen, seen from an isometric-looking angle; the ground is light green with faint cell
//   lines, the sky pale blue, the sun warm with soft shadows; no two buildings overlap; holding the keys, scrolling and
//   dragging feel like a city builder (Q/E and the middle drag may feel inverted: a sign change).
// - AC-30 [Look]: apply a routine that calls Housing.expand() and Commercial.expand() every month (with wait_month()) and
//   watch a house and a shop appear at the edge of the patch at the start of every month while the budget allows.
// - W4's and W5's colours, the cell lines' width, the sun's angle and the sky (part of AC-29's look). Spec 063 replaces
//   these values (F2) and checks its own from the settings: MiddayLightAndTerrainTests (spec063_midday_light_and_terrain.gd).

/// <summary>
/// Spec 027. Every test that is a single <c>Check()</c> is one check of
/// <c>game/tests/godot/spec027_city_stage_and_camera.gd</c>, with the same name.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class CityStageAndCameraTests
{
    private const string CheckScript = "res://tests/godot/spec027_city_stage_and_camera.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC8_main_scene_is_the_city_stage() => Check();
    [Fact] public void AC9_the_stage_loads_with_a_Node3D_root_and_the_CityStage_script() => Check();
    [Fact] public void AC9_City_is_a_scene_unique_Node_with_the_CityNode_script() => Check();
    [Fact] public void AC9_Ground_Buildings_Sun_Environment_and_Camera_are_scene_unique_and_of_their_types() => Check();
    [Fact] public void AC9_ClockBar_and_CodeEditorWindow_are_instances_of_their_scenes() => Check();
    [Fact] public void AC9_the_sun_casts_shadows() => Check();
    [Fact] public void AC9_there_are_no_module_boxes() => Check();
    [Fact] public void AC9_S2_the_clock_bar_and_the_editor_window_sit_on_a_CanvasLayer_inside_a_Control_that_fills_the_window() => Check();
    [Fact] public void AC9_S2_the_editor_window_is_85_percent_and_centred_and_the_clock_bar_at_the_top_centre() => Check();
    [Fact] public void AC11_right_after_ready_Buildings_holds_the_20_starting_houses_on_fill_order_indexes_0_to_19() => Check();
    [Fact] public void AC11_W2_at_launch_each_type_is_its_own_model_in_module_order() => Check();
    [Fact] public void AC11_W2_every_child_of_Buildings_faces_its_street_at_scale_1_and_stands_on_y_0() => Check();
    [Fact] public void AC11_W2_buildings_have_no_collision() => Check();
    [Fact] public void AC12_expand_in_the_routine_adds_a_house_on_index_20_and_a_workshop_on_index_21_by_the_time_Advance_returns() => Check();
    [Fact] public void AC13_contract_in_the_routine_removes_the_house_placed_last_and_the_others_keep_their_nodes() => Check();
    [Fact] public void AC14_two_shops_set_on_City_appear_after_one_frame_on_the_next_two_free_cells() => Check();
    [Fact] public void AC14_one_house_fewer_frees_the_most_recently_placed_house_and_nothing_else() => Check();
    [Fact] public void AC14_a_frame_with_no_change_adds_and_frees_no_node() => Check();
    [Fact] public void AC16_each_model_is_at_most_13_m_wide_on_X_and_Z_and_its_bottom_is_at_y_0() => Check();
    [Fact] public void AC17_the_ground_covers_minus_430_to_430_on_X_and_Z_with_its_top_at_y_0() => Check();
    [Fact] public void AC18_Camera_is_the_current_perspective_camera_with_a_vertical_field_of_view_of_50() => Check();
    [Fact] public void AC18_the_camera_starts_at_the_start_camera_position() => Check();
    [Fact] public void AC18_the_camera_looks_at_the_centre_within_0_1_degrees() => Check();
    [Fact] public void AC18_C5_the_camera_looks_with_plus_Y_up() => Check();
    [Fact] public void AC19_K1_the_camera_actions_are_bound_to_their_physical_keys() => Check();
    [Fact] public void AC19_with_the_editor_hidden_W_for_half_a_second_moves_the_camera_as_MoveByKeys_forward() => Check();
    [Fact] public void AC19_the_Up_arrow_does_the_same_as_W() => Check();
    [Fact] public void AC19_A_D_S_and_the_Left_Right_and_Down_arrows_move_as_their_rows_of_K1_say() => Check();
    [Fact] public void AC19_Q_for_half_a_second_turns_to_yaw_0_and_E_to_yaw_90() => Check();
    [Fact] public void AC19_W_and_S_held_together_change_nothing() => Check();
    [Fact] public void AC20_typing_in_the_code_area_types_wasdqe_and_leaves_the_camera() => Check();
    [Fact] public void AC20_with_the_New_File_dialog_open_the_camera_keys_leave_the_camera() => Check();
    [Fact] public void AC21_after_clicking_pause_the_Right_arrow_moves_the_camera_and_the_focus_stays_on_pause_or_none() => Check();
    [Fact] public void AC22_a_left_click_on_the_city_takes_the_focus_from_the_editor_and_keeps_it_shown() => Check();
    [Fact] public void AC22_after_clicking_the_city_W_moves_the_camera() => Check();
    [Fact] public void AC22_K3_a_right_or_middle_click_on_the_city_also_takes_the_focus_from_the_editor() => Check();
    [Fact] public void AC23_a_wheel_step_up_over_the_city_zooms_to_144_5_toward_the_ground_point_under_the_mouse() => Check();
    [Fact] public void AC23_a_wheel_step_over_the_editor_window_or_the_clock_bar_leaves_the_camera() => Check();
    [Fact] public void AC23_K4_a_wheel_step_where_the_mouse_is_above_the_horizon_zooms_toward_the_focus() => Check();
    [Fact] public void AC24_a_right_drag_over_the_city_keeps_the_grabbed_ground_point_under_the_mouse() => Check();
    [Fact] public void AC24_a_right_drag_started_over_the_editor_window_leaves_the_camera() => Check();
    [Fact] public void AC24_K5_a_right_drag_from_the_city_onto_the_editor_window_keeps_panning() => Check();
    [Fact] public void AC25_a_middle_drag_40px_right_turns_to_yaw_55_and_40px_down_tilts_to_pitch_60() => Check();
    [Fact] public void AC25_after_release_a_further_motion_changes_nothing() => Check();
    [Fact] public void AC25_a_middle_drag_started_over_the_clock_bar_changes_nothing() => Check();
    [Fact] public void AC26_with_the_clock_paused_W_moves_the_camera_exactly_as_at_1x() => Check();
    [Fact] public void AC26_at_speed_4x_W_moves_the_camera_exactly_as_at_1x() => Check();
    [Fact] public void AC27_at_launch_the_editor_window_is_shown_with_the_focus_in_the_code_area() => Check();
    [Fact] public void AC27_ctrl_tab_hides_the_editor_window_and_shows_it_again() => Check();
    [Fact] public void AC27_while_the_stage_is_in_the_tree_the_window_cannot_be_smaller_than_1152_by_648() => Check();
    [Fact] public void AC27_S3_R6_in_a_window_forced_to_800_by_500_the_whole_UI_scales_down_to_fit_it() => Check();
    [Fact] public void AC27_S3_the_applied_code_runs_on_the_stages_city() => Check();
    [Fact] public void AC31_a_wheel_step_over_the_city_zooms_as_in_AC23_and_the_code_area_keeps_the_focus() => Check();
    [Fact] public void AC32_a_right_drag_that_leaves_the_ground_resumes_with_no_jump_when_it_comes_back() => Check();
    [Fact] public void AC33_a_held_W_stops_while_the_editor_has_the_focus_and_moves_again_once_it_is_hidden() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(CityStageAndCameraTests), CheckScript);
}

/// <summary>Spec 027 AC-15, a Godot run of its own (<c>game/tests/godot/spec027_overflow.gd</c>).</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class CityStageOverflowTests
{
    private const string CheckScript = "res://tests/godot/spec027_overflow.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC15_1700_houses_and_one_frame_leave_exactly_1681_children_in_Buildings() => Check();

    /// <summary>AC-15: "with no error printed". The run holds only that check, so everything it printed is the check's.</summary>
    [Fact]
    public void AC15_the_overflow_prints_no_error() => ScriptChecks.PrintsNoError(CheckScript);

    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(CityStageOverflowTests), CheckScript);
}

/// <summary>
/// Spec 027 AC-28, a Godot run of its own (<c>game/tests/godot/spec027_sandbox_alone.gd</c>). These hold before the
/// implementation too: they guard the sandbox against being broken or removed when the main scene moves (S4).
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class SandboxStillWorksTests
{
    private const string CheckScript = "res://tests/godot/spec027_sandbox_alone.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC28_the_sandbox_loads_with_its_City_module_boxes_editor_window_and_clock_bar() => Check();
    [Fact] public void AC28_a_run_in_the_sandbox_changes_its_city() => Check();

    /// <summary>AC-28: "Sandbox.tscn loads without errors". The run loads only the sandbox.</summary>
    [Fact]
    public void AC28_loading_and_running_the_sandbox_prints_no_error() => ScriptChecks.PrintsNoError(CheckScript);

    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(SandboxStillWorksTests), CheckScript);
}

/// <summary>What the three classes above share.</summary>
internal static class ScriptChecks
{
    public static void EveryCheckIsATest(Type testClass, string script)
    {
        var tests = testClass
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var reported = GodotChecks.Of(script).Reported;
        var unseen = reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(reported.Count > 0, $"{script} reported no check at all.\n\n" + GodotChecks.Of(script).Describe());
        Assert.True(unseen.Length == 0, $"{script} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }

    public static void PrintsNoError(string script)
    {
        var checks = GodotChecks.Of(script);
        var errors = new GodotRun("", 0, checks.Output).Errors;

        Assert.True(
            errors.Count == 0,
            $"The run of {script} printed errors:\n" + string.Concat(errors.Select(line => $"  {line}\n")) + "\n" + checks.Describe());
    }
}
