using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 068 - Deep-debt failure: a city whose budget ends 6 months in a row below -5000 fails, and the player can study why
// and start a new city. The criteria about the game, AC-15 to AC-21: the checks of game/tests/godot/spec068_deep_debt.gd,
// on new copies of CityStage.tscn and Sandbox.tscn at 1152 x 648 (a 1920 x 1080 screen of game units), with chance events
// off and EconomyBudget -1000000 set on the City node; "a month" is one %ClockBar.Advance(10) at 1x. The Scripting criteria
// AC-1 to AC-14 are in Debt/.
//
// Earlier Godot checks restated by this spec (the two new Economy rows, debt_months 0 and debt_limit -5000 on a new city,
// after high_tech_export_price): spec 007's SECTION_TEXTS (spec007_city_node_and_modules_panel.gd), spec 011's VARIABLES
// and ECONOMY_NOT_ZERO_TEXTS (spec011_sandbox_and_editor_window.gd) and VARIABLES and the not-zero texts
// (spec011_editor_alone.gd). Spec 012/013/015/030/031's clock, program and button checks are not contradicted: their cities
// never stay below -5000 for 6 months (a throwaway prototype of the spec passed them unchanged), so the clock still stops
// only with the pause button and the program runs while the clock moves until a city fails.
//
// What no test here judges (a person's check at verify, as the spec says): the failure window and the warning read clearly
// at 1152 x 648 and 1920 x 1080; the warning's red reads as a warning; E1's line is not in the Error colour (a RichTextLabel
// keeps no readable record of a line's colour); E2's line for a file that could not be written; G1's "no lines" (transport
// lines) and "the camera where it starts at launch" after Start a new city; D1's window body in Inter Regular 14 in the
// Text colour, wrapped, with 20 padding, and the button in the theme's default look; the cards' shadow.

/// <summary>Spec 068 AC-15 to AC-21. Every test is one check of <c>game/tests/godot/spec068_deep_debt.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class DeepDebtGameTests
{
    private const string CheckScript = "res://tests/godot/spec068_deep_debt.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC15_at_launch_the_warning_is_hidden() => Check();
    [Fact] public void AC15_after_1_month_the_warning_reads_fails_in_5_months_in_the_Error_colour() => Check();
    [Fact] public void AC15_C2_the_warning_is_a_white_card_24_high_centred_under_the_clock_bar_card_its_top_at_48() => Check();
    [Fact] public void AC15_C2_the_warning_text_is_Inter_SemiBold_13_with_12_padding_left_and_right() => Check();
    [Fact] public void AC15_after_4_more_months_the_warning_reads_fails_in_1_month() => Check();
    [Fact] public void AC15_setting_EconomyBudget_to_0_and_passing_a_month_hides_the_warning() => Check();
    [Fact] public void AC15_C2_while_shown_the_warning_lets_the_mouse_through_to_the_city_and_takes_no_focus() => Check();
    [Fact] public void AC16_after_6_months_the_failure_window_is_shown_centred_520_wide_and_titled_City_failed() => Check();
    [Fact] public void AC16_the_failure_window_shows_the_FailureText_of_July_2100_and_a_Start_a_new_city_button() => Check();
    [Fact] public void AC16_after_the_failure_the_warning_is_hidden() => Check();
    [Fact] public void AC16_the_clock_bar_keeps_July_2100_and_its_progress_through_30_more_seconds() => Check();
    [Fact] public void AC16_after_the_failure_slow_down_pause_and_speed_up_are_disabled() => Check();
    [Fact] public void AC16_after_the_failure_the_clock_bar_raises_no_MonthBegan_and_no_Ticked() => Check();
    [Fact] public void AC16_after_the_failure_the_Charts_button_still_toggles_the_Charts_window() => Check();
    [Fact] public void AC16_D1_the_failure_window_comes_in_front_of_the_editor_and_the_charts_window_and_the_clock_bar_stays_in_front_of_it() => Check();
    [Fact] public void AC17_the_last_record_is_July_2100_and_later_Advances_add_none() => Check();
    [Fact] public void AC17_at_5_months_one_Advance_of_25_seconds_adds_one_record_and_runs_one_month_step() => Check();
    [Fact] public void AC18_the_failure_stops_the_applied_program_with_one_console_line() => Check();
    [Fact] public void AC18_nothing_more_is_printed_through_30_more_seconds() => Check();
    [Fact] public void AC18_after_the_failure_Run_is_disabled_and_F5_does_nothing() => Check();
    [Fact] public void AC18_after_the_failure_Apply_with_valid_code_saves_it_and_starts_nothing() => Check();
    [Fact] public void AC18_after_the_failure_Apply_with_a_parse_error_shows_it_and_writes_nothing() => Check();
    [Fact] public void AC19_after_the_failure_ctrl_tab_hides_and_shows_the_editor() => Check();
    [Fact] public void AC19_after_the_failure_ctrl_G_shows_and_hides_the_charts_window() => Check();
    [Fact] public void AC19_pressing_the_editor_brings_it_in_front_of_the_failure_window() => Check();
    [Fact] public void AC19_the_failure_window_moves_by_its_title_bar() => Check();
    [Fact] public void AC19_the_failure_window_has_no_way_to_close() => Check();
    [Fact] public void AC19_after_the_failure_holding_W_pans_the_camera() => Check();
    [Fact] public void AC19_the_cell_label_is_hidden_over_the_failure_window() => Check();
    [Fact] public void AC20_start_a_new_city_starts_the_clock_over_at_January_2100_1x_running() => Check();
    [Fact] public void AC20_start_a_new_city_gives_the_City_node_its_scene_values_not_failed_and_no_district() => Check();
    [Fact] public void AC20_start_a_new_city_leaves_one_record_January_2100_and_hides_the_charts_failure_window_and_warning() => Check();
    [Fact] public void AC20_start_a_new_city_shows_the_editor_centred_with_the_saved_code_and_runs_it() => Check();
    [Fact] public void AC20_G2_start_a_new_city_keeps_the_game_windows_size_and_position() => Check();
    [Fact] public void AC21_the_Modules_panel_ends_Economy_with_debt_months_and_debt_limit_reading_minus_5000() => Check();
    [Fact] public void AC21_the_sandbox_Economy_box_ends_with_debt_months_and_debt_limit() => Check();
    [Fact] public void AC21_H1_the_sandbox_shows_no_failure_window_and_no_warning_after_6_months_below_the_line() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(DeepDebtGameTests), CheckScript);

    [Fact]
    public void The_deep_debt_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
