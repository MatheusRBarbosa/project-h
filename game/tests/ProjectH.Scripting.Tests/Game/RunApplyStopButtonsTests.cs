using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Game;

// Spec 031 - Run, Apply and Stop in the Files card: the game runs main.ai through the program runner. The Godot side is
// checked in the two ways described in GodotProject.cs.
//
// Where each criterion is checked:
// - AC-1 to AC-15, AC-17 to AC-19 [Scriptable]: RunApplyStopButtonsTests below (game/tests/godot/spec031_run_apply_stop_buttons.gd).
//   The checks read the runner's Mode from %CodeEditor.RunnerMode ("None", "Once", "Always", added to the contract after
//   RED) next to B2's words. AC-11 subscribes to %ClockBar's Ticked and MonthBegan, Godot signals (amended B6).
// - AC-16 [xUnit]: Simulation/SampleProgramTests.AC16_..., with the runner part of AC-17 there too, and spec 010 AC-14
//   (SavingCode/SavedProjectTests.AC14_SampleMainSource_is_the_sample_program_of_spec_031_B11).
// - AC-21 [Build]: spec 027 AC-8's tests (CityStageAndCameraTests.AC8_main_scene_is_the_city_stage, spec 003 AC-22's import and
//   headless-run tests in MacosLookAndCaretTests), `dotnet build` and the headless `--build-solutions`.
// - AC-22 [Review]: RunApplyStopFilesTests below guards what a file search and reflection can see. That pacing and slots
//   are the runner's, and that the stage only passes time and months on, is read at verification.
// - AC-23: every earlier check, as "Changes to earlier specs" changes it: specs 002/003 (MacosLookAndCaretTests), 007
//   (CityNodeAndModulesPanelTests), 008 (NewFilesTests), 010 (SavingCodeTests), 011 (SandboxAndEditorWindowTests,
//   SandboxEditorAloneTests), 015 (ApplyAndMonthlyRoutineTests), 016 (MonthStepEconomyTests), 017, 022, 027
//   (CityStageAndCameraTests, SandboxStillWorksTests). The helpers they share (press_apply, press_run, run_once) are in
//   game/tests/godot/checks.gd.
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-20 [Look] 1 to 4: at launch the sample is applied, Apply reads Stop and Hello, world! appears once a month; a loop
//   that builds with wait_month() adds one building a month and prints at a calm pace; a short Run shows its lines one
//   by one, about five a second at 1x, faster at 4x, frozen while paused, then Finished.; the buttons sit neatly in the
//   Files title row at 1920 x 1080 and at 1152 x 648.
// - B7's colours: printed lines in the Text colour, errors in the Error colour (a RichTextLabel keeps no readable record
//   of the colour it draws a line in), and that the console scrolls to its bottom as lines come.
// - B8's "at their next refresh (every 0.5 s)": the checks call Refresh() themselves, since they cannot wait.

