using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 052 - Internal events: a rare economic crisis slows shops, workshops and offices, and a rare outbreak makes more
// people ill, both forecast one month ahead and fading. The criteria about the game; the Scripting criteria are in
// InternalEvents/InternalEventsModuleTests.cs, InternalEvents/InternalEventsMonthStepTests.cs and
// CodeAssistance/InternalEventsCodeAssistTests.cs.
//
// Where each criterion is checked:
// - AC-15 (the Modules panel's InternalEvents section, last, after ForeignEvents, with the eight variables of AC-1 and no
//   methods, economic_crisis false on a new launch; after %City.ScheduleCrisis() and one month step the section and the
//   sandbox's InternalEvents box show economic_crisis true and production_cut 30), AC-16 (twenty boxes in four columns and
//   five full rows, InternalEvents fourth in the fifth row, every box the same size, InternalEvents' eight rows and every row
//   of NaturalEvents and ForeignEvents with no scroll bar, rows 4 apart or, D-181, 2 apart in every box when the eight rows
//   need it), AC-18 (no inspector property; a relaunch shows economic_crisis false and extra_sickness 0), AC-30
//   (extra_sickness 3.3333333333333335 in full, in the panel on its own line when it does not fit, and in the 1920 x 1080
//   box on its row) and C4 (%City.ScheduleCrisis(), ScheduleOutbreak(), ScheduleFestival(), methods):
//   InternalEventsGameTests below (game/tests/godot/spec052_internal_events.gd). AC-29's "The City node's three schedule
//   methods hold no number" is InternalEventsModuleTests.AC29_C4_*.
// - Earlier Godot checks restated by this spec (twenty modules; InternalEvents in the fourth place of the fifth row, so the
//   grid is full, D-179; the eight rows of InternalEvents need its rows 2 apart, so every box's rows are 2 apart, D-181,
//   measured on a prototype: 8 rows of 18 units and 7 gaps of 4 make 172 units in a scroll area of 163, 2 apart 158):
//   spec 003 AC-24 (the texts on the editor screen gain InternalEvents); spec 007 (SECTIONS, SECTION_TEXTS,
//   VARIABLE_COUNT gain InternalEvents, AC13_ twenty sections); spec 011 (MODULES, VARIABLES, the texts at 0 and of spec 006
//   AC-1's city gain InternalEvents, AC7_ twenty boxes, AC15_ twenty boxes, the fourth place of the fifth row no longer
//   empty) and spec 011 AC-6 (the editor alone shows InternalEvents of a new city); spec 014 AC3_ (twenty boxes); spec 039
//   G3a (_expect_g3a no longer expects the fourth place of the fifth row empty) and G3d (ROW_SEPARATION 2, the checks named
//   after a separation of 4 renamed after 2); the checks of specs 033 to 049 named after nineteen boxes renamed after twenty,
//   and those named after rows 4 units apart renamed after 2 (specs 043, 045, 046, 047, 048, 049); spec 049 AC-22 (the
//   InternalEvents section follows ForeignEvents and is the last); spec 051 AC-13 (twenty boxes, the fifth row Tourism,
//   NaturalEvents, ForeignEvents and InternalEvents, the fourth place of the fifth row holds InternalEvents).
//
// What no test here judges (a person's check):
// - The look of the InternalEvents box and of every box with its rows 2 apart instead of 4 (D-181), at 1920 x 1080 and at
//   1152 x 648: rows still read as separate lines, nothing looks cramped.

