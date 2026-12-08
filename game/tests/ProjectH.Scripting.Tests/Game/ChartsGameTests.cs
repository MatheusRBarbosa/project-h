using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 054 - Charts: a Charts window shows the month-by-month history of 18 key indicators since launch, as a line chart
// and a table. The criteria about the game, "In the game"; the Scripting criteria (AC-1 to AC-9, B3 to B7, C6's texts,
// C11's "the history adds no module, member or enum") are in Charts/CityHistoryTests.cs.
//
// Where each criterion is checked:
// - AC-10 to AC-18 and AC-19's list: ChartsGameTests below (game/tests/godot/spec054_charts.gd), on new copies of
//   CityStage.tscn and Sandbox.tscn laid out at 1152 x 648 (a 1920 x 1080 screen of game units), with chance events off,
//   real frames passing after every event, real clicks and keys sent through Input.parse_input_event. C1's size, centring,
//   title, drag limits and "keeps its place", C2's place, look values, focus and shortcut rules, C3's draw order, C4's list,
//   C5's points, scale and months, C6's table, C7's "within one frame", C8's mouse and keys and C10 are judged there, under
//   the criterion they belong to.
// - AC-19's file scan: ChartsFilesTests below (no Godot).
// - AC-10's "before the stage tells the program runner": telling the runner changes no value (the program's next line
//   runs a slot later, spec 031), so no check can see it; the February record is compared with %City read in a MonthBegan
//   handler connected after the stage's own, that is right after the stage's month step. The order in the stage's handler
//   is a review point at verify.
//
// Earlier tests this spec touches, none of which it contradicts (a throwaway prototype of the spec passed the whole suite
// unchanged): spec 012's clock bar checks (the five parts in order, the three buttons' rules) and spec 013's month progress
// bar (AC7_MonthProgress_is_under_the_row_as_wide_as_it_and_3px_high still ends it at %SpeedLabel's right edge, which C2
// keeps); spec 011's Ctrl+Tab checks (K2, K3), restated for Ctrl+G here; spec 028's drag rules, applied to the Charts window
// here; spec 038's AC4_CellLabel_is_drawn_before_CodeEditorWindow_and_ClockBar and AC-6 (hidden over the editor and the
// clock bar), extended to the Charts window by AC18_C3_... and AC15_the_cell_label_... here; spec 027's camera checks over
// the editor window (AC-23, AC-24), extended to the Charts window by the AC-15 checks here. The Charts window is hidden at
// launch, so every earlier check of the stages still sees what it saw.
//
// What no test here judges (a person's check, screenshots at verify):
// - C1's look: a white rounded card with the card shadow, the title bar with the three dots (which do nothing), like the
//   editor window; C9's look: the list on #F5F5F7, labels Inter Regular 13 in #1D1D1F, headers Inter SemiBold 11 in
//   #6E6E73, the selected row #0A84FF with white text, the chart line 2 px #0A84FF with small dots, axis text Inter
//   Regular 12 in #6E6E73 (only the table's JetBrains Mono Regular 13 is checked); C4's layout (the list 260 wide on the
//   left; the label and latest value at the top right, the chart under them, the table under the chart); C5's drawn line
//   (straight segments between the points, no point and a joined line around a NaN value), the scale ends at the left and
//   the months under the chart's two ends; C6's table scrolling when longer than its area and the wheel scrolling it;
// - C11's "no value of Tuning written out under game/UI/, game/Entities/ or game/Stages/": a review of the diff at verify.

