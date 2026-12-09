using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 051 - Foreign events: a world economy in boom, normal or recession, drawn once a year, moves trade prices, newcomers
// from abroad and tourists. The criteria about the game; the Scripting criteria are in ForeignEvents/ForeignEventsModuleTests.cs,
// ForeignEvents/ForeignEventsMonthStepTests.cs and CodeAssistance/ForeignEventsCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-12 (the Modules panel's ForeignEvents section after NaturalEvents with the five variables of AC-1 and no methods,
//   world_economy WorldEconomy.NORMAL on a new launch; after %City.ScheduleWorldEconomy(Recession) and one month step the
//   section and the sandbox's ForeignEvents box show WorldEconomy.RECESSION and 70), AC-13 (nineteen boxes in four columns
//   and five rows, ForeignEvents third in the fifth row, its fourth place empty, every box the same size, about 198 units
//   tall at 1920 x 1080, spec 039 G3, the ForeignEvents and NaturalEvents boxes with no scroll bar), AC-15 (no inspector
//   property; a relaunch shows NORMAL and 100) and C4 (%City.ScheduleWorldEconomy, a method): ForeignEventsGameTests below
//   (game/tests/godot/spec051_sandbox_boxes.gd). The section's place and texts are also in spec 007's restated checks
//   (CityNodeAndModulesPanelTests: SECTIONS and SECTION_TEXTS gain ForeignEvents) and spec 049's AC22 check (ForeignEvents
//   now the last section, right after NaturalEvents).
// - Earlier Godot checks restated by this spec (nineteen modules; boxes in four columns and five rows, D-179; W1 sets the
//   utility prices at every month step, D-178): spec 003 AC-24 (the texts on the editor screen gain ForeignEvents); spec 007
//   (SECTIONS, SECTION_TEXTS, VARIABLE_COUNT gain ForeignEvents, AC13_ nineteen sections); spec 011 (MODULES, VARIABLES, the
//   texts at 0 and of spec 006 AC-1's city gain ForeignEvents, AC7_ nineteen boxes, AC15_ nineteen boxes in four columns and
//   five rows) and spec 011 AC-6 (the editor alone shows ForeignEvents of a new city); spec 014 AC3_ (nineteen boxes, a
//   quarter wide and a fifth tall); spec 016 AC-19 and AC-20 (city B pays its 35 units of utility cover at 15 from the first
//   month step: budget 1175 after a month, 2130 after two); spec 033 AC-23, spec 035 AC-22, spec 037 AC-27, spec 039 AC-22,
//   spec 040 AC-28, spec 041 AC-26 and AC-33, spec 043 AC-26, spec 045 AC-29, spec 046 AC-29, spec 047 AC-14, spec 048 AC-15
//   and spec 049 AC-22 and AC-23 (nineteen boxes, each module's box checked in its new cell of the 4 x 5 grid by the shared
//   _expect_box_in_place of spec033_sandbox_boxes.gd; renamed after their new places).
//
// What no test here judges (a person's check):
// - The look of the nineteen narrower boxes at 1920 x 1080 and at 1152 x 648: titles and values still read well a quarter of
//   the width across, and the empty fourth place of the fifth row does not look like a missing box.

