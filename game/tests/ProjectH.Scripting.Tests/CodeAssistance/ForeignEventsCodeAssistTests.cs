using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 051 AC-14 and C3 (code assistance knows ForeignEvents like the other modules, and WorldEconomy like the other
/// built-in enums), with C5's descriptions beside suggestions, on <see cref="CodeAssist.Suggest"/>. Notation: see
/// <see cref="Assist"/>. The sets of earlier specs that gain ForeignEvents on import lines or WorldEconomy where a value is
/// typed are restated in their own files (SuggestionsTests, EnumCodeAssistTests and every module's code-assist tests).
/// </summary>
public class ForeignEventsCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy";

    /// <summary>AC-1's five variables, and no method. Changed by spec 058 (A1, AC-9): then energy_crisis and energy_crisis_forecast, last.</summary>
    private const string EventsMembers = "Attribute: world_economy forecast price_factor immigrants tourism_factor energy_crisis energy_crisis_forecast";

    private const string PhaseMembers = "EnumMember: BOOM NORMAL RECESSION";

    // ---- AC-14: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import For|")]
    [InlineData("import Housing\nimport |")]
    [InlineData("import NaturalEvents\nimport |")]
    public void AC14_on_an_import_line_ForeignEvents_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var events = result.Where(suggestion => suggestion.Name == "ForeignEvents").ToArray();
        Assert.True(events.Length == 1 && events[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module ForeignEvents once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("ForeignEvents"), events[0].Description);
    }

    [Fact]
    public void AC14_import_lines_offer_the_nineteen_modules_ForeignEvents_last()
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |"); // restated by spec 052 (A1): InternalEvents twentieth

    [Fact]
    public void AC14_once_imported_ForeignEvents_is_not_offered_again_on_an_import_line()
    {
        // Only meaningful once ForeignEvents exists: without its import it is offered.
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "ForeignEvents" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents InternalEvents", "import ForeignEvents\nimport |"); // restated by spec 052 (A1): InternalEvents twentieth
    }

    /// <summary>A2: WorldEconomy is an enum, never offered on an import line.</summary>
    [Fact]
    public void AC14_WorldEconomy_is_never_offered_on_an_import_line()
    {
        // Only meaningful once WorldEconomy exists: it is offered where a value is typed.
        Assert.Contains(Suggest("print(|"), suggestion => suggestion.Name == "WorldEconomy" && suggestion.Kind == SuggestionKind.Enum);

        Assert.DoesNotContain(Suggest("import |"), suggestion => suggestion.Name == "WorldEconomy");
        Assert.DoesNotContain(Suggest("import Wor|"), suggestion => suggestion.Name == "WorldEconomy");
    }

    // ---- C3: where a name is typed ----

    [Fact]
    public void AC14_C3_once_imported_ForeignEvents_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: ForeignEvents", "import ForeignEvents\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC14_C3_once_imported_ForeignEvents_is_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: ForeignEvents; {EnumNames}", "import ForeignEvents\nprint(|");

    [Fact]
    public void AC14_C3_without_its_import_ForeignEvents_is_not_offered_where_a_name_is_typed()
    {
        // Only meaningful once ForeignEvents exists: with the import it is offered.
        Assert.Contains(Suggest("import ForeignEvents\n|"), suggestion => suggestion.Name == "ForeignEvents");

        Assert.DoesNotContain(Suggest("import Housing\n|"), suggestion => suggestion.Name == "ForeignEvents");
    }

    // ---- AC-14: after ForeignEvents. ----

    [Theory]
    [InlineData("import ForeignEvents\nForeignEvents.|")]
    [InlineData("import ForeignEvents\nForeignEvents.pri|")]
    [InlineData("import ForeignEvents\nprint(ForeignEvents.|")]
    [InlineData("import ForeignEvents\nimport Housing\nwhile true:\n    if ForeignEvents.forecast == WorldEconomy.RECESSION:\n        print(ForeignEvents.|")]
    public void AC14_after_ForeignEvents_dot_the_offers_are_exactly_the_seven_variables_of_AC1_and_spec_058(string marked)
        => Suggests(EventsMembers, marked);

    [Fact]
    public void AC14_after_ForeignEvents_dot_without_the_import_nothing_is_offered()
    {
        Suggests(EventsMembers, "import ForeignEvents\nForeignEvents.|");

        Suggests("nothing", "ForeignEvents.|");
    }

    [Fact]
    public void AC14_C5_the_variables_of_ForeignEvents_have_their_descriptions_and_no_parameters()
    {
        var result = Suggest("import ForeignEvents\nForeignEvents.|");
        Assert.Equal(7, result.Count); // changed by spec 058 (A1): energy_crisis and energy_crisis_forecast

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.Attribute, suggestion.Kind);
            Assert.Equal(CityModules.Describe("ForeignEvents", suggestion.Name), suggestion.Description);
            Assert.Empty(suggestion.Parameters);
        }
    }

    [Fact]
    public void AC14_in_a_class_file_after_ForeignEvents_dot_the_same_seven_variables()
        => SuggestsIn("World.ai", EventsMembers, "import ForeignEvents\nclass World:\n    function f():\n        ForeignEvents.|", (Main, ""));

    // ---- AC-14: after WorldEconomy. ----

    [Theory]
    [InlineData("var p = WorldEconomy.|")]
    [InlineData("print(WorldEconomy.|")]
    [InlineData("print(WorldEconomy.RE|")]
    [InlineData("import ForeignEvents\nif ForeignEvents.forecast == WorldEconomy.|")]
    public void AC14_after_WorldEconomy_dot_the_offers_are_exactly_BOOM_NORMAL_and_RECESSION(string marked)
        => Suggests(PhaseMembers, marked);

    [Fact]
    public void AC14_after_WorldEconomy_dot_in_a_class_method_the_three_members()
        => SuggestsIn("World.ai", PhaseMembers, "class World:\n    function f():\n        var p = WorldEconomy.|", (Main, ""));

    [Fact]
    public void AC14_C5_the_members_of_WorldEconomy_have_their_descriptions_and_no_parameters()
    {
        var result = Suggest("print(WorldEconomy.|");
        Assert.Equal(3, result.Count);

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.EnumMember, suggestion.Kind);
            Assert.Equal(BuiltinEnums.Describe("WorldEconomy", suggestion.Name), suggestion.Description);
            Assert.Empty(suggestion.Parameters);
        }
    }

    // ---- WorldEconomy where a value is typed ----

    public static TheoryData<string, string> ValuePositions() => new()
    {
        { Main, "if |" },
        { Main, "var x = |" },
        { Main, "print(1, |" },
        { "Traffic.ai", "class Traffic:\n    var speed = |" },
        { "Traffic.ai", "class Traffic:\n    function go(dt):\n        print(|" },
    };

    [Theory]
    [MemberData(nameof(ValuePositions))]
    public void AC14_A2_WorldEconomy_is_offered_wherever_TaxType_is_with_its_description(string fileName, string marked)
    {
        var result = fileName == Main ? Suggest(marked) : SuggestIn(fileName, marked, (Main, ""));

        var taxType = result.Any(suggestion => suggestion.Name == "TaxType" && suggestion.Kind == SuggestionKind.Enum);
        var phase = result.Where(suggestion => suggestion.Name == "WorldEconomy" && suggestion.Kind == SuggestionKind.Enum).ToArray();
        Assert.True(taxType, $"Setup: TaxType is not offered in {fileName} = {Show(marked)}: {Show(result)}.");
        Assert.True(phase.Length == 1, $"Suggest in {fileName} = {Show(marked)}: expected Enum WorldEconomy once, got {Show(result)}.");
        Assert.Equal(BuiltinEnums.Describe("WorldEconomy"), phase[0].Description);
        Assert.Empty(phase[0].Parameters);
    }
}