/// <summary>Spec 052 AC-15, AC-16, AC-18, AC-30 and C4. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec052_internal_events.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class InternalEventsGameTests
{
    private const string CheckScript = "res://tests/godot/spec052_internal_events.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC16_at_1920_by_1080_twenty_boxes_in_tree_order_InternalEvents_fourth_in_the_fifth_row_beside_ForeignEvents() => Check();
    [Fact] public void AC16_at_1920_by_1080_the_five_rows_hold_four_boxes_each_the_fifth_Tourism_NaturalEvents_ForeignEvents_and_InternalEvents() => Check();
    [Fact] public void AC16_at_1920_by_1080_all_twenty_boxes_have_the_same_size_fill_four_columns_and_five_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC16_at_1920_by_1080_InternalEvents_shows_its_eight_rows_with_no_scroll_bar() => Check();
    [Fact] public void AC16_at_1920_by_1080_NaturalEvents_and_ForeignEvents_still_show_every_row_with_no_scroll_bar() => Check();
    [Fact] public void AC16_at_1920_by_1080_every_box_has_its_rows_4_apart_or_every_box_2_apart_when_the_eight_rows_need_it() => Check();
    [Fact] public void AC16_at_1920_by_1080_the_InternalEvents_box_lists_the_variables_of_AC1_with_their_values() => Check();
    [Fact] public void AC16_at_1152_by_648_twenty_boxes_in_tree_order_InternalEvents_fourth_in_the_fifth_row_beside_ForeignEvents() => Check();
    [Fact] public void AC16_at_1152_by_648_the_five_rows_hold_four_boxes_each_the_fifth_Tourism_NaturalEvents_ForeignEvents_and_InternalEvents() => Check();
    [Fact] public void AC16_at_1152_by_648_all_twenty_boxes_have_the_same_size_fill_four_columns_and_five_rows_and_stay_inside_the_window() => Check();
    [Fact] public void AC16_at_1152_by_648_InternalEvents_shows_its_eight_rows_with_no_scroll_bar() => Check();
    [Fact] public void AC16_at_1152_by_648_NaturalEvents_and_ForeignEvents_still_show_every_row_with_no_scroll_bar() => Check();
    [Fact] public void AC16_at_1152_by_648_every_box_has_its_rows_4_apart_or_every_box_2_apart_when_the_eight_rows_need_it() => Check();
    [Fact] public void AC16_at_1152_by_648_the_InternalEvents_box_lists_the_variables_of_AC1_with_their_values() => Check();
    [Fact] public void AC15_C4_the_sandboxs_City_node_has_the_methods_ScheduleCrisis_ScheduleOutbreak_and_ScheduleFestival() => Check();
    [Fact] public void AC15_on_a_new_launch_the_InternalEvents_section_is_last_after_ForeignEvents_with_the_eight_variables_and_no_methods() => Check();
    [Fact] public void AC15_on_a_new_launch_the_InternalEvents_section_shows_economic_crisis_false() => Check();
    [Fact] public void AC15_after_ScheduleCrisis_and_one_month_step_the_InternalEvents_section_shows_economic_crisis_true_and_production_cut_30() => Check();
    [Fact] public void AC15_after_ScheduleCrisis_and_one_month_step_the_InternalEvents_box_shows_economic_crisis_true_and_production_cut_30() => Check();
    [Fact] public void AC18_the_City_node_has_no_inspector_property_for_internal_events() => Check();
    [Fact] public void AC18_after_a_relaunch_the_InternalEvents_section_shows_economic_crisis_false_and_extra_sickness_0() => Check();
    [Fact] public void AC30_at_1920_by_1080_after_ScheduleOutbreak_and_two_month_steps_the_panel_shows_extra_sickness_in_full() => Check();
    [Fact] public void AC30_at_1152_by_648_after_ScheduleOutbreak_and_two_month_steps_the_panel_shows_extra_sickness_in_full() => Check();
    [Fact] public void AC30_at_1920_by_1080_after_ScheduleOutbreak_and_two_month_steps_the_InternalEvents_box_shows_extra_sickness_on_its_row_not_cut() => Check();

    /// <summary>C4, AC-18: no scene saves an internal events value on City.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC18_C4_the_scene_saves_no_internal_events_value_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.Contains("Internal", StringComparison.OrdinalIgnoreCase)
            || line.Contains("Crisis", StringComparison.OrdinalIgnoreCase) || line.Contains("Outbreak", StringComparison.OrdinalIgnoreCase)
            || line.Contains("Festival", StringComparison.OrdinalIgnoreCase) || line.Contains("Sickness", StringComparison.OrdinalIgnoreCase)
            || line.Contains("ProductionCut", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>C4: "Nothing in the game calls them": the schedule methods are called only by the City node's own methods (and the checks).</summary>
    [Theory]
    [InlineData("ScheduleCrisis")]
    [InlineData("ScheduleOutbreak")]
    [InlineData("ScheduleFestival")]
    public void C4_nothing_in_the_game_calls_the_schedule_method_but_the_City_node(string name)
    {
        // Only meaningful once the City node has the method.
        Assert.Contains($"void {name}()", File.ReadAllText(GameFiles.PathOf("Entities/City/CityNode.cs")), StringComparison.Ordinal);

        var callers = new[] { "UI", "Stages", "Entities" }.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".gd", StringComparison.OrdinalIgnoreCase))
            .Where(file => !file.EndsWith("Entities/City/CityNode.cs", StringComparison.OrdinalIgnoreCase))
            .Where(file => File.ReadAllText(GameFiles.PathOf(file)).Contains(name, StringComparison.Ordinal))
            .ToArray();

        Assert.True(callers.Length == 0, $"These game files call {name}, which is for the checks only: " + string.Join(", ", callers));
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(InternalEventsGameTests), CheckScript);

    [Fact]
    public void The_internal_events_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
