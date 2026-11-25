using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 015 - Apply: the city runs the applied code every month. The Godot side is checked in the two ways described in
// GodotProject.cs.
//
// Changed by spec 031 ("Changes to earlier specs", spec 015), where D-078 and D-079 supersede D-057's monthly run:
// - AC-1 to AC-10 (CityRoutine) are retired with CityRoutine (spec 031 B12): spec 030's ProgramRunner tests
//   (Simulation/ProgramRunnerTests.cs) cover the runner, and spec 031 AC-22 (RunApplyStopFilesTests) that CityRoutine is
//   gone. AC-23 (A6, the sample) is replaced by spec 031 B11 and AC-16 (Simulation/SampleProgramTests.cs).
// - AC-22's "CityRoutine lives in Scripting/Simulation" and "the Godot side ... uses CityRoutine" are replaced by spec 031
//   AC-22 (RunApplyStopFilesTests): code is checked and run only through ProgramRunner.
// - The A2 checks (AC13_A2_several_months_in_one_frame_..., AC13_A2_a_Runtime_error_...) are retired: A2 is replaced by
//   spec 031 B6 and B7, checked by spec 031 AC-9, AC-11, AC-12 and AC-13 (RunApplyStopButtonsTests).
// - AC-11, AC-12 to AC-18, AC-24, AC-25, AC-27, AC-28: as spec 031 changed them (see the script's header).
//
// Where each criterion is checked:
// - AC-11 to AC-18 and AC-24 to AC-29 (Scriptable parts): ApplyAndMonthlyRoutineTests (spec015_apply_and_monthly_routine.gd).
//   AC-11's look (spec 003 AC-19) is the AC19 button checks of MacosLookAndCaretTests (spec003_macos_look_and_caret.gd).
// - AC-20: spec 011 AC-1's tests in SandboxAndEditorWindowTests and MacosLookAndCaretTests (build, import, headless run).
// - AC-21: the checks of specs 002, 003, 007, 008, 010, 011 and 014, as changed by specs 015 and 031.
// - AC-29 [Review]: ApplyAndMonthlyRoutineFilesTests below guards what a file search can see.
//
// What no test here can judge, and stays a person's check in the running game:
// - "in the error colour" (A1, A4): a RichTextLabel keeps no readable record of the colour it draws a line in;
// - AC-19 and AC-30 [Look]; of AC-29, typing and waiting several seconds writes nothing (no check can wait).

/// <summary>
/// Spec 015: what the criteria say about the running game. Every test that is a single <c>Check()</c> is one check of
/// <c>game/tests/godot/spec015_apply_and_monthly_routine.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class ApplyAndMonthlyRoutineTests
{
    private const string CheckScript = "res://tests/godot/spec015_apply_and_monthly_routine.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- AC-11: the buttons (spec 031 B1) ---

    [Fact] public void AC11_ApplyButton_is_a_Button_in_FilesPanel_reading_Apply_once_the_sample_is_stopped() => Check();
    [Fact] public void AC11_RunButton_is_a_Button_in_FilesPanel_again() => Check();

    // --- AC-12 to AC-16: Apply, then the applied code plays as time passes ---

    [Fact] public void AC12_Apply_shows_the_Applied_line_and_runs_nothing() => Check();
    [Fact] public void AC13_the_applied_code_runs_as_time_passes_with_no_date_header() => Check();
    [Fact] public void AC14_edits_wait_for_Apply() => Check();
    [Fact] public void AC15_a_failed_Apply_shows_the_error_and_the_earlier_code_still_runs() => Check();
    [Fact] public void AC15_A1_a_Lex_error_is_shown_as_file_line_column() => Check();
    [Fact] public void AC16_with_nothing_applied_months_pass_and_nothing_runs() => Check();
    [Fact] public void AC16_A5_a_failed_launch_Apply_shows_the_error_after_the_launch_notice() => Check();
    [Fact] public void AC16_A5_a_successful_launch_Apply_adds_nothing_after_the_launch_notice() => Check();

    // --- AC-17, AC-18 ---

    [Fact] public void AC17_while_paused_no_month_begins_and_nothing_runs() => Check();
    [Fact] public void AC18_F5_in_the_code_area_runs() => Check();

    // --- AC-24 to AC-29: saving and launch ---

    [Fact] public void AC24_first_launch_applies_the_sample_and_writes_nothing() => Check();
    [Fact] public void AC24_A5_a_first_launch_with_a_folder_that_does_not_exist_writes_nothing() => Check();
    [Fact] public void AC25_launch_applies_the_saved_code_and_writes_nothing() => Check();
    [Fact] public void AC26_only_a_successful_Apply_saves() => Check();
    [Fact] public void AC26_A4_an_Apply_writes_only_files_whose_text_changed() => Check();
    [Fact] public void AC26_A4_a_failed_Apply_writes_no_file_at_all() => Check();
    [Fact] public void AC27_unapplied_edits_are_lost_and_the_applied_code_comes_back() => Check();
    [Fact] public void AC28_save_failures_are_shown_after_the_Applied_line_and_the_code_is_applied_all_the_same() => Check();
    [Fact] public void AC29_the_code_editor_has_no_AutosaveDelay_property() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => GameClockBarTests.ShouldShowEveryCheck(typeof(ApplyAndMonthlyRoutineTests), CheckScript);
}

/// <summary>
/// Spec 015 AC-29 [Review]: the part a file search can see. No Godot needed. Comment lines are left out.
/// </summary>
public class ApplyAndMonthlyRoutineFilesTests
{
    private static readonly string[] GodotSideFolders = ["UI", "Stages", "Entities"];

    /// <summary>AC-29 [Review] "No code saves on a timer": A4 removes the autosave, so nothing named autosave is left.</summary>
    [Fact]
    public void AC29_nothing_on_the_Godot_side_is_named_autosave()
    {
        var found = Matches(new Regex("autosave", RegexOptions.IgnoreCase), GodotSideFolders);

        Assert.True(found.Count == 0, "The Godot side still has an autosave; only a successful Apply saves (A4):\n" + Lines(found));
    }

    private static List<string> Matches(Regex pattern, string[] folders)
    {
        var found = new List<string>();
        var files = folders.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".tscn", StringComparison.OrdinalIgnoreCase)
                || file.EndsWith(".gd", StringComparison.OrdinalIgnoreCase));
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(GameFiles.PathOf(file));
            for (var index = 0; index < lines.Length; index++)
            {
                var text = lines[index].TrimStart();
                if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal)
                    || text.StartsWith('#') || text.StartsWith(';'))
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

    private static string Lines(IEnumerable<string> lines) => string.Concat(lines.Select(line => $"  {line}\n"));
}
