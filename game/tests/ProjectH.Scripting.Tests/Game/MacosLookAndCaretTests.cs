using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 003 - macOS-style look for the code editor, and a blinking caret.
//
// Nothing in game/Scripting changes for this spec, so there is no language test here. The criteria are
// about the Godot project, and are checked in the two ways described in GodotProject.cs.
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-2, AC-6, AC-10, AC-12, AC-13, AC-14, AC-18 in full (AC-12's colours are read from a screenshot,
//   which the headless checks cannot take; since spec 011 its "window edges" are the edges of the editor
//   window's body, below the title bar and inside its border, about 977 x 521 at the default window size);
// - of the [Look, values Scriptable] criteria (AC-1, AC-8, AC-9, AC-11, AC-15, AC-16, AC-17, AC-19,
//   AC-20, AC-21, AC-24, AC-26), whether the result looks right on screen. The tests below check their
//   values only.
// And by review: that the font files are byte-for-byte those of the release archives (AC-7), and AC-25.

/// <summary>Spec 003: what the criteria say about the files of the project (AC-4, AC-7). No Godot needed.</summary>
public class MacosLookAndCaretFilesTests
{
    private const string ThemeFile = "UI/Theme/ProjectTheme.tres";
    private const string InterFolder = "assets/fonts/inter";
    private const string JetBrainsMonoFolder = "assets/fonts/jetbrains-mono";

    private const string InterRegular = InterFolder + "/Inter-Regular.ttf";
    private const string InterSemiBold = InterFolder + "/Inter-SemiBold.ttf";
    private const string JetBrainsMonoRegular = JetBrainsMonoFolder + "/JetBrainsMono-Regular.ttf";
    private const string JetBrainsMonoNoLigaturesRegular = JetBrainsMonoFolder + "/JetBrainsMonoNL-Regular.ttf";

    private static readonly string[] FontFileExtensions = [".ttf", ".otf", ".ttc", ".otc", ".woff", ".woff2"];

    [Fact]
    public void AC4_the_project_theme_is_a_theme_resource_at_UI_Theme_ProjectTheme_tres()
    {
        var path = GameFiles.PathOf(ThemeFile);
        Assert.True(File.Exists(path), $"There is no game/{ThemeFile}.");
        Assert.True(IsThemeResource(ThemeFile), $"game/{ThemeFile} is not a Godot theme: it does not start with [gd_resource type=\"Theme\" …].");
    }

    [Fact]
    public void AC4_there_is_only_one_theme_in_the_project()
    {
        var files = GameFiles.GodotProjectFiles();
        var themes = files.Where(IsThemeResource).ToList();
        themes.AddRange(files.Where(HoldsAThemeOfItsOwn).Select(scene => $"{scene} (a theme built into the scene)"));

        Assert.True(
            themes.SequenceEqual([ThemeFile]),
            $"Expected exactly one theme in the Godot project, game/{ThemeFile}. Found: {List(themes)}.");
    }

    [Fact]
    public void AC7_inter_folder_holds_exactly_Inter_Regular_and_Inter_SemiBold()
    {
        var fonts = FontFilesUnder(InterFolder);

        Assert.True(
            fonts.SequenceEqual([InterRegular, InterSemiBold], StringComparer.Ordinal),
            $"Expected the font files under game/{InterFolder}/ to be exactly Inter-Regular.ttf and Inter-SemiBold.ttf. "
            + $"Found: {List(fonts)}.");
    }

    [Fact]
    public void AC7_jetbrains_mono_folder_holds_exactly_one_regular_file()
    {
        var fonts = FontFilesUnder(JetBrainsMonoFolder);

        Assert.True(
            fonts.SequenceEqual([JetBrainsMonoRegular], StringComparer.Ordinal)
            || fonts.SequenceEqual([JetBrainsMonoNoLigaturesRegular], StringComparer.Ordinal),
            $"Expected exactly one font file under game/{JetBrainsMonoFolder}/: JetBrainsMono-Regular.ttf or JetBrainsMonoNL-Regular.ttf. "
            + $"Found: {List(fonts)}.");
    }

    /// <summary>
    /// "Exactly three font files" and "no other font files under game/assets/fonts/": looked for in the whole
    /// Godot project, so a font kept beside a scene or the theme counts too.
    /// </summary>
    [Fact]
    public void AC7_the_project_holds_exactly_three_font_files()
    {
        var fonts = GameFiles.GodotProjectFiles().Where(IsFontFile).ToArray();
        var known = new HashSet<string>(
            [InterRegular, InterSemiBold, JetBrainsMonoRegular, JetBrainsMonoNoLigaturesRegular],
            StringComparer.Ordinal);

        var others = fonts.Where(font => !known.Contains(font)).ToArray();

        Assert.True(others.Length == 0, $"Expected no font file besides the three the spec names. Also found: {List(others)}.");
        Assert.True(fonts.Length == 3, $"Expected exactly three font files in the Godot project. Found {fonts.Length}: {List(fonts)}.");
    }

    [Theory]
    [InlineData(InterFolder, @"\bInter\b")]
    [InlineData(JetBrainsMonoFolder, @"\bJetBrains\s?Mono\b")]
    public void AC7_font_folder_holds_that_fonts_licence_text(string folder, string fontNamePattern)
    {
        var files = GameFiles.FilesUnder(folder);
        var licences = files.Where(file => IsOpenFontLicenceFor(file, fontNamePattern)).ToArray();

        Assert.True(
            licences.Length > 0,
            $"Expected a text file under game/{folder}/ with the SIL Open Font License, Version 1.1, of that font "
            + $"(it names the font: /{fontNamePattern}/). Found: {List(files)}.");
    }

    private static string[] FontFilesUnder(string folder)
        => GameFiles.FilesUnder(folder).Where(IsFontFile).ToArray();

    private static bool IsFontFile(string file)
        => FontFileExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase);

    /// <summary>A theme saved as its own resource: a text resource of type Theme, or Godot's binary theme file.</summary>
    private static bool IsThemeResource(string file)
    {
        var extension = Path.GetExtension(file).ToLowerInvariant();
        if (extension == ".theme")
        {
            return true;
        }

        return extension == ".tres"
            && File.Exists(GameFiles.PathOf(file))
            && Regex.IsMatch(File.ReadAllText(GameFiles.PathOf(file)), @"^\s*\[gd_resource\s+type=""Theme""");
    }

    private static bool HoldsAThemeOfItsOwn(string file)
        => Path.GetExtension(file).Equals(".tscn", StringComparison.OrdinalIgnoreCase)
           && Regex.IsMatch(File.ReadAllText(GameFiles.PathOf(file)), @"\[sub_resource\s+type=""Theme""");

    private static bool IsOpenFontLicenceFor(string file, string fontNamePattern)
    {
        var info = new FileInfo(GameFiles.PathOf(file));
        if (IsFontFile(file) || file.EndsWith(".import", StringComparison.OrdinalIgnoreCase) || info.Length > 1_000_000)
        {
            return false;
        }

        var text = File.ReadAllText(info.FullName);
        return text.Contains("SIL OPEN FONT LICENSE", StringComparison.OrdinalIgnoreCase)
               && Regex.IsMatch(text, @"Version\s+1\.1", RegexOptions.IgnoreCase)
               && Regex.IsMatch(text, fontNamePattern);
    }

    private static string List(IReadOnlyCollection<string> items)
        => items.Count == 0 ? "nothing" : string.Join(", ", items);
}

