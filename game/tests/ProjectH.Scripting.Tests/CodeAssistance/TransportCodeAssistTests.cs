using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 045 AC-30 and E3 (code assistance knows Transport like the other modules and TransportMode like the other enums),
/// with E4's descriptions beside suggestions and on hover, on <see cref="CodeAssist.Suggest"/>,
/// <see cref="CodeAssist.OpensListAt"/> and <see cref="CodeAssist.Describe"/>. Notation: see <see cref="Assist"/>. The
/// import-line and enum-name sets of specs 009, 021, 033, 035, 037, 039, 040, 041 and 043 that gain Transport and
/// TransportMode are restated in SuggestionsTests, EnumCodeAssistTests and the module code-assist tests. The texts of table
/// E4 are checked in Transport/TransportModuleTests.cs and DescriptionsTests.TableD.
/// </summary>
public class TransportCodeAssistTests
{
    private const string ValueStart = "Keyword: true false null not; Function: print wait_month";

    private const string EnumNames = "Enum: TaxType ServiceType ZoneType SurplusMode EducationLevel TransportMode LeisureType IndustryTier WorldEconomy"; // restated by spec 046 (E3): and LeisureType; restated by spec 050 (G3): and IndustryTier; restated by spec 051 (C3): and WorldEconomy

    /// <summary>AC-1's 18 members: 9 variables and 9 methods. Restated by spec 056 (AC-20): houses_in_range makes 19.</summary>
    private const string TransportMembers =
        "Attribute: line_count stop_count bus_stop_cost metro_station_cost bus_stop_radius metro_station_radius covered_houses coverage happiness_bonus needed; " + // changed by spec 055 (AC-18): needed
        "Method: create_line remove_line add_stop remove_stop line_name line_mode line_stop_count stop_x stop_z houses_in_range";

    private const string ModeMembers = "EnumMember: BUS METRO";

    // ---- AC-30: import lines ----

    [Theory]
    [InlineData("import |")]
    [InlineData("import Tra|")]
    [InlineData("import Housing\nimport |")]
    [InlineData("import Education\nimport |")]
    public void AC30_on_an_import_line_Transport_is_offered_with_its_description(string marked)
    {
        var result = Suggest(marked);

        var transport = result.Where(suggestion => suggestion.Name == "Transport").ToArray();
        Assert.True(transport.Length == 1 && transport[0].Kind == SuggestionKind.Module,
            $"Suggest in main.ai = {Show(marked)}: expected Module Transport once, got {Show(result)}.");
        Assert.Equal(CityModules.Describe("Transport"), transport[0].Description);
    }

    [Fact]
    public void AC30_import_lines_offer_the_fourteen_modules_Transport_last()
        => Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Transport Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import |"); // restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth

    [Fact]
    public void AC30_once_imported_Transport_is_not_offered_again_on_an_import_line()
    {
        // Only meaningful once Transport exists: without its import it is offered.
        Assert.Contains(Suggest("import |"), suggestion => suggestion.Name == "Transport" && suggestion.Kind == SuggestionKind.Module);

        Suggests("Module: Population Economy Housing Commercial Industry Health Administration Utilities Telecom Offices Security Emergency Education Leisure Environment Tourism NaturalEvents ForeignEvents InternalEvents", "import Transport\nimport |"); // restated by spec 046 (E3): and Leisure; restated by spec 047 (D3): and Environment; restated by spec 048: and Tourism; restated by spec 049 (D3): and NaturalEvents; restated by spec 051 (C3): and ForeignEvents; restated by spec 052 (A1): InternalEvents twentieth
    }

    /// <summary>E3: TransportMode is an enum, never offered on an import line, not even with a file of that name.</summary>
    [Fact]
    public void AC30_TransportMode_is_never_offered_on_an_import_line()
    {
        // Only meaningful once TransportMode exists: it is offered where a value is typed.
        Assert.Contains(Suggest("print(|"), suggestion => suggestion.Name == "TransportMode" && suggestion.Kind == SuggestionKind.Enum);

        Assert.DoesNotContain(Suggest("import |", ("TransportMode.ai", "class TransportMode:")), suggestion => suggestion.Name == "TransportMode");
    }

    [Fact]
    public void AC30_E3_once_imported_Transport_is_offered_where_a_name_is_typed()
        => Suggests("Keyword: var if while for function run_once import; Function: print wait_month; Module: Transport", "import Transport\n|"); // restated by spec 070 (Editor): run_once at a top-level line start of main.ai

