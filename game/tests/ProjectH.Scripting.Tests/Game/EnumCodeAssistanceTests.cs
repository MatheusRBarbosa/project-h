using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ProjectH.Scripting.Tests.Game;

// Spec 021 - Code assistance for enums, the Godot side. The Scripting side (AC-1 to AC-8) is in
// CodeAssistance/EnumCodeAssistTests.cs.
//
// What no test here can judge, and stays a person's check in the running game:
// - AC-11 [Look]: the list opening by itself right after typing `(` at `Economy.set_tax_rate(` / `Economy.set_budget(`,
//   and right after writing a set_tax_rate() / set_budget() entry; no list after `print(`; the tooltip on TaxType and
//   HOUSING. The harness cannot type or wait, and the contract gives no Scripting member for "opens by itself here"
//   (A7 leaves it to the game-agent's design), so no check reads it.
// AC-12 is spec 011 AC-1's tests (SandboxAndEditorWindowTests and the spec 003 AC-22 build/run tests). AC-13 is
// CodeSuggestionsTests, with spec 021's changes. AC-14 is by review; EnumCodeAssistanceFilesTests guards the part a
// file search can see.

/// <summary>
/// Spec 021: AC-9 and AC-10. Every test that is a single <c>Check()</c> is one check of
/// <c>game/tests/godot/spec021_enum_code_assistance.gd</c>, with the same name.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class EnumCodeAssistanceTests
{
    private const string CheckScript = "res://tests/godot/spec021_enum_code_assistance.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    // --- Entries (AC-9) ---

    [Fact] public void AC9_the_entries_at_set_tax_rate_are_the_three_TaxType_values_without_brackets() => Check();
    [Fact] public void AC9_writing_TaxType_COMMERCIAL_gives_the_full_value_and_the_caret_at_the_end() => Check();
    [Fact] public void AC9_A7_writing_TaxType_HOUSING_after_Ta_replaces_the_word() => Check();
    [Fact] public void AC9_after_TaxType_dot_the_entries_are_its_three_members() => Check();
    [Fact] public void AC9_A7_writing_a_member_after_TaxType_dot_adds_no_brackets() => Check();

    // --- Icons and description (AC-10) ---

    [Fact] public void AC10_every_option_has_the_icon_of_demand() => Check();
    [Fact] public void AC10_TaxType_has_the_icon_of_Economy() => Check();
    [Fact] public void AC10_A7_ServiceType_has_the_icon_of_Economy_and_a_member_does_not() => Check();
    [Fact] public void AC10_the_box_shows_the_description_of_TaxType_HOUSING() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(EnumCodeAssistanceTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}

/// <summary>
/// Spec 021 AC-14 [Review], the part a file search can guard: "nothing under game/UI/ names set_tax_rate, set_budget,
/// TaxType or ServiceType" (outside comments). No Godot needed. It holds before the implementation and guards against
/// the A4 positions or the enums being written into the editor.
/// </summary>
public class EnumCodeAssistanceFilesTests
{
    [Fact]
    public void AC14_nothing_under_UI_names_set_tax_rate_set_budget_TaxType_or_ServiceType()
    {
        var pattern = new Regex(@"\b(set_tax_rate|set_budget|TaxType|ServiceType)\b");
        var found = new List<string>();
        foreach (var file in GameFiles.FilesUnder("UI")
                     .Where(file => Path.GetExtension(file).ToLowerInvariant() is ".cs" or ".tscn" or ".tres" or ".gd"))
        {
            var lines = File.ReadAllLines(GameFiles.PathOf(file));
            for (var index = 0; index < lines.Length; index++)
            {
                var text = lines[index].TrimStart();
                if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('#') || text.StartsWith('*'))
                {
                    continue;
                }

                var match = pattern.Match(lines[index]);
                if (match.Success)
                {
                    found.Add($"game/{file}:{index + 1}: {match.Value}");
                }
            }
        }

        Assert.True(found.Count == 0,
            "The A4 positions or the enums are named under game/UI/; they must come from game/Scripting/ (spec 021 AC-14):\n"
            + string.Concat(found.Select(line => $"  {line}\n")));
    }
}