/// <summary>Spec 051 AC-12, AC-13, AC-15 and C4. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec051_sandbox_boxes.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class ForeignEventsGameTests
{
    private const string CheckScript = "res://tests/godot/spec051_sandbox_boxes.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC13_at_1920_by_1080_twenty_boxes_in_tree_order_ForeignEvents_third_in_the_fifth_row_beside_NaturalEvents() => Check();
    [Fact] public void AC13_at_1920_by_1080_rows_1_to_4_hold_four_boxes_each_and_the_fifth_holds_Tourism_NaturalEvents_ForeignEvents_and_InternalEvents() => Check();
    [Fact] public void AC13_at_1920_by_1080_the_fourth_place_of_the_fifth_row_holds_InternalEvents() => Check();
    [Fact] public void AC13_at_1920_by_1080_all_twenty_boxes_have_the_same_size_fill_four_columns_and_five_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC13_at_1920_by_1080_every_box_is_about_198_units_tall() => Check();
    [Fact] public void AC13_at_1920_by_1080_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC13_at_1920_by_1080_ForeignEvents_shows_its_seven_rows_with_no_scroll_bar() => Check();
    [Fact] public void AC13_at_1920_by_1080_NaturalEvents_still_shows_its_six_rows_with_no_scroll_bar() => Check();
    [Fact] public void AC13_at_1920_by_1080_the_ForeignEvents_box_lists_the_variables_of_AC1_with_their_values() => Check();
    [Fact] public void AC13_at_1152_by_648_twenty_boxes_in_tree_order_ForeignEvents_third_in_the_fifth_row_beside_NaturalEvents() => Check();
    [Fact] public void AC13_at_1152_by_648_rows_1_to_4_hold_four_boxes_each_and_the_fifth_holds_Tourism_NaturalEvents_ForeignEvents_and_InternalEvents() => Check();
    [Fact] public void AC13_at_1152_by_648_the_fourth_place_of_the_fifth_row_holds_InternalEvents() => Check();
    [Fact] public void AC13_at_1152_by_648_all_twenty_boxes_have_the_same_size_fill_four_columns_and_five_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC13_at_1152_by_648_each_box_has_its_title_at_the_top_and_its_rows_in_one_ScrollContainer_with_no_horizontal_scrolling() => Check();
    [Fact] public void AC13_at_1152_by_648_ForeignEvents_shows_its_seven_rows_with_no_scroll_bar() => Check();
    [Fact] public void AC13_at_1152_by_648_NaturalEvents_still_shows_its_six_rows_with_no_scroll_bar() => Check();
    [Fact] public void AC13_at_1152_by_648_the_ForeignEvents_box_lists_the_variables_of_AC1_with_their_values() => Check();
    [Fact] public void AC12_C4_the_sandboxs_City_node_has_the_method_ScheduleWorldEconomy() => Check();
    [Fact] public void AC12_after_ScheduleWorldEconomy_Recession_and_one_month_step_the_ForeignEvents_box_shows_RECESSION_and_70() => Check();
    [Fact] public void AC12_after_ScheduleWorldEconomy_Recession_and_one_month_step_the_ForeignEvents_section_shows_RECESSION_and_70() => Check();
    [Fact] public void AC12_on_a_new_launch_the_ForeignEvents_section_shows_world_economy_NORMAL() => Check();
    [Fact] public void AC15_the_City_node_has_no_inspector_property_for_the_world_economy() => Check();
    [Fact] public void AC15_after_a_relaunch_the_ForeignEvents_section_shows_world_economy_NORMAL_and_price_factor_100() => Check();

    /// <summary>C4, AC-15: no scene saves a world economy value on City.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC15_C4_the_scene_saves_no_world_economy_value_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.Contains("Foreign", StringComparison.OrdinalIgnoreCase)
            || line.Contains("WorldEconomy", StringComparison.OrdinalIgnoreCase) || line.Contains("PriceFactor", StringComparison.OrdinalIgnoreCase)
            || line.Contains("Immigrants", StringComparison.OrdinalIgnoreCase) || line.Contains("TourismFactor", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>C4: "Nothing in the game calls it": ScheduleWorldEconomy is called only by the City node's own method (and the checks).</summary>
    [Fact]
    public void C4_nothing_in_the_game_calls_ScheduleWorldEconomy_but_the_City_node()
    {
        var callers = new[] { "UI", "Stages", "Entities" }.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".gd", StringComparison.OrdinalIgnoreCase))
            .Where(file => !file.EndsWith("Entities/City/CityNode.cs", StringComparison.OrdinalIgnoreCase))
            .Where(file => File.ReadAllText(GameFiles.PathOf(file)).Contains("ScheduleWorldEconomy", StringComparison.Ordinal))
            .ToArray();

        Assert.True(callers.Length == 0, "These game files call ScheduleWorldEconomy, which is for the checks only: " + string.Join(", ", callers));
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(ForeignEventsGameTests), CheckScript);

    [Fact]
    public void The_foreign_events_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
