using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 035 AC-23 (code assistance knows Utilities and SurplusMode like the other modules and enums, F4) and the "shown
/// beside suggestions and on hover" part of F5, on <see cref="CodeAssist.Suggest"/>, <see cref="CodeAssist.OpensListAt"/>
/// and <see cref="CodeAssist.Describe"/>. Notation: see <see cref="Assist"/>. The sets of spec 009, 021 and 033 that gain
/// Utilities on import lines and SurplusMode where enum names are offered are restated in SuggestionsTests,
/// EnumCodeAssistTests and AdministrationCodeAssistTests.
/// </summary>
public class UtilitiesCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string UtilitiesMembers =
        "Attribute: consumption production imported exported wasted shortage supply essential_supply self_supplied ordered " +
        "plant_count plant_cost surplus_mode export_revenue storage_count storage_capacity stored drawn storage_cost; " +
        "Method: build_plant remove_plant buy set_surplus build_storage remove_storage"; // changed by spec 036 (AC-1, AC-17): the five variables and two methods of storage

    private const string SurplusMembers = "EnumMember: WASTE SELL STORE"; // changed by spec 036 (A4, AC-17)
    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 045 (E3): and TransportMode; restated by spec 046 (E3): and LeisureType; restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    // ---- AC-23: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Util|")]
    [InlineData("import Housing\nimport |")]
    public void AC23_on_an_import_line_Utilities_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var utilities = result.Where(suggestion => suggestion.Name == "Utilities").ToArray();
        Assert.True(utilities.Length == 1 && utilities[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module Utilities once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("Utilities"), utilities[0].Description);
    }

    [Fact]
    public void AC23_once_imported_Utilities_is_not_offered_again_on_an_import_line()
    {
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "Utilities" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import Utilities\nimport |"); // Telecom: spec 037; Offices: spec 039; Security: spec 040; Emergency: spec 041; restated by spec 045 (E3): and Transport; restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    }

    [Fact]
    public void AC23_SurplusMode_is_never_offered_on_an_import_line()
    {
        // Only meaningful once SurplusMode exists: it is offered where a value is typed.
        Assert.Contains(Suggest("print(|"), suggestion => suggestion.Name == "SurplusMode" && suggestion.Kind == SuggestionKind.Enum);

        Assert.DoesNotContain(Suggest("import |", ("SurplusMode.ai", "class SurplusMode:")), suggestion => suggestion.Name == "SurplusMode");
    }

    // ---- AC-23: where a name is typed ----

    [Fact]
    public void AC23_once_imported_Utilities_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Utilities", "import Utilities\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC23_once_imported_Utilities_and_SurplusMode_are_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: Utilities; {EnumNames}", "import Utilities\nprint(|");

    // ---- AC-23: after Utilities. ----

    [Theory]
    [InlineData("import Utilities\nUtilities.|")]
    [InlineData("import Utilities\nUtilities.pl|")]
    [InlineData("import Utilities\nprint(Utilities.|")]
    [InlineData("import Utilities\nwhile true:\n    var missing = Utilities.|")]
    // Changed by spec 036 (AC-1, AC-17): 25 members (the test was named ..._its_18_members).
    public void AC23_after_Utilities_dot_the_offers_are_exactly_its_25_members(string marked)
        => Suggests(UtilitiesMembers, marked);

    [Fact]
    public void AC23_after_Utilities_dot_without_the_import_nothing_is_offered()
    {
        Suggests(UtilitiesMembers, "import Utilities\nUtilities.|");

        Suggests("nothing", "Utilities.|");
    }

    [Fact]
    public void AC23_F5_the_members_of_Utilities_have_their_descriptions_and_parameters()
    {
        var result = Suggest("import Utilities\nUtilities.|");
        Assert.Equal(25, result.Count); // changed by spec 036 (AC-1): 19 variables and 6 methods

        foreach (var suggestion in result)
        {
            Assert.Equal(CityModules.Describe("Utilities", suggestion.Name), suggestion.Description);
        }

        Assert.Equal(["x?", "z?"], result.Single(suggestion => suggestion.Name == "build_plant").Parameters.ToArray()); // restated by spec 056 (AC-19)
        Assert.Empty(result.Single(suggestion => suggestion.Name == "remove_plant").Parameters);
        Assert.Equal(["amount"], result.Single(suggestion => suggestion.Name == "buy").Parameters.ToArray());
        Assert.Equal(["mode"], result.Single(suggestion => suggestion.Name == "set_surplus").Parameters.ToArray());
        Assert.Empty(result.Single(suggestion => suggestion.Name == "supply").Parameters);
    }

    // ---- AC-23: after Economy. ----

    [Fact]
    public void AC23_after_Economy_dot_the_offers_include_the_two_prices_with_their_descriptions()
    {
        var result = Suggest("import Economy\nEconomy.|");

        foreach (var name in new[] { "utility_import_price", "utility_export_price" })
        {
            var found = result.Where(suggestion => suggestion.Name == name).ToArray();
            Assert.True(found.Length == 1 && found[0].Kind == SuggestionKind.Attribute,
                $"After Economy. expected Attribute {name} once, got {Show(result)}.");
            Assert.Equal(CityModules.Describe("Economy", name), found[0].Description);
        }
    }

    /// <summary>Restated by spec 039 (D1): office_tax_rate comes right after industry_tax_rate. Restated by spec 050 (AC-1): the three export prices last.
    /// Restated by spec 068 (A5, AC-10): debt_months and debt_limit last (the test was named ..._its_15_variables_...).</summary>
    [Fact]
    public void AC23_after_Economy_dot_the_offers_are_exactly_its_17_variables_and_2_methods()
        => Suggests(
            "Attribute: budget income expenses profit housing_tax_rate commercial_tax_rate industry_tax_rate office_tax_rate tax_revenue maintenance_cost " +
            "utility_import_price utility_export_price basic_export_price intermediate_export_price high_tech_export_price debt_months debt_limit; Method: set_tax_rate set_budget",
            "import Economy\nEconomy.|");

    // ---- AC-23: after SurplusMode. ----

    [Theory]
    [InlineData("var s = SurplusMode.|")]
    [InlineData("print(SurplusMode.|")]
    [InlineData("print(SurplusMode.SE|")]
    [InlineData("import Utilities\nUtilities.set_surplus(SurplusMode.|")]
    // Changed by spec 036 (A4, AC-17): and STORE (the test was named ..._exactly_WASTE_and_SELL).
    public void AC23_after_SurplusMode_dot_the_offers_are_exactly_WASTE_SELL_and_STORE(string marked)
        => Suggests(SurplusMembers, marked);

    [Fact]
    // Changed by spec 036 (A4, AC-17): and STORE (the test was named ..._WASTE_and_SELL).
    public void AC23_after_SurplusMode_dot_in_a_class_method_WASTE_SELL_and_STORE()
        => SuggestsIn("Bank.ai", SurplusMembers, "class Bank:\n    function f():\n        var s = SurplusMode.|", (Main, ""));

    [Fact]
    public void AC23_F5_the_members_of_SurplusMode_have_their_descriptions_and_no_parameters()
    {
        var result = Suggest("print(SurplusMode.|");
        Assert.Equal(3, result.Count); // changed by spec 036 (A4): STORE

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.EnumMember, suggestion.Kind);
            Assert.Equal(BuiltinEnums.Describe("SurplusMode", suggestion.Name), suggestion.Description);
            Assert.Empty(suggestion.Parameters);
        }
    }

    [Theory]
    [InlineData("print(surplusmode.|")]
    [InlineData("print(SurplusMode.SELL.|")]
    public void AC23_another_case_or_a_dot_after_a_member_gives_nothing(string marked)
    {
        // Only meaningful once SurplusMode exists: the exact name gives its members.
        Suggests(SurplusMembers, "print(SurplusMode.|");

        Suggests("nothing", marked);
    }

    // ---- AC-23: SurplusMode where TaxType is offered ----

    public static TheoryData<string, string> ValuePositions() => new()
    {
        { Main, "if |" },
        { Main, "var x = |" },
        { Main, "print(1, |" },
        { Main, "import Utilities\nUtilities.set_surplus(|" },
        { Main, "import Utilities\nUtilities.buy(|" },
        { "Traffic.ai", "class Traffic:\n    var speed = |" },
        { "Traffic.ai", "class Traffic:\n    function go(dt):\n        print(|" },
    };

    [Theory]
    [MemberData(nameof(ValuePositions))]
    public void AC23_SurplusMode_is_offered_wherever_TaxType_is_with_its_description(string fileName, string marked)
    {
        var result = fileName == Main ? Suggest(marked) : SuggestIn(fileName, marked, (Main, ""));

        var taxType = result.Any(suggestion => suggestion.Name == "TaxType" && suggestion.Kind == SuggestionKind.Enum);
        var surplus = result.Where(suggestion => suggestion.Name == "SurplusMode" && suggestion.Kind == SuggestionKind.Enum).ToArray();
        Assert.True(taxType, $"Setup: TaxType is not offered in {fileName} = {Show(marked)}: {Show(result)}.");
        Assert.True(surplus.Length == 1, $"Suggest in {fileName} = {Show(marked)}: expected Enum SurplusMode once, got {Show(result)}.");
        Assert.Equal(BuiltinEnums.Describe("SurplusMode"), surplus[0].Description);
        Assert.Empty(surplus[0].Parameters);
    }

    /// <summary>F4: "The list does not open by itself at their arguments (D-068 still applies only to the Economy methods)."</summary>
    [Theory]
    [InlineData("import Utilities\nUtilities.set_surplus(|")]
    [InlineData("import Utilities\nUtilities.buy(|")]
    public void AC23_F4_the_list_does_not_open_by_itself_at_the_arguments_of_Utilities(string marked)
    {
        // Only meaningful once Utilities exists: the position offers the values, SurplusMode among them.
        Assert.Contains(Suggest(marked), suggestion => suggestion.Name == "SurplusMode" && suggestion.Kind == SuggestionKind.Enum);

        var (text, line, column) = Caret(marked);
        Assert.False(CodeAssist.OpensListAt(Files((Main, text)), Main, line, column), $"OpensListAt is true in main.ai = {Show(marked)}.");
    }

    // ---- F5 on hover ----

    private const string HoverText =
        "import Utilities\n" +
        "import Economy\n" +
        "Utilities.set_surplus(SurplusMode.SELL)\n" +
        "print(Utilities.self_supplied, Economy.utility_export_price)";

    /// <summary>Each word F5 describes, by its line, first and last column, and its description ("Enum|" for an enum).</summary>
    public static TheoryData<int, int, int, string> HoverWords => new()
    {
        { 3, 1, 9, "Utilities|" },
        { 3, 11, 21, "Utilities|set_surplus" },
        { 3, 23, 33, "SurplusMode|" },
        { 3, 35, 38, "SurplusMode|SELL" },
        { 4, 17, 29, "Utilities|self_supplied" },
        { 4, 40, 59, "Economy|utility_export_price" },
    };

    [Theory]
    [MemberData(nameof(HoverWords))]
    public void AC23_F5_hovering_a_word_of_Utilities_or_SurplusMode_gives_its_description(int line, int first, int last, string word)
    {
        var parts = word.Split('|');
        var expected = parts[0] == "SurplusMode"
            ? (parts[1] == "" ? BuiltinEnums.Describe("SurplusMode") : BuiltinEnums.Describe("SurplusMode", parts[1]))
            : (parts[1] == "" ? CityModules.Describe(parts[0]) : CityModules.Describe(parts[0], parts[1]));
        var files = Files((Main, HoverText));

        foreach (var column in new[] { first, (first + last) / 2, last })
        {
            var actual = CodeAssist.Describe(files, Main, line, column);
            Assert.True(expected == actual, $"Describe at line {line}, column {column} ({word}): expected \"{expected}\", got {(actual is null ? "null" : $"\"{actual}\"")}.");
        }
    }
}
