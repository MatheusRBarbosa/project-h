using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 056 D, "Editor and descriptions" (AC-19, AC-20): <see cref="CityModules.All"/> and <see cref="ModuleMethod.Parameters"/>
/// (optional parameters end with "?"), code assistance (<see cref="CodeAssist.Suggest"/>, <see cref="CodeAssist.OpensListAt"/>,
/// <see cref="CodeAssist.Describe"/>) and the exact texts of table D2 through <see cref="CityModules.Describe(string, string)"/>.
/// Notation: see <see cref="Assist"/>. The per-module member lists and counts that these change are restated in the
/// modules' own tests (see the list in Placement/ChosenCellTests.cs).
/// </summary>
public class ServicePlacementCodeAssistTests
{
    /// <summary>Table D2, exactly as the spec gives it.</summary>
    public static readonly (string Module, string Member, string Text)[] TableD2 =
    [
        ("Telecom", "houses_in_range", "How many houses without signal a tower on the grid cell (x, z) would reach. Builds nothing."),
        ("Leisure", "houses_in_range", "How many houses without leisure a place of the given type on the grid cell (x, z) would reach. Builds nothing."),
        ("Transport", "houses_in_range", "How many houses without transit a stop of the given mode on the grid corner (x, z) would reach. Builds nothing."),
        ("Administration", "houses_in_range", "How many houses stand within radius cells of the grid cell (x, z), served or not."),
        ("Health", "expand", "Builds one hospital, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."),
        ("Utilities", "build_plant", "Builds a plant not next to a house, on grid cell (x, z) if given. Returns false if no cell fits or money is short."),
        ("Security", "expand", "Builds a police station, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."),
        ("Security", "build_prison", "Builds a prison by a police station, on grid cell (x, z) if given. Returns false if no cell fits or money is short."),
        ("Emergency", "expand", "Builds a fire station, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."),
        ("Education", "build_school", "Builds a school of the level, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."),
        ("Environment", "expand", "Builds a cleaning station, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."),
        ("Tourism", "expand", "Builds an attraction, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."),
        ("Tourism", "build_hotel", "Builds a hotel for tourists, on grid cell (x, z) if given. Returns false if the cell is taken or money is short."),
    ];

