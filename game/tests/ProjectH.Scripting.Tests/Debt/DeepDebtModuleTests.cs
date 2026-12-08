using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Emergency;
using ProjectH.Scripting.Tests.Game;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests.Debt;

/// <summary>Spec 068 AC-1, AC-9 to AC-12, AC-14 and the Scripting contract.</summary>
public class DeepDebtModuleTests
{
    /// <summary>A5's two descriptions, exactly as the spec writes them.</summary>
    public const string DebtMonthsDescription = "Months in a row the budget has ended below debt_limit. When it reaches 6, the city fails.";
    public const string DebtLimitDescription = "The deep-debt line. A month that ends with the budget below it adds one to debt_months.";

    // ---- AC-1 ----

    [Theory]
    [InlineData("DebtLimit", typeof(double), -5000.0)]
    [InlineData("DebtFailMonths", typeof(int), 6.0)]
    public void AC1_Tuning_has_the_constant_with_its_type_and_value(string name, Type type, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 068 A1: {value.ToString(CultureInfo.InvariantCulture)}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        Assert.Equal(type, field.FieldType);
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 068 A1 gives {value}.");
    }

    [Fact]
    public void AC1_a_new_CityState_has_DebtMonths_0_and_is_not_failed()
    {
        var economy = new CityState().Economy;

        Assert.Equal("0 not failed", $"{economy.DebtMonths} {(economy.Failed ? "failed" : "not failed")}");
    }

    [Theory]
    [InlineData("DebtMonths", typeof(int))]
    [InlineData("Failed", typeof(bool))]
    public void AC1_Contract_EconomyState_has_the_plain_get_set_property(string name, Type type)
    {
        var property = typeof(EconomyState).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        Assert.True(property is not null, $"EconomyState has no public property {name} (spec 068 A2).");
        Assert.Equal(type, property!.PropertyType);
        Assert.True(property.CanWrite && property.SetMethod!.IsPublic, $"EconomyState.{name} has no public setter (A2: plain get/set).");
    }

    [Fact]
    public void AC1_the_snapshot_of_spec_042_reads_a_failed_city_in_debt_without_throwing()
    {
        var city = new CityState();
        city.Economy.DebtMonths = 7;
        city.Economy.Failed = true;

        var everything = FireClock.Everything(city);

        Assert.DoesNotContain("Exception>", everything, StringComparison.Ordinal);
        Assert.Equal("7 True", $"{city.Economy.DebtMonths} {city.Economy.Failed}");
        // Spec 006's snapshot reads every number of the six module objects, DebtMonths among them.
        Assert.Equal(7, City.Snapshot(city)["Economy.DebtMonths"]);
    }

    // ---- AC-9 ----

    [Fact]
    public void AC9_print_Economy_debt_months_prints_the_count()
    {
        var city = new CityState();
        city.Economy.DebtMonths = 3;

        Script.Run(Script.Listing("import Economy", "print(Economy.debt_months)"), City.Options(city), "068 AC-9")
            .ShouldSucceedPrinting("3");
    }

    [Fact]
    public void AC9_print_Economy_debt_limit_prints_minus_5000()
        => Script.Run(Script.Listing("import Economy", "print(Economy.debt_limit)"), City.Options(new CityState()), "068 AC-9")
            .ShouldSucceedPrinting("-5000");

    [Theory]
    [InlineData("Economy.debt_months = 0", "debt_months")]
    [InlineData("Economy.debt_limit = 0", "debt_limit")]
    public void AC9_assigning_either_variable_is_the_read_only_Runtime_error(string line, string name)
    {
        var city = new CityState();
        city.Economy.DebtMonths = 3;
        city.Economy.Budget = -6000;

        var outcome = Script.Run(Script.Listing("import Economy", line), City.Options(city), $"068 AC-9 {line}")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("3 -6000", string.Create(CultureInfo.InvariantCulture, $"{city.Economy.DebtMonths} {city.Economy.Budget}"));
    }

    [Fact]
    public void AC9_the_variables_read_the_state_and_the_constant()
    {
        var city = new CityState();
        city.Economy.DebtMonths = 5;

        Assert.Equal(["5", "-5000"], [Reads(city, "debt_months"), Reads(city, "debt_limit")]);
    }