/// <summary>Spec 054 AC-10 to AC-19. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec054_charts.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class ChartsGameTests
{
    private const string CheckScript = "res://tests/godot/spec054_charts.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- AC-10: the history on the City stage ---

    [Fact] public void AC10_right_after_launch_the_history_has_one_record_January_2100_with_population_100_and_budget_10000() => Check();
    [Fact] public void AC10_when_February_2100_begins_there_are_2_records_the_second_with_the_values_right_after_that_step() => Check();
    [Fact] public void AC10_while_the_clock_is_paused_no_record_is_added() => Check();
    [Fact] public void AC10_B2_one_frame_that_crosses_twelve_months_records_each_month_in_date_order_into_the_next_year() => Check();

    // --- AC-11: the button and the shortcut (C2) ---

    [Fact] public void AC11_the_clock_bar_has_a_ChartsButton_in_ClockBar_tscn_reading_Charts_8_right_of_the_speed_label_and_centred_on_the_card() => Check();
    [Fact] public void AC11_the_month_progress_bar_still_runs_from_the_date_left_edge_to_the_speed_label_right_edge() => Check();
    [Fact] public void AC11_C2_the_button_is_Inter_Regular_13_in_1D1D1F_24_high_with_8_padding_and_never_takes_the_focus() => Check();
    [Fact] public void AC11_C2_the_button_draws_no_fill_or_focus_outline_a_E8E8ED_box_under_the_mouse_and_a_D2D2D7_box_held_down() => Check();
    [Fact] public void AC11_ChartsWindow_is_hidden_at_launch_a_click_on_the_button_shows_it_and_a_second_click_hides_it() => Check();
    [Fact] public void AC11_a_click_on_the_button_leaves_the_focus_in_the_code_area() => Check();
    [Fact] public void AC11_toggle_charts_has_exactly_one_event_ctrl_G() => Check();
    [Fact] public void AC11_ctrl_G_shows_the_window_and_hides_it_again() => Check();
    [Fact] public void AC11_ctrl_G_with_the_focus_in_the_code_area_toggles_the_window_and_types_nothing() => Check();
    [Fact] public void AC11_C2_ctrl_G_matched_exactly_and_never_on_a_held_keys_repeat() => Check();
    [Fact] public void AC11_ctrl_tab_shows_and_hides_the_editor_and_leaves_the_charts_window_as_it_is() => Check();
    [Fact] public void AC11_with_the_New_File_dialog_open_ctrl_G_does_nothing() => Check();

    // --- AC-12: the window shown for the first time (C1, C4, C5, C6) ---

    [Fact] public void AC12_shown_for_the_first_time_the_window_is_centred_1100_by_640_game_units_and_titled_Charts() => Check();
    [Fact] public void AC12_the_list_shows_the_four_headers_and_the_18_labels_in_order_with_Population_selected() => Check();
    [Fact] public void AC12_the_chart_has_1_dot_in_the_middle_and_the_table_1_row_January_2100_and_100() => Check();
    [Fact] public void AC12_FirstMonth_reads_January_2100_LastMonth_is_empty_and_the_scale_reads_0_and_100() => Check();
    [Fact] public void AC12_C9_the_table_is_JetBrains_Mono_Regular_13() => Check();

    // --- AC-13, AC-14: three months, then a fourth while shown (C5, C6, C7) ---

    [Fact] public void AC13_after_three_months_clicking_Budget_shows_3_points_the_scale_the_months_and_3_rows_March_first() => Check();
    [Fact] public void AC14_with_Budget_selected_when_April_2100_begins_the_chart_has_4_points_and_April_heads_the_table_within_one_frame() => Check();

    // --- AC-15: mouse, keys and dragging (C1, C8) ---

    [Fact] public void AC15_a_wheel_step_over_the_window_does_not_zoom_the_camera() => Check();
    [Fact] public void AC15_a_right_drag_that_starts_over_the_window_does_not_pan_the_camera() => Check();
    [Fact] public void AC15_the_cell_label_is_hidden_while_the_mouse_is_over_the_window() => Check();
    [Fact] public void AC15_with_the_focus_in_the_editor_a_click_on_Budget_selects_it_and_takes_the_focus_away_from_the_editor() => Check();
    [Fact] public void AC15_after_that_click_holding_W_pans_the_camera() => Check();
    [Fact] public void AC15_a_title_bar_drag_moves_the_window_by_the_mouse_motion() => Check();
    [Fact] public void AC15_dragged_far_up_down_right_and_left_the_window_stops_at_spec_028s_limits() => Check();
    [Fact] public void AC15_C1_hidden_and_shown_again_the_window_keeps_its_place_and_a_new_copy_starts_centred() => Check();

    // --- AC-16: which window is in front (C3) ---

    [Fact] public void AC16_with_the_editor_shown_opening_the_charts_window_puts_it_in_front_of_the_editor() => Check();
    [Fact] public void AC16_a_click_on_the_editor_then_puts_the_editor_in_front_and_opening_the_charts_window_again_puts_it_back() => Check();

    // --- AC-17: the sandbox (C10) ---

    [Fact] public void AC17_the_sandbox_has_the_button_and_a_hidden_ChartsWindow_that_a_click_shows() => Check();
    [Fact] public void AC17_the_sandbox_window_shows_the_sandbox_citys_history_month_by_month() => Check();
    [Fact] public void AC17_C2_ctrl_G_on_the_sandbox_shows_the_window_and_hides_it_again() => Check();

    // --- AC-18: behind the clock bar, in front of the rest (C3) ---

    [Fact] public void AC18_on_the_City_stage_with_the_window_dragged_under_the_clock_bar_the_bar_is_in_front_and_pause_pauses() => Check();
    [Fact] public void AC18_on_the_sandbox_with_the_window_dragged_under_the_clock_bar_the_bar_is_in_front_and_pause_pauses() => Check();
    [Fact] public void AC18_C3_the_charts_window_is_drawn_in_front_of_the_city_and_the_module_boxes_and_the_cell_label_behind_it() => Check();

    // --- AC-19: the list comes from Scripting (C11) ---

    [Fact] public void AC19_the_window_list_shows_exactly_the_groups_and_labels_of_table_A() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(ChartsGameTests), CheckScript);

    [Fact]
    public void The_charts_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}

