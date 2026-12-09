using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 069 - Rename and delete files, the Godot side. The Scripting side (AC-4, AC-12, AC-14 to AC-17, AC-27 to AC-29) is in
// FileActions/RenameAndDeleteFilesTests.cs.
//
// Where each criterion is checked:
// - AC-1 to AC-3, AC-5 to AC-13, AC-18 to AC-26: RenameAndDeleteFilesGameTests below (game/tests/godot/spec069_rename_and_delete_files.gd),
//   each code editor with a save folder of the check's own, never the player's save.
// - S6 ("only Delete and Rename, when confirmed, delete or move" a file) and "the rename's logic is Scripting's":
//   RenameAndDeleteFilesFilesTests below, and spec 010's AC31 guard in SavingCodeTests.cs, changed by this spec.
// - Earlier checks restated by this spec, each with a "Changed by spec 069" comment: spec 008's
//   AC8_files_menu_is_a_PopupMenu_with_one_entry_New_File (now read after a right click on the card's title) and spec 010's
//   AC31_nothing_on_the_Godot_side_deletes_renames_or_moves_a_file (now: only under game/UI/CodeEditor/).
//
// What no test here judges (a person's check in the running game):
// - the menu opens at the mouse on a real right click, on a row, the empty space and the title (the checks emit the input);
// - both dialogs not dimmed behind, clicks behind them doing nothing centred (fitting in the window on first opening is checked, added at VERIFY);
// - AC-11's keyboard focus in %RenameFileName when the dialog opens (it is given after the dialog's own focusing, a frame later);
// - N3: a click on the checkbox's label, and Space while it has the focus, toggle it;
// - AC-8 and AC-24's Error colour of the console line (a RichTextLabel keeps no readable record of a line's colour); the checks
//   read the lines' text;
// - S5's failed move (no check can make a move fail reliably on every platform): with Bank.ai held open by another program on
//   Windows, Rename must change nothing, close the dialog and add one Error line naming Bank.ai.

