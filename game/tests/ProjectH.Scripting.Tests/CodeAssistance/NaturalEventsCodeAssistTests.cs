using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 049 AC-24 and D3 (code assistance knows NaturalEvents like the other modules), with D4's descriptions beside
/// suggestions, on <see cref="CodeAssist.Suggest"/>. Notation: see <see cref="Assist"/>. The sets of earlier specs that gain
/// NaturalEvents on import lines are restated in their own files (SuggestionsTests, EnumCodeAssistTests and every module's
/// code-assist tests).
/// </summary>
public class NaturalEventsCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    /// <summary>AC-1's six variables, and no method.</summary>
    private const string EventsMembers =
        "Attribute: earthquake earthquake_strength earthquake_count buildings_lost earthquake_forecast forecast_strength";

    // ---- AC-24: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Nat|")]
    [InlineData("import Housing\nimport |")]
    [InlineData("import Tourism\nimport |")]
    public void AC24_on_an_import_line_NaturalEvents_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var events = result.Where(suggestion => suggestion.Name == "NaturalEvents").ToArray();
        Assert.True(events.Length == 1 && events[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module NaturalEvents once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("NaturalEvents"), events[0].Description);
    }

    [Fact]
    public void AC24_import_lines_offer_the_eighteen_modules_NaturalEvents_last()
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |"); // restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    [Fact]
    public void AC24_once_imported_NaturalEvents_is_not_offered_again_on_an_import_line()
    {
        // Only meaningful once NaturalEvents exists: without its import it is offered.
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "NaturalEvents" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism ForeignEvents InternalEvents", "import NaturalEvents\nimport |"); // restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    }

    // ---- D3: where a name is typed ----

    [Fact]
    public void AC24_D3_once_imported_NaturalEvents_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: NaturalEvents", "import NaturalEvents\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC24_D3_once_imported_NaturalEvents_is_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: NaturalEvents; {EnumNames}", "import NaturalEvents\nprint(|");

    [Fact]
    public void AC24_D3_without_its_import_NaturalEvents_is_not_offered_where_a_name_is_typed()
    {
        // Only meaningful once NaturalEvents exists: with the import it is offered.
        Assert.Contains(Suggest("import NaturalEvents\n|"), suggestion => suggestion.Name == "NaturalEvents");

        Assert.DoesNotContain(Suggest("import Housing\n|"), suggestion => suggestion.Name == "NaturalEvents");
    }

    // ---- AC-24: after NaturalEvents. ----

    [Theory]
    [InlineData("import NaturalEvents\nNaturalEvents.|")]
    [InlineData("import NaturalEvents\nNaturalEvents.ear|")]
    [InlineData("import NaturalEvents\nprint(NaturalEvents.|")]
    [InlineData("import NaturalEvents\nimport Emergency\nwhile true:\n    if NaturalEvents.earthquake_forecast:\n        print(NaturalEvents.|")]
    public void AC24_after_NaturalEvents_dot_the_offers_are_exactly_the_six_variables_of_AC1(string marked)
        => Suggests(EventsMembers, marked);

    [Fact]
    public void AC24_after_NaturalEvents_dot_without_the_import_nothing_is_offered()
    {
        Suggests(EventsMembers, "import NaturalEvents\nNaturalEvents.|");

        Suggests("nothing", "NaturalEvents.|");
    }

    [Fact]
    public void AC24_D4_the_variables_of_NaturalEvents_have_their_descriptions_and_no_parameters()
    {
        var result = Suggest("import NaturalEvents\nNaturalEvents.|");
        Assert.Equal(6, result.Count);

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.Attribute, suggestion.Kind);
            Assert.Equal(CityModules.Describe("NaturalEvents", suggestion.Name), suggestion.Description);
            Assert.Empty(suggestion.Parameters);
        }
    }

    [Fact]
    public void AC24_in_a_class_file_after_NaturalEvents_dot_the_same_six_variables()
        => SuggestsIn("Quakes.ai", EventsMembers, "import NaturalEvents\nclass Quakes:\n    function f():\n        NaturalEvents.|", (Main, ""));
}