    public static TheoryData<string, string, string> D2Rows()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var (module, member, text) in TableD2)
        {
            data.Add(module, member, text);
        }

        return data;
    }

    private static string[] MethodsOf(string module)
    {
        var info = CityModules.All.SingleOrDefault(candidate => candidate.Name == module);
        Assert.True(info is not null, $"CityModules.All has no module {module}.");
        return info.Methods.Select(method => $"{method.Name} [{string.Join(", ", method.Parameters)}]").ToArray();
    }

    // ---- AC-19 ----

    /// <summary>AC-19: every method of A1 lists the optional cell last, written with "?", for example "expand [x?, z?]".</summary>
    [Theory]
    [InlineData("Health", "expand [x?, z?]")]
    [InlineData("Utilities", "build_plant [x?, z?]")]
    [InlineData("Security", "expand [x?, z?]")]
    [InlineData("Security", "build_prison [x?, z?]")]
    [InlineData("Emergency", "expand [x?, z?]")]
    [InlineData("Education", "build_school [level, x?, z?]")]
    [InlineData("Environment", "expand [x?, z?]")]
    [InlineData("Tourism", "expand [x?, z?]")]
    [InlineData("Tourism", "build_hotel [x?, z?]")]
    public void AC19_each_build_method_of_A1_lists_the_optional_cell(string module, string method)
        => Assert.Contains(method, MethodsOf(module));

    /// <summary>AC-19: houses_in_range is listed after the module's existing methods (it is the last one), with its parameters.</summary>
    [Theory]
    [InlineData("Telecom", "houses_in_range [x, z]", 5)]
    [InlineData("Leisure", "houses_in_range [type, x, z]", 8)]
    [InlineData("Transport", "houses_in_range [mode, x, z]", 10)]
    [InlineData("Administration", "houses_in_range [x, z, radius]", 3)]
    public void AC19_houses_in_range_comes_after_the_modules_existing_methods(string module, string method, int count)
    {
        var methods = MethodsOf(module);

        Assert.Equal(count, methods.Length);
        Assert.Equal(method, methods[^1]);
    }

    /// <summary>A1, "Out of scope": houses, shops, workshops and offices keep the fill order: their expand takes no cell.</summary>
    [Theory]
    [InlineData("Housing")]
    [InlineData("Offices")]
    public void AC19_houses_shops_workshops_and_offices_still_take_no_cell(string module)
        => Assert.Equal(["expand []", "contract []"], MethodsOf(module));

    /// <summary>Restated by spec 050 (AC-1): shops still take no cell; Commercial gains stock_of(tier) and sold(tier) after them.</summary>
    [Fact]
    public void AC19_shops_still_take_no_cell()
        => Assert.Equal(["expand []", "contract []", "stock_of [tier]", "sold [tier]"], MethodsOf("Commercial"));

    /// <summary>Restated by spec 050 (A2, G3): workshops still take no cell; Industry's expand and contract take an optional tier.</summary>
    [Fact]
    public void AC19_workshops_still_take_no_cell_their_expand_and_contract_take_an_optional_tier()
        => Assert.Equal(["expand [tier?]", "contract [tier?]"], MethodsOf("Industry").Take(2).ToArray());

    /// <summary>D1: only the A1 build methods have optional parameters; every other parameter is plain.</summary>
    [Fact]
    public void AC19_no_other_method_has_an_optional_parameter()
    {
        string[] a1 =
        [
            "Health.expand", "Utilities.build_plant", "Security.expand", "Security.build_prison", "Emergency.expand",
            "Education.build_school", "Environment.expand", "Tourism.expand", "Tourism.build_hotel",
            "Industry.expand", "Industry.contract", // restated by spec 050 (A2, G3): the optional tier
            "Utilities.build_storage", // changed by spec 036 (A2): build_storage takes the optional cell of spec 056
            "Education.build_research_centre", // changed by spec 060 (A1): build_research_centre takes the optional cell of spec 056
        ];
        var optional = CityModules.All
            .SelectMany(module => module.Methods.Where(method => method.Parameters.Any(parameter => parameter.EndsWith('?'))).Select(method => $"{module.Name}.{method.Name}"))
            .ToArray();

        Assert.Equal(a1.Order(StringComparer.Ordinal), optional.Order(StringComparer.Ordinal));
    }

    // ---- AC-20: code assistance ----

    [Theory]
    [InlineData("Telecom")]
    [InlineData("Leisure")]
    [InlineData("Transport")]
    [InlineData("Administration")]
    public void AC20_code_assistance_offers_houses_in_range_after_the_modules_name_with_its_description_and_parameters(string module)
    {
        var result = Suggest($"import {module}\n{module}.|");

        var houses = result.SingleOrDefault(suggestion => suggestion.Name == "houses_in_range");
        Assert.True(houses is not null, $"After {module}. code assistance offers no houses_in_range: {Show(result)}.");
        Assert.Equal(SuggestionKind.Method, houses.Kind);
        Assert.Equal(TableD2.Single(row => row.Module == module && row.Member == "houses_in_range").Text, houses.Description);
        Assert.Equal(
            CityModules.All.Single(info => info.Name == module).Methods.Single(method => method.Name == "houses_in_range").Parameters,
            houses.Parameters);
    }

    [Theory]
    [InlineData("Health", "expand", new[] { "x?", "z?" })]
    [InlineData("Education", "build_school", new[] { "level", "x?", "z?" })]
    [InlineData("Tourism", "build_hotel", new[] { "x?", "z?" })]
    public void AC20_code_assistance_shows_the_optional_cell_beside_the_build_methods(string module, string method, string[] parameters)
    {
        var suggestion = Suggest($"import {module}\n{module}.|").SingleOrDefault(candidate => candidate.Name == method);

        Assert.True(suggestion is not null, $"After {module}. code assistance offers no {method}.");
        Assert.Equal(parameters, suggestion.Parameters.ToArray());
        Assert.Equal(TableD2.Single(row => row.Module == module && row.Member == method).Text, suggestion.Description);
    }

    [Theory]
    [MemberData(nameof(D2Rows))]
    public void AC20_CityModules_Describe_returns_exactly_the_text_of_table_D2(string module, string member, string text)
        => Assert.Equal(text, CityModules.Describe(module, member));

    [Fact]
    public void AC20_every_D2_text_is_one_line_of_at_most_120_characters()
    {
        var problems = TableD2
            .Select(row => (Name: $"{row.Module}.{row.Member}", Text: CityModules.Describe(row.Module, row.Member)))
            .Where(row => row.Text.Length > 120 || row.Text.Contains('\n') || row.Text.Contains('\r'))
            .Select(row => $"{row.Name}: {row.Text.Length} characters")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    /// <summary>D2: hovering houses_in_range gives its description.</summary>
    [Fact]
    public void AC20_hovering_houses_in_range_gives_the_D2_text()
    {
        const string text = "import Administration\nprint(Administration.houses_in_range(0, 0, 3))";

        Assert.Equal(
            TableD2.Single(row => row.Module == "Administration").Text,
            CodeAssist.Describe(Files((Main, text)), Main, 2, 22));
    }

    /// <summary>D1, AC-20: no argument of a houses_in_range method opens the editor's list by itself.</summary>
    [Theory]
    [InlineData("import Leisure\nLeisure.houses_in_range(|")]
    [InlineData("import Leisure\nLeisure.houses_in_range(LeisureType.PARK, |")]
    [InlineData("import Transport\nTransport.houses_in_range(|")]
    [InlineData("import Transport\nTransport.houses_in_range(TransportMode.BUS, 0, |")]
    [InlineData("import Telecom\nTelecom.houses_in_range(|")]
    [InlineData("import Administration\nAdministration.houses_in_range(0, 0, |")]
    public void AC20_typing_houses_in_range_opens_no_list_by_itself(string marked)
    {
        // Only meaningful once the list opens by itself somewhere: D-068's set_tax_rate( still does.
        var (taxText, taxLine, taxColumn) = Caret("import Economy\nEconomy.set_tax_rate(|");
        Assert.True(CodeAssist.OpensListAt(Files((Main, taxText)), Main, taxLine, taxColumn), "Setup: OpensListAt is false at Economy.set_tax_rate(.");
        // And only meaningful once houses_in_range exists.
        var module = marked[(marked.IndexOf('\n') + 1)..marked.IndexOf('.')];
        Assert.Contains(Suggest($"import {module}\n{module}.|"), suggestion => suggestion.Name == "houses_in_range");

        var (text, line, column) = Caret(marked);
        Assert.False(CodeAssist.OpensListAt(Files((Main, text)), Main, line, column), $"OpensListAt is true at {Show(marked)}.");
    }

    /// <summary>D1: the optional cell changes nothing for build_school's level: the list still opens by itself there (spec 043 E4).</summary>
    [Fact]
    public void AC20_build_schools_level_still_opens_the_list_by_itself()
    {
        Assert.Equal(["level", "x?", "z?"], CityModules.All.Single(info => info.Name == "Education").Methods.Single(method => method.Name == "build_school").Parameters);

        var (text, line, column) = Caret("import Education\nEducation.build_school(|");
        Assert.True(CodeAssist.OpensListAt(Files((Main, text)), Main, line, column), "OpensListAt is false at Education.build_school(.");
    }
}