/// <summary>
/// Spec 031. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec031_run_apply_stop_buttons.gd</c>,
/// with the same name.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class RunApplyStopButtonsTests
{
    private const string CheckScript = "res://tests/godot/spec031_run_apply_stop_buttons.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- AC-1: where the buttons are (B1) ---

    [Fact] public void AC1_RunButton_and_ApplyButton_are_Buttons_in_FilesPanel_on_the_title_row_right_of_the_title_Run_first() => Check();
    [Fact] public void AC1_the_code_bar_holds_no_Button() => Check();
    [Fact] public void AC1_both_buttons_have_the_Accent_look_of_spec_003_AC19() => Check();
    [Fact] public void AC1_at_1920_by_1080_neither_button_overlaps_FilesTitle_and_both_lie_inside_FilesPanel() => Check();
    [Fact] public void AC1_B1_with_a_class_file_open_Run_and_Apply_act_on_main_ai() => Check();

    // --- AC-2: the words follow the mode (B2) ---

    [Fact] public void AC2_the_words_follow_the_mode() => Check();

    // --- AC-3 to AC-9: Run, Apply, Stop (B3 to B5, B7) ---

    [Fact] public void AC3_Run_plays_main_ai_once_line_by_line_then_Finished() => Check();
    [Fact] public void AC4_Run_plays_unsaved_edits_with_their_imports_and_saves_nothing() => Check();
    [Fact] public void AC5_Apply_plays_main_ai_over_and_over_and_saves_it() => Check();
    [Fact] public void AC6_Stop_ends_the_applied_program_and_keeps_it_saved() => Check();
    [Fact] public void AC6_B5_after_Stop_the_next_launch_applies_the_saved_code_again() => Check();
    /// <summary>Added at VERIFY: B2, B5 with %RunButton reading Stop.</summary>
    [Fact] public void AC6_B5_pressing_RunButton_reading_Stop_stops_the_Run() => Check();
    [Fact] public void AC7_Run_replaces_an_applied_program_which_does_not_come_back() => Check();
    [Fact] public void AC8_a_failed_Run_or_Apply_shows_the_error_and_what_was_running_goes_on() => Check();
    [Fact] public void AC8_B4_a_failed_Apply_while_a_Run_plays_leaves_it_playing_and_saves_nothing() => Check();
    [Fact] public void AC9_a_Runtime_error_ends_a_Run_with_no_Finished_line() => Check();
    [Fact] public void AC9_after_a_Runtime_error_an_applied_program_starts_again() => Check();

    // --- AC-10 to AC-13: time (B6) ---

    [Fact] public void AC10_lines_follow_the_clock_speed_and_stop_while_paused() => Check();
    [Fact] public void AC11_Ticked_and_MonthBegan_are_raised_in_time_order() => Check();
    [Fact] public void AC11_B6_an_Advance_over_several_months_interleaves_Ticked_and_MonthBegan_in_date_order() => Check();
    [Fact] public void AC11_B6_Ticked_carries_the_clock_time_real_seconds_times_the_speed() => Check();
    /// <summary>B6 as amended (frame hitch): split at month starts, one Ticked never carries more than 10 clock seconds.</summary>
    [Fact] public void AC11_B6_one_Ticked_never_carries_more_than_one_month_of_clock_time() => Check();
    /// <summary>B6 as amended after RED: no Ticked(0), and Advance(0) raises nothing.</summary>
    [Fact] public void AC11_B6_Ticked_is_never_raised_with_0() => Check();
    [Fact] public void AC12_wait_month_waits_for_the_month_and_goes_on_after_it() => Check();
    [Fact] public void AC13_months_that_begin_add_no_line_to_the_console() => Check();

    // --- AC-14: launch (B9) ---

    [Fact] public void AC14_launch_applies_the_saved_code_silently_and_writes_nothing() => Check();
    [Fact] public void AC14_launch_with_a_failing_check_shows_the_error_and_runs_nothing() => Check();

    // --- AC-15: keys (B10) ---

    [Fact] public void AC15_F5_in_the_code_area_runs_main_ai_once() => Check();
    [Fact] public void AC15_shift_F5_stops_the_program() => Check();
    [Fact] public void AC15_shift_F5_stops_an_applied_program_too() => Check();
    [Fact] public void AC15_shift_F5_with_nothing_running_changes_nothing() => Check();
    [Fact] public void AC15_with_the_window_hidden_F5_does_nothing() => Check();
    [Fact] public void AC15_K4_with_the_window_hidden_shift_F5_does_nothing() => Check();
    [Fact] public void AC15_a_program_started_before_hiding_keeps_adding_lines_while_hidden() => Check();
    [Fact] public void AC15_F5_while_a_Run_plays_restarts_it_from_the_top() => Check();
    [Fact] public void AC15_F5_with_the_window_shown_and_nothing_focused_runs() => Check();
    /// <summary>Added at VERIFY: B10, the focus on another control than the code area.</summary>
    [Fact] public void AC15_B10_F5_and_shift_F5_with_another_control_focused_work() => Check();
    [Fact] public void AC15_F5_with_the_New_File_dialog_open_does_nothing() => Check();
    [Fact] public void AC15_B10_F5_with_the_Files_menu_open_does_nothing() => Check();
    [Fact] public void AC15_B10_F5_while_an_applied_program_plays_replaces_it() => Check();

    // --- AC-17 to AC-19 ---

    [Fact] public void AC17_first_launch_the_sample_greets_once_a_month() => Check();
    [Fact] public void AC18_the_console_keeps_the_last_1000_lines_under_a_notice() => Check();
    /// <summary>Added at VERIFY: B7, the notice's count past the cap and after the console is replaced.</summary>
    [Fact] public void AC18_B7_past_the_cap_Stop_counts_and_a_new_Run_starts_the_count_again() => Check();
    [Fact] public void AC19_on_the_sandbox_Run_plays_once_as_in_AC3() => Check();
    [Fact] public void AC19_on_the_sandbox_Apply_plays_over_and_over_and_saves_as_in_AC5() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test() => ScriptChecks.EveryCheckIsATest(typeof(RunApplyStopButtonsTests), CheckScript);
}

/// <summary>
/// Spec 031 AC-22 [Review] and B12, the parts a file search and reflection can see. No Godot needed. Comment lines are left
/// out: naming something in a comment is not a use of it. These replace spec 015 AC-22's and spec 008 AC-28's CityRoutine
/// checks ("Changes to earlier specs").
/// </summary>
public class RunApplyStopFilesTests
{
    private static readonly string[] GodotSideFolders = ["UI", "Stages", "Entities"];

