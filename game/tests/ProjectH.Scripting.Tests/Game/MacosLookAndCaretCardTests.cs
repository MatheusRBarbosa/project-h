using System.Reflection;
using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

/// <summary>
/// Spec 003, added in the verify pass: AC-11 read on each of the four cards, which the checks of the red pass
/// (MacosLookAndCaretTests) left open. Each test is one check of <c>game/tests/godot/spec003_verify_cards.gd</c>,
/// with the same name; the check is there.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class MacosLookAndCaretCardTests
{
    private const string CheckScript = "res://tests/godot/spec003_verify_cards.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC11_each_of_the_four_cards_has_10px_corners_and_the_card_shadow() => Check();
    [Fact] public void AC11_each_card_keeps_its_content_at_least_8px_inside() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(MacosLookAndCaretCardTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}