    [Fact]
    public void AC30_E3_once_imported_Transport_and_TransportMode_are_offered_where_a_value_is_typed()
        => Suggests($"{ValueStart}; Module: Transport; {EnumNames}", "import Transport\nprint(|");

    [Fact]
    public void AC30_E3_without_its_import_Transport_is_not_offered_where_a_name_is_typed()
    {
        // Only meaningful once Transport exists: with the import it is offered.
        Assert.Contains(Suggest("import Transport\n|"), suggestion => suggestion.Name == "Transport");

        Assert.DoesNotContain(Suggest("import Housing\n|"), suggestion => suggestion.Name == "Transport");
    }

    // ---- AC-30: after Transport. ----

    [Theory]
    [InlineData("import Transport\nTransport.|")]
    [InlineData("import Transport\nTransport.add|")]
    [InlineData("import Transport\nprint(Transport.|")]
    [InlineData("import Transport\nwhile Transport.coverage < 50:\n    Transport.|")]
    public void AC30_after_Transport_dot_the_offers_are_exactly_its_20_members(string marked)
        => Suggests(TransportMembers, marked);

    [Fact]
    public void AC30_after_Transport_dot_without_the_import_nothing_is_offered()
    {
        Suggests(TransportMembers, "import Transport\nTransport.|");

        Suggests("nothing", "Transport.|");
    }

    [Fact]
    public void AC30_E4_the_members_of_Transport_have_their_descriptions_and_parameters()
    {
        var result = Suggest("import Transport\nTransport.|");
        Assert.Equal(20, result.Count); // restated by spec 056 (AC-20); changed by spec 055 (AC-18): needed

        foreach (var suggestion in result)
        {
            Assert.Equal(CityModules.Describe("Transport", suggestion.Name), suggestion.Description);
        }

        var parameters = new Dictionary<string, string[]>
        {
            ["create_line"] = ["name", "mode"],
            ["remove_line"] = ["name"],
            ["add_stop"] = ["name", "x", "z"],
            ["remove_stop"] = ["name", "x", "z"],
            ["line_name"] = ["index"],
            ["line_mode"] = ["name"],
            ["line_stop_count"] = ["name"],
            ["stop_x"] = ["name", "index"],
            ["stop_z"] = ["name", "index"],
            ["houses_in_range"] = ["mode", "x", "z"], // spec 056 AC-19
        };
        foreach (var (method, names) in parameters)
        {
            Assert.Equal(names, result.Single(suggestion => suggestion.Name == method).Parameters.ToArray());
        }

        Assert.Empty(result.Single(suggestion => suggestion.Name == "coverage").Parameters);
    }

    [Fact]
    public void AC30_in_a_class_file_after_Transport_dot_the_same_20_members()
        => SuggestsIn("Network.ai", TransportMembers, "import Transport\nclass Network:\n    function f():\n        Transport.|", (Main, ""));

    // ---- AC-30: after TransportMode. ----

    [Theory]
    [InlineData("var m = TransportMode.|")]
    [InlineData("print(TransportMode.|")]
    [InlineData("print(TransportMode.ME|")]
    [InlineData("import Transport\nTransport.create_line(\"Azul\", TransportMode.|")]
    public void AC30_after_TransportMode_dot_the_offers_are_exactly_BUS_and_METRO(string marked)
        => Suggests(ModeMembers, marked);

    [Fact]
    public void AC30_after_TransportMode_dot_in_a_class_method_BUS_and_METRO()
        => SuggestsIn("Network.ai", ModeMembers, "class Network:\n    function f():\n        var m = TransportMode.|", (Main, ""));

