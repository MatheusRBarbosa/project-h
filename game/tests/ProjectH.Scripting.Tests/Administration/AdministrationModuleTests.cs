using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Administration;

// Spec 033 - Administration: districts and the building types they allow. The Scripting criteria of "Module and enum"
// (AC-1 to AC-3), "Creating and changing districts" (AC-4 to AC-12), the descriptions (AC-25) and the criteria added at
// RED (AC-26 to AC-28). Where new buildings go (AC-13 to AC-20) is in World/DistrictPlacementTests.cs, code assistance
// (AC-24) in CodeAssistance/AdministrationCodeAssistTests.cs, and the game (AC-21 to AC-23) in
// Game/AdministrationGameTests.cs.
//
// As the spec says: "Script examples start with import Administration and run on a new CityState() unless said
// otherwise." A run goes through AiScript.Run with that city (Script.Run, City.Options); the districts are read back
// through the contract, CityState.Administration.Districts. Message parts are compared ignoring case (spec 001), except
// where AC-26 says "exactly".
//
// Earlier tests restated by this spec (a seventh module, a third enum):
// - spec 006/007: ModuleDescriptionTests (M1 gains Administration; 44 variables, 14 methods; the AC-2 calls);
// - spec 009: DescriptionsTests.TableD (D4's four Administration rows), Assist.ModuleNames, SuggestionsTests' module and
//   enum sets;
// - spec 020: BuiltinEnumsListTests (All lists ZoneType third; D4's ZoneType texts are N7 rows);
// - spec 021: EnumCodeAssistTests' enum sets;
// - spec 053: StreetsTests.AC15 (CityModules.All lists the six modules and then Administration);
// - spec 007/011/014/003 Godot checks: the Modules panel's seventh section, the sandbox's seventh box and three rows.

/// <summary>Helpers shared by the spec 033 tests.</summary>
internal static class Districts
{
    /// <summary>"Script examples start with import Administration".</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Administration", .. lines]), City.Options(city), $"033 {label}");

    /// <summary>The city's districts through the contract.</summary>
    public static IReadOnlyList<District> Of(CityState city) => city.Administration.Districts;

    /// <summary>The one district called <paramref name="name"/>.</summary>
    public static District Named(CityState city, string name)
    {
        var found = Of(city).Where(district => district.Name == name).ToArray();
        Assert.True(found.Length == 1, $"Expected one district named \"{name}\", found {found.Length} ({string.Join(", ", Of(city).Select(Show))}).");
        return found[0];
    }

    /// <summary>A district as a test message shows it: Name X a..b Z c..d [zones].</summary>
    public static string Show(District district)
        => $"{district.Name} X {district.MinX}..{district.MaxX} Z {district.MinZ}..{district.MaxZ} [{string.Join(", ", district.Zones)}]";

    /// <summary>Every district of the city as text, in creation order: "every district is unchanged" compares these.</summary>
    public static string[] Shown(CityState city) => Of(city).Select(Show).ToArray();

    /// <summary>The district has exactly this area and these zones (each once, in enum order).</summary>
    public static void ShouldBe(District district, string name, int minX, int maxX, int minZ, int maxZ, params ZoneType[] zones)
    {
        var expected = $"{name} X {minX}..{maxX} Z {minZ}..{maxZ} [{string.Join(", ", zones)}]";
        Assert.Equal(expected, Show(district));
        foreach (var zone in Enum.GetValues<ZoneType>())
        {
            Assert.True(district.Allows(zone) == zones.Contains(zone), $"{Show(district)}: Allows({zone}) is {district.Allows(zone)}.");
        }
    }