    private static string Reads(CityState city, string name)
    {
        try
        {
            return CityModules.ReadText(city, "Economy", name);
        }
        catch (Exception exception)
        {
            return $"<{exception.GetType().Name}: {exception.Message}>";
        }
    }

    // ---- AC-10 ----

    [Fact]
    public void AC10_CityModules_lists_Economys_variables_ending_with_high_tech_export_price_debt_months_debt_limit()
    {
        var economy = CityModules.All.Single(module => module.Name == "Economy");

        Assert.Equal(
            ["budget", "income", "expenses", "profit", "housing_tax_rate", "commercial_tax_rate", "industry_tax_rate", "office_tax_rate",
                "tax_revenue", "maintenance_cost", "utility_import_price", "utility_export_price",
                "basic_export_price", "intermediate_export_price", "high_tech_export_price", "debt_months", "debt_limit"],
            economy.Variables.ToArray());
    }

    [Theory]
    [InlineData("debt_months", DebtMonthsDescription)]
    [InlineData("debt_limit", DebtLimitDescription)]
    public void AC10_each_variable_has_its_description_of_A5_under_120_characters(string name, string text)
    {
        Assert.True(text.Length <= 120, $"Setup: the description of {name} is {text.Length} characters.");
        Assert.Equal(text, CityModules.Describe("Economy", name));
    }