    [Fact]
    public void AC30_E4_the_members_of_TransportMode_have_their_descriptions_and_no_parameters()
    {
        var result = Suggest("print(TransportMode.|");
        Assert.Equal(2, result.Count);

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.EnumMember, suggestion.Kind);
            Assert.Equal(BuiltinEnums.Describe("TransportMode", suggestion.Name), suggestion.Description);
            Assert.Empty(suggestion.Parameters);
        }
    }

    /// <summary>E3: TransportMode is offered wherever TaxType is, with its description.</summary>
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
    public void AC30_E3_TransportMode_is_offered_wherever_TaxType_is_with_its_description(string fileName, string marked)
    {
        var result = fileName == Main ? Suggest(marked) : SuggestIn(fileName, marked, (Main, ""));

        var taxType = result.Any(suggestion => suggestion.Name == "TaxType" && suggestion.Kind == SuggestionKind.Enum);
        var mode = result.Where(suggestion => suggestion.Name == "TransportMode" && suggestion.Kind == SuggestionKind.Enum).ToArray();
        Assert.True(taxType, $"Setup: TaxType is not offered in {fileName} = {Show(marked)}: {Show(result)}.");
        Assert.True(mode.Length == 1, $"Suggest in {fileName} = {Show(marked)}: expected Enum TransportMode once, got {Show(result)}.");
        Assert.Equal(BuiltinEnums.Describe("TransportMode"), mode[0].Description);
        Assert.Empty(mode[0].Parameters);
    }

    // ---- E3: the list does not open by itself at any Transport argument ----

    public static TheoryData<string> ArgumentPositions() => new()
    {
        "import Transport\nTransport.create_line(|",
        "import Transport\nTransport.create_line(\"Azul\", |",
        "import Transport\nTransport.remove_line(|",
        "import Transport\nTransport.add_stop(|",
        "import Transport\nTransport.add_stop(\"Azul\", |",
        "import Transport\nTransport.add_stop(\"Azul\", 1, |",
        "import Transport\nTransport.remove_stop(|",
        "import Transport\nTransport.line_name(|",
        "import Transport\nTransport.line_mode(|",
        "import Transport\nTransport.line_stop_count(|",
        "import Transport\nTransport.stop_x(|",
        "import Transport\nTransport.stop_z(\"Azul\", |",
    };

    [Theory]
    [MemberData(nameof(ArgumentPositions))]
    public void AC30_E3_the_list_does_not_open_by_itself_at_any_Transport_argument(string marked)
    {
        // Only meaningful once the list opens by itself somewhere: D-068's set_tax_rate( still does.
        var (taxText, taxLine, taxColumn) = Caret("import Economy\nEconomy.set_tax_rate(|");
        Assert.True(CodeAssist.OpensListAt(Files((Main, taxText)), Main, taxLine, taxColumn), "Setup: OpensListAt is false at Economy.set_tax_rate(.");
        // And only meaningful once Transport exists.
        Assert.Contains(Suggest("import Transport\nTransport.|"), suggestion => suggestion.Name == "create_line");

        var (text, line, column) = Caret(marked);

        Assert.False(CodeAssist.OpensListAt(Files((Main, text)), Main, line, column), $"OpensListAt is true at {Show(marked)}; E3: the list does not open by itself at any Transport argument.");
    }

    /// <summary>E3: at the mode of create_line, typed by hand, the value set is offered (TransportMode among the enums), not only its members.</summary>
    [Fact]
    public void AC30_E3_at_the_mode_of_create_line_the_usual_value_set_is_offered()
        => Suggests($"{ValueStart}; Module: Transport; {EnumNames}", "import Transport\nTransport.create_line(\"Azul\", |");

    // ---- E4 on hover ----

    private const string HoverText =
        "import Transport\n" +
        "Transport.create_line(\"Azul\", TransportMode.METRO)\n" +
        "print(Transport.coverage)";

    /// <summary>Each word E4 describes, by its line, first and last column, and its description ("Enum|" for an enum).</summary>
    public static TheoryData<int, int, int, string> HoverWords => new()
    {
        { 2, 1, 9, "Transport|" },
        { 2, 11, 21, "Transport|create_line" },
        { 2, 31, 43, "TransportMode|" },
        { 2, 45, 49, "TransportMode|METRO" },
        { 3, 17, 24, "Transport|coverage" },
    };

    [Theory]
    [MemberData(nameof(HoverWords))]
    public void AC30_E4_hovering_a_word_of_Transport_or_TransportMode_gives_its_description(int line, int first, int last, string word)
    {
        var parts = word.Split('|');
        var expected = parts[0] == "TransportMode"
            ? (parts[1] == "" ? BuiltinEnums.Describe("TransportMode") : BuiltinEnums.Describe("TransportMode", parts[1]))
            : (parts[1] == "" ? CityModules.Describe(parts[0]) : CityModules.Describe(parts[0], parts[1]));
        var files = Files((Main, HoverText));

        foreach (var column in new[] { first, (first + last) / 2, last })
        {
            var actual = CodeAssist.Describe(files, Main, line, column);
            Assert.True(expected == actual, $"Describe at line {line}, column {column} ({word}): expected \"{expected}\", got {(actual is null ? "null" : $"\"{actual}\"")}.");
        }
    }
}