/// <summary>
/// Spec 054 AC-19 (C11), the part a file search sees: no <c>.cs</c>, <c>.tscn</c> or <c>.gd</c> file under <c>game/UI/</c>,
/// <c>game/Entities/</c> or <c>game/Stages/</c> holds a label or key of table A as a string, comments aside and lines that
/// are only an inspector attribute (<c>[ExportGroup("Population")]</c>) aside.
/// </summary>
public class ChartsFilesTests
{
    /// <summary>Table A's labels and keys, written here from the spec (AC-1 checks CityHistory.Indicators against the same table).</summary>
    private static readonly string[] LabelsAndKeys =
    [
        "Population", "Happiness", "Employment rate", "Budget", "Income", "Expenses", "Profit", "Housing demand", "Commercial demand",
        "Basic industry demand", "Intermediate industry demand", "High-tech industry demand", "Office demand",
        "Basic goods export price", "Processed goods export price", "High-tech export price", "Utility import price", "Utility export price",
        "Population.count", "Population.happiness", "Population.employment_rate", "Economy.budget", "Economy.income", "Economy.expenses",
        "Economy.profit", "Housing.demand", "Commercial.demand", "Industry.demand", "Industry.tier_demand(IndustryTier.INTERMEDIATE)",
        "Industry.tier_demand(IndustryTier.HIGH_TECH)", "Offices.demand", "Economy.basic_export_price",
        "Economy.intermediate_export_price", "Economy.high_tech_export_price", "Economy.utility_import_price", "Economy.utility_export_price",
    ];

    private static readonly string[] Extensions = [".cs", ".tscn", ".gd"];

    /// <summary>A line that is only an inspector attribute: [ExportGroup("…")], [ExportSubgroup("…")], [ExportCategory("…")].</summary>
    private static readonly Regex InspectorAttribute = new(@"^\s*\[\s*Export(Group|Subgroup|Category)\s*\(\s*""[^""]*""\s*(,\s*""[^""]*""\s*)?\)\s*\]\s*$", RegexOptions.Compiled);

    [Fact]
    public void AC19_no_file_under_UI_Entities_or_Stages_holds_a_label_or_key_of_table_A_as_a_string()
    {
        var files = GameFiles.FilesUnder("UI").Concat(GameFiles.FilesUnder("Entities")).Concat(GameFiles.FilesUnder("Stages"))
            .Where(file => Extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
            .ToArray();
        Assert.NotEmpty(files);

        var problems = new List<string>();
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(GameFiles.PathOf(file));
            for (var index = 0; index < lines.Length; index++)
            {
                var line = lines[index];
                if (IsComment(line) || InspectorAttribute.IsMatch(line))
                {
                    continue;
                }

                foreach (var text in LabelsAndKeys.Where(text => line.Contains($"\"{text}\"", StringComparison.Ordinal)))
                {
                    problems.Add($"game/{file}:{index + 1}: \"{text}\"");
                }
            }
        }

        Assert.True(problems.Count == 0,
            "The Charts window takes its groups, labels and keys from CityHistory.Indicators (C11); these files write them out:\n  "
            + string.Join("\n  ", problems));
    }

    private static bool IsComment(string line)
    {
        var text = line.TrimStart();
        return text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal)
            || text.StartsWith('#') || text.StartsWith(';');
    }
}
