using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests.Game;

// Spec 009 - Code suggestions and descriptions, the Godot side. The Scripting side (AC-1 to AC-23) is in
// CodeAssistance/.
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-29 (the list opening by itself while typing, narrowing, Tab and Enter, Escape, no list for new names, in
//   strings and comments, or on paste; Ctrl+Space; Bank. with no description box);
// - AC-30 (where the description box sits: right of the list with a 4 px gap, or left of it near the right edge;
//   centred vertically on the list within 1 px, moved only as far as needed to stay inside the window (changed
//   after VERIFIED); never covering the list; typing still goes into the code). The box's position depends on
//   where Godot draws the caret, which a check cannot wait for, so no check reads it;
// - AC-31 (the tooltip after half a second on demand, Housing and expand; none on if, 50, a space, a line number
//   or empty space; it goes on moving off or a key; none while the list is open). What text it shows is
//   CodeAssist.Describe, AC-23;
// - of AC-32 and AC-33, how it looks on screen (the values are checked below); that the list's 1 px border is
//   fully visible on all four sides wherever the list is, also at the code area's right edge (clarified after
//   VERIFY); that the box and the tooltip wrap long descriptions at 280 px of text width (clarified after RED);
// - of AC-30, where the description box goes when there is no room on either side (E5, clarified after VERIFY);
// - AC-34 (nothing else changed).
// AC-35 is spec 003 AC-22's tests in MacosLookAndCaretTests (build, import, headless run), plus `dotnet build` and
// the headless `--build-solutions`. AC-36 is the checks of specs 002, 003, 007 and 008 in MacosLookAndCaretTests,
// MacosLookAndCaretCardTests, CityNodeAndModulesPanelTests and NewFilesTests, unchanged. AC-37 is by review;
// CodeSuggestionsFilesTests below guards the parts a file search can see.

/// <summary>
/// Spec 009: what the criteria say about the running game. Every test that is a single <c>Check()</c> is one
/// check of <c>game/tests/godot/spec009_code_suggestions.gd</c>, with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class CodeSuggestionsTests
{
    private const string CheckScript = "res://tests/godot/spec009_code_suggestions.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- Switched on ---

    [Fact] public void AC24_code_completion_is_on() => Check();

    /// <summary>Godot's default binding of ui_text_completion_query, so this one holds before the implementation: it guards against a change.</summary>
    [Fact] public void AC24_ctrl_space_asks_for_the_list() => Check();

    // --- Entries come from Scripting ---

    [Fact] public void AC25_after_Housing_dot_the_entries_are_its_seven_members() => Check();
    [Fact] public void AC25_Housing_dot_ex_narrows_to_expand() => Check();
    [Fact] public void AC25_an_empty_main_ai_gives_the_line_start_entries() => Check();
    [Fact] public void AC25_inside_a_string_there_are_no_entries() => Check();
    [Fact] public void AC25_E1_the_entries_use_every_file_of_the_project() => Check();
    [Fact] public void AC25_E1_the_entries_are_worked_out_in_the_open_file() => Check();

    /// <summary>Added in VERIFY: a list left open across a file switch keeps the other file's entries.</summary>
    [Fact] public void AC25_E1_switching_files_with_the_list_open_keeps_no_entries_of_the_other_file() => Check();

    /// <summary>Added in VERIFY: Godot counts an emoji as one column, C# strings as two.</summary>
    [Fact] public void AC25_E3_after_an_emoji_on_the_line_Housing_dot_ex_narrows_to_expand() => Check();

    // --- Writing an entry ---

    [Fact] public void AC26_writing_expand_adds_brackets_and_puts_the_caret_after_them() => Check();
    [Fact] public void AC26_writing_set_tax_rate_puts_the_caret_between_the_brackets() => Check();
    [Fact] public void AC26_writing_demand_adds_no_brackets() => Check();
    [Fact] public void AC26_writing_Housing_on_an_import_line() => Check();
    [Fact] public void AC26_writing_before_a_bracket_adds_no_second_pair() => Check();

    /// <summary>Added in VERIFY: Godot counts an emoji as one column, C# strings as two.</summary>
    [Fact] public void AC26_E4_writing_after_an_emoji_on_the_line_replaces_only_the_word() => Check();

    // --- Entry colours ---

    [Fact] public void AC27_keyword_entries_are_in_the_keyword_colour_and_print_in_the_text_colour() => Check();

    // --- Description box ---

    // --- Kind icons (AC-27a, E1a; added after VERIFIED, 2026-11-12) ---

    [Fact] public void AC27a_every_entry_of_an_empty_main_ai_has_an_icon() => Check();
    [Fact] public void AC27a_every_entry_after_Housing_dot_has_an_icon() => Check();
    [Fact] public void AC27a_every_entry_on_a_new_line_after_a_variable_has_an_icon() => Check();
    [Fact] public void AC27a_the_four_kind_groups_have_four_different_icons_shared_within_each_group() => Check();

    [Fact] public void AC28_the_description_box_exists_and_is_hidden_at_launch() => Check();
    [Fact] public void AC28_the_box_shows_the_description_of_the_highlighted_member() => Check();
    [Fact] public void AC28_the_box_hides_for_an_entry_with_no_description() => Check();
    [Fact] public void AC28_the_box_hides_when_the_list_closes() => Check();
    [Fact] public void AC28_the_box_takes_no_focus() => Check();

    // --- Look values (how it looks on screen is a person's check) ---

    [Fact] public void AC32_the_list_box_is_white_with_6px_corners_and_a_1px_hairline_border() => Check();
    [Fact] public void AC32_the_list_background_colour_is_the_surface_or_nothing() => Check();
    [Fact] public void AC32_the_highlighted_entry_is_behind_the_selection_colour() => Check();
    [Fact] public void AC32_the_list_scrollbar_is_black_at_25_and_50_percent() => Check();

    /// <summary>Godot's default, so this one holds before the implementation: it guards against a change.</summary>
    [Fact] public void AC32_seven_entries_are_shown_at_once() => Check();

    [Fact] public void AC33_the_tooltip_box_is_white_with_6px_corners_a_1px_hairline_border_no_shadow_and_8px_margins() => Check();
    [Fact] public void AC33_the_tooltip_text_is_inter_regular_13_in_the_text_colour() => Check();
    [Fact] public void AC33_the_description_box_is_white_with_6px_corners_a_1px_hairline_border_no_shadow_and_8px_margins() => Check();
    [Fact] public void AC33_the_description_text_is_inter_regular_13_in_the_text_colour() => Check();

    /// <summary>Changed after VERIFIED (2026-11-12): the text starts at the box's left padding.</summary>
    [Fact] public void AC33_the_description_text_is_left_aligned() => Check();

    /// <summary>Added in RED (2026-11-12): E5, the box is only as wide as its widest wrapped line plus 8 px each side.</summary>
    [Fact] public void AC30_E5_the_box_is_as_wide_as_a_one_line_description_plus_its_padding() => Check();

    /// <summary>Added in RED (2026-11-12): the same for a description that wraps onto more lines.</summary>
    [Fact] public void AC30_E5_the_box_is_as_wide_as_the_widest_wrapped_line_plus_its_padding() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(CodeSuggestionsTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var reported = GodotChecks.Of(CheckScript).Reported;
        var unseen = reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(reported.Count > 0, $"{CheckScript} reported no check at all.");
        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}

/// <summary>
/// Spec 009 AC-37 [Review], the parts a file search can guard. No Godot needed. Comment lines are left out:
/// naming something in a comment is not a copy of it.
/// </summary>
public class CodeSuggestionsFilesTests
{
    private static readonly string[] SourceExtensions = [".cs", ".tscn", ".tres", ".gd"];

    /// <summary>"The description texts live once, beside the module list in game/Scripting/API/."</summary>
    [Fact]
    public void AC37_each_description_text_is_written_once_under_Scripting_API()
    {
        var problems = new List<string>();
        foreach (var (module, member, text) in DescriptionsTests.TableD)
        {
            var fragment = Fragment(text);
            var found = GameSourceFiles()
                .SelectMany(file => Occurrences(file, fragment).Select(line => $"game/{file}:{line}"))
                .ToArray();
            var where = member == "" ? module : $"{module}.{member}";
            if (found.Length != 1 || !found[0].StartsWith("game/Scripting/API/", StringComparison.Ordinal))
            {
                problems.Add($"{where} (\"{fragment}\"): found {(found.Length == 0 ? "nowhere" : string.Join(", ", found))}");
            }
        }

        Assert.True(problems.Count == 0, "Each text of table D must be written exactly once, in a file under game/Scripting/API/:\n  " + string.Join("\n  ", problems));
    }

    /// <summary>"No keyword list, member list or description text exists outside game/Scripting/": nothing of the kind under UI/ or Entities/.</summary>
    [Fact]
    public void AC37_no_list_of_keywords_or_module_members_written_out_under_UI_or_Entities()
    {
        var keywords = AiScript.Keywords.Concat(["print", "range"]).ToHashSet(StringComparer.Ordinal);
        var members = CityModules.All
            .SelectMany(module => module.Variables.Concat(module.Methods.Select(method => method.Name)))
            .ToHashSet(StringComparer.Ordinal);
        var literal = new Regex("\"([A-Za-z_]+)\"");

        var problems = new List<string>();
        foreach (var file in GodotSideFiles())
        {
            var words = CodeLines(file).SelectMany(line => literal.Matches(line).Select(match => match.Groups[1].Value)).ToHashSet(StringComparer.Ordinal);
            var keywordsHere = words.Where(keywords.Contains).Order(StringComparer.Ordinal).ToArray();
            var membersHere = words.Where(members.Contains).Order(StringComparer.Ordinal).ToArray();
            if (keywordsHere.Length >= 2)
            {
                problems.Add($"game/{file} writes out the words {string.Join(", ", keywordsHere)}");
            }

            if (membersHere.Length >= 2)
            {
                problems.Add($"game/{file} writes out the module members {string.Join(", ", membersHere)}");
            }
        }

        Assert.True(problems.Count == 0, "What can be typed must come from CodeAssist and CityModules, not from a list under game/UI/ or game/Entities/:\n  " + string.Join("\n  ", problems));
    }

    [Fact]
    public void AC37_no_description_text_under_UI_or_Entities()
    {
        var found = DescriptionsTests.TableD
            .Select(row => Fragment(row.Text))
            .SelectMany(fragment => GodotSideFiles().SelectMany(file => Occurrences(file, fragment).Select(line => $"game/{file}:{line}: {fragment}")))
            .ToArray();

        Assert.True(found.Length == 0, "A description text of table D is written out under game/UI/ or game/Entities/; it must come from CityModules:\n  " + string.Join("\n  ", found));
    }

    /// <summary>"What can be typed, and the descriptions, come from CodeAssist": the editor calls CodeAssist.Suggest (the list) and CodeAssist.Describe (the tooltip, H).</summary>
    [Fact]
    public void AC37_the_editor_calls_CodeAssist_Suggest_and_Describe()
    {
        var suggest = new Regex(@"\bCodeAssist\s*\.\s*Suggest\s*\(");
        var describe = new Regex(@"\bCodeAssist\s*\.\s*Describe\s*\(");
        var code = GameFiles.FilesUnder("UI").Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)).SelectMany(CodeLines).ToArray();

        Assert.True(code.Any(line => suggest.IsMatch(line)), "No file under game/UI/ calls CodeAssist.Suggest.");
        Assert.True(code.Any(line => describe.IsMatch(line)), "No file under game/UI/ calls CodeAssist.Describe.");
    }

    /// <summary>The longest part of a text without quotes or backslashes, which is how it appears in any C# string literal.</summary>
    private static string Fragment(string text)
        => text.Split('"', '\\').OrderByDescending(part => part.Length).First().Trim();

    /// <summary>Files of the game's own code and resources: game/ without tests, tools, Godot's cache and build output.</summary>
    private static IEnumerable<string> GameSourceFiles()
    {
        string[] skipped = ["tests/", "tools/", ".godot/"];
        return GameFiles.FilesUnder(".")
            .Select(file => file.StartsWith("./", StringComparison.Ordinal) ? file[2..] : file)
            .Where(file => !skipped.Any(prefix => file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            .Where(file => !file.Contains("/bin/", StringComparison.OrdinalIgnoreCase) && !file.Contains("/obj/", StringComparison.OrdinalIgnoreCase))
            .Where(file => SourceExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase));
    }

    private static IEnumerable<string> GodotSideFiles()
        => GameFiles.FilesUnder("UI").Concat(GameFiles.FilesUnder("Entities"))
            .Where(file => SourceExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase));

    private static IEnumerable<int> Occurrences(string file, string fragment)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(file));
        for (var index = 0; index < lines.Length; index++)
        {
            if (!IsComment(lines[index]) && lines[index].Contains(fragment, StringComparison.Ordinal))
            {
                yield return index + 1;
            }
        }
    }

    private static IEnumerable<string> CodeLines(string file) => File.ReadAllLines(GameFiles.PathOf(file)).Where(line => !IsComment(line));

    private static bool IsComment(string line)
    {
        var text = line.TrimStart();
        return text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith("/*", StringComparison.Ordinal)
            || text.StartsWith('#') || text.StartsWith(';');
    }
}
