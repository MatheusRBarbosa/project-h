using System.Globalization;
using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests.IndustryTiers;

// Spec 050 - Industry tiers: basic, intermediate and high-tech workshops form a chain, shops sell all three, and what is
// left over is exported per tier. Where each criterion is checked:
// - AC-1 to AC-4, AC-16, AC-17, AC-23, A1 (IndustryTier like TaxType), A3 to A6 and the Contract:
//   IndustryTiers/IndustryTiersModuleTests.cs;
// - AC-5 to AC-14, AC-21, AC-22 and the rules of sections B to F the spec states: IndustryTiers/IndustryTiersMonthStepTests.cs;
// - G1 (placing order, districts, contract(tier) takes the most recent, no ruin): World/IndustryTierPlacementTests.cs;
// - AC-20's Scripting part (G3: IndustryTier in code assistance, the list opening by itself at the tier argument) and the
//   descriptions on hover: CodeAssistance/IndustryTiersCodeAssistTests.cs;
// - AC-18, AC-19, AC-20's Modules panel part, G2 and the two models: Game/IndustryTiersGameTests.cs
//   (game/tests/godot/spec050_industry_tiers.gd);
// - spec 048 AC-22's tiered part (tourists buy per tier, D-123): Tourism/TourismMonthStepTests.cs;
// - AC-15 (with only basic workshops nothing changes): the existing tests of specs 016 to 023, 039, 044, 047 and 049, which
//   keep their expected values; the ones the spec's note for the qa-agent names are restated where they stand (listed in
//   IndustryTiersModuleTests.cs).

/// <summary>Helpers shared by the spec 050 tests.</summary>
internal static class Tiers
{
    /// <summary>The members of IndustryTier, in order (A1).</summary>
    public static readonly string[] Members = ["BASIC", "INTERMEDIATE", "HIGH_TECH"];

    /// <summary>"Script examples import the modules they use": Industry, Commercial and Economy, always.</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Industry", "import Commercial", "import Economy", .. lines]), Tests.City.Options(city), $"050 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the three imports.</summary>
    public static int Line(int n) => n + 3;

    /// <summary>
    /// What print shows for each expression, read by one script on the city (with Industry, Commercial, Economy and
    /// Population imported); a run that fails gives "&lt;error: message&gt;" for every expression from the failing one on.
    /// Running the script changes nothing (it only reads).
    /// </summary>
    public static string[] Values(CityState city, params string[] expressions)
    {
        var outcome = Script.Run(
            Script.Listing(["import Industry", "import Commercial", "import Economy", "import Population", .. expressions.Select(expression => $"print({expression})")]),
            Tests.City.Options(city),
            "050 read");
        var values = new string[expressions.Length];
        for (var i = 0; i < expressions.Length; i++)
        {
            values[i] = i < outcome.Printed.Count
                ? outcome.Printed[i]
                : $"<error: {outcome.Result?.Error?.Message ?? "no output"}>";
        }

        return values;
    }

    /// <summary>One reading, as print shows it.</summary>
    public static string Value(CityState city, string expression) => Values(city, expression)[0];

    /// <summary>A value through the contract, or the exception a stub throws, so a mismatch is listed rather than thrown.</summary>
    public static string Safe<T>(Func<T> read)
    {
        try
        {
            return Convert.ToString(read(), CultureInfo.InvariantCulture) ?? "null";
        }
        catch (Exception exception)
        {
            return $"<{exception.GetType().Name}>";
        }
    }

    // Table H, written here from the spec so the tests do not read the values under test.
    public const double InputPerItem = 1;
    public const double IntermediateBoughtPerPerson = 0.1;
    public const double HighTechBoughtPerPerson = 0.05;
    public const double IntermediateItemPrice = 300;
    public const double HighTechItemPrice = 600;
    public const double IntermediateExportPrice = 120;
    public const double HighTechExportPrice = 300;
    public const double IntermediateRevenuePerWorker = 185;
    public const double HighTechRevenuePerWorker = 250;
    public const double IntermediateSalary = 150;
    public const double HighTechSalary = 200;
    public const double IntermediateIndustryCost = 2250;
    public const double HighTechIndustryCost = 3000;

    // Kept for the basic tier (table H, "Kept"): the values of spec 016 and spec 017.
    public const double ItemsBoughtPerPerson = 0.5;
    public const double ItemPrice = 150;
    public const double ExportPrice = 50;
    public const double IndustryRevenuePerWorker = 120;
    public const double IndustryCost = 1500;
    public const double IndustryUpkeep = 30;
}

/// <summary>Collects every mismatch of one criterion and fails once, listing them all.</summary>
internal sealed class Expect(string when)
{
    private const double Tolerance = 0.001;
    private readonly List<string> _problems = [];

    public Expect Number(string what, Func<double> actual, double expected)
    {
        double value;
        try
        {
            value = actual();
        }
        catch (Exception exception)
        {
            _problems.Add($"{what}: expected {expected}, got {exception.GetType().Name}.");
            return this;
        }

        if (!(Math.Abs(value - expected) <= Tolerance))
        {
            _problems.Add($"{what}: expected {expected} (within {Tolerance}), got {value}.");
        }

        return this;
    }

    public Expect Text(string what, string actual, string expected)
    {
        if (actual != expected)
        {
            _problems.Add($"{what}: expected \"{expected}\", got \"{actual}\".");
        }

        return this;
    }

    /// <summary>Each expression read by one script on the city, compared with what print should show.</summary>
    public Expect Reads(CityState city, params (string Expression, string Printed)[] rows)
    {
        var values = Tiers.Values(city, rows.Select(row => row.Expression).ToArray());
        for (var i = 0; i < rows.Length; i++)
        {
            Text($"print({rows[i].Expression})", values[i], rows[i].Printed);
        }

        return this;
    }

    public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
}