/// <summary>
/// Spec 069: what the criteria say about the running game. Every test that is a single <c>Check()</c> is one check of
/// <c>game/tests/godot/spec069_rename_and_delete_files.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class RenameAndDeleteFilesGameTests
{
    private const string CheckScript = "res://tests/godot/spec069_rename_and_delete_files.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- The Files menu ---

    [Fact] public void AC1_right_clicking_the_Bank_ai_row_shows_New_File_Rename_Delete_all_enabled() => Check();
    [Fact] public void AC1_R1_the_right_click_does_not_change_the_open_file() => Check();
    [Fact] public void AC2_right_clicking_the_main_ai_row_shows_the_three_entries_with_Rename_and_Delete_disabled() => Check();
    [Fact] public void AC2_R2_disabled_entries_are_in_the_Line_number_colour() => Check();
    [Fact] public void AC2_choosing_the_disabled_Rename_or_Delete_on_main_ai_changes_nothing() => Check();
    [Fact] public void AC3_right_clicking_the_empty_space_of_the_card_shows_only_New_File() => Check();
    [Fact] public void AC3_right_clicking_the_title_of_the_card_shows_only_New_File() => Check();
    [Fact] public void AC3_R1_New_File_from_a_rows_menu_opens_the_New_File_dialog() => Check();

    // --- Delete ---

    [Fact] public void AC5_Delete_on_Bank_ai_opens_the_Delete_File_dialog_naming_its_importers() => Check();
    [Fact] public void AC5_Delete_on_Other_ai_shows_only_the_first_two_lines() => Check();
    [Fact] public void AC5_the_Delete_File_dialog_is_modal_with_Cancel_left_of_Delete() => Check();
    [Fact] public void AC5_D1_the_Delete_File_dialog_has_the_New_File_dialogs_look() => Check();
    [Fact] public void AC5_D1_the_Delete_File_dialog_fits_the_window_the_first_time_it_opens() => Check(); // added at VERIFY
    [Fact] public void AC6_the_Delete_button_deletes_Bank_ai_from_the_list_and_the_folder_at_once() => Check();
    [Fact] public void AC6_Enter_deletes_Bank_ai_from_the_list_and_the_folder_at_once() => Check();
    [Fact] public void AC6_Cancel_changes_nothing() => Check();
    [Fact] public void AC6_Escape_changes_nothing() => Check();
    [Fact] public void AC7_deleting_the_open_file_opens_main_ai_with_empty_undo() => Check();
    [Fact] public void AC8_after_deleting_Bank_ai_Run_shows_one_error_line_in_main_ai_line_1() => Check();
    [Fact] public void AC9_deleting_a_new_file_never_applied_leaves_the_folder_as_it_was() => Check();
    [Fact] public void AC10_after_deleting_Bank_ai_New_File_takes_the_name_bank() => Check();
    [Fact] public void AC24_a_file_that_cannot_be_deleted_stays_and_the_console_names_it() => Check();

    // --- Rename: the dialog ---

    [Fact] public void AC11_Rename_on_Bank_ai_opens_the_Rename_File_dialog_with_Bank_selected() => Check();
    [Fact] public void AC11_the_Rename_File_dialog_is_modal_with_Cancel_left_of_Rename() => Check();
    [Fact] public void AC11_N1_the_Rename_File_dialog_has_the_New_File_dialogs_look() => Check();
    [Fact] public void AC11_N1_the_Rename_File_dialog_fits_the_window_the_first_time_it_opens() => Check(); // added at VERIFY
    [Fact] public void AC12_the_preview_and_Rename_follow_the_typing() => Check();
    [Fact] public void AC12_N4_Enter_with_the_current_or_a_refused_name_renames_nothing() => Check();
    [Fact] public void AC13_the_checkbox_is_checked_again_each_time_the_dialog_opens() => Check();
    [Fact] public void AC13_N1_the_field_holds_the_current_name_each_time_the_dialog_opens() => Check();

    // --- Rename: the editor and the disk ---

    [Fact] public void AC18_renaming_the_open_Bank_ai_shows_PiggyBank_ai_in_the_list_the_tab_and_the_code_area() => Check();
    [Fact] public void AC18_N4_Enter_renames_the_same_way() => Check();
    [Fact] public void AC18_Cancel_changes_nothing() => Check();
    [Fact] public void AC18_Escape_changes_nothing() => Check();
    [Fact] public void AC19_with_the_checkbox_checked_the_folder_gets_the_rename_applied_to_the_saved_texts_at_once() => Check();
    [Fact] public void AC19_N7_the_open_main_ai_changed_by_the_rename_has_empty_undo() => Check();
    [Fact] public void AC20_with_the_checkbox_cleared_only_the_file_is_renamed_on_disk() => Check();
    [Fact] public void AC21_a_case_only_rename_leaves_exactly_one_file_named_in_the_new_case() => Check();
    [Fact] public void AC22_renaming_a_file_never_applied_writes_nothing() => Check();
    [Fact] public void AC23_a_name_taken_in_the_folder_since_launch_is_refused_at_Rename() => Check();

    // --- Running and keys ---

    [Fact] public void AC25_deleting_Bank_ai_leaves_the_running_program_running() => Check();
    [Fact] public void AC25_renaming_Bank_ai_leaves_the_running_program_running() => Check();
    [Fact] public void AC26_Ctrl_Tab_F5_and_Shift_F5_do_nothing_while_the_Delete_File_dialog_is_open() => Check();
    [Fact] public void AC26_Ctrl_Tab_F5_and_Shift_F5_do_nothing_while_the_Rename_File_dialog_is_open() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(RenameAndDeleteFilesGameTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}

/// <summary>
/// Spec 069 Contract: "The rename of the saved texts (S2) uses the same ProjectFiles.RenameFile", and the importers and the
/// names come from ProjectFiles, so no copy of the rename's rules lives on the Godot side. No Godot needed; comment lines are
/// left out.
/// </summary>
public class RenameAndDeleteFilesFilesTests
{
    [Theory]
    [InlineData("RenameFile")]
    [InlineData("ImportersOf")]
    [InlineData("NameRenamedFile")]
    public void Contract_the_code_editor_uses_ProjectFiles(string member)
    {
        var calls = CodeLines("UI").Count(line => Regex.IsMatch(line, $@"\bProjectFiles\s*\.\s*{member}\s*\("));

        Assert.True(calls > 0, $"Nothing under game/UI/ calls ProjectFiles.{member}.");
    }

    private static IEnumerable<string> CodeLines(string folder)
        => GameFiles.FilesUnder(folder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            .SelectMany(file => File.ReadAllLines(GameFiles.PathOf(file)))
            .Where(line => !IsComment(line));

    private static bool IsComment(string line)
    {
        var text = line.TrimStart();
        return text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal);
    }
}
