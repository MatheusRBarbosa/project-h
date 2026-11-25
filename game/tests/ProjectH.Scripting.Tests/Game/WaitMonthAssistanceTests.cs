using System.Reflection;
using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 025 - Code assistance for wait_month(). The Scripting side (AC-1 to AC-3, and AC-7's file search) is in
// CodeAssistance/WaitMonthAssistTests.cs; the spec 009 and 021 sets that gain wait_month are in SuggestionsTests,
// EnumCodeAssistTests, SuggestionDetailsTests (AC-17) and spec009_code_suggestions.gd (AC-25's line-start entries).
//
// Where each criterion is checked:
// - AC-4 [Scriptable]: WaitMonthAssistanceTests below (game/tests/godot/spec025_wait_month_code_assistance.gd).
// - AC-6 [Build]: spec 011 AC-1's tests in SandboxAndEditorWindowTests and MacosLookAndCaretTests.
// - AC-7 [Review]: WaitMonthAssistTests.AC7_the_K2_text_is_written_once_in_game_Scripting, plus review.
//
// What no test here can judge, and stays a person's check:
// - AC-5 [Look]: type `wa` on an empty line: the list shows wait_month(), with its description beside it. Rest the mouse
//   on `wait_month` in the code: the description shows. Spec 009 AC-29 step 1: after `i` the list also holds wait_month(),
//   and after `im` it holds import and wait_month().

/// <summary>
/// Spec 025 AC-4. Every test that is a single <c>Check()</c> is one check of
/// <c>game/tests/godot/spec025_wait_month_code_assistance.gd</c>, with the same name.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class WaitMonthAssistanceTests
{
    private const string CheckScript = "res://tests/godot/spec025_wait_month_code_assistance.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC4_an_empty_main_ai_lists_wait_month() => Check();
    [Fact] public void AC4_the_box_shows_the_description_of_wait_month() => Check();
    [Fact] public void AC4_K1_wait_month_has_the_icon_of_print() => Check();
    [Fact] public void AC4_writing_wait_month_gives_wait_month_and_the_caret_at_the_end() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(WaitMonthAssistanceTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}
