using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 050 AC-20's Scripting part and G3: "Code assistance offers IndustryTier like the other built-in enums: after
/// IndustryTier. the three options; at the first argument of Industry.expand(, contract( and the readings of A3, the list opens
/// by itself with exactly those three (as spec 021). The panel and code assistance name the parameter tier", with G4's
/// descriptions beside suggestions and on hover, on <see cref="CodeAssist.Suggest"/>, <see cref="CodeAssist.OpensListAt"/>
/// and <see cref="CodeAssist.Describe"/>. Notation: see <see cref="Assist"/>. The enum-name sets of earlier specs that gain
/// IndustryTier are restated in their own files (EnumCodeAssistTests, SuggestionsTests and every module's code-assist tests).
/// </summary>
public class IndustryTiersCodeAssistTests
{
    private const string TierMembers = "EnumMember: BASIC INTERMEDIATE HIGH_TECH";

    private const string TierOptions = "EnumMember: IndustryTier.BASIC IndustryTier.INTERMEDIATE IndustryTier.HIGH_TECH";

    // ---- After IndustryTier. ----

    [Theory]
    [InlineData("var t = IndustryTier.|")]
    [InlineData("print(IndustryTier.|")]
    [InlineData("print(IndustryTier.HI|")]
    [InlineData("import Industry\nIndustry.expand(IndustryTier.|")]
    [InlineData("import Commercial\nprint(Commercial.sold(IndustryTier.|")]
    public void AC20_after_IndustryTier_dot_the_offers_are_exactly_BASIC_INTERMEDIATE_and_HIGH_TECH(string marked)
        => Suggests(TierMembers, marked);

    [Fact]
    public void AC20_after_IndustryTier_dot_in_a_class_method_the_three_members()
        => SuggestsIn("Plan.ai", TierMembers, "class Plan:\n    function f():\n        var t = IndustryTier.|", (Main, ""));

