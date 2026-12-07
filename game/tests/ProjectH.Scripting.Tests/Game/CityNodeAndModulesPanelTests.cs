using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 007 - City-state node and modules panel, the Godot side. The Scripting side (AC-1 to AC-3, AC-27 to
// AC-29) is in CityModules/ModuleDescriptionTests.cs and CityModules/HostValuesTests.cs.
//
// What no test here can judge, and stays a person's check in the running game or the Godot editor:
// - AC-10 (tweaking in the inspector, the remote tree and the timed refresh), AC-11 (nothing kept between
//   launches), AC-19 (interaction), AC-21 (fold arrow), AC-22 (fitting and scrolling), AC-23 (nothing else
//   on the screen changed);
// - of AC-20, how it looks on screen, the 4 px space between sections, the hairline before the methods and
//   the 8 px inner spacing (the values are checked below);
// - AC-18's timer actually firing every 0.5 s while the game runs (AC-10 step 3); the check reads the interval.
// And by review: AC-26. One part of it, "no second copy of the module list outside game/Scripting/", has a
// guard below that reads the files.
// AC-24 (build, tests, import, Godot build, headless run) is spec 003 AC-22's tests in MacosLookAndCaretTests,
// plus `dotnet build` and the headless `--build-solutions`. AC-25 is the spec 002/003 checks in
// MacosLookAndCaretTests and MacosLookAndCaretCardTests, updated for the names and texts spec 007 changed.
//
// Changed by spec 011 ("Changes to earlier specs"): %City is in the sandbox (res://Stages/Sandbox/Sandbox.tscn).
// The AC-4, AC-5, AC-6, AC-30 and AC-31 checks read the sandbox's %City; the AC-7, AC-8, AC-9 and AC-14 to AC-17
// checks, and the AC-20 checks that set the city to 0, build a copy of the sandbox and use its %City and %CodeEditor.
// AC-10 and AC-11 ([Look]) open Sandbox.tscn instead of CodeEditor.tscn to select City.

/// <summary>
/// Spec 007: what the criteria say about the running game. Every test that is a single <c>Check()</c> is one
/// check of <c>game/tests/godot/spec007_city_node_and_modules_panel.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class CityNodeAndModulesPanelTests
{
    private const string CheckScript = "res://tests/godot/spec007_city_node_and_modules_panel.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- City node: what it is and what it exports ---

    [Fact] public void AC4_city_is_a_scene_unique_Node_with_the_CityNode_script() => Check();
    [Fact] public void AC4_exported_properties_are_exactly_those_of_N2_and_spec_016_each_once() => Check();
    [Fact] public void AC4_whole_values_are_int_and_the_others_float() => Check();
    [Fact] public void AC4_properties_sit_in_seven_groups_named_and_ordered_like_the_modules() => Check();
    [Fact] public void AC4_profit_and_operational_cost_have_no_exported_property() => Check();
    [Fact] public void AC5_whole_values_and_the_three_health_amounts_cannot_go_below_0() => Check();
    [Fact] public void AC5_tax_rates_are_limited_to_0_to_100() => Check();
    [Fact] public void AC5_every_other_property_has_no_range_hint() => Check();
    [Fact] public void AC31_whole_values_cannot_go_above_the_largest_int() => Check();
    /// <summary>Changed after VERIFIED (2026-11-11, D-044): the saved starting values are the user's; only their range is checked.</summary>
    [Fact] public void AC6_every_exported_property_is_inside_its_range_hint_and_every_float_is_finite_and_not_minus_zero() => Check();

    // --- City node: the properties are the city ---

    [Fact] public void AC7_a_run_reads_the_values_set_on_the_node() => Check();
    [Fact] public void AC7_a_run_that_fails_to_parse_changes_nothing_on_the_node() => Check();
    [Fact] public void AC8_script_changes_stay_on_the_node() => Check();
    [Fact] public void AC9_changes_made_before_a_runtime_error_stay() => Check();

    // --- City node: only plain numbers ---

    [Fact] public void AC30_EconomyBudget_ignores_NaN_and_both_infinities() => Check();
    [Fact] public void AC30_HealthBudget_set_to_minus_zero_reads_zero_with_a_positive_sign() => Check();
    [Fact] public void AC30_every_float_property_ignores_non_finite_values_and_stores_minus_zero_as_zero() => Check();

    // --- Modules panel ---

    [Fact] public void AC12_the_right_card_is_ModulesPanel_and_there_is_no_FunctionsPanel() => Check();
    [Fact] public void AC12_the_title_of_the_card_reads_Modules() => Check();
    [Fact] public void AC12_the_text_no_functions_available_yet_appears_nowhere() => Check();

    /// <summary>These names and types are spec 002's, so this one holds before the implementation: it guards against a change.</summary>
    [Fact] public void AC12_the_other_scene_unique_names_keep_their_node_types() => Check();

    [Fact] public void AC13_eight_folded_sections_titled_like_the_modules_in_order() => Check();
    [Fact] public void AC14_each_unfolded_section_lists_its_variables_with_values_then_its_methods() => Check();
    [Fact] public void AC15_after_a_refresh_the_values_are_those_of_the_node() => Check();
    [Fact] public void AC16_after_a_run_that_succeeds_the_panel_shows_the_change_at_its_next_refresh() => Check();
    [Fact] public void AC16_after_a_run_that_fails_the_panel_shows_the_change_at_its_next_refresh() => Check();
    [Fact] public void AC17_folding_survives_a_run_and_a_refresh() => Check();
    [Fact] public void AC18_the_panel_refreshes_every_half_second() => Check();

    // --- Modules panel: look values (how it looks on screen is a person's check) ---

    [Fact] public void AC20_section_titles_are_inter_semibold_14_in_the_text_colour() => Check();
    [Fact] public void AC20_section_title_bar_has_no_fill_and_a_tab_fill_hover_box_with_6px_corners() => Check();
    [Fact] public void AC20_unfolded_content_box_is_white_with_8px_corners_no_border_and_no_shadow() => Check();
    [Fact] public void AC20_names_and_methods_are_jetbrains_mono_regular_13_in_the_text_colour() => Check();
    [Fact] public void AC20_values_are_jetbrains_mono_regular_13_secondary_right_aligned_and_cut_off_with_an_ellipsis() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(CityNodeAndModulesPanelTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}

/// <summary>
/// Spec 007 AC-26 [Review], the one part a file search can guard: "The panel takes module names, member names,
/// parameter names and value texts from CityModules. No second copy of that list exists outside game/Scripting/."
/// No Godot needed. It holds before the implementation and guards against a copy being added.
/// </summary>
public class CityNodeAndModulesPanelFilesTests
{
    /// <summary>
    /// Script-visible member names of spec 006 M1 that only a copy of the module list would hold. The short,
    /// common ones (count, demand, budget, expand, …) are left out: they would match ordinary words.
    /// </summary>
    private static readonly string[] MemberNames =
    [
        "building_count", "staff_count", "waiting_time", "unattended_patients", "operational_cost",
        "housing_tax_rate", "commercial_tax_rate", "industry_tax_rate", "tax_revenue", "maintenance_cost",
        "set_tax_rate", "set_budget", "hire_staff", "fire_staff", "build_cost", "treatment_rate",
    ];

    [Fact]
    public void AC26_no_copy_of_the_module_member_names_under_UI_or_Entities()
    {
        var pattern = new Regex($@"\b({string.Join("|", MemberNames)})\b");
        var found = new List<string>();
        foreach (var folder in new[] { "UI", "Entities" })
        {
            foreach (var file in GameFiles.FilesUnder(folder).Where(IsSourceOrScene))
            {
                var lines = File.ReadAllLines(GameFiles.PathOf(file));
                for (var index = 0; index < lines.Length; index++)
                {
                    var line = lines[index];
                    if (IsComment(line))
                    {
                        continue;
                    }

                    var match = pattern.Match(line);
                    if (match.Success)
                    {
                        found.Add($"game/{file}:{index + 1}: {match.Value}");
                    }
                }
            }
        }

        Assert.True(
            found.Count == 0,
            "The module list of spec 006 M1 is written out under game/UI/ or game/Entities/; the panel must take it from "
            + "CityModules (spec 007 AC-26):\n" + string.Concat(found.Select(line => $"  {line}\n")));
    }

    private static bool IsSourceOrScene(string file)
        => Path.GetExtension(file).ToLowerInvariant() is ".cs" or ".tscn" or ".tres" or ".gd";

    /// <summary>A line that is only a comment: naming a member in a comment is not a copy of the list.</summary>
    private static bool IsComment(string line)
    {
        var text = line.TrimStart();
        return text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith("///", StringComparison.Ordinal)
            || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal);
    }
}
