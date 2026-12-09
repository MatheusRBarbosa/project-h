using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 052 AC-17 and C3 (code assistance knows InternalEvents like the other modules), with C5's descriptions beside
/// suggestions, on <see cref="CodeAssist.Suggest"/>. Notation: see <see cref="Assist"/>. The sets of earlier specs that gain
/// InternalEvents on import lines are restated in their own files (SuggestionsTests, EnumCodeAssistTests and every module's
/// code-assist tests).
/// </summary>
public class InternalEventsCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy";

    /// <summary>AC-1's eight variables (with the D-123 amendment's festival rows), and no method.</summary>
    private const string EventsMembers =
        "Attribute: economic_crisis crisis_forecast production_cut outbreak outbreak_forecast extra_sickness festival festival_forecast";

    // ---- AC-17: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Int|")]
    [InlineData("import Housing\nimport |")]
    [InlineData("import ForeignEvents\nimport |")]
    public void AC17_on_an_import_line_InternalEvents_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var events = result.Where(suggestion => suggestion.Name == "InternalEvents").ToArray();
        Assert.True(events.Length == 1 && events[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module InternalEvents once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("InternalEvents"), events[0].Description);
    }

    [Fact]
    public void AC17_import_lines_offer_the_twenty_modules_InternalEvents_last()
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |");

    [Fact]
    public void AC17_once_imported_InternalEvents_is_not_offered_again_on_an_import_line()
    {
        // Only meaningful once InternalEvents exists: without its import it is offered.
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "InternalEvents" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents", "import InternalEvents\nimport |");
    }

    // ---- C3: where a name is typed ----

    [Fact]
    public void AC17_C3_once_imported_InternalEvents_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: InternalEvents", "import InternalEvents\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC17_C3_once_imported_InternalEvents_is_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: InternalEvents; {EnumNames}", "import InternalEvents\nprint(|");

    [Fact]
    public void AC17_C3_without_its_import_InternalEvents_is_not_offered_where_a_name_is_typed()
    {
        // Only meaningful once InternalEvents exists: with the import it is offered.
        Assert.Contains(Suggest("import InternalEvents\n|"), suggestion => suggestion.Name == "InternalEvents");

        Assert.DoesNotContain(Suggest("import Housing\n|"), suggestion => suggestion.Name == "InternalEvents");
    }

    // ---- AC-17: after InternalEvents. ----

    [Theory]
    [InlineData("import InternalEvents\nInternalEvents.|")]
    [InlineData("import InternalEvents\nInternalEvents.out|")]
    [InlineData("import InternalEvents\nprint(InternalEvents.|")]
    [InlineData("import InternalEvents\nimport Health\nwhile true:\n    if InternalEvents.outbreak_forecast:\n        print(InternalEvents.|")]
    public void AC17_after_InternalEvents_dot_the_offers_are_exactly_the_eight_variables_of_AC1(string marked)
        => Suggests(EventsMembers, marked);

    [Fact]
    public void AC17_after_InternalEvents_dot_without_the_import_nothing_is_offered()
    {
        Suggests(EventsMembers, "import InternalEvents\nInternalEvents.|");

        Suggests("nothing", "InternalEvents.|");
    }

    [Fact]
    public void AC17_C5_the_variables_of_InternalEvents_have_their_descriptions_and_no_parameters()
    {
        var result = Suggest("import InternalEvents\nInternalEvents.|");
        Assert.Equal(8, result.Count);

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.Attribute, suggestion.Kind);
            Assert.Equal(CityModules.Describe("InternalEvents", suggestion.Name), suggestion.Description);
            Assert.Empty(suggestion.Parameters);
        }
    }

    [Fact]
    public void AC17_in_a_class_file_after_InternalEvents_dot_the_same_eight_variables()
        => SuggestsIn("Plan.ai", EventsMembers, "import InternalEvents\nclass Plan:\n    function f():\n        InternalEvents.|", (Main, ""));

    /// <summary>Contract: the hidden values (months left, the outbreak's tourism cut) are never offered.</summary>
    [Theory]
    [InlineData("crisis_months_left")]
    [InlineData("outbreak_months_left")]
    [InlineData("outbreak_tourism_cut")]
    public void AC17_the_hidden_values_are_never_offered(string name)
    {
        var result = Suggest("import InternalEvents\nInternalEvents.|");

        // Only meaningful once InternalEvents exists: its variables are offered.
        Assert.Contains(result, suggestion => suggestion.Name == "economic_crisis");
        Assert.DoesNotContain(result, suggestion => suggestion.Name == name);
    }
}
