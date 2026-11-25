using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests.Game;

// Spec 008 - New files in the Files panel, the Godot side. The Scripting side (AC-1 to AC-6) is in
// NewFiles/NewFileNamingTests.cs.
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-31's [Look] parts (clicks behind the open dialog do nothing; after opening or creating a file, typing
//   goes straight into the code area);
// - AC-9 (right-click opens the menu at the mouse from a row, the empty space or the title; Escape and a click
//   elsewhere close it; a right click never changes the open file; the field has the keyboard focus when the
//   dialog opens), AC-25 (nothing else changed, the three dividers);
// - AC-21 (nothing kept between launches) is replaced by spec 010 AC-27 and S1-S9 (SavingCodeTests.cs);
// - of AC-22, AC-23 and AC-24, how it looks on screen: rows 8 px from the card's edges, the list with 12 files
//   and with the 40-letter name, the menu when open, the dialog centred and not dimmed behind, its close
//   button dark or absent, nothing in it in Godot's dark look, 12 px between its edge and its content (the
//   values are checked below);
// - of AC-18, that the error line is red (the console's colours are spec 002/003's and unchanged).
// AC-26 is spec 003 AC-22's tests in MacosLookAndCaretTests, plus `dotnet build` and the headless
// `--build-solutions`. AC-27 is the spec 002/003/007 checks in MacosLookAndCaretTests,
// MacosLookAndCaretCardTests and CityNodeAndModulesPanelTests, updated for "Changes to earlier specs".
// AC-28 is by review; NewFilesFilesTests below guards the parts a file search can see. Its part about running code is
// spec 031 AC-22 since spec 031 (RunApplyStopFilesTests).

