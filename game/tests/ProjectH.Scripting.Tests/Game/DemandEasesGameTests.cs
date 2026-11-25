using System.Reflection;
using System.Runtime.CompilerServices;

namespace ProjectH.Scripting.Tests.Game;

// Spec 023 - Demand eases down after expand(). The Scripting side (AC-1 to AC-9) is in Simulation/DemandEasesTests.cs;
// the changed values of specs 016 and 019 are in CitySimulationTests, CitySimulationVerifyTests, PopulationGrowthTests and
// the checks spec016_month_step.gd (AC19, IndustryDemand 45) and spec019_population_growth.gd (AC13's first month).
//
// Where each criterion is checked:
// - AC-10 [Scriptable]: DemandEasesGameTests below (game/tests/godot/spec023_demand_eases.gd).
// - AC-12 [Build]: spec 011 AC-1's tests in SandboxAndEditorWindowTests and MacosLookAndCaretTests.
// - AC-13 [Review]: the rules are in game/Scripting/ (compiled without Godot) and use Tuning; spec 016 AC-24's file guard
//   checks that the Godot side reads no Tuning constant but DefaultTaxRate.
//
// What no test here can judge, and stays a person's check:
// - AC-11 [Look]: launch with the saved scene and apply `import Housing` / `import Industry` / `import Commercial` /
//   `if Housing.demand > 60:` / `    Housing.expand()` / `if Industry.demand > 60:` / `    Industry.expand()` /
//   `if Commercial.demand > 60:` / `    Commercial.expand()`. Over the next few months each demand that was high goes down
//   step by step after its expand(), never jumping straight to 0, and climbs back when the city outgrows its buildings.

/// <summary>
/// Spec 023 AC-10. Every test that is a single <c>Check()</c> is one check of <c>game/tests/godot/spec023_demand_eases.gd</c>,
/// with the same name.
/// </summary>
[Collection("Godot")]
[Trait("Category", "Godot")]
public class DemandEasesGameTests
{
    private const string CheckScript = "res://tests/godot/spec023_demand_eases.gd";

    private static void Check([CallerMemberName] string check = "") => GodotChecks.Of(CheckScript).ShouldPass(check);

    [Fact] public void AC10_with_22_houses_for_110_people_housing_demand_eases_from_100_to_50_in_a_month() => Check();

    /// <summary>A check added to the script without a test here would run and fail unseen.</summary>
    [Fact]
    public void Every_check_of_the_script_is_shown_as_a_test()
    {
        var tests = typeof(DemandEasesGameTests)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
            .Select(method => method.Name)
            .ToHashSet(StringComparer.Ordinal);

        var unseen = GodotChecks.Of(CheckScript).Reported.Where(check => !tests.Contains(check)).Order(StringComparer.Ordinal).ToArray();

        Assert.True(unseen.Length == 0, $"{CheckScript} has checks with no test of the same name here: {string.Join(", ", unseen)}.");
    }
}