    [Fact]
    public void AC20_G4_the_members_of_IndustryTier_have_their_descriptions_and_no_parameters()
    {
        var result = Suggest("print(IndustryTier.|");
        Assert.Equal(3, result.Count);

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.EnumMember, suggestion.Kind);
            Assert.Equal(BuiltinEnums.Describe("IndustryTier", suggestion.Name), suggestion.Description);
            Assert.Empty(suggestion.Parameters);
        }
    }

    // ---- IndustryTier where a value is typed ----

    public static TheoryData<string, string> ValuePositions() => new()
    {
        { Main, "if |" },
        { Main, "var x = |" },
        { Main, "print(1, |" },
        { Main, "import Utilities\nUtilities.set_surplus(|" },
        { "Traffic.ai", "class Traffic:\n    var speed = |" },
        { "Traffic.ai", "class Traffic:\n    function go(dt):\n        print(|" },
    };

    [Theory]
    [MemberData(nameof(ValuePositions))]
    public void AC20_IndustryTier_is_offered_wherever_TaxType_is_with_its_description(string fileName, string marked)
    {
        var result = fileName == Main ? Suggest(marked) : SuggestIn(fileName, marked, (Main, ""));

        var taxType = result.Any(suggestion => suggestion.Name == "TaxType" && suggestion.Kind == SuggestionKind.Enum);
        var tier = result.Where(suggestion => suggestion.Name == "IndustryTier" && suggestion.Kind == SuggestionKind.Enum).ToArray();
        Assert.True(taxType, $"Setup: TaxType is not offered in {fileName} = {Show(marked)}: {Show(result)}.");
        Assert.True(tier.Length == 1, $"Suggest in {fileName} = {Show(marked)}: expected Enum IndustryTier once, got {Show(result)}.");
        Assert.Equal(BuiltinEnums.Describe("IndustryTier"), tier[0].Description);
        Assert.Empty(tier[0].Parameters);
    }

    /// <summary>A1: IndustryTier is an enum, never offered on an import line, not even with a file of that name.</summary>
    [Fact]
    public void AC20_IndustryTier_is_never_offered_on_an_import_line()
    {
        // Only meaningful once IndustryTier exists: it is offered where a value is typed.
        Assert.Contains(Suggest("print(|"), suggestion => suggestion.Name == "IndustryTier" && suggestion.Kind == SuggestionKind.Enum);

        Assert.DoesNotContain(Suggest("import |", ("IndustryTier.ai", "class IndustryTier:")), suggestion => suggestion.Name == "IndustryTier");
    }

    // ---- The first argument of the tier methods (as spec 021) ----

    public static TheoryData<string> TierMethods() => new()
    {
        "Industry.expand", "Industry.contract", "Industry.buildings", "Industry.workers", "Industry.output", "Industry.exported",
        "Industry.tier_demand", "Industry.cost", "Commercial.stock_of", "Commercial.sold",
    };

    [Theory]
    [MemberData(nameof(TierMethods))]
    public void AC20_at_the_first_argument_the_list_opens_by_itself_with_exactly_the_three_tiers(string method)
    {
        var module = method[..method.IndexOf('.')];
        var marked = $"import {module}\n{method}(|";
        var (text, line, column) = Caret(marked);

        Assert.True(CodeAssist.OpensListAt(Files((Main, text)), Main, line, column), $"OpensListAt is false at the first argument of {method}(.");
        Suggests(TierOptions, marked);
    }

    /// <summary>Spec 021 A4: other first-argument positions give the same three options.</summary>
    [Theory]
    [InlineData("import Industry\nIndustry.expand( |")]
    [InlineData("import Industry\nIndustry.expand(Ind|")]
    [InlineData("import Industry\nprint(Industry.output(|")]
    [InlineData("import Industry\nif Industry.tier_demand(|")]
    [InlineData("import Industry\nIndustry.buildings(|)")]
    [InlineData("import Commercial\nvar s = Commercial.stock_of(|")]
    public void AC20_other_first_argument_positions_give_the_same_three_options(string marked)
        => Suggests(TierOptions, marked);

    [Fact]
    public void AC20_G4_each_option_has_its_member_description()
    {
        var result = Suggest("import Industry\nIndustry.expand(|");
        Assert.Equal(3, result.Count);

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.EnumMember, suggestion.Kind);
            var member = suggestion.Name["IndustryTier.".Length..];
            Assert.Equal(BuiltinEnums.Describe("IndustryTier", member), suggestion.Description);
        }
    }

    /// <summary>Spec 021 A8: the list opens by itself only where the module is imported.</summary>
    [Fact]
    public void AC20_without_import_Industry_the_list_does_not_open_by_itself()
    {
        // Only meaningful once the list opens with the import.
        var (imported, importedLine, importedColumn) = Caret("import Industry\nIndustry.expand(|");
        Assert.True(CodeAssist.OpensListAt(Files((Main, imported)), Main, importedLine, importedColumn), "OpensListAt is false at Industry.expand( with import Industry.");

        var (text, line, column) = Caret("Industry.expand(|");

        Assert.False(CodeAssist.OpensListAt(Files((Main, text)), Main, line, column), "OpensListAt is true at Industry.expand( without import Industry.");
    }

    /// <summary>The list does not open at a second argument, nor at Commercial.expand( and contract(, which take none.</summary>
    [Theory]
    [InlineData("import Industry\nIndustry.expand(IndustryTier.BASIC, |")]
    [InlineData("import Commercial\nCommercial.expand(|")]
    [InlineData("import Commercial\nCommercial.contract(|")]
    [InlineData("import Industry\nIndustry.expand(IndustryTier.|")]
    public void AC20_the_list_does_not_open_by_itself_elsewhere(string marked)
    {
        // Only meaningful once the list opens at Industry.expand(.
        var (tierText, tierLine, tierColumn) = Caret("import Industry\nIndustry.expand(|");
        Assert.True(CodeAssist.OpensListAt(Files((Main, tierText)), Main, tierLine, tierColumn), "Setup: OpensListAt is false at Industry.expand(.");

        var (text, line, column) = Caret(marked);

        Assert.False(CodeAssist.OpensListAt(Files((Main, text)), Main, line, column), $"OpensListAt is true at {Show(marked)}.");
    }

    // ---- After Industry., Commercial. and Economy. ----

    [Fact]
    public void AC20_after_Industry_dot_the_offers_are_its_seven_variables_and_eight_methods()
        => Suggests(
            "Attribute: demand capacity building_count production jobs revenue build_cost; Method: expand contract buildings workers output exported tier_demand cost",
            "import Industry\nIndustry.|");

    [Fact]
    public void AC20_after_Commercial_dot_the_offers_are_its_seven_variables_and_four_methods()
        => Suggests(
            "Attribute: demand capacity building_count jobs revenue stock build_cost; Method: expand contract stock_of sold",
            "import Commercial\nCommercial.|");

    [Fact]
    public void AC20_after_Economy_dot_the_three_export_prices_are_offered_with_their_descriptions()
    {
        var result = Suggest("import Economy\nEconomy.|");

        foreach (var name in new[] { "basic_export_price", "intermediate_export_price", "high_tech_export_price" })
        {
            var found = result.Where(suggestion => suggestion.Name == name).ToArray();
            Assert.True(found.Length == 1 && found[0].Kind == SuggestionKind.Attribute, $"Economy.{name} is not offered once as an Attribute: {Show(result)}.");
            Assert.Equal(CityModules.Describe("Economy", name), found[0].Description);
        }
    }

    /// <summary>G3: the parameter is named tier, optional (tier?) on expand and contract.</summary>
    [Fact]
    public void AC20_G3_the_methods_show_their_tier_parameter()
    {
        var industry = Suggest("import Industry\nIndustry.|");
        var commercial = Suggest("import Commercial\nCommercial.|");

        Assert.Equal(["tier?"], industry.Single(suggestion => suggestion.Name == "expand").Parameters.ToArray());
        Assert.Equal(["tier?"], industry.Single(suggestion => suggestion.Name == "contract").Parameters.ToArray());
        foreach (var name in new[] { "buildings", "workers", "output", "exported", "tier_demand", "cost" })
        {
            Assert.Equal(["tier"], industry.Single(suggestion => suggestion.Name == name).Parameters.ToArray());
        }

        Assert.Equal(["tier"], commercial.Single(suggestion => suggestion.Name == "stock_of").Parameters.ToArray());
        Assert.Equal(["tier"], commercial.Single(suggestion => suggestion.Name == "sold").Parameters.ToArray());
        Assert.Empty(commercial.Single(suggestion => suggestion.Name == "expand").Parameters);
    }

    // ---- G4 on hover ----

    private const string HoverText =
        "import Industry\n" +
        "Industry.expand(IndustryTier.HIGH_TECH)\n" +
        "print(Industry.tier_demand(IndustryTier.BASIC))";

    /// <summary>Each word G4 describes, by its line, first and last column, and its description ("Enum|" for an enum).</summary>
    public static TheoryData<int, int, int, string> HoverWords => new()
    {
        { 2, 17, 28, "IndustryTier|" },
        { 2, 30, 38, "IndustryTier|HIGH_TECH" },
        { 3, 16, 26, "Industry|tier_demand" },
        { 3, 41, 45, "IndustryTier|BASIC" },
    };

    [Theory]
    [MemberData(nameof(HoverWords))]
    public void AC20_G4_hovering_a_word_of_Industry_or_IndustryTier_gives_its_description(int line, int first, int last, string word)
    {
        var parts = word.Split('|');
        var expected = parts[0] == "IndustryTier"
            ? (parts[1] == "" ? BuiltinEnums.Describe("IndustryTier") : BuiltinEnums.Describe("IndustryTier", parts[1]))
            : CityModules.Describe(parts[0], parts[1]);
        var files = Files((Main, HoverText));

        foreach (var column in new[] { first, (first + last) / 2, last })
        {
            var actual = CodeAssist.Describe(files, Main, line, column);
            Assert.True(expected == actual, $"Describe at line {line}, column {column} ({word}): expected \"{expected}\", got {(actual is null ? "null" : $"\"{actual}\"")}.");
        }
    }
}