/// <summary>
/// Spec 003: what the criteria say about the running game. Every test that is a single <c>Check()</c> is
/// one check of <c>game/tests/godot/spec003_macos_look_and_caret.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class MacosLookAndCaretTests
{
    private const string CheckScript = "res://tests/godot/spec003_macos_look_and_caret.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- Caret ---

    [Fact] public void AC3_caret_blink_is_on() => Check();
    [Fact] public void AC3_caret_blink_interval_is_half_a_second() => Check();

    /// <summary>The line caret is Godot's default, so this one holds before the implementation: it guards against a change.</summary>
    [Fact] public void AC3_caret_is_a_line_not_a_block() => Check();

    [Fact] public void AC1_caret_is_in_the_text_colour() => Check();

    // --- One theme for the project ---

    [Fact] public void AC4_project_default_theme_is_the_project_theme() => Check();
    [Fact] public void AC5_bare_panel_is_surface_coloured_with_10px_corners() => Check();
    [Fact] public void AC5_bare_label_is_inter_regular_14_in_the_text_colour() => Check();
    [Fact] public void AC5_bare_button_is_accent_with_6px_corners_and_on_accent_text() => Check();

    // --- Cards: the shadow values ---

    [Fact] public void AC11_bare_panel_shadow_is_black_at_12_percent_3px_wide_shifted_1px_down() => Check();

    /// <summary>
    /// The spec's script part names the bare panel only. This one reads the cards themselves: every panel of the code editor that draws a shadow.
    /// Since spec 008, panels inside a window (the Files menu, the New File dialog) are left out: they are not cards.
    /// </summary>
    [Fact] public void AC11_every_panel_shadow_in_the_code_editor_has_the_card_shadow_values() => Check();

    // --- Fonts ---

    [Fact] public void AC7_inter_files_are_the_static_regular_and_semibold() => Check();
    [Fact] public void AC7_jetbrains_mono_file_is_the_static_regular() => Check();

    // AC-8: the tab is not checked (it has no name in the contract and may be a tab or a label).
    [Fact] public void AC8_titles_are_inter_semibold_13_in_the_secondary_text_colour() => Check();
    /// <summary>Spec 008: the file entry is now a row of %FileList (an ItemList), and the check reads that list.</summary>
    [Fact] public void AC8_file_entry_is_inter_regular_14_in_the_text_colour() => Check();
    /// <summary>Spec 007 removed the empty state, so this replaces the check of its look.</summary>
    [Fact] public void AC8_the_functions_empty_state_is_no_longer_shown() => Check();
    [Fact] public void AC8_apply_is_inter_regular_14() => Check();
    [Fact] public void AC9_code_is_jetbrains_mono_regular_14() => Check();
    [Fact] public void AC9_console_output_is_jetbrains_mono_regular_14() => Check();
    [Fact] public void AC9_ten_i_and_ten_m_are_equally_wide_in_the_code_and_the_console() => Check();

    /// <summary>
    /// Godot's default font joins none of the pairs, so these two hold before the implementation. They
    /// fail when the standard JetBrains Mono file is used with its ligatures left on.
    /// </summary>
    [Fact] public void AC9_code_shows_operator_pairs_as_two_characters() => Check();
    [Fact] public void AC9_console_shows_operator_pairs_as_two_characters() => Check();

    // --- Code area ---

    [Fact] public void AC15_line_numbers_are_in_the_line_number_colour() => Check();
    [Fact] public void AC16_keywords_are_in_the_keyword_colour() => Check();
    [Fact] public void AC16_strings_are_in_the_string_colour() => Check();
    [Fact] public void AC16_numbers_are_in_the_number_colour() => Check();
    [Fact] public void AC16_comments_are_in_the_comment_colour() => Check();
    [Fact] public void AC16_names_and_symbols_are_in_the_text_colour() => Check();
    [Fact] public void AC17_selected_code_has_the_selection_colour_and_keeps_its_text_colours() => Check();

    // --- Apply button (the Run button until spec 015): only the fill changes between its three states ---

    [Fact] public void AC19_apply_button_has_the_accent_fill_6px_corners_and_no_border() => Check();
    [Fact] public void AC19_apply_button_under_the_mouse_has_the_accent_hover_fill() => Check();
    [Fact] public void AC19_apply_button_held_down_has_the_accent_pressed_fill() => Check();
    [Fact] public void AC19_the_word_apply_is_in_the_on_accent_colour() => Check();

    /// <summary>The Apply button (Run until spec 015) cannot take focus since spec 002, so this one holds before the implementation: it guards against a change.</summary>
    [Fact] public void AC19_apply_button_never_draws_a_focus_outline() => Check();

    // --- Run button: spec 031 ("Changes to earlier specs", spec 003 AC-19): the look holds for both buttons ---

    [Fact] public void AC19_run_button_has_the_accent_fill_6px_corners_and_no_border() => Check();
    [Fact] public void AC19_run_button_under_the_mouse_has_the_accent_hover_fill() => Check();
    [Fact] public void AC19_run_button_held_down_has_the_accent_pressed_fill() => Check();
    [Fact] public void AC19_the_word_run_is_in_the_on_accent_colour() => Check();
    [Fact] public void AC19_run_button_never_draws_a_focus_outline() => Check();

    // --- Console and scrollbars ---

    [Fact] public void AC20_console_output_is_in_the_text_colour() => Check();
    [Fact] public void AC21_code_scrollbar_is_a_translucent_black_thumb_with_no_track() => Check();
    [Fact] public void AC21_console_scrollbar_is_a_translucent_black_thumb_with_no_track() => Check();

    // --- Right-click menu of the code area: read from a PopupMenu with no overrides, the code area's menu and its submenus ---

    [Fact] public void AC26_menu_has_the_surface_fill_6px_corners_and_a_1px_hairline_border() => Check();
    [Fact] public void AC26_menu_entries_are_inter_regular_14_in_the_text_colour() => Check();
    [Fact] public void AC26_unusable_menu_entries_are_in_the_line_number_colour() => Check();
    [Fact] public void AC26_menu_shortcut_hints_are_in_the_secondary_text_colour() => Check();
    [Fact] public void AC26_menu_entry_under_the_mouse_has_the_accent_fill_4px_corners_and_on_accent_text() => Check();
    [Fact] public void AC26_menu_separators_are_1px_hairlines() => Check();

    /// <summary>The menu is Godot's own, so this one holds before the implementation: it guards against the menu being switched off or rebuilt.</summary>
    [Fact] public void AC26_right_click_menu_keeps_its_entries() => Check();

    // --- Nothing else changes: these hold before the implementation and must keep holding after it ---
    // (Except the main scene, which spec 011 changed to the sandbox and spec 027 to the City stage.)

    /// <summary>Changed by spec 011, then by spec 027: the main scene is res://Stages/City/CityStage.tscn (spec 002 AC-1, spec 003 AC-22).</summary>
    [Fact] public void AC22_main_scene_is_the_city_stage() => Check();

    /// <summary>An import of a project whose assets are already imported: the first import after assets are added is not judged.</summary>
    [Fact]
    public void AC22_headless_import_prints_no_errors()
    {
        var run = HeadlessGodot.Import;

        Assert.True(run.Finished, "The headless import did not end.\n\n" + run.Describe());
        Assert.True(run.ExitCode == 0, "The headless import did not end with exit code 0.\n\n" + run.Describe());
        Assert.True(run.Errors.Count == 0, "The headless import printed errors:\n" + Lines(run.Errors) + "\n" + run.Describe());
    }

    /// <summary>
    /// Since spec 010 the main scene loads and saves the player's code in user://project, so this run gets a user
    /// data folder of its own (HeadlessGodot.Run) and never touches the player's save.
    /// </summary>
    [Fact]
    public void AC22_headless_run_prints_no_errors()
    {
        var run = HeadlessGodot.SmokeRun;

        Assert.True(run.Finished, "The project did not quit after 60 frames.\n\n" + run.Describe());
        Assert.True(run.ExitCode == 0, "The headless run did not end with exit code 0.\n\n" + run.Describe());
        Assert.True(run.Errors.Count == 0, "The headless run printed errors:\n" + Lines(run.Errors) + "\n" + run.Describe());
    }

    [Fact] public void AC23_scene_unique_names_keep_their_node_types() => Check();
    [Fact] public void AC23_spec002_AC5_files_panel_lists_exactly_main_ai() => Check();
    /// <summary>Spec 010: holds with an empty save folder, which is what every check gets.</summary>
    [Fact] public void AC23_spec002_AC7_editor_starts_with_the_sample_program() => Check();
    [Fact] public void AC23_spec002_AC12_indenting_uses_spaces_never_a_tab_character() => Check();
    /// <summary>Spec 010: holds when there is no launch notice; every check gets an empty save folder.</summary>
    [Fact] public void AC23_spec002_AC17_console_is_empty_before_the_first_run() => Check();
    [Fact] public void AC23_spec002_AC18_run_prints_hello_world() => Check();
    [Fact] public void AC23_spec002_AC20_every_run_clears_the_console_first() => Check();
    [Fact] public void AC23_spec002_AC21_output_lines_appear_in_order() => Check();
    [Fact] public void AC23_spec002_AC22_runtime_error_follows_the_output_before_it() => Check();
    [Fact] public void AC23_spec002_AC23_parse_error_shows_only_the_error() => Check();
    /// <summary>Spec 031 ("Changes to earlier specs", spec 002 AC-24) replaces "leaves the console empty".</summary>
    [Fact] public void AC23_spec002_AC24_empty_or_comment_only_program_run_shows_Running_then_Finished() => Check();
    [Fact] public void AC23_spec002_AC25_console_shows_text_literally() => Check();
    [Fact] public void AC23_spec002_AC27_console_keeps_the_last_1000_lines() => Check();
    [Fact] public void AC23_spec002_AC30_running_does_not_change_the_code() => Check();
    [Fact] public void AC24_all_texts_on_screen_are_unchanged() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(MacosLookAndCaretTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }

    private static string Lines(IEnumerable<string> lines) => string.Concat(lines.Select(line => $"  {line}\n"));
}
