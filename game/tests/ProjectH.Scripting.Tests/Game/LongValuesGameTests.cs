using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 067 - Long values on their own line: a Modules-panel value too long to sit beside its name shows in full on the line
// below. Amends spec 007 P4 and AC-20 (D-180). No Scripting change: every criterion is a Godot check of
// game/tests/godot/spec067_long_values.gd, each at 1920 x 1080 and at 1152 x 648 (L7).
//
// Where each criterion is checked (LongValuesGameTests below):
// - AC-1: AC1_ (world_economy WorldEconomy.NORMAL on its own line, in full, right edge at price_factor's 100's).
// - AC-2: AC2_ (after %City.ScheduleWorldEconomy(Recession), one month step and a refresh, world_economy and forecast).
// - AC-3: AC3_ (surplus_mode SurplusMode.WASTE).
// - AC-4: AC4_ (the L1 rule over Population, Economy, Utilities and ForeignEvents at 260 units; the named rows, 120 below
//   intermediate_export_price; the same rule with every section unfolded, the card widened by Administration).
// - AC-5: AC5_ (a refresh moves maintenance_cost both ways; folding and vertical scroll offset kept).
// - AC-6: AC6_ (420 units: beside the name, in full; back at 260: on its own line).
// - AC-7, in the form restated by spec 058: AC7a_ (only ForeignEvents unfolded: no sideways scrolling at any width tried, the
//   same minimum width with the values on one line or two) and AC7b_ (only Population unfolded at its narrowest, happiness
//   1/3 on its own line and cut with an ellipsis, the card's width unchanged).
// - AC-8: AC8_ (the sandbox's boxes keep one line per row; WorldEconomy.NORMAL in full beside world_economy). Holds before
//   this spec too: a guard that the boxes are left alone (L6).
// - AC-9 [Look, values Scriptable]: AC9_ (the two-line row's geometry: value top at the name's bottom, values' right edge, no
//   separator between, usual spacing to the next row; value in JetBrains Mono 13, Secondary text colour, right-aligned).
// - Spec 007 P4 and AC-20 restated: spec 007's AC20_ value check (right-aligned, cut with an ellipsis when too long) still
//   holds as L4 states it, unchanged in code; see the note in spec007_city_node_and_modules_panel.gd.
//
// What no test here judges (a person's check):
// - That a two-line row reads as one row on screen: the name and its value look like they belong together, the value line
//   does not look like a row of its own, at 1920 x 1080 and at 1152 x 648.

/// <summary>Spec 067 AC-1 to AC-9. Every test is one check of <c>game/tests/godot/spec067_long_values.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class LongValuesGameTests
{
    private const string CheckScript = "res://tests/godot/spec067_long_values.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC1_at_1920_by_1080_world_economy_NORMAL_is_on_its_own_line_in_full_at_the_right_edge_of_price_factor_100() => Check();
    [Fact] public void AC1_at_1152_by_648_world_economy_NORMAL_is_on_its_own_line_in_full_at_the_right_edge_of_price_factor_100() => Check();
    [Fact] public void AC2_at_1920_by_1080_after_a_scheduled_recession_world_economy_and_forecast_show_RECESSION_on_their_own_lines_in_full() => Check();
    [Fact] public void AC2_at_1152_by_648_after_a_scheduled_recession_world_economy_and_forecast_show_RECESSION_on_their_own_lines_in_full() => Check();
    [Fact] public void AC3_at_1920_by_1080_surplus_mode_WASTE_is_on_its_own_line_in_full() => Check();
    [Fact] public void AC3_at_1152_by_648_surplus_mode_WASTE_is_on_its_own_line_in_full() => Check();
    [Fact] public void AC4_at_1920_by_1080_with_four_sections_unfolded_a_value_is_on_the_names_line_exactly_when_it_fits_beside_it() => Check();
    [Fact] public void AC4_at_1152_by_648_with_four_sections_unfolded_a_value_is_on_the_names_line_exactly_when_it_fits_beside_it() => Check();
    [Fact] public void AC4_at_1920_by_1080_count_budget_price_factor_immigrants_tourism_factor_stay_on_the_names_line_and_120_moves_below_intermediate_export_price() => Check();
    [Fact] public void AC4_at_1152_by_648_count_budget_price_factor_immigrants_tourism_factor_stay_on_the_names_line_and_120_moves_below_intermediate_export_price() => Check();
    [Fact] public void AC4_at_1920_by_1080_with_every_section_unfolded_the_card_widens_and_a_value_is_on_the_names_line_exactly_when_it_fits() => Check();
    [Fact] public void AC4_at_1152_by_648_with_every_section_unfolded_the_card_widens_and_a_value_is_on_the_names_line_exactly_when_it_fits() => Check();
    [Fact] public void AC5_at_1920_by_1080_a_refresh_moves_maintenance_cost_below_and_back_keeping_folding_and_scroll_offset() => Check();
    [Fact] public void AC5_at_1152_by_648_a_refresh_moves_maintenance_cost_below_and_back_keeping_folding_and_scroll_offset() => Check();
    [Fact] public void AC6_at_1920_by_1080_at_420_units_world_economy_is_on_the_names_line_in_full_and_back_at_260_on_its_own_line() => Check();
    [Fact] public void AC6_at_1152_by_648_at_420_units_world_economy_is_on_the_names_line_in_full_and_back_at_260_on_its_own_line() => Check();
    [Fact] public void AC7a_at_1920_by_1080_with_ForeignEvents_unfolded_the_card_never_scrolls_sideways_and_its_minimum_width_ignores_the_values() => Check();
    [Fact] public void AC7a_at_1152_by_648_with_ForeignEvents_unfolded_the_card_never_scrolls_sideways_and_its_minimum_width_ignores_the_values() => Check();
    [Fact] public void AC7b_at_1920_by_1080_at_the_narrowest_a_happiness_of_a_third_is_on_its_own_line_cut_with_an_ellipsis_and_the_card_keeps_its_width() => Check();
    [Fact] public void AC7b_at_1152_by_648_at_the_narrowest_a_happiness_of_a_third_is_on_its_own_line_cut_with_an_ellipsis_and_the_card_keeps_its_width() => Check();
    [Fact] public void AC8_at_1920_by_1080_every_box_value_is_on_its_names_line_and_world_economy_NORMAL_shows_in_full() => Check();
    [Fact] public void AC8_at_1152_by_648_every_box_value_is_on_its_names_line_and_world_economy_NORMAL_shows_in_full() => Check();
    [Fact] public void AC9_at_1920_by_1080_a_two_line_row_reads_as_one_row() => Check();
    [Fact] public void AC9_at_1152_by_648_a_two_line_row_reads_as_one_row() => Check();
    [Fact] public void AC9_at_1920_by_1080_a_value_on_its_own_line_is_jetbrains_mono_13_secondary_and_right_aligned() => Check();
    [Fact] public void AC9_at_1152_by_648_a_value_on_its_own_line_is_jetbrains_mono_13_secondary_and_right_aligned() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(LongValuesGameTests), CheckScript);

    [Fact]
    public void The_long_values_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