    /// <summary>
    /// Contains(x, z) is true exactly for the cells of the district's rectangle, checked on every cell of the 41 x 41 grid
    /// and one ring beyond it; returns how many grid cells it contains.
    /// </summary>
    public static int CellsContained(District district)
    {
        var count = 0;
        for (var x = -21; x <= 21; x++)
        {
            for (var z = -21; z <= 21; z++)
            {
                var inside = x >= district.MinX && x <= district.MaxX && z >= district.MinZ && z <= district.MaxZ;
                Assert.True(district.Contains(x, z) == inside, $"{Show(district)}: Contains({x}, {z}) is {district.Contains(x, z)}.");
                if (inside && x is >= -20 and <= 20 && z is >= -20 and <= 20)
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>AC-4's line.</summary>
    public const string Centro = "Administration.create_district(\"Centro\", -2, -2, 2, 2, ZoneType.HOUSING)";

    /// <summary>A city on which AC-4's line has run (through the script, as "After AC-4" says).</summary>
    public static CityState AfterAc4()
    {
        var city = City.Make();
        Run(city, "AC-4 setup", $"print({Centro})").ShouldSucceedPrinting("true");
        return city;
    }

    /// <summary>The message lists of A5. Restated by spec 039 (E2): ZoneType.OFFICE is the fourth.</summary>
    public const string ZoneList = "ZoneType.HOUSING, ZoneType.COMMERCIAL, ZoneType.INDUSTRY or ZoneType.OFFICE";
}

/// <summary>Spec 033 AC-1 to AC-3: the module and the enum.</summary>
public class AdministrationModuleAndEnumTests
{
    // ---- AC-1 ----

    /// <summary>Restated by spec 035 (A1): Utilities comes eighth, after Administration. Restated by spec 037 (B1): Telecom ninth. Restated by spec 039 (A1): Offices tenth. Restated by spec 040 (A1): Security eleventh. Restated by spec 041 (A1): Emergency twelfth. Restated by spec 043 (B1): Education thirteenth.</summary>
    [Fact]
    public void AC1_CityModules_All_lists_the_six_modules_as_before_then_Administration()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 045 (B1): Transport fourteenth; restated by spec 046 (B1): Leisure fifteenth; restated by spec 047 (A1): Environment sixteenth; restated by spec 048 (A1): Tourism seventeenth; restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    /// <summary>Restated by spec 056 (C2, AC-19): houses_in_range(x, z, radius) follows the two methods of spec 033.</summary>
    [Fact]
    public void AC1_Administration_has_the_variable_district_count_and_the_three_methods_with_their_parameters()
    {
        var administration = CityModules.All.SingleOrDefault(module => module.Name == "Administration");
        Assert.True(administration is not null, "CityModules.All has no module Administration.");

        Assert.Equal(["district_count"], administration.Variables.ToArray());
        Assert.Equal(
            ["create_district(name, x1, z1, x2, z2, ...zones)", "set_zones(name, ...zones)", "houses_in_range(x, z, radius)"],
            administration.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());
    }

    [Fact]
    public void AC1_ReadText_of_district_count_on_a_new_city_is_0()
        => Assert.Equal("0", CityModules.ReadText(new CityState(), "Administration", "district_count"));

    // ---- AC-2 ----

    [Fact]
    public void AC2_BuiltinEnums_All_lists_TaxType_ServiceType_ZoneType_and_ZoneType_has_its_three_members()
    {
        var all = BuiltinEnums.All;

        // Restated by spec 035 (B1): SurplusMode comes after ZoneType. Restated by spec 043 (A1): EducationLevel after SurplusMode.
        Assert.Equal(["TaxType", "ServiceType", "ZoneType", "SurplusMode", "EducationLevel", "TransportMode", "LeisureType", "IndustryTier", "WorldEconomy"], all.Select(info => info.Name).ToArray()); // restated by spec 050 (A1, Contract): IndustryTier last; // restated by spec 045 (B2): TransportMode sixth; restated by spec 046 (B2): LeisureType seventh; restated by spec 051 (A2): and WorldEconomy
        // Restated by spec 039 (E2): OFFICE is the fourth member.
        Assert.Equal(["HOUSING", "COMMERCIAL", "INDUSTRY", "OFFICE"], all[2].Members.ToArray());
    }

    [Fact]
    public void AC2_print_ZoneType_INDUSTRY_without_any_import_prints_ZoneType_INDUSTRY()
        => Script.Run(Script.Listing("print(ZoneType.INDUSTRY)"), label: "033 AC-2 print")
            .ShouldSucceedPrinting("ZoneType.INDUSTRY");

    /// <summary>B1 "prints as written", in every file: a class file and with a city, without an import.</summary>
    [Fact]
    public void AC2_B1_every_member_prints_as_written_in_a_class_file_too()
        => Project.Run(
                [
                    Project.MainFile(Script.Listing("import Zoning", "Zoning.show()")),
                    Project.File("Zoning.ai", Script.Listing(
                        "class Zoning:",
                        "    function show():",
                        "        print(ZoneType.HOUSING, ZoneType.COMMERCIAL, ZoneType.INDUSTRY)")),
                ],
                City.Options(City.Make()),
                "033 B1 class file")
            .ShouldSucceedPrinting("ZoneType.HOUSING ZoneType.COMMERCIAL ZoneType.INDUSTRY");

    /// <summary>B1 "equals only itself".</summary>
    [Fact]
    public void AC2_B1_a_ZoneType_value_equals_only_itself()
        => Script.Run(Script.Listing(
                    "print(ZoneType.HOUSING == ZoneType.HOUSING)",
                    "print(ZoneType.HOUSING == ZoneType.INDUSTRY)",
                    "print(ZoneType.HOUSING == TaxType.HOUSING)",
                    "print(ZoneType.HOUSING == \"ZoneType.HOUSING\")",
                    "print(ZoneType.INDUSTRY != ZoneType.COMMERCIAL)"),
                label: "033 B1 equality")
            .ShouldSucceedPrinting("true", "false", "false", "false", "true");

    /// <summary>
    /// Restated by spec 039 (E2, AC-2): OFFICE is now a member of ZoneType, so the unknown member is HEALTH,
    /// and the message lists the four members.
    /// </summary>
    [Fact]
    public void AC2_an_unknown_ZoneType_member_gives_the_same_kind_of_error_as_TaxType_HOUSE_listing_the_four_members()
    {
        var tax = Script.Run(Script.Listing("print(TaxType.HOUSE)"), label: "033 AC-2 TaxType.HOUSE");
        Assert.False(tax.Result?.Success ?? true, "Setup: print(TaxType.HOUSE) succeeded.");

        var outcome = Script.Run(Script.Listing("print(ZoneType.HEALTH)"), label: "033 AC-2 ZoneType.HEALTH")
            .ShouldFail(tax.Result!.Error!.Kind, line: 1, column: 16, ["ZoneType.HOUSING", "ZoneType.COMMERCIAL", "ZoneType.INDUSTRY", "ZoneType.OFFICE"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    [Fact]
    public void AC2_import_ZoneType_is_a_parse_error_like_import_TaxType()
    {
        var tax = Script.Run(Script.Listing("import TaxType"), label: "033 AC-2 import TaxType");
        Assert.Equal(ScriptErrorKind.Parse, tax.Result?.Error?.Kind);

        // Spec 020 N4: importing an enum is the Parse error "... needs no import".
        Script.Run(Script.Listing("import ZoneType"), label: "033 AC-2 import ZoneType")
            .ShouldFail(ScriptErrorKind.Parse, line: 1, column: tax.Result!.Error!.Column, ["ZoneType", "needs no import"], prints: []);
    }

    [Fact]
    public void AC2_var_ZoneType_gives_the_same_kind_of_error_as_var_TaxType()
    {
        var tax = Script.Run(Script.Listing("var TaxType = 1"), label: "033 AC-2 var TaxType");
        Assert.False(tax.Result?.Success ?? true, "Setup: var TaxType = 1 succeeded.");

        Script.Run(Script.Listing("var ZoneType = 1"), label: "033 AC-2 var ZoneType")
            .ShouldFail(tax.Result!.Error!.Kind, line: 1, column: tax.Result.Error.Column, ["ZoneType", "built-in"], prints: []);
    }

    /// <summary>B1 "the name is reserved": as a function, a parameter and a loop variable too.</summary>
    [Theory]
    [InlineData("function ZoneType():\n    return 1", 10)]
    [InlineData("function f(ZoneType):\n    return 1", 12)]
    [InlineData("for ZoneType in range(3):\n    print(1)", 5)]
    [InlineData("ZoneType = 1", 1)]
    public void AC2_B1_ZoneType_is_a_reserved_name(string source, int column)
        => Script.Run(source + "\n", label: $"033 B1 {source}")
            .ShouldFail(ScriptErrorKind.Parse, line: 1, column, ["ZoneType", "built-in"], prints: []);

    /// <summary>B1 "a project file ZoneType.ai is never read".</summary>
    [Fact]
    public void AC2_B1_a_ZoneType_ai_file_is_never_read()
        => Project.Run(
                Project.MainFile(Script.Listing("print(ZoneType.HOUSING)")),
                Project.File("ZoneType.ai", Script.Listing("class ZoneType:", "    var HOUSING = 2", "not @ code")))
            .ShouldSucceedPrinting("ZoneType.HOUSING");

    /// <summary>B1, with spec 020 N5: a new file cannot be named after the enum, in any case.</summary>
    [Theory]
    [InlineData("ZoneType")]
    [InlineData("zone type")]
    [InlineData("ZONETYPE")]
    [InlineData("zonetype.ai")]
    public void AC2_B1_NameNewFile_refuses_ZoneType_in_any_case_as_built_in(string typed)
    {
        var result = ProjectFiles.NameNewFile(typed, ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, $"NameNewFile(\"{typed}\") accepted the name of the built-in enum ZoneType.");
        Assert.Contains("ZoneType", result.Problem ?? "", StringComparison.Ordinal);
        Assert.Contains("built-in", result.Problem ?? "", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>B2 "Only enum values are zones": ZoneType has no other members, and its members are upper case only.</summary>
    [Theory]
    [InlineData("print(ZoneType.housing)", 16)]
    [InlineData("print(ZoneType.HEALTH)", 16)]
    public void AC2_B2_B3_other_members_are_errors_listing_the_three(string line, int column)
        => Script.Run(Script.Listing(line), label: $"033 B3 {line}")
            .ShouldFail(ScriptErrorKind.Runtime, line: 1, column, ["ZoneType.HOUSING", "ZoneType.COMMERCIAL", "ZoneType.INDUSTRY", "ZoneType.OFFICE"], prints: []); // spec 039 E2: OFFICE too

    // ---- AC-3 ----

    [Fact]
    public void AC3_on_a_new_city_district_count_prints_0()
        => Districts.Run(City.Make(), "AC-3", "print(Administration.district_count)").ShouldSucceedPrinting("0");

    [Fact]
    public void AC3_without_import_Administration_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "033 AC-3 Housing");
        var administration = Script.Run(Script.Listing("print(Administration.building_count)"), City.Options(City.Make()), "033 AC-3 Administration");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(administration.Result?.Success ?? true, "Administration without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = administration.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expected.Message.Replace("Housing", "Administration", StringComparison.Ordinal), actual.Message);
    }

    [Fact]
    public void AC3_assigning_district_count_is_a_runtime_error_naming_it_read_only()
    {
        var city = City.Make();
        var outcome = Districts.Run(city, "AC-3 read-only", "Administration.district_count = 3")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: ["district_count", "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
        Assert.Empty(Districts.Of(city));
    }
}

/// <summary>Spec 033 AC-4 to AC-12 and AC-26 to AC-28: creating and changing districts.</summary>
public class CreatingAndChangingDistrictsTests
{
    // ---- AC-4 ----

    [Fact]
    public void AC4_create_district_returns_true_and_the_city_holds_Centro()
    {
        var city = City.Make();
        Districts.Run(city, "AC-4", $"print({Districts.Centro})", "print(Administration.district_count)")
            .ShouldSucceedPrinting("true", "1");

        Assert.Single(Districts.Of(city));
        var centro = Districts.Of(city)[0];
        Districts.ShouldBe(centro, "Centro", -2, 2, -2, 2, ZoneType.Housing);
        Assert.Equal(25, Districts.CellsContained(centro));
    }

    [Fact]
    public void AC4_A6_a_new_city_has_no_districts()
        => Assert.Empty(new CityState().Administration.Districts);

    // ---- AC-5 ----

    [Fact]
    public void AC5_corners_in_any_order_cover_X_1_to_3_and_Z_4_to_5()
    {
        var city = City.Make();
        Districts.Run(city, "AC-5 A", "print(Administration.create_district(\"A\", 3, 5, 1, 4, ZoneType.INDUSTRY))").ShouldSucceedPrinting("true");

        var a = Districts.Named(city, "A");
        Districts.ShouldBe(a, "A", 1, 3, 4, 5, ZoneType.Industry);
        Assert.Equal(6, Districts.CellsContained(a));
    }

    [Fact]
    public void AC5_the_same_corner_twice_covers_the_one_cell_7_7()
    {
        var city = City.Make();
        Districts.Run(city, "AC-5 B", "print(Administration.create_district(\"B\", 7, 7, 7, 7, ZoneType.INDUSTRY))").ShouldSucceedPrinting("true");

        var b = Districts.Named(city, "B");
        Districts.ShouldBe(b, "B", 7, 7, 7, 7, ZoneType.Industry);
        Assert.Equal(1, Districts.CellsContained(b));
    }

    [Fact]
    public void AC5_minus_20_to_20_covers_all_1681_cells()
    {
        var city = City.Make();
        Districts.Run(city, "AC-5 All", "print(Administration.create_district(\"All\", -20, -20, 20, 20, ZoneType.HOUSING))").ShouldSucceedPrinting("true");

        var all = Districts.Named(city, "All");
        Districts.ShouldBe(all, "All", -20, 20, -20, 20, ZoneType.Housing);
        Assert.Equal(1681, Districts.CellsContained(all));
    }

    /// <summary>A3: the two other corner orders (x1 &gt; x2 only, z1 &gt; z2 only) give the same rectangle.</summary>
    [Theory]
    [InlineData(1, 5, 3, 4)]
    [InlineData(3, 4, 1, 5)]
    [InlineData(1, 4, 3, 5)]
    public void AC5_A3_every_order_of_the_corners_gives_the_same_district(int x1, int z1, int x2, int z2)
    {
        var city = City.Make();
        Districts.Run(city, "A3 order", $"print(Administration.create_district(\"A\", {x1}, {z1}, {x2}, {z2}, ZoneType.INDUSTRY))").ShouldSucceedPrinting("true");

        Districts.ShouldBe(Districts.Named(city, "A"), "A", 1, 3, 4, 5, ZoneType.Industry);
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_a_mixed_district_allows_Housing_and_Commercial_once_each_and_not_Industry()
    {
        var city = City.Make();
        Districts.Run(city, "AC-6",
                "print(Administration.create_district(\"Mix\", 5, 5, 6, 6, ZoneType.HOUSING, ZoneType.COMMERCIAL, ZoneType.HOUSING))")
            .ShouldSucceedPrinting("true");

        Districts.ShouldBe(Districts.Named(city, "Mix"), "Mix", 5, 6, 5, 6, ZoneType.Housing, ZoneType.Commercial);
    }

    /// <summary>Contract: Zones holds "each once, in enum order", whatever order the script gives them in.</summary>
    [Fact]
    public void AC6_Zones_are_in_enum_order_whatever_the_order_given()
    {
        var city = City.Make();
        Districts.Run(city, "AC-6 order",
                "print(Administration.create_district(\"Mix\", 5, 5, 6, 6, ZoneType.INDUSTRY, ZoneType.HOUSING, ZoneType.COMMERCIAL, ZoneType.INDUSTRY))")
            .ShouldSucceedPrinting("true");

        Districts.ShouldBe(Districts.Named(city, "Mix"), "Mix", 5, 6, 5, 6, ZoneType.Housing, ZoneType.Commercial, ZoneType.Industry);
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_a_taken_name_returns_false_and_changes_nothing()
    {
        var city = Districts.AfterAc4();
        var before = Districts.Shown(city);

        Districts.Run(city, "AC-7", "print(Administration.create_district(\"Centro\", 10, 10, 11, 11, ZoneType.INDUSTRY))", "print(Administration.district_count)")
            .ShouldSucceedPrinting("false", "1");

        Assert.Equal(before, Districts.Shown(city));
    }

    [Fact]
    public void AC7_names_are_compared_exactly_so_centro_is_another_name()
    {
        var city = Districts.AfterAc4();

        Districts.Run(city, "AC-7 centro", "print(Administration.create_district(\"centro\", 10, 10, 11, 11, ZoneType.INDUSTRY))", "print(Administration.district_count)")
            .ShouldSucceedPrinting("true", "2");

        Assert.Equal(["Centro", "centro"], Districts.Of(city).Select(district => district.Name).ToArray());
        Districts.ShouldBe(Districts.Of(city)[1], "centro", 10, 11, 10, 11, ZoneType.Industry);
    }

    /// <summary>A3: a taken name returns false even when the area would be free and the zones differ; names keep their spaces.</summary>
    [Fact]
    public void AC7_A3_a_name_with_spaces_is_kept_as_written_and_differs_from_the_trimmed_one()
    {
        var city = City.Make();

        Districts.Run(city, "A3 spaces",
                "print(Administration.create_district(\" Centro \", 0, 0, 0, 0, ZoneType.HOUSING))",
                "print(Administration.create_district(\"Centro\", 1, 1, 1, 1, ZoneType.HOUSING))",
                "print(Administration.create_district(\" Centro \", 2, 2, 2, 2, ZoneType.HOUSING))")
            .ShouldSucceedPrinting("true", "true", "false");

        Assert.Equal([" Centro ", "Centro"], Districts.Of(city).Select(district => district.Name).ToArray());
    }

    // ---- AC-8 ----

    [Fact]
    public void AC8_an_area_that_shares_a_cell_returns_false_and_changes_nothing()
    {
        var city = Districts.AfterAc4();
        var before = Districts.Shown(city);

        Districts.Run(city, "AC-8 Edge", "print(Administration.create_district(\"Edge\", 2, 2, 4, 4, ZoneType.INDUSTRY))")
            .ShouldSucceedPrinting("false");

        Assert.Equal(before, Districts.Shown(city));
    }

    [Fact]
    public void AC8_an_area_that_only_touches_along_an_edge_is_fine()
    {
        var city = Districts.AfterAc4();

        Districts.Run(city, "AC-8 Next", "print(Administration.create_district(\"Next\", 3, -2, 4, 2, ZoneType.INDUSTRY))", "print(Administration.district_count)")
            .ShouldSucceedPrinting("true", "2");

        Districts.ShouldBe(Districts.Named(city, "Next"), "Next", 3, 4, -2, 2, ZoneType.Industry);
    }

    /// <summary>A3: an area wholly inside another, or wholly around it, shares cells too; a corner-to-corner touch does not.</summary>
    [Theory]
    [InlineData("Inside", 0, 0, 0, 0, "false")]
    [InlineData("Around", -5, -5, 5, 5, "false")]
    [InlineData("Corner", 3, 3, 4, 4, "true")]
    [InlineData("Below", -2, -4, 2, -3, "true")]
    public void AC8_A3_overlap_is_any_shared_cell(string name, int x1, int z1, int x2, int z2, string printed)
    {
        var city = Districts.AfterAc4();

        Districts.Run(city, $"A3 {name}", $"print(Administration.create_district(\"{name}\", {x1}, {z1}, {x2}, {z2}, ZoneType.INDUSTRY))")
            .ShouldSucceedPrinting(printed);

        Assert.Equal(printed == "true" ? 2 : 1, Districts.Of(city).Count);
    }

    /// <summary>A3: "So a routine that runs its setup lines again on every pass (Apply) does no harm."</summary>
    [Fact]
    public void AC8_A3_running_the_same_setup_lines_twice_leaves_the_districts_of_the_first_run()
    {
        var city = City.Make();
        string[] setup =
        [
            "print(Administration.create_district(\"Centro\", -3, -3, 3, 3, ZoneType.HOUSING, ZoneType.COMMERCIAL))",
            "print(Administration.create_district(\"Fabricas\", 10, -2, 14, 2, ZoneType.INDUSTRY))",
            "print(Administration.district_count)",
        ];

        Districts.Run(city, "A3 first pass", setup).ShouldSucceedPrinting("true", "true", "2");
        var first = Districts.Shown(city);
        Districts.Run(city, "A3 second pass", setup).ShouldSucceedPrinting("false", "false", "2");

        Assert.Equal(first, Districts.Shown(city));
    }

    // ---- AC-9 ----

    public static TheoryData<string, string> BadNames => new()
    {
        { "\"\"", "empty" },
        { "\"   \"", "only spaces" },
        { "5", "a number" },
        { "null", "null" },
    };

    [Theory]
    [MemberData(nameof(BadNames))]
    public void AC9_a_bad_name_is_a_runtime_error_containing_district_name(string name, string what)
    {
        var city = City.Make();
        var outcome = Districts.Run(city, $"AC-9 name {what}", "print(1)", $"Administration.create_district({name}, 0, 0, 1, 1, ZoneType.HOUSING)")
            .ShouldFail(ScriptErrorKind.Runtime, line: 3, messageContains: ["district name"], prints: ["1"]);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Empty(Districts.Of(city));
    }

    /// <summary>Each bad corner is put in a different one of the four places, so every corner is checked.</summary>
    public static TheoryData<string, string> BadCorners => new()
    {
        { "21, 0, 1, 1", "x1 21" },
        { "0, -21, 1, 1", "z1 -21" },
        { "0, 0, 2.5, 1", "x2 2.5" },
        { "0, 0, 1, \"3\"", "z2 \"3\"" },
        { "-21, 0, 1, 1", "x1 -21" },
        { "0, 21, 1, 1", "z1 21" },
        { "0, 0, null, 1", "x2 null" },
        { "0, 0, 1, true", "z2 true" },
    };

    [Theory]
    [MemberData(nameof(BadCorners))]
    public void AC9_a_bad_corner_is_a_runtime_error_containing_from_minus_20_to_20(string corners, string what)
    {
        var city = City.Make();
        var outcome = Districts.Run(city, $"AC-9 corner {what}", $"Administration.create_district(\"A\", {corners}, ZoneType.HOUSING)")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: ["from -20 to 20"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Empty(Districts.Of(city));
    }

    public static TheoryData<string, string> BadZones => new()
    {
        { "", "no zone" },
        { ", \"housing\"", "the string housing" },
        { ", TaxType.HOUSING", "TaxType.HOUSING" },
        { ", 1", "the number 1" },
        { ", ZoneType.HOUSING, \"housing\"", "a good zone then a string" },
        { ", ServiceType.HEALTH", "ServiceType.HEALTH" },
        { ", null", "null" },
    };

    [Theory]
    [MemberData(nameof(BadZones))]
    public void AC9_no_zone_or_a_bad_zone_is_a_runtime_error_listing_the_three_zones(string zones, string what)
    {
        var city = City.Make();
        var outcome = Districts.Run(city, $"AC-9 zone {what}", $"Administration.create_district(\"A\", 0, 0, 1, 1{zones})")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: [Districts.ZoneList], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Empty(Districts.Of(city));
    }

    [Fact]
    public void AC9_a_bad_zone_is_an_error_even_when_the_name_is_taken()
    {
        var city = Districts.AfterAc4();
        var before = Districts.Shown(city);

        Districts.Run(city, "AC-9 taken name", "Administration.create_district(\"Centro\", 0, 0, 0, 0, \"x\")")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: [Districts.ZoneList], prints: []);

        Assert.Equal(before, Districts.Shown(city));
    }

    /// <summary>A5: "Bad arguments are reported even when the name is taken or unknown"; an overlap does not hide them either.</summary>
    [Fact]
    public void AC9_A5_a_bad_corner_is_an_error_even_when_the_area_overlaps()
    {
        var city = Districts.AfterAc4();
        var before = Districts.Shown(city);

        Districts.Run(city, "A5 overlap", "Administration.create_district(\"Other\", 0, 0, 0, 21, ZoneType.HOUSING)")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: ["from -20 to 20"], prints: []);

        Assert.Equal(before, Districts.Shown(city));
    }

    /// <summary>A5: "the arguments left to right, so the first bad argument is the one reported".</summary>
    public static TheoryData<string, string, string> FirstBadArgument => new()
    {
        { "\"\", 21, 0, 0, 0, \"x\"", "district name", "from -20 to 20" },
        { "\"A\", 21, 0, 0, 0, \"x\"", "from -20 to 20", "ZoneType.HOUSING, ZoneType.COMMERCIAL" },
        { "\"A\", 0, 0, 0, 2.5, \"x\"", "from -20 to 20", "ZoneType.HOUSING, ZoneType.COMMERCIAL" },
        { "5, 0, 0, 0, 0", "district name", "ZoneType.HOUSING, ZoneType.COMMERCIAL" },
    };

    [Theory]
    [MemberData(nameof(FirstBadArgument))]
    public void AC9_A5_the_first_bad_argument_is_the_one_reported(string arguments, string reported, string notReported)
        => Districts.Run(City.Make(), $"A5 order {arguments}", $"Administration.create_district({arguments})")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: [reported], prints: [], messageDoesNotContain: [notReported]);

    /// <summary>A5 "Errors ... nothing changes": a district created earlier in the same run stays, and nothing else is added.</summary>
    [Fact]
    public void AC9_A5_an_error_keeps_what_the_run_did_before_and_adds_nothing()
    {
        var city = City.Make();

        Districts.Run(city, "A5 keeps", Districts.Centro, "Administration.create_district(\"Other\", 5, 5, 6, 6, 1)")
            .ShouldFail(ScriptErrorKind.Runtime, line: 3, messageContains: [Districts.ZoneList]);

        Assert.Equal(["Centro"], Districts.Of(city).Select(district => district.Name).ToArray());
    }

    // ---- AC-10 ----

    [Fact]
    public void AC10_set_zones_replaces_the_zones_keeps_the_area_and_returns_true()
    {
        var city = Districts.AfterAc4();

        Districts.Run(city, "AC-10", "print(Administration.set_zones(\"Centro\", ZoneType.INDUSTRY, ZoneType.COMMERCIAL))")
            .ShouldSucceedPrinting("true");

        Districts.ShouldBe(Districts.Named(city, "Centro"), "Centro", -2, 2, -2, 2, ZoneType.Commercial, ZoneType.Industry);
    }

    [Fact]
    public void AC10_set_zones_with_the_same_zones_again_returns_true()
    {
        var city = Districts.AfterAc4();

        Districts.Run(city, "AC-10 again",
                "print(Administration.set_zones(\"Centro\", ZoneType.INDUSTRY, ZoneType.COMMERCIAL))",
                "print(Administration.set_zones(\"Centro\", ZoneType.INDUSTRY, ZoneType.COMMERCIAL))",
                "print(Administration.set_zones(\"Centro\", ZoneType.COMMERCIAL, ZoneType.INDUSTRY, ZoneType.COMMERCIAL))")
            .ShouldSucceedPrinting("true", "true", "true");

        Districts.ShouldBe(Districts.Named(city, "Centro"), "Centro", -2, 2, -2, 2, ZoneType.Commercial, ZoneType.Industry);
    }

    [Fact]
    public void AC10_set_zones_of_an_unknown_name_returns_false_and_changes_nothing()
    {
        var city = Districts.AfterAc4();
        var before = Districts.Shown(city);

        Districts.Run(city, "AC-10 Nowhere",
                "print(Administration.set_zones(\"Nowhere\", ZoneType.INDUSTRY))",
                "print(Administration.set_zones(\"centro\", ZoneType.INDUSTRY))",
                "print(Administration.district_count)")
            .ShouldSucceedPrinting("false", "false", "1");

        Assert.Equal(before, Districts.Shown(city));
    }

    [Theory]
    [InlineData("Administration.set_zones(\"Centro\")")]
    [InlineData("Administration.set_zones(\"Centro\", \"industry\")")]
    [InlineData("Administration.set_zones(\"Centro\", ZoneType.INDUSTRY, TaxType.INDUSTRY)")]
    [InlineData("Administration.set_zones(\"Nowhere\", 3)")]
    public void AC10_set_zones_with_no_zone_or_a_bad_zone_is_a_runtime_error_and_Centro_is_unchanged(string call)
    {
        var city = Districts.AfterAc4();
        var before = Districts.Shown(city);

        var outcome = Districts.Run(city, $"AC-10 {call}", call)
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: [Districts.ZoneList], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(before, Districts.Shown(city));
    }

    /// <summary>A4 "A district's name and area never change": set_zones of a mixed district to one type keeps the rest.</summary>
    [Fact]
    public void AC10_A4_set_zones_changes_only_the_named_district()
    {
        var city = City.Make();
        Districts.Run(city, "A4",
                "Administration.create_district(\"Centro\", -3, -3, 3, 3, ZoneType.HOUSING, ZoneType.COMMERCIAL)",
                "Administration.create_district(\"Fabricas\", 10, -2, 14, 2, ZoneType.INDUSTRY)",
                "print(Administration.set_zones(\"Centro\", ZoneType.HOUSING))")
            .ShouldSucceedPrinting("true");

        Districts.ShouldBe(Districts.Of(city)[0], "Centro", -3, 3, -3, 3, ZoneType.Housing);
        Districts.ShouldBe(Districts.Of(city)[1], "Fabricas", 10, 14, -2, 2, ZoneType.Industry);
    }

    // ---- AC-11 ----

    [Fact]
    public void AC11_districts_belong_to_the_city_and_a_second_run_sees_them()
    {
        var city = City.Make();
        Districts.Run(city, "AC-11 first run", Districts.Centro).ShouldSucceed();

        Districts.Run(city, "AC-11 second run",
                "print(Administration.district_count)",
                $"print({Districts.Centro})")
            .ShouldSucceedPrinting("1", "false");
    }

    /// <summary>A6: "Each stage's City has its own": two CityState objects never share districts.</summary>
    [Fact]
    public void AC11_A6_another_city_has_its_own_districts()
    {
        var first = Districts.AfterAc4();
        var second = City.Make();

        Districts.Run(second, "A6 second city", "print(Administration.district_count)", $"print({Districts.Centro})")
            .ShouldSucceedPrinting("0", "true");

        Assert.Single(Districts.Of(first));
        Assert.Single(Districts.Of(second));
    }

    // ---- AC-12 ----

    /// <summary>
    /// Every draw gets its lower limit, except Q3's earthquake chance (restated by spec 049, its note for the qa-agent: the
    /// one draw from 1 to 100 these cities ask, after the health draws, is answered 100, so no earthquake is forecast).
    /// </summary>
    private sealed class LowestRandom : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => (minInclusive, maxInclusive) == (1, 100) ? 100 : minInclusive;
    }

    /// <summary>A lived-in city, so the month step has something to change.</summary>
    private static CityState LivedIn() => City.Make(city =>
    {
        city.Population.Count = 120;
        city.Population.Growth = 6;
        city.Population.Happiness = 70;
        city.Economy.Budget = 20000;
        city.Economy.HousingTaxRate = 9;
        city.Economy.CommercialTaxRate = 9;
        city.Economy.IndustryTaxRate = 9;
        city.Housing.BuildingCount = 30;
        city.Commercial.BuildingCount = 4;
        city.Industry.BuildingCount = 3;
        city.Health.BuildingCount = 1;
        city.Health.StaffCount = 2;
        city.Health.BaseCost = 100; // changed by spec 059 (B2): HealthState.BaseSalary is gone
    });

    [Fact]
    public void AC12_the_month_step_gives_the_same_values_with_or_without_districts_and_leaves_them_unchanged()
    {
        var plain = LivedIn();
        var zoned = LivedIn();
        Assert.True(zoned.Administration.CreateDistrict("Centro", -3, -3, 3, 3, ZoneType.Housing, ZoneType.Commercial), "Setup: CreateDistrict(Centro) returned false.");
        Assert.True(zoned.Administration.CreateDistrict("Fabricas", 10, -2, 14, 2, ZoneType.Industry), "Setup: CreateDistrict(Fabricas) returned false.");
        var districts = Districts.Shown(zoned);

        for (var month = 1; month <= 3; month++)
        {
            new CitySimulation(new LowestRandom()).Step(plain);
            new CitySimulation(new LowestRandom()).Step(zoned);

            var problems = City.AfterwardsProblems(City.Snapshot(plain), zoned);
            Assert.True(problems.Count == 0, $"After step {month}, the city with districts differs from the one without:\n" + string.Join("\n", problems));
            Assert.Equal(districts, Districts.Shown(zoned));
            Assert.Empty(Districts.Of(plain));
        }
    }

    // ---- AC-26 ----

    [Fact]
    public void AC26_create_district_with_three_arguments_gives_the_exact_count_message()
        => ShouldFailExactly(Districts.AfterAc4(), "Administration.create_district(\"A\", 1, 2)",
            "'create_district' takes 5 values and then one or more zones (name, x1, z1, x2, z2, ...zones), but it was given 3.");

    [Fact]
    public void AC26_the_count_is_checked_before_the_name_so_create_district_5_gives_the_count_message()
        => ShouldFailExactly(Districts.AfterAc4(), "Administration.create_district(5)",
            "'create_district' takes 5 values and then one or more zones (name, x1, z1, x2, z2, ...zones), but it was given 1.");

    [Fact]
    public void AC26_set_zones_with_no_argument_gives_the_exact_count_message()
        => ShouldFailExactly(Districts.AfterAc4(), "Administration.set_zones()",
            "'set_zones' takes 1 value and then one or more zones (name, ...zones), but it was given 0.");

    /// <summary>A5: "fewer arguments than create_district's five before the zones": 0 and 4 too.</summary>
    [Theory]
    [InlineData("Administration.create_district()", 0)]
    [InlineData("Administration.create_district(\"A\", 1, 2, 3)", 4)]
    public void AC26_A5_create_district_with_fewer_than_five_values_gives_the_count_message(string call, int given)
        => ShouldFailExactly(Districts.AfterAc4(), call,
            $"'create_district' takes 5 values and then one or more zones (name, x1, z1, x2, z2, ...zones), but it was given {given}.");

    private static void ShouldFailExactly(CityState city, string call, string message)
    {
        var before = Districts.Shown(city);
        var outcome = Districts.Run(city, $"AC-26 {call}", call).ShouldFail(ScriptErrorKind.Runtime, line: 2, prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(message, outcome.Result!.Error!.Message);
        Assert.Equal(before, Districts.Shown(city));
    }

    // ---- AC-27 ----

    [Theory]
    [InlineData("\"\"")]
    [InlineData("\"   \"")]
    [InlineData("5")]
    [InlineData("null")]
    public void AC27_set_zones_with_a_bad_name_is_a_runtime_error_containing_district_name_not_false(string name)
    {
        var city = Districts.AfterAc4();
        var before = Districts.Shown(city);

        var outcome = Districts.Run(city, $"AC-27 {name}", $"print(Administration.set_zones({name}, ZoneType.INDUSTRY))")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: ["district name"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(before, Districts.Shown(city));
    }

    // ---- AC-28 ----

    [Fact]
    public void AC28_a_whole_number_written_with_a_decimal_point_is_accepted()
    {
        var city = City.Make();
        Districts.Run(city, "AC-28", "print(Administration.create_district(\"Whole\", 3.0, 0, 4.0, 1, ZoneType.INDUSTRY))")
            .ShouldSucceedPrinting("true");

        var whole = Districts.Named(city, "Whole");
        Districts.ShouldBe(whole, "Whole", 3, 4, 0, 1, ZoneType.Industry);
        Assert.Equal(4, Districts.CellsContained(whole));
    }

    /// <summary>A3: -20 and 20 are inside the range; -20.0 too.</summary>
    [Fact]
    public void AC28_A3_the_ends_of_the_range_are_accepted()
    {
        var city = City.Make();
        Districts.Run(city, "A3 ends",
                "print(Administration.create_district(\"West\", -20, -20.0, -20, 20, ZoneType.INDUSTRY))",
                "print(Administration.create_district(\"East\", 20, 20, 20.0, -20, ZoneType.INDUSTRY))")
            .ShouldSucceedPrinting("true", "true");

        Districts.ShouldBe(Districts.Named(city, "West"), "West", -20, -20, -20, 20, ZoneType.Industry);
        Districts.ShouldBe(Districts.Named(city, "East"), "East", 20, 20, -20, 20, ZoneType.Industry);
    }
}

/// <summary>
/// Spec 033 contract: <see cref="AdministrationState"/> from C#, "same rules and results as the script methods; a bad
/// argument throws ArgumentException (or a subclass) and changes nothing".
/// </summary>
public class AdministrationStateContractTests
{
    [Fact]
    public void AC4_CreateDistrict_from_CSharp_gives_the_same_district_as_the_script()
    {
        var city = new CityState();

        Assert.True(city.Administration.CreateDistrict("Centro", 2, 2, -2, -2, ZoneType.Housing));
        Districts.ShouldBe(Districts.Named(city, "Centro"), "Centro", -2, 2, -2, 2, ZoneType.Housing);
    }

    [Fact]
    public void AC7_AC8_CreateDistrict_returns_false_for_a_taken_name_or_a_shared_cell()
    {
        var city = new CityState();
        Assert.True(city.Administration.CreateDistrict("Centro", -2, -2, 2, 2, ZoneType.Housing));

        Assert.False(city.Administration.CreateDistrict("Centro", 10, 10, 11, 11, ZoneType.Industry));
        Assert.False(city.Administration.CreateDistrict("Edge", 2, 2, 4, 4, ZoneType.Industry));
        Assert.True(city.Administration.CreateDistrict("Next", 3, -2, 4, 2, ZoneType.Industry));
        Assert.Equal(["Centro", "Next"], city.Administration.Districts.Select(district => district.Name).ToArray());
    }

    [Fact]
    public void AC10_SetZones_from_CSharp()
    {
        var city = new CityState();
        Assert.True(city.Administration.CreateDistrict("Centro", -2, -2, 2, 2, ZoneType.Housing));

        Assert.True(city.Administration.SetZones("Centro", ZoneType.Industry, ZoneType.Commercial, ZoneType.Industry));
        Assert.False(city.Administration.SetZones("Nowhere", ZoneType.Industry));
        Districts.ShouldBe(Districts.Named(city, "Centro"), "Centro", -2, 2, -2, 2, ZoneType.Commercial, ZoneType.Industry);
    }

    public static TheoryData<string, Action<AdministrationState>> BadCalls => new()
    {
        { "empty name", state => state.CreateDistrict("", 0, 0, 0, 0, ZoneType.Housing) },
        { "spaces name", state => state.CreateDistrict("  ", 0, 0, 0, 0, ZoneType.Housing) },
        { "null name", state => state.CreateDistrict(null!, 0, 0, 0, 0, ZoneType.Housing) },
        { "x1 21", state => state.CreateDistrict("A", 21, 0, 0, 0, ZoneType.Housing) },
        { "z2 -21", state => state.CreateDistrict("A", 0, 0, 0, -21, ZoneType.Housing) },
        { "no zone", state => state.CreateDistrict("A", 0, 0, 0, 0) },
        { "null zones", state => state.CreateDistrict("A", 0, 0, 0, 0, null!) },
        { "undefined zone", state => state.CreateDistrict("A", 0, 0, 0, 0, (ZoneType)7) },
        { "SetZones empty name", state => state.SetZones("", ZoneType.Housing) },
        { "SetZones null name", state => state.SetZones(null!, ZoneType.Housing) },
        { "SetZones no zone", state => state.SetZones("Centro") },
        { "SetZones undefined zone", state => state.SetZones("Centro", (ZoneType)(-1)) },
    };

    [Theory]
    [MemberData(nameof(BadCalls))]
    public void AC9_a_bad_argument_from_CSharp_throws_ArgumentException_and_changes_nothing(string what, Action<AdministrationState> call)
    {
        var city = new CityState();
        Assert.True(city.Administration.CreateDistrict("Centro", -2, -2, 2, 2, ZoneType.Housing));
        var before = Districts.Shown(city);

        var thrown = Record.Exception(() => call(city.Administration));

        Assert.True(thrown is ArgumentException, $"{what}: expected an ArgumentException, got {thrown?.GetType().Name ?? "nothing"}.");
        Assert.Equal(before, Districts.Shown(city));
    }

    /// <summary>Districts is read-only: a host cannot add to it through IList.</summary>
    [Fact]
    public void AC4_Districts_cannot_be_changed_through_the_list()
    {
        var city = new CityState();
        Assert.True(city.Administration.CreateDistrict("Centro", -2, -2, 2, 2, ZoneType.Housing));

        if (city.Administration.Districts is ICollection<District> list)
        {
            Assert.True(list.IsReadOnly, "CityState.Administration.Districts can be changed through ICollection<District>.");
        }

        if (city.Administration.Districts[0].Zones is ICollection<ZoneType> zones)
        {
            Assert.True(zones.IsReadOnly, "District.Zones can be changed through ICollection<ZoneType>.");
        }
    }
}

/// <summary>Spec 033 AC-25: the descriptions of table D4.</summary>
public class AdministrationDescriptionTests
{
    public static readonly (string Module, string Member, string Text)[] ModuleTexts =
    [
        ("Administration", "", "The city's administration. For now it divides the city into districts and sets which buildings each one allows."),
        ("Administration", "district_count", "How many districts the city has."),
        ("Administration", "create_district", "Creates a district called name on cells (x1, z1) to (x2, z2) for the zones given. False if the name or area is taken."),
        ("Administration", "set_zones", "Changes the building types the district called name allows. Buildings already there stay. False if no such district."),
        // Restated by spec 056 (D2): the fourth member of Administration.
        ("Administration", "houses_in_range", "How many houses stand within radius cells of the grid cell (x, z), served or not."),
    ];

    public static readonly (string Enum, string Member, string Text)[] EnumTexts =
    [
        ("ZoneType", "", "The kinds of building a district can allow. Use them with Administration.create_district and Administration.set_zones."),
        ("ZoneType", "HOUSING", "Houses, where people live."),
        ("ZoneType", "COMMERCIAL", "Commercial buildings: the shops."),
        ("ZoneType", "INDUSTRY", "Industry buildings: workshops that make goods."),
    ];

    public static TheoryData<string, string, string> ModuleRows()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var (module, member, text) in ModuleTexts)
        {
            data.Add(module, member, text);
        }

        return data;
    }

    public static TheoryData<string, string, string> EnumRows()
    {
        var data = new TheoryData<string, string, string>();
        foreach (var (name, member, text) in EnumTexts)
        {
            data.Add(name, member, text);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ModuleRows))]
    public void AC25_CityModules_Describe_returns_the_D4_text(string module, string member, string text)
        => Assert.Equal(text, member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member));

    [Theory]
    [MemberData(nameof(EnumRows))]
    public void AC25_BuiltinEnums_Describe_returns_the_D4_text(string name, string member, string text)
        => Assert.Equal(text, member == "" ? BuiltinEnums.Describe(name) : BuiltinEnums.Describe(name, member));

    /// <summary>Spec 009's limit, on the texts the implementation returns.</summary>
    [Fact]
    public void AC25_every_D4_text_is_one_line_of_at_most_120_characters()
    {
        var problems = ModuleTexts.Select(row => (Item1: $"{row.Module}.{row.Member}", Text: row.Member == "" ? CityModules.Describe(row.Module) : CityModules.Describe(row.Module, row.Member)))
            .Concat(EnumTexts.Select(row => (Item1: $"{row.Enum}.{row.Member}", Text: row.Member == "" ? BuiltinEnums.Describe(row.Enum) : BuiltinEnums.Describe(row.Enum, row.Member))))
            .Where(row => row.Text.Length > 120 || row.Text.Contains('\n') || row.Text.Contains('\r'))
            .Select(row => $"{row.Item1}: {row.Text.Length} characters")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    [Theory]
    [InlineData("Administration", "district")]
    [InlineData("Administration", "districts")]
    [InlineData("Administration", "DISTRICT_COUNT")]
    public void AC25_an_unknown_member_of_Administration_throws_ArgumentException(string module, string member)
    {
        // Only meaningful once Administration exists: CityModules.Describe("Administration") must not throw.
        Assert.Equal(ModuleTexts[0].Text, CityModules.Describe(module));
        Assert.ThrowsAny<ArgumentException>(() => CityModules.Describe(module, member));
    }

    [Theory]
    [InlineData("ZoneType", "OFFICES")] // restated by spec 039: OFFICE is a member now
    [InlineData("ZoneType", "HEALTH")]
    [InlineData("ZoneType", "housing")]
    public void AC25_an_unknown_member_of_ZoneType_throws_ArgumentException(string name, string member)
    {
        // Only meaningful once ZoneType exists: BuiltinEnums.Describe("ZoneType") must not throw.
        Assert.Equal(EnumTexts[0].Text, BuiltinEnums.Describe(name));
        Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe(name, member));
    }
}