/// <summary>
/// Spec 008: what the criteria say about the running game. Every test that is a single <c>Check()</c> is one
/// check of <c>game/tests/godot/spec008_new_files.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class NewFilesTests
{
    private const string CheckScript = "res://tests/godot/spec008_new_files.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- Files panel at launch ---

    [Fact] public void AC7_file_list_is_an_ItemList_in_FilesPanel_holding_only_main_ai_selected() => Check();
    [Fact] public void AC7_file_tab_is_a_TabBar_with_one_tab_titled_main_ai() => Check();

    /// <summary>
    /// Spec 002's sample program, so this one holds before the implementation: it guards against a change. Since
    /// spec 010 it holds with an empty save folder, which is what every check gets.
    /// </summary>
    [Fact] public void AC7_code_input_holds_the_sample_program() => Check();

    // --- The menu and the dialog ---

    [Fact] public void AC8_files_menu_is_a_PopupMenu_with_one_entry_New_File() => Check();
    [Fact] public void AC8_choosing_New_File_opens_the_dialog_titled_New_File() => Check();
    [Fact] public void AC8_the_dialog_buttons_are_Create_and_Cancel() => Check();
    [Fact] public void AC8_the_dialog_opens_with_an_empty_field_an_empty_preview_and_Create_disabled() => Check();
    [Fact] public void AC8_opening_again_after_typing_and_cancelling_shows_the_field_empty() => Check();
    [Fact] public void AC10_the_preview_and_Create_follow_the_typing() => Check();

    // --- Create, refuse, cancel ---

    [Fact] public void AC11_create_adds_the_file_and_opens_it_with_the_new_class_text() => Check();
    [Fact] public void AC11_enter_in_the_field_creates_the_file_the_same_way() => Check();
    [Fact] public void AC12_enter_with_a_refused_or_empty_name_does_nothing() => Check();
    /// <summary>Added in VERIFY: F6 "Enter while the name is not valid ... does nothing", with real key presses.</summary>
    [Fact] public void AC12_F6_after_enter_with_a_refused_or_empty_name_the_field_still_takes_typing() => Check();
    [Fact] public void AC12_an_existing_name_in_another_case_is_refused_in_the_dialog() => Check();
    [Fact] public void AC13_cancel_closes_the_dialog_and_changes_nothing() => Check();

    // --- The list and switching files ---

    [Fact] public void AC14_main_ai_first_then_the_files_sorted_by_name() => Check();
    [Fact] public void AC14_F1_sorting_ignores_upper_and_lower_case() => Check();
    [Fact] public void AC15_switching_files_keeps_each_files_text() => Check();
    [Fact] public void AC15_F2_opening_the_file_that_is_already_open_changes_nothing() => Check();
    [Fact] public void AC16_undo_is_empty_right_after_opening_a_file() => Check();
    [Fact] public void AC16_undo_is_empty_right_after_creating_a_file() => Check();

    // --- Run ---

    [Fact] public void AC17_run_from_a_new_open_file_runs_main_ai() => Check();
    [Fact] public void AC17_run_with_another_file_open_runs_main_ai_and_its_imports() => Check();
    [Fact] public void AC18_an_error_in_a_class_file_starts_with_that_files_name() => Check();
    [Fact] public void AC18_an_error_in_main_ai_still_starts_with_main_ai() => Check();
    [Fact] public void AC19_a_broken_file_that_nobody_imports_does_not_stop_run() => Check();
    /// <summary>Changed by spec 011: checked on a copy of the sandbox, with its %City and %CodeEditor.</summary>
    [Fact] public void AC20_run_with_another_file_open_still_uses_the_city() => Check();

    // --- Look values (how it looks on screen is a person's check) ---

    [Fact] public void AC22_rows_are_inter_regular_14_in_the_text_colour() => Check();
    [Fact] public void AC22_the_open_row_box_is_the_tab_fill_with_6px_corners() => Check();
    [Fact] public void AC22_the_hovered_row_box_is_the_tab_fill_at_50_percent_with_6px_corners() => Check();
    [Fact] public void AC22_the_list_draws_no_background() => Check();
    [Fact] public void AC22_a_long_name_is_cut_off_with_an_ellipsis_and_the_list_never_scrolls_sideways() => Check();
    [Fact] public void AC22_the_list_scrollbar_is_the_spec003_scrollbar() => Check();
    [Fact] public void AC23_files_menu_has_the_surface_fill_6px_corners_and_a_1px_hairline_border() => Check();
    [Fact] public void AC23_files_menu_entries_are_inter_regular_14_in_the_text_colour() => Check();
    [Fact] public void AC23_files_menu_entry_under_the_mouse_has_the_accent_fill_4px_corners_and_on_accent_text() => Check();
    [Fact] public void AC24_dialog_panel_is_white_with_10px_corners_no_border_and_a_soft_shadow() => Check();
    [Fact] public void AC24_dialog_title_is_inter_semibold_13_in_the_text_colour() => Check();
    [Fact] public void AC24_text_field_normal_box_is_white_with_a_1px_hairline_border_and_6px_corners() => Check();
    [Fact] public void AC24_text_field_focus_box_is_the_same_with_a_1px_accent_border() => Check();
    [Fact] public void AC24_field_text_is_inter_regular_14_in_the_text_colour_and_the_placeholder_in_the_line_number_colour() => Check();
    [Fact] public void AC24_field_caret_is_in_the_text_colour_and_selected_text_behind_the_selection_colour() => Check();
    [Fact] public void AC24_preview_is_inter_regular_13() => Check();
    [Fact] public void AC24_create_has_the_spec003_button_look() => Check();
    [Fact] public void AC24_create_disabled_box_is_the_accent_fill_at_40_percent() => Check();
    [Fact] public void AC24_cancel_normal_box_is_the_tab_fill_with_6px_corners_and_no_border() => Check();
    [Fact] public void AC24_cancel_under_the_mouse_and_held_down_has_the_hairline_fill() => Check();
    [Fact] public void AC24_cancel_text_is_in_the_text_colour() => Check();

    // --- Added after RED: look values the spec now names (AC-30), and the modal dialog (AC-31) ---

    [Fact] public void AC30_the_open_row_under_the_mouse_has_the_open_row_box() => Check();
    [Fact] public void AC30_row_text_is_the_text_colour_in_every_state() => Check();
    [Fact] public void AC30_the_list_draws_no_focus_outline_and_no_cursor_box() => Check();
    [Fact] public void AC30_create_disabled_text_is_on_accent() => Check();
    [Fact] public void AC30_create_and_cancel_draw_no_focus_box() => Check();

    /// <summary>A ConfirmationDialog is exclusive by default, so this guards against it being switched off.</summary>
    [Fact] public void AC31_the_dialog_is_exclusive() => Check();

    // --- Added after VERIFY (AC-36, the keyboard staying in the dialog after a click behind it, is a person's check) ---

    [Fact] public void AC33_a_field_of_only_whitespace_shows_no_problem_and_Create_is_disabled() => Check();
    [Fact] public void AC34_cancel_is_left_of_create() => Check();
    [Fact] public void AC35_numbers_in_names_sort_by_value() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(NewFilesTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}

/// <summary>
/// Spec 008 AC-28 [Review], the parts a file search can guard. No Godot needed. Comment lines are left out:
/// naming something in a comment is not a copy of it.
/// </summary>
public class NewFilesFilesTests
{
    // Spec 031 ("Changes to earlier specs", spec 008 AC-28): AC-28's part about running code ("calls no AiScript.Run or
    // RunProject; checks and runs code only through CityRoutine") becomes spec 031 AC-22, checked by
    // RunApplyStopFilesTests (Game/RunApplyStopButtonsTests.cs). The parts below are unchanged.

    /// <summary>"The ... new-file text come[s] from ProjectFiles. No copy ... exists under game/UI/."</summary>
    [Fact]
    public void AC28_no_copy_of_the_new_file_text_under_UI()
    {
        var pattern = new Regex(@"holds one class|this\.count\s*=\s*this\.count\s*\+\s*amount");

        var found = Matches(pattern, "UI", ".cs", ".tscn", ".tres", ".gd");

        Assert.True(found.Count == 0, "The text of a new file (F8) is written out under game/UI/; it must come from ProjectFiles.NewClassSource:\n" + Lines(found));
    }

    /// <summary>"... and the built-in module names from CityModules. No copy ... exists under game/UI/."</summary>
    [Fact]
    public void AC28_no_built_in_module_name_written_out_as_a_string_under_UI()
    {
        Assert.NotEmpty(CityModules.All);
        var names = string.Join("|", CityModules.All.Select(module => Regex.Escape(module.Name)));
        var pattern = new Regex($@"""(?i:{names})""");

        var found = Matches(pattern, "UI", ".cs", ".tscn", ".tres", ".gd");

        Assert.True(found.Count == 0, "A built-in module name is written out as a string under game/UI/; it must come from CityModules:\n" + Lines(found));
    }

    private static List<string> Matches(Regex pattern, string folder, params string[] extensions)
    {
        var found = new List<string>();
        foreach (var file in GameFiles.FilesUnder(folder).Where(file => extensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)))
        {
            var lines = File.ReadAllLines(GameFiles.PathOf(file));
            for (var index = 0; index < lines.Length; index++)
            {
                if (IsComment(lines[index]))
                {
                    continue;
                }

                foreach (Match match in pattern.Matches(lines[index]))
                {
                    found.Add($"game/{file}:{index + 1}: {match.Value}");
                }
            }
        }

        return found;
    }

    private static bool IsComment(string line)
    {
        var text = line.TrimStart();
        return text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal)
            || text.StartsWith('#') || text.StartsWith(';');
    }

    private static string Lines(IEnumerable<string> lines) => string.Concat(lines.Select(line => $"  {line}\n"));
}
