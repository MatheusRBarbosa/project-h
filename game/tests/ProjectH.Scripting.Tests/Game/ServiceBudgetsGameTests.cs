using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 059 - Service budgets: money per building makes hospitals, police, fire crews and schools do more; one salary for all
// service staff; patients in hospital are off work. The criteria about the game; the Scripting criteria are in
// ServiceBudgets/ServiceBudgetsTests.cs.
//
// Where each criterion is checked:
// - AC-15 (chance events off, D-171: the Modules panel's rows and their places, the sandbox's boxes showing the new rows
//   reachable by scrolling, every box's size and row spacing as before, the event boxes still showing every row without
//   scrolling, and the Modules card's narrowest width at 1152 x 648 with only one of the five sections unfolded, as measured
//   before this spec on the rebuilt game: Population 165 and Health 197, where the spec's numbers (174, 206) came from the
//   game before the data loss; Security 204, Emergency 220 and Education 259 as the spec gives): ServiceBudgetsGameTests below (game/tests/godot/spec059_service_budgets.gd). Its code-assistance part
//   (the new members offered, set_budget's list opening with exactly the four ServiceType options) is
//   ServiceBudgetEditorTests.AC15_* (Scripting), since the editor takes its offers from CodeAssist.
// - AC-11's Godot check (the City node's Health group lists HealthBaseCost and no HealthBaseSalary) and the Contract (no new
//   City node property): below.
// - Earlier Godot checks restated by this spec (HealthBaseSalary removed; Health's cost 1000 + staff x 100 + budget; the new
//   rows): spec 007 (PROPERTIES, NOT_BELOW_ZERO, SECTION_TEXTS, VARIABLE_COUNT, SPEC006_AC1_CITY, AC-7 "4 1300", AC-15
//   "2600"), spec 011 (VARIABLES, PROPERTIES, SPEC006_AC1_CITY and SPEC006_AC1_TEXTS, AC-5 "4 1300" and "5 1300", AC-9
//   "2600"), spec 011 editor alone (VARIABLES), spec 015, 016, 017, 018 and 019 (PROPERTIES), spec 043 sandbox boxes (13
//   value labels in the Education box).
//
// What no test here judges (a person's check):
// - The look of the Population, Health, Security, Emergency and Education boxes with their new rows at 1152 x 648 and
//   1920 x 1080: scrolling a box to budget_bonus or off_work should feel like scrolling to any other row.

/// <summary>Spec 059 AC-15 and AC-11's Godot check. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec059_service_budgets.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class ServiceBudgetsGameTests
{
    private const string CheckScript = "res://tests/godot/spec059_service_budgets.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC15_on_a_new_launch_the_Modules_panel_lists_the_new_variables_in_their_places_each_with_0() => Check();
    [Fact] public void AC15_at_1920_by_1080_the_sandboxs_boxes_show_the_new_rows_reachable_by_scrolling_their_box() => Check();
    [Fact] public void AC15_at_1152_by_648_the_sandboxs_boxes_show_the_new_rows_reachable_by_scrolling_their_box() => Check();
    [Fact] public void AC15_at_1920_by_1080_all_twenty_boxes_keep_their_size_and_place() => Check();
    [Fact] public void AC15_at_1152_by_648_all_twenty_boxes_keep_their_size_and_place() => Check();
    [Fact] public void AC15_at_1920_by_1080_every_box_is_about_198_units_tall_as_before() => Check();
    [Fact] public void AC15_at_1152_by_648_every_box_is_about_198_units_tall_as_before() => Check();
    [Fact] public void AC15_at_1920_by_1080_every_boxs_rows_are_2_apart_as_before() => Check();
    [Fact] public void AC15_at_1152_by_648_every_boxs_rows_are_2_apart_as_before() => Check();
    [Fact] public void AC15_at_1920_by_1080_the_three_event_boxes_still_show_every_row_without_scrolling() => Check();
    [Fact] public void AC15_at_1152_by_648_the_three_event_boxes_still_show_every_row_without_scrolling() => Check();
    [Fact] public void AC15_at_1152_by_648_with_only_Population_unfolded_the_cards_narrowest_width_is_165() => Check();
    [Fact] public void AC15_at_1152_by_648_with_only_Health_unfolded_the_cards_narrowest_width_is_197() => Check();
    [Fact] public void AC15_at_1152_by_648_with_only_Security_unfolded_the_cards_narrowest_width_is_204() => Check();
    [Fact] public void AC15_at_1152_by_648_with_only_Emergency_unfolded_the_cards_narrowest_width_is_220() => Check();
    [Fact] public void AC15_at_1152_by_648_with_only_Education_unfolded_the_cards_narrowest_width_is_275() => Check(); // renamed by spec 060 (AC-12): the card grows to show build_research_centre(x?, z?)
    [Fact] public void AC11_the_City_nodes_Health_group_lists_HealthBaseCost_and_no_HealthBaseSalary() => Check();
    [Fact] public void Contract_the_City_node_has_no_inspector_property_for_the_new_budgets_or_off_work() => Check();

    /// <summary>B2, Out of scope: no scene saves HealthBaseSalary or a new budget on City.</summary>
    [Theory]
    [InlineData("Stages/Sandbox/Sandbox.tscn")]
    [InlineData("Stages/City/CityStage.tscn")]
    public void AC11_the_scene_saves_no_HealthBaseSalary_and_no_new_budget_on_City(string file)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        var start = Array.FindIndex(lines, line => line.StartsWith("[node name=\"City\"", StringComparison.Ordinal));
        Assert.True(start >= 0, $"{file} has no node named City.");
        var section = lines.Skip(start + 1).TakeWhile(line => !line.StartsWith('[')).Select(line => line.Trim()).ToArray();

        Assert.DoesNotContain(section, line => line.Contains("BaseSalary", StringComparison.Ordinal)
            || line.Contains("BudgetBonus", StringComparison.Ordinal) || line.Contains("OffWork", StringComparison.Ordinal)
            || line.StartsWith("SecurityBudget", StringComparison.Ordinal) || line.StartsWith("EmergencyBudget", StringComparison.Ordinal)
            || line.StartsWith("EducationBudget", StringComparison.Ordinal));
    }

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(ServiceBudgetsGameTests), CheckScript);

    [Fact]
    public void The_service_budget_checks_print_no_script_error() => AdministrationGameTests.NoScriptError(CheckScript);
}
