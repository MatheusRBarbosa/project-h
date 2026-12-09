using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 070 - run_once: a block of one-time instructions in main.ai, run only by a run_once button in the Files card. The
// Godot side; the language, the runner and the suggestions are in RunOnce/.
//
// Where each criterion is checked:
// - AC-1, AC-19 to AC-21: RunOnce/RunOnceLanguageTests.cs (AC-20 and AC-19's "nothing runs" also through the runner).
// - AC-2 to AC-4: RunOnceLanguageTests (slots) and the checks below (console lines, highlight).
// - AC-5 to AC-16, AC-27: RunOnce/RunOnceBlockRunnerTests.cs (ProgramRunner.RunOnceBlock) and the checks below (console
//   lines, the buttons' words, %CodeEditor.RunnerMode, the save folder).
// - AC-17, AC-18, AC-22 to AC-24: the checks below (game/tests/godot/spec070_run_once.gd).
// - AC-25, AC-26: RunOnce/RunOnceCodeAssistTests.cs; AC-25's "writing the entry" and its keyword icon are checks below.
// - The editor's run_once button acts through ProgramRunner.RunOnceBlock: RunOnceFilesTests below.
//
// Earlier checks restated by this spec, each marked "spec 070": the exact keyword lists of spec 005 (AC-28) and spec 006
// (AC-19), now 23 words; every exact set of suggestions at the start of a top-level line of main.ai (specs 009, 021, 025,
// 033, 035, 037, 039 to 041, 043, 045 to 049, 051, 052), now with run_once; spec 009's line-start entries
// (spec009_code_suggestions.gd); spec 003's AC-23 texts of the Files panel and AC-24 texts on the editor's screen
// (spec003_macos_look_and_caret.gd), now with run_once. Spec 031's checks of %RunButton and %ApplyButton still hold: they read those two buttons only.
//
// What no test here judges (a person's check in the running game):
// - the console lines `Running the run_once block.` and `main.ai has no run_once: block.` in the Text colour, and AC-8's
//   error line in the Error colour (a RichTextLabel keeps no readable record of a line's colour); the checks read the text;
// - the button read as a button among Run and Apply at 1152 x 648 and 1920 x 1080 (its look values are checked);
// - a real mouse click on the button (the checks emit its `pressed`, as spec 031's checks press Run and Apply).