    [Theory]
    [InlineData(DebtMonthsDescription)]
    [InlineData(DebtLimitDescription)]
    public void AC10_each_description_is_written_exactly_once_under_Scripting_API(string text)
    {
        var found = GameFiles.FilesUnder("Scripting/API")
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal))
            .Select(file => (file, count: Regex.Matches(File.ReadAllText(GameFiles.PathOf(file)), Regex.Escape(text)).Count))
            .Where(pair => pair.count > 0)
            .ToArray();

        Assert.True(found.Sum(pair => pair.count) == 1,
            $"\"{text}\" is written {found.Sum(pair => pair.count)} times under game/Scripting/API/ ({string.Join(", ", found.Select(pair => $"{pair.file}: {pair.count}"))}); A5: exactly once.");
    }

    [Fact]
    public void AC10_Economys_own_description_is_unchanged()
        => Assert.Equal("The city's money: what comes in, what goes out, and the tax rates you choose.", CityModules.Describe("Economy"));

    [Fact]
    public void AC10_after_Economy_dot_code_assistance_offers_both_with_their_descriptions()
    {
        var result = Suggest("import Economy\nEconomy.|");

        foreach (var (name, text) in new[] { ("debt_months", DebtMonthsDescription), ("debt_limit", DebtLimitDescription) })
        {
            var found = result.Where(suggestion => suggestion.Name == name).ToArray();
            Assert.True(found.Length == 1 && found[0].Kind == SuggestionKind.Attribute, $"Economy.{name} is not offered once as an Attribute: {Show(result)}.");
            Assert.Equal(text, found[0].Description);
        }
    }

    // ---- AC-11 ----

    [Theory]
    [InlineData(0, false, null)]
    [InlineData(6, false, null)]
    [InlineData(1, false, "Deep debt: the city fails in 5 months")]
    [InlineData(4, false, "Deep debt: the city fails in 2 months")]
    [InlineData(5, false, "Deep debt: the city fails in 1 month")]
    [InlineData(3, true, null)]
    public void AC11_WarningText(int months, bool failed, string? expected)
    {
        var economy = new EconomyState { DebtMonths = months, Failed = failed };

        Assert.Equal(expected, DeepDebt.WarningText(economy));
    }

    /// <summary>A6's edges: "null when DebtMonths is 0 or less, or DebtMonths is DebtFailMonths or more".</summary>
    [Theory]
    [InlineData(-1, null)]
    [InlineData(2, "Deep debt: the city fails in 4 months")]
    [InlineData(3, "Deep debt: the city fails in 3 months")]
    [InlineData(7, null)]
    [InlineData(int.MaxValue, null)]
    [InlineData(int.MinValue, null)]
    public void AC11_A6_WarningText_edges(int months, string? expected)
    {
        var economy = new EconomyState { DebtMonths = months, Budget = -6000 };

        Assert.Equal(expected, DeepDebt.WarningText(economy));
    }

    [Fact]
    public void AC11_A6_WarningText_does_not_depend_on_the_budget()
    {
        var economy = new EconomyState { DebtMonths = 2, Budget = 50000 };

        Assert.Equal("Deep debt: the city fails in 4 months", DeepDebt.WarningText(economy));
    }

    // ---- AC-12 ----

    [Fact]
    public void AC12_FailureText_for_September_2104_with_a_budget_of_minus_6800()
    {
        var economy = new EconomyState { Budget = -6800, DebtMonths = 6, Failed = true };

        Assert.Equal(
            "The budget ended below -5000 for 6 months in a row.\nThe city failed in September 2104 with a budget of -6800.",
            DeepDebt.FailureText(economy, 2104, 9));
    }

    [Theory]
    [InlineData("")]
    [InlineData("de-DE")]
    [InlineData("sv-SE")]
    [InlineData("fr-FR")]
    [InlineData("ar-SA")]
    public void AC12_FailureText_writes_the_budget_as_the_Charts_table_whatever_the_culture(string culture)
    {
        var economy = new EconomyState { Budget = -6800.456, DebtMonths = 6, Failed = true };
        var before = CultureInfo.CurrentCulture;
        string text;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            text = DeepDebt.FailureText(economy, 2104, 9);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
            CultureInfo.CurrentUICulture = before;
        }

        Assert.Equal(
            "The budget ended below -5000 for 6 months in a row.\nThe city failed in September 2104 with a budget of -6800.46.",
            text);
    }

    [Fact]
    public void AC12_A6_FailureText_writes_the_month_as_the_clock_and_the_budget_as_CityHistory_ValueText()
    {
        var economy = new EconomyState { Budget = -1000000, DebtMonths = 6, Failed = true };

        var lines = DeepDebt.FailureText(economy, 2100, 7).Split('\n');

        Assert.Equal(
            ["The budget ended below -5000 for 6 months in a row.", $"The city failed in {GameClock.MonthText(2100, 7)} with a budget of {CityHistory.ValueText(-1000000)}."],
            lines);
        Assert.Equal("The city failed in July 2100 with a budget of -1000000.", lines[1]);
    }

    // ---- AC-14 ----

    /// <summary>
    /// AC-14: "Comment lines, line-end comments and string literals aside, game/Scripting/Simulation/CitySimulation.cs
    /// writes neither 5000 nor 6". Checked as numeric literals.
    /// </summary>
    [Fact]
    public void AC14_CitySimulation_writes_neither_5000_nor_6()
    {
        var banned = new Regex(@"(?<![\w.])-?(5000|6)(\.0*)?([eE][+-]?\d+)?[dDmMfFlLuU]*(?![\w.])");

        var found = CodeOutsideCommentsAndStrings("Scripting/Simulation/CitySimulation.cs")
            .Where(line => banned.IsMatch(line.Code))
            .Select(line => $"  line {line.Number}: {line.Code.Trim()}")
            .ToArray();

        Assert.True(found.Length == 0, "CitySimulation.cs writes 5000 or 6 instead of reading Tuning.DebtLimit and Tuning.DebtFailMonths:\n" + string.Join("\n", found));
    }

    /// <summary>A1 ("Everything reads them from Tuning"): DeepDebt's texts read the two constants too.</summary>
    [Fact]
    public void AC14_A1_DeepDebt_writes_neither_5000_nor_6_and_reads_the_two_constants()
    {
        var file = GameFiles.FilesUnder("Scripting")
            .Where(path => path.EndsWith(".cs", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal) && !path.Contains("/bin/", StringComparison.Ordinal))
            .SingleOrDefault(path => Regex.IsMatch(File.ReadAllText(GameFiles.PathOf(path)), @"\bclass\s+DeepDebt\b"));
        Assert.True(file is not null, "No file under game/Scripting/ declares the class DeepDebt (Contract).");

        var code = CodeOutsideCommentsAndStrings(file!).ToArray();
        var banned = new Regex(@"(?<![\w.])-?(5000|6)(\.0*)?[dDmMfFlLuU]*(?![\w.])");
        var found = code.Where(line => banned.IsMatch(line.Code)).Select(line => $"  line {line.Number}: {line.Code.Trim()}").ToArray();

        Assert.True(found.Length == 0, $"{file} writes 5000 or 6:\n" + string.Join("\n", found));
        // The names may sit in an interpolated string's holes, which the code lines above blank: read the lines as written,
        // comment lines aside.
        var text = string.Join("\n", File.ReadAllLines(GameFiles.PathOf(file!)).Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));
        Assert.Matches(new Regex(@"\bDebtLimit\b"), text);
        Assert.Matches(new Regex(@"\bDebtFailMonths\b"), text);
    }

    /// <summary>
    /// AC-14: "no .cs file under game/UI/, game/Entities/ or game/Stages/ writes 5000 or names DebtLimit or DebtFailMonths"
    /// (comments and strings aside).
    /// </summary>
    [Fact]
    public void AC14_the_Godot_side_writes_no_5000_and_names_neither_constant()
    {
        var pattern = new Regex(@"(?<![\w.])5000(?![\w])|\bDebtLimit\b|\bDebtFailMonths\b");
        var found = new[] { "UI", "Entities", "Stages" }
            .SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.Ordinal))
            .SelectMany(file => CodeOutsideCommentsAndStrings(file).Where(line => pattern.IsMatch(line.Code)).Select(line => $"  {file}:{line.Number}: {line.Code.Trim()}"))
            .ToArray();

        Assert.True(found.Length == 0, "The Godot side restates the deep-debt rule:\n" + string.Join("\n", found));
    }

    /// <summary>
    /// The lines of a file under game/ that are code: comment lines left out, a comment at the end of a line cut off, and
    /// the text of string and character literals blanked.
    /// </summary>
    private static IEnumerable<(int Number, string Code)> CodeOutsideCommentsAndStrings(string relative)
    {
        var lines = File.ReadAllLines(GameFiles.PathOf(relative));
        var inBlock = false;
        for (var index = 0; index < lines.Length; index++)
        {
            var text = lines[index].TrimStart();
            if (inBlock)
            {
                if (text.Contains("*/", StringComparison.Ordinal))
                {
                    inBlock = false;
                }

                continue;
            }

            if (text.StartsWith("/*", StringComparison.Ordinal))
            {
                inBlock = !text.Contains("*/", StringComparison.Ordinal);
                continue;
            }

            if (text.StartsWith("//", StringComparison.Ordinal) || text.StartsWith('*') || text.StartsWith('#'))
            {
                continue;
            }

            var code = Regex.Replace(lines[index], "\\$?@?\"(?:[^\"\\\\]|\\\\.)*\"", "\"\"");
            code = Regex.Replace(code, "'(?:[^'\\\\]|\\\\.)'", "''");
            var comment = code.IndexOf("//", StringComparison.Ordinal);
            if (comment >= 0)
            {
                code = code[..comment];
            }

            yield return (index + 1, code);
        }
    }

    // ---- Contract ----

    [Fact]
    public void Contract_DeepDebt_is_a_static_class_in_Simulation_with_the_two_methods()
    {
        var type = typeof(DeepDebt);

        Assert.Equal("ProjectH.Scripting.Simulation", type.Namespace);
        Assert.True(type.IsAbstract && type.IsSealed, "DeepDebt is not static.");
        var warning = type.GetMethod("WarningText", BindingFlags.Public | BindingFlags.Static, [typeof(EconomyState)]);
        var failure = type.GetMethod("FailureText", BindingFlags.Public | BindingFlags.Static, [typeof(EconomyState), typeof(int), typeof(int)]);
        Assert.True(warning is not null && warning.ReturnType == typeof(string), "DeepDebt has no public static string? WarningText(EconomyState).");
        Assert.True(failure is not null && failure.ReturnType == typeof(string), "DeepDebt has no public static string FailureText(EconomyState, int, int).");
    }
}