    /// <summary>B12, AC-22: "CityRoutine and its tests are gone."</summary>
    [Fact]
    public void AC22_CityRoutine_and_its_tests_are_gone()
    {
        var scripting = typeof(ProgramRunner).Assembly;
        var types = scripting.GetTypes().Where(type => type.Name == "CityRoutine").Select(type => type.FullName).ToArray();
        Assert.True(types.Length == 0, $"The Scripting assembly still has a type named CityRoutine: {string.Join(", ", types)}.");
        Assert.False(File.Exists(GameFiles.PathOf("Scripting/Simulation/CityRoutine.cs")), "game/Scripting/Simulation/CityRoutine.cs still exists.");

        var tests = GameFiles.FilesUnder("tests/ProjectH.Scripting.Tests")
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal) && Path.GetFileName(file).StartsWith("CityRoutine", StringComparison.Ordinal))
            .ToArray();
        Assert.True(tests.Length == 0, $"CityRoutine's tests are still there: {string.Join(", ", tests)}.");
    }

    /// <summary>
    /// AC-22: "Nothing in game/UI/, game/Stages/ or game/Entities/ calls AiScript.Run, RunProject or a RunMonth". Nor does it
    /// reach the language's own parts (the reader or the interpreter): code is checked and run only through ProgramRunner.
    /// </summary>
    [Fact]
    public void AC22_nothing_on_the_Godot_side_calls_AiScript_Run_RunProject_or_a_RunMonth()
    {
        var found = Matches(new Regex(@"\bAiScript\s*\.\s*Run(Project)?\b|\bRunProject\s*\(|\bRunMonth\b|\bCityRoutine\b|\bProjectReader\b|\bInterpreter\b"));

        Assert.True(found.Count == 0, "The Godot side runs code other than through ProgramRunner:\n" + Lines(found));
    }

    /// <summary>
    /// AC-22, B3 to B6, B12: the Godot side checks and runs code through ProgramRunner: Run, Stop, Advance(clockSeconds,
    /// output, city), MonthBegan() and, added at VERIFY once CityRoutine was gone, Runner.Apply.
    /// </summary>
    [Theory]
    [InlineData(@"\bProgramRunner\b")]
    [InlineData(@"\.\s*Run\s*\(")]
    [InlineData(@"\bRunner\s*\.\s*Apply\s*\(")]
    [InlineData(@"\.\s*Stop\s*\(\s*\)")]
    [InlineData(@"\.\s*Advance\s*\([^)]*,")]
    [InlineData(@"\.\s*MonthBegan\s*\(\s*\)")]
    public void AC22_the_Godot_side_checks_and_runs_code_through_ProgramRunner(string pattern)
    {
        var found = Matches(new Regex(pattern));

        Assert.True(found.Count > 0, $"Nothing in game/UI/, game/Stages/ or game/Entities/ matches {pattern}: code must be checked and run through ProgramRunner (Run, Apply, Stop, Advance(clockSeconds, output, city), MonthBegan()).");
    }

    /// <summary>B12: "The editor exposes its runner as Runner for the checks" (contract: %CodeEditor.Runner, read-only).</summary>
    [Fact]
    public void AC22_B12_the_code_editor_exposes_its_ProgramRunner_as_Runner()
    {
        var path = GameFiles.PathOf("UI/CodeEditor/CodeEditor.cs");
        Assert.True(File.Exists(path), "game/UI/CodeEditor/CodeEditor.cs does not exist.");
        var code = string.Join("\n", File.ReadAllLines(path).Where(line => !IsComment(line)));

        var property = new Regex(@"\bpublic\s+(ProjectH\.Scripting\.Simulation\.)?ProgramRunner\s+Runner\s*(\{\s*get\s*;\s*\}|\{\s*get\s*;\s*private\s+set\s*;\s*\}|\{\s*get\s*;\s*init\s*;\s*\}|=>|\{\s*get\s*=>)");
        Assert.True(property.IsMatch(code), "CodeEditor.cs declares no public read-only property `ProgramRunner Runner` (B12, contract).");
        Assert.DoesNotMatch(new Regex(@"\bpublic\s+(ProjectH\.Scripting\.Simulation\.)?ProgramRunner\s+Runner\s*\{[^}]*\bset\s*;"), code);
    }

    /// <summary>
    /// B6, contract: "%ClockBar Ticked: C# event: clock seconds that passed". The checks subscribe to it from GDScript, which
    /// needs a Godot signal: a [Signal] delegate TickedEventHandler(double …) gives both the signal and the C# event Ticked.
    /// The file search sees that the bar declares it.
    /// </summary>
    [Fact]
    public void AC11_B6_the_clock_bar_declares_Ticked()
    {
        var path = GameFiles.PathOf("UI/ClockBar/ClockBar.cs");
        Assert.True(File.Exists(path), "game/UI/ClockBar/ClockBar.cs does not exist.");
        var code = string.Join("\n", File.ReadAllLines(path).Where(line => !IsComment(line)));

        Assert.Matches(new Regex(@"\bTickedEventHandler\b|\bevent\s+Action<double>\??\s+Ticked\b"), code);
    }

    private static List<string> Matches(Regex pattern)
    {
        var found = new List<string>();
        var files = GodotSideFolders.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".gd", StringComparison.OrdinalIgnoreCase));
        foreach (var file in files)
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