/// <summary>Spec 070: every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec070_run_once.gd</c>.</summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class RunOnceGameTests
{
    private const string CheckScript = "res://tests/godot/spec070_run_once.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC2_Run_skips_the_block_printing_a_and_b_then_Finished() => Check();
    [Fact] public void AC2_R3_Run_never_highlights_the_header_or_the_lines_of_the_block() => Check();
    [Fact] public void AC3_three_passes_of_Apply_print_a_b_a_b_a_b_and_never_s() => Check();
    [Fact] public void AC4_a_Parse_error_inside_the_block_fails_Run_and_Apply_at_main_ai_2() => Check();
    [Fact] public void AC4_a_line_of_the_block_that_divides_by_zero_never_runs_in_a_Run() => Check();
    [Fact] public void AC5_a_click_replaces_the_console_runs_the_block_once_then_Finished() => Check();
    [Fact] public void AC5_R7_the_running_line_tint_follows_the_block_and_goes_at_the_end() => Check();
    [Fact] public void AC5_R5_with_a_class_file_open_the_button_acts_on_main_ai() => Check();
    [Fact] public void AC6_the_imported_class_is_set_up_before_the_block_and_90_is_printed() => Check();
    [Fact] public void AC7_each_click_builds_one_house_and_Apply_never_runs_the_block() => Check();
    [Fact] public void AC8_a_Runtime_error_in_the_block_ends_it_with_no_Finished() => Check();
    [Fact] public void AC9_a_var_of_the_block_prints_1() => Check();
    [Fact] public void AC9_a_top_level_variable_of_main_ai_is_an_unknown_name_in_the_block() => Check();
    [Fact] public void AC9_a_function_of_main_ai_prints_7() => Check();
    [Fact] public void AC10_wait_month_in_the_block_waits_for_the_next_month_and_the_button_reads_Stop() => Check();
    [Fact] public void AC11_with_no_block_the_console_says_so_and_the_applied_program_goes_on() => Check();
    [Fact] public void AC12_a_Parse_error_in_main_ai_shows_it_and_the_applied_program_goes_on() => Check();
    [Fact] public void AC12_a_Parse_error_in_an_imported_file_shows_it_and_the_applied_program_goes_on() => Check();
    [Fact] public void AC13_a_click_drops_the_applied_program_which_does_not_come_back() => Check();
    [Fact] public void AC14_clicking_the_button_reading_Stop_stops_the_block_and_its_changes_stay() => Check();
    [Fact] public void AC14_shift_F5_stops_the_block_and_its_changes_stay() => Check();
    [Fact] public void AC15_F5_while_the_block_plays_starts_main_ai_once() => Check();
    [Fact] public void AC15_Run_while_the_block_plays_starts_main_ai_once() => Check();
    [Fact] public void AC15_Apply_while_the_block_plays_starts_the_applied_program() => Check();
    [Fact] public void AC16_an_edited_block_never_applied_runs_and_no_file_in_the_folder_changes() => Check();
    [Fact] public void AC17_at_launch_the_applied_passes_never_print_the_blocks_s() => Check();
    [Fact] public void AC17_after_Start_a_new_city_on_a_failed_city_the_applied_passes_never_print_s() => Check();
    [Fact] public void AC18_after_the_failure_the_button_is_disabled_and_a_click_does_nothing() => Check();
    [Fact] public void AC18_after_Start_a_new_city_the_button_is_enabled_and_runs_the_block() => Check();
    [Fact] public void AC18_on_the_sandbox_a_failed_city_leaves_the_button_enabled() => Check();
    [Fact] public void AC22_on_the_sandbox_a_click_runs_the_block_as_in_AC5() => Check();
    [Fact] public void AC22_on_the_sandbox_each_click_builds_one_house_as_in_AC7() => Check();
    [Fact] public void AC23_RunOnceButton_is_a_Button_in_the_title_row_between_FilesTitle_and_RunButton() => Check();
    [Fact] public void AC23_the_three_buttons_have_the_Accent_look() => Check();
    [Fact] public void AC23_with_the_Files_card_at_its_narrowest_the_title_and_the_three_buttons_show_whole() => Check();
    [Fact] public void AC24_run_once_is_drawn_in_the_Keyword_colour() => Check();
    [Fact] public void AC25_the_list_of_an_empty_main_ai_offers_run_once_with_the_keyword_icon() => Check();
    [Fact] public void AC25_writing_run_once_after_run_writes_run_once_with_no_brackets() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(RunOnceGameTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}

/// <summary>
/// Spec 070 Contract: the button acts through <c>ProgramRunner.RunOnceBlock</c>, so no copy of the block's rules lives on
/// the Godot side, and the editor has %RunOnceButton. File searches; no Godot needed; comment lines are left out.
/// </summary>
public class RunOnceFilesTests
{
    [Fact]
    public void Contract_the_code_editor_calls_ProgramRunner_RunOnceBlock()
    {
        var calls = CodeLines("UI").Count(line => Regex.IsMatch(line, @"\.\s*RunOnceBlock\s*\("));

        Assert.True(calls > 0, "Nothing under game/UI/ calls RunOnceBlock( on the program runner.");
    }

    [Fact]
    public void Contract_the_code_editor_scene_has_a_RunOnceButton_before_RunButton()
    {
        var scene = File.ReadAllText(GameFiles.PathOf("UI/CodeEditor/CodeEditor.tscn"));
        var once = scene.IndexOf("[node name=\"RunOnceButton\"", StringComparison.Ordinal);
        var run = scene.IndexOf("[node name=\"RunButton\"", StringComparison.Ordinal);

        Assert.True(once >= 0, "UI/CodeEditor/CodeEditor.tscn has no node named RunOnceButton.");
        Assert.True(once < run, "In UI/CodeEditor/CodeEditor.tscn, RunOnceButton does not come before RunButton.");
    }

    [Fact]
    public void Rule3_no_file_of_the_Godot_side_reads_the_run_once_block_itself()
    {
        // The block is found, skipped and run by Scripting; the Godot side only shows what the runner says.
        var hits = GameFiles.FilesUnder("UI").Concat(GameFiles.FilesUnder("Stages")).Concat(GameFiles.FilesUnder("Entities"))
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            .SelectMany(file => File.ReadAllLines(GameFiles.PathOf(file)).Where(line => !IsComment(line)).Select(line => (file, line)))
            .Where(hit => hit.line.Contains("\"run_once:", StringComparison.Ordinal) || hit.line.Contains("run_once:\"", StringComparison.Ordinal))
            .Select(hit => $"{hit.file}: {hit.line.Trim()}")
            .ToArray();

        Assert.True(hits.Length == 0, $"Godot-side code looks for the run_once: header itself:\n{string.Join("\n", hits)}");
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
