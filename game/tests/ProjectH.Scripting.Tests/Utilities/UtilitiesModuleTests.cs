using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Utilities;

// Spec 035 - Utilities: one resource, plants, buying and selling. The Scripting criteria of "Module and enum" (AC-1 to
// AC-3, AC-30), "Methods" (AC-4 to AC-8), the price on buy() of AC-17, the descriptions (AC-24) and the constants
// (AC-25). The month step (AC-9 to AC-18, AC-26, AC-27, AC-31, AC-32, AC-34 to AC-36) is in UtilitiesMonthStepTests.cs,
// where plants stand (AC-19's cell, AC-28, AC-29, E1) in World/UtilityPlantPlacementTests.cs, code assistance (AC-23) in
// CodeAssistance/UtilitiesCodeAssistTests.cs and the game (AC-19 to AC-22) in Game/UtilitiesGameTests.cs.
// AC-33 (storage drawn first) is not tested with this spec: the spec defers it to spec 036 (its AC-19), tested in
// Utilities/StorageMonthStepTests.cs (AC19_...).
//
// As the spec says: "Script examples start with import Utilities (and import Economy where used) and run on a new
// CityState() unless said otherwise." Every run here starts with both imports (UtilitiesScript.Run), so the first line of the
// example is line 3. Message parts are compared ignoring case (spec 001).
//
// Earlier tests restated by this spec (an eighth module, a fourth enum, two Economy variables, two Economy texts, and a
// month step that buys utility):
// - spec 006/007: ModuleDescriptionTests (M1 gains the two prices and Utilities; 60 variables, 18 methods);
// - spec 009: DescriptionsTests.TableD (the F5 rows; income and expenses changed), Assist.ModuleNames, SuggestionsTests'
//   module and enum sets;
// - spec 020: BuiltinEnumsListTests (All lists SurplusMode fourth);
// - spec 021: EnumCodeAssistTests' enum sets;
// - spec 033: AdministrationModuleAndEnumTests.AC1/AC2 and AdministrationCodeAssistTests (the module and enum lists);
// - spec 053: StreetsTests.AC15 (CityModules.All lists eight modules);
// - specs 016, 018, 019, 023 (AC-18): every CitySimulation.Step of CitySimulationTests, CitySimulationVerifyTests,
//   HealthQueueTests, PopulationGrowthTests and DemandEasesTests now has Utilities.Ordered set to the city's consumption
//   first (Support/Utility.cs), so no city is short and none pays a cover;
// - the Godot checks listed in Game/UtilitiesGameTests.cs.

/// <summary>Helpers shared by the spec 035 tests.</summary>
internal static class UtilitiesScript
{
    /// <summary>"Script examples start with import Utilities (and import Economy where used)": both, always.</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Utilities", "import Economy", .. lines]), City.Options(city), $"035 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the two imports.</summary>
    public static int Line(int n) => n + 2;

    /// <summary>The members of AC-1, in order.</summary>
    public static readonly string[] Variables =
    [
        "consumption", "production", "imported", "exported", "wasted", "shortage", "supply", "essential_supply", "self_supplied",
        "ordered", "plant_count", "plant_cost", "surplus_mode", "export_revenue",
        "storage_count", "storage_capacity", "stored", "drawn", "storage_cost", // changed by spec 036 (A1, AC-1): the five storage variables after export_revenue
    ];

    /// <summary>Restated by spec 056 (A1, AC-19): build_plant takes an optional cell, x? and z?.
    /// Changed by spec 036 (A2, AC-1): build_storage(x?, z?) and remove_storage() follow.</summary>
    public static readonly string[] Methods = ["build_plant(x?, z?)", "remove_plant()", "buy(amount)", "set_surplus(mode)", "build_storage(x?, z?)", "remove_storage()"];

    /// <summary>The message list of A3 for set_surplus. Changed by spec 036 (A4, AC-2): STORE is listed too.</summary>
    public const string SurplusList = "SurplusMode.WASTE, SurplusMode.SELL or SurplusMode.STORE";
}

/// <summary>Spec 035 AC-1 to AC-3 and AC-30: the module and the enum.</summary>
public class UtilitiesModuleAndEnumTests
{
    // ---- AC-1 ----

    /// <summary>Restated by spec 037 (B1): Telecom comes ninth, after Utilities. Restated by spec 039 (A1): Offices tenth. Restated by spec 040 (A1): Security eleventh. Restated by spec 041 (A1): Emergency twelfth. Restated by spec 043 (B1): Education thirteenth.</summary>
    [Fact]
    public void AC1_CityModules_All_lists_the_seven_modules_as_before_then_Utilities()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 045 (B1): Transport fourteenth; restated by spec 046 (B1): Leisure fifteenth; restated by spec 047 (A1): Environment sixteenth; restated by spec 048 (A1): Tourism seventeenth; restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    /// <summary>Changed by spec 036 (AC-1): 19 variables, the five storage variables last (the test was named ..._the_14_variables_...).</summary>
    [Fact]
    public void AC1_Utilities_has_the_19_variables_in_order()
    {
        var utilities = CityModules.All.SingleOrDefault(module => module.Name == "Utilities");
        Assert.True(utilities is not null, "CityModules.All has no module Utilities.");

        Assert.Equal(UtilitiesScript.Variables, utilities.Variables.ToArray());
    }

    /// <summary>Changed by spec 036 (AC-1): six methods, build_storage and remove_storage last (the test was named ..._the_four_methods_...).</summary>
    [Fact]
    public void AC1_Utilities_has_the_six_methods_with_their_parameters()
    {
        var utilities = CityModules.All.SingleOrDefault(module => module.Name == "Utilities");
        Assert.True(utilities is not null, "CityModules.All has no module Utilities.");

        Assert.Equal(
            UtilitiesScript.Methods,
            utilities.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());
    }

    [Fact]
    public void AC1_Economy_variables_end_with_maintenance_cost_then_the_two_utility_prices()
    {
        var economy = CityModules.All.Single(module => module.Name == "Economy");

        // Restated by spec 050 (AC-1): the three export prices follow the two utility prices. Restated by spec 068 (A5): and
        // debt_months and debt_limit follow them.
        Assert.Equal(["maintenance_cost", "utility_import_price", "utility_export_price"], economy.Variables.SkipLast(5).TakeLast(3).ToArray());
        Assert.Equal(17, economy.Variables.Count); // restated by spec 039 (D1): office_tax_rate; restated by spec 050 (AC-1): 15; restated by spec 068 (A5): 17
    }

    // ---- AC-2 ----

    /// <summary>Restated by spec 043 (A1): EducationLevel comes fifth, after SurplusMode, so SurplusMode is the fourth, no longer the last.
    /// Changed by spec 036 (A4, AC-2): SurplusMode is WASTE, SELL, STORE (the test was named ..._SurplusMode_WASTE_SELL).</summary>
    [Fact]
    public void AC2_BuiltinEnums_All_ends_with_SurplusMode_WASTE_SELL_STORE()
    {
        var all = BuiltinEnums.All;

        Assert.Equal(["TaxType", "ServiceType", "ZoneType", "SurplusMode", "EducationLevel", "TransportMode", "LeisureType", "IndustryTier", "WorldEconomy"], all.Select(info => info.Name).ToArray()); // restated by spec 050 (A1, Contract): IndustryTier last; // restated by spec 045 (B2): TransportMode sixth; restated by spec 046 (B2): LeisureType seventh; restated by spec 051 (A2): and WorldEconomy
        Assert.Equal(["WASTE", "SELL", "STORE"], all[3].Members.ToArray()); // changed by spec 036 (A4)
    }

    [Fact]
    public void AC2_B2_there_is_no_PlantType_enum()
    {
        // Only meaningful once SurplusMode exists.
        Assert.Contains(BuiltinEnums.All, info => info.Name == "SurplusMode");

        Assert.DoesNotContain(BuiltinEnums.All, info => info.Name.Contains("Plant", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void AC2_print_SurplusMode_SELL_without_any_import_prints_SurplusMode_SELL()
        => Script.Run(Script.Listing("print(SurplusMode.SELL)"), label: "035 AC-2 print")
            .ShouldSucceedPrinting("SurplusMode.SELL");

    /// <summary>B1 "prints as written", in a class file and with a city too, without an import.</summary>
    [Fact]
    public void AC2_B1_both_members_print_as_written_in_a_class_file_too()
        => Project.Run(
                [
                    Project.MainFile(Script.Listing("import Plant", "Plant.show()")),
                    Project.File("Plant.ai", Script.Listing(
                        "class Plant:",
                        "    function show():",
                        "        print(SurplusMode.WASTE, SurplusMode.SELL)")),
                ],
                City.Options(City.Make()),
                "035 B1 class file")
            .ShouldSucceedPrinting("SurplusMode.WASTE SurplusMode.SELL");

    /// <summary>B1 "equals only itself".</summary>
    [Fact]
    public void AC2_B1_a_SurplusMode_value_equals_only_itself()
        => Script.Run(Script.Listing(
                    "print(SurplusMode.SELL == SurplusMode.SELL)",
                    "print(SurplusMode.SELL == SurplusMode.WASTE)",
                    "print(SurplusMode.WASTE == ZoneType.HOUSING)",
                    "print(SurplusMode.SELL == \"SurplusMode.SELL\")",
                    "print(SurplusMode.WASTE != SurplusMode.SELL)"),
                label: "035 B1 equality")
            .ShouldSucceedPrinting("true", "false", "false", "false", "true");

    /// <summary>
    /// Changed by spec 036 (A4, AC-2): SurplusMode.STORE is a member now (print(SurplusMode.STORE) prints it, see
    /// StorageModuleTests), so an unknown member stands in for it, SurplusMode.KEEP, and the error lists the three members
    /// (the test was named AC2_B2_SurplusMode_STORE_gives_the_same_kind_of_error_as_TaxType_HOUSE_listing_the_two_members).
    /// </summary>
    [Fact]
    public void AC2_B2_SurplusMode_KEEP_gives_the_same_kind_of_error_as_TaxType_HOUSE_listing_the_three_members()
    {
        var tax = Script.Run(Script.Listing("print(TaxType.HOUSE)"), label: "035 AC-2 TaxType.HOUSE");
        Assert.False(tax.Result?.Success ?? true, "Setup: print(TaxType.HOUSE) succeeded.");

        var outcome = Script.Run(Script.Listing("print(SurplusMode.KEEP)"), label: "035 AC-2 SurplusMode.KEEP")
            .ShouldFail(tax.Result!.Error!.Kind, line: 1, column: 19, ["SurplusMode.WASTE", "SurplusMode.SELL", "SurplusMode.STORE"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    /// <summary>Changed by spec 036 (A4): the error lists the three members (the test was named ..._listing_the_two).</summary>
    [Theory]
    [InlineData("print(SurplusMode.sell)")]
    [InlineData("print(SurplusMode.EXPORT)")]
    public void AC2_B1_other_members_are_errors_listing_the_three(string line)
        => Script.Run(Script.Listing(line), label: $"035 B1 {line}")
            .ShouldFail(ScriptErrorKind.Runtime, line: 1, column: 19, ["SurplusMode.WASTE", "SurplusMode.SELL", "SurplusMode.STORE"], prints: []);

    [Fact]
    public void AC2_import_SurplusMode_is_a_parse_error_like_import_TaxType()
    {
        var tax = Script.Run(Script.Listing("import TaxType"), label: "035 AC-2 import TaxType");
        Assert.Equal(ScriptErrorKind.Parse, tax.Result?.Error?.Kind);

        Script.Run(Script.Listing("import SurplusMode"), label: "035 AC-2 import SurplusMode")
            .ShouldFail(ScriptErrorKind.Parse, line: 1, column: tax.Result!.Error!.Column, ["SurplusMode", "needs no import"], prints: []);
    }

    [Fact]
    public void AC2_var_SurplusMode_gives_the_same_kind_of_error_as_var_TaxType()
    {
        var tax = Script.Run(Script.Listing("var TaxType = 1"), label: "035 AC-2 var TaxType");
        Assert.False(tax.Result?.Success ?? true, "Setup: var TaxType = 1 succeeded.");

        Script.Run(Script.Listing("var SurplusMode = 1"), label: "035 AC-2 var SurplusMode")
            .ShouldFail(tax.Result!.Error!.Kind, line: 1, column: tax.Result.Error.Column, ["SurplusMode", "built-in"], prints: []);
    }

    /// <summary>B1 "the name is reserved", with spec 020 N5: a new file cannot be named after the enum, in any case.</summary>
    [Theory]
    [InlineData("SurplusMode")]
    [InlineData("surplus mode")]
    [InlineData("surplusmode.ai")]
    public void AC2_B1_NameNewFile_refuses_SurplusMode_in_any_case_as_built_in(string typed)
    {
        var result = ProjectFiles.NameNewFile(typed, ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, $"NameNewFile(\"{typed}\") accepted the name of the built-in enum SurplusMode.");
        Assert.Contains("SurplusMode", result.Problem ?? "", StringComparison.Ordinal);
        Assert.Contains("built-in", result.Problem ?? "", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A1 / spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_A1_NameNewFile_refuses_Utilities_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("utilities", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"utilities\") accepted the name of the built-in module Utilities.");
        Assert.Contains("Utilities", result.Problem ?? "", StringComparison.Ordinal);
    }

    // ---- AC-3 ----

    [Fact]
    public void AC3_on_a_new_city_the_five_values_print_0_0_0_2000_SurplusMode_WASTE()
        => UtilitiesScript.Run(City.Make(), "AC-3",
                "print(Utilities.consumption, Utilities.supply, Utilities.plant_count, Utilities.plant_cost, Utilities.surplus_mode)",
                "print(Utilities.surplus_mode == SurplusMode.WASTE)")
            .ShouldSucceedPrinting("0 0 0 2000 SurplusMode.WASTE", "true");

    /// <summary>A2: "All are 0 in a new CityState, except surplus_mode, which is SurplusMode.WASTE, and plant_cost" (and self_supplied, false).</summary>
    [Fact]
    public void AC3_A2_ReadText_of_every_variable_of_a_new_city()
    {
        var city = new CityState();
        var expected = UtilitiesScript.Variables.ToDictionary(
            name => name,
            name => name switch
            {
                "plant_cost" => "2000",
                "storage_cost" => "1500", // changed by spec 036 (A1): storage_cost is the constant StorageCost
                "surplus_mode" => "SurplusMode.WASTE",
                "self_supplied" => "false",
                _ => "0",
            });

        var problems = new List<string>();
        foreach (var (name, text) in expected)
        {
            string actual;
            try
            {
                actual = CityModules.ReadText(city, "Utilities", name);
            }
            catch (Exception exception)
            {
                actual = $"{exception.GetType().Name}: {exception.Message}";
            }

            if (actual != text)
            {
                problems.Add($"ReadText(new CityState(), \"Utilities\", \"{name}\"): expected \"{text}\", got \"{actual}\".");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC3_A2_a_new_CityState_has_every_utility_value_0_SurplusMode_Waste_and_prices_0()
    {
        var city = new CityState();
        var utilities = city.Utilities;

        Assert.Equal(0, utilities.PlantCount);
        Assert.Equal(new double[10],
            new[] { utilities.Consumption, utilities.Production, utilities.Imported, utilities.Exported, utilities.Wasted, utilities.Shortage,
                utilities.Supply, utilities.EssentialSupply, utilities.Ordered, utilities.ExportRevenue });
        Assert.Equal(SurplusMode.Waste, utilities.SurplusMode);
        Assert.False(utilities.SelfSupplied);
        Assert.Equal(0, city.Economy.UtilityImportPrice);
        Assert.Equal(0, city.Economy.UtilityExportPrice);
        // And the script sees the module (the contract alone does not make it).
        Assert.Equal("0", CityModules.ReadText(city, "Utilities", "ordered"));
    }

    [Theory]
    [InlineData("Utilities.supply = 5", "supply")]
    [InlineData("Economy.utility_import_price = 1", "utility_import_price")]
    [InlineData("Utilities.plant_count = 3", "plant_count")]
    [InlineData("Utilities.surplus_mode = SurplusMode.SELL", "surplus_mode")]
    [InlineData("Economy.utility_export_price = 1", "utility_export_price")]
    public void AC3_assigning_a_variable_is_a_runtime_error_naming_it_read_only(string line, string name)
    {
        var city = City.Make(city => city.Economy.UtilityImportPrice = 15);
        var outcome = UtilitiesScript.Run(city, $"AC-3 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: UtilitiesScript.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(0, city.Utilities.Supply);
        Assert.Equal(0, city.Utilities.PlantCount);
        Assert.Equal(SurplusMode.Waste, city.Utilities.SurplusMode);
        Assert.Equal(15, city.Economy.UtilityImportPrice);
    }

    [Fact]
    public void AC3_without_import_Utilities_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "035 AC-3 Housing");
        var utilities = Script.Run(Script.Listing("print(Utilities.building_count)"), City.Options(City.Make()), "035 AC-3 Utilities");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(utilities.Result?.Success ?? true, "Utilities without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = utilities.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expected.Message.Replace("Housing", "Utilities", StringComparison.Ordinal), actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same line reads the value.</summary>
    [Fact]
    public void AC3_with_import_Utilities_the_module_is_read()
        => Script.Run(Script.Listing("import Utilities", "print(Utilities.plant_count)"), City.Options(City.Make()), "035 AC-3 with import")
            .ShouldSucceedPrinting("0");

    // ---- AC-30 ----

    [Fact]
    public void AC30_on_a_new_city_self_supplied_prints_false()
        => UtilitiesScript.Run(City.Make(), "AC-30", "print(Utilities.self_supplied)").ShouldSucceedPrinting("false");

    [Fact]
    public void AC30_assigning_self_supplied_is_a_runtime_error_naming_it_read_only()
    {
        var city = City.Make();
        var outcome = UtilitiesScript.Run(city, "AC-30 read-only", "Utilities.self_supplied = true")
            .ShouldFail(ScriptErrorKind.Runtime, line: UtilitiesScript.Line(1), messageContains: ["self_supplied", "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
        Assert.False(city.Utilities.SelfSupplied);
    }

    /// <summary>The value a host sets is the value a script reads (A4), for the bool and the enum too.</summary>
    [Fact]
    public void AC30_A4_scripts_read_the_values_the_host_set()
    {
        var city = City.Make(city =>
        {
            city.Utilities.SelfSupplied = true;
            city.Utilities.SurplusMode = SurplusMode.Sell;
            city.Utilities.PlantCount = 3;
            city.Utilities.Ordered = 12.5;
            city.Utilities.EssentialSupply = 40;
            city.Economy.UtilityImportPrice = 15;
            city.Economy.UtilityExportPrice = 5;
        });

        UtilitiesScript.Run(city, "A4 host values",
                "print(Utilities.self_supplied, Utilities.surplus_mode, Utilities.plant_count, Utilities.ordered, Utilities.essential_supply)",
                "print(Utilities.surplus_mode == SurplusMode.SELL)",
                "print(Economy.utility_import_price, Economy.utility_export_price)")
            .ShouldSucceedPrinting("true SurplusMode.SELL 3 12.5 40", "true", "15 5");
    }
}

/// <summary>Spec 035 AC-4 to AC-8, and the price on buy() of AC-17.</summary>
public class UtilitiesMethodsTests
{
    // ---- AC-4 ----

    [Fact]
    public void AC4_with_budget_5000_build_plant_returns_true_plant_count_1_budget_3000()
    {
        var city = City.Make(city => city.Economy.Budget = 5000);
        UtilitiesScript.Run(city, "AC-4", "print(Utilities.build_plant())", "print(Utilities.plant_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 3000");

        Assert.Equal(1, city.Utilities.PlantCount);
        Assert.Equal(3000, city.Economy.Budget);
    }

    [Fact]
    public void AC4_with_budget_1999_build_plant_returns_false_and_changes_nothing()
    {
        var city = City.Make(city => city.Economy.Budget = 1999);
        UtilitiesScript.Run(city, "AC-4 1999", "print(Utilities.build_plant())", "print(Utilities.plant_count, Economy.budget)")
            .ShouldSucceedPrinting("false", "0 1999");

        Assert.Equal(0, city.Utilities.PlantCount);
        Assert.Equal(1999, city.Economy.Budget);
        Assert.False(city.Utilities.SelfSupplied);
    }

    /// <summary>A3 "when Economy.budget ≥ plant_cost": exactly the cost is enough.</summary>
    [Fact]
    public void AC4_A3_a_budget_of_exactly_2000_builds_a_plant_and_leaves_0()
    {
        var city = City.Make(city => city.Economy.Budget = 2000);
        UtilitiesScript.Run(city, "A3 2000", "print(Utilities.build_plant(), Utilities.build_plant())").ShouldSucceedPrinting("true false");

        Assert.Equal(1, city.Utilities.PlantCount);
        Assert.Equal(0, city.Economy.Budget);
    }

    // Restated by spec 056 (A3, AC-7): build_plant(1) is no longer the error of Housing.expand(1); it names the optional
    // cell. See AC4_spec056_build_plant_with_one_value_names_the_optional_cell below.
    [Theory]
    [InlineData("Utilities.remove_plant(\"x\")", "Housing.contract(\"x\")", "remove_plant", "contract")]
    public void AC4_a_wrong_number_of_arguments_gives_the_error_any_module_method_gives_and_changes_nothing(
        string call, string housingCall, string method, string housingMethod)
    {
        // The same program shape (two imports, then the call on line 3), with Housing in place of Utilities.
        var housing = Script.Run(
            Script.Listing("import Housing", "import Economy", housingCall),
            City.Options(City.Make(city => { city.Economy.Budget = 5000; city.Housing.BuildingCount = 2; })),
            $"035 AC-4 {housingCall}");
        Assert.False(housing.Result?.Success ?? true, $"Setup: {housingCall} succeeded.");
        var expected = housing.Result!.Error!;
        Assert.Equal(UtilitiesScript.Line(1), expected.Line);

        var city = City.Make(city =>
        {
            city.Economy.Budget = 5000;
            city.Utilities.PlantCount = 2;
        });
        var outcome = UtilitiesScript.Run(city, $"AC-4 {call}", call)
            .ShouldFail(expected.Kind, line: expected.Line, prints: []);
        var actual = outcome.Result!.Error!;
        Assert.Contains(method, actual.Message, StringComparison.Ordinal);
        Assert.Equal(
            expected.Message.Replace("Housing", "Utilities", StringComparison.Ordinal).Replace(housingMethod, method, StringComparison.Ordinal),
            actual.Message);

        Assert.Equal(2, city.Utilities.PlantCount);
        Assert.Equal(5000, city.Economy.Budget);
    }

    /// <summary>Restated by spec 056 (A3, AC-7): "takes 0 or 2 values (x?, z?)", and nothing changes.</summary>
    [Theory]
    [InlineData("Utilities.build_plant(1)", 1)]
    [InlineData("Utilities.build_plant(1, 2, 3)", 3)]
    public void AC4_spec056_build_plant_with_one_value_or_three_names_the_optional_cell_and_changes_nothing(string call, int given)
    {
        var city = City.Make(city =>
        {
            city.Economy.Budget = 5000;
            city.Utilities.PlantCount = 2;
        });
        var outcome = UtilitiesScript.Run(city, $"AC-4 {call}", call)
            .ShouldFail(ScriptErrorKind.Runtime, line: UtilitiesScript.Line(1), prints: []);
        Assert.Equal($"'build_plant' takes 0 or 2 values (x?, z?), but it was given {given}.", outcome.Result!.Error!.Message);

        Assert.Equal(2, city.Utilities.PlantCount);
        Assert.Equal(5000, city.Economy.Budget);
    }

    // ---- AC-5 ----

    [Fact]
    public void AC5_with_two_plants_and_budget_100_remove_plant_returns_true_plant_count_1_budget_100()
    {
        var city = City.Make(city =>
        {
            city.Utilities.PlantCount = 2;
            city.Economy.Budget = 100;
        });
        UtilitiesScript.Run(city, "AC-5", "print(Utilities.remove_plant())", "print(Utilities.plant_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 100");

        Assert.Equal(1, city.Utilities.PlantCount);
        Assert.Equal(100, city.Economy.Budget);
    }

    [Fact]
    public void AC5_at_0_remove_plant_returns_false()
    {
        var city = City.Make(city => city.Economy.Budget = 100);
        UtilitiesScript.Run(city, "AC-5 at 0", "print(Utilities.remove_plant())", "print(Utilities.plant_count, Economy.budget)")
            .ShouldSucceedPrinting("false", "0 100");

        Assert.Equal(0, city.Utilities.PlantCount);
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_buy_20_then_buy_10_5_with_budget_1000_and_price_15()
    {
        var city = City.Make(city =>
        {
            city.Economy.Budget = 1000;
            city.Economy.UtilityImportPrice = 15;
        });
        UtilitiesScript.Run(city, "AC-6",
                "print(Utilities.buy(20))",
                "print(Utilities.ordered, Economy.budget)",
                "print(Utilities.buy(10.5))",
                "print(Utilities.ordered, Economy.budget)")
            .ShouldSucceedPrinting("true", "20 700", "true", "30.5 542.5");

        Assert.Equal(30.5, city.Utilities.Ordered);
        Assert.Equal(542.5, city.Economy.Budget);
    }

    [Fact]
    public void AC6_with_budget_100_buy_10_costing_150_returns_false_and_changes_nothing()
    {
        var city = City.Make(city =>
        {
            city.Economy.Budget = 100;
            city.Economy.UtilityImportPrice = 15;
            city.Utilities.Ordered = 3;
        });
        UtilitiesScript.Run(city, "AC-6 100", "print(Utilities.buy(10))", "print(Utilities.ordered, Economy.budget)")
            .ShouldSucceedPrinting("false", "3 100");

        Assert.Equal(3, city.Utilities.Ordered);
        Assert.Equal(100, city.Economy.Budget);
    }

    /// <summary>A3 "When Economy.budget ≥ cost": exactly the cost is enough.</summary>
    [Fact]
    public void AC6_A3_a_budget_of_exactly_the_cost_buys()
    {
        var city = City.Make(city =>
        {
            city.Economy.Budget = 150;
            city.Economy.UtilityImportPrice = 15;
        });
        UtilitiesScript.Run(city, "A3 exact", "print(Utilities.buy(10), Utilities.ordered, Economy.budget)").ShouldSucceedPrinting("true 10 0");
    }

    [Theory]
    [InlineData("Utilities.buy(0)")]
    [InlineData("Utilities.buy(-5)")]
    [InlineData("Utilities.buy(\"10\")")]
    [InlineData("Utilities.buy(null)")]
    [InlineData("Utilities.buy(true)")]
    [InlineData("Utilities.buy(SurplusMode.SELL)")]
    public void AC6_a_bad_amount_is_a_runtime_error_containing_greater_than_0_and_changes_nothing(string call)
    {
        var city = City.Make(city =>
        {
            city.Economy.Budget = 1000;
            city.Economy.UtilityImportPrice = 15;
            city.Utilities.Ordered = 4;
        });
        var outcome = UtilitiesScript.Run(city, $"AC-6 {call}", call)
            .ShouldFail(ScriptErrorKind.Runtime, line: UtilitiesScript.Line(1), messageContains: ["greater than 0"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(4, city.Utilities.Ordered);
        Assert.Equal(1000, city.Economy.Budget);
    }

    [Fact]
    public void AC6_buy_without_an_argument_is_the_usual_wrong_number_of_arguments_error()
    {
        var city = City.Make(city => city.Economy.Budget = 1000);
        var outcome = UtilitiesScript.Run(city, "AC-6 buy()", "Utilities.buy()");
        Assert.False(outcome.Result?.Success ?? true, "Utilities.buy() succeeded.");
        Assert.Equal(ScriptErrorKind.Runtime, outcome.Result!.Error!.Kind);
        Assert.Equal(0, city.Utilities.Ordered);
        Assert.Equal(1000, city.Economy.Budget);
        // Only meaningful once buy exists: buy(1) succeeds on the same city.
        UtilitiesScript.Run(city, "AC-6 buy(1)", "print(Utilities.buy(1))").ShouldSucceedPrinting("true");
    }

    [Fact]
    public void AC6_with_price_0_buy_5_returns_true_and_leaves_the_budget_unchanged()
    {
        var city = City.Make(city => city.Economy.Budget = 50);
        UtilitiesScript.Run(city, "AC-6 price 0", "print(Utilities.buy(5))", "print(Utilities.ordered, Economy.budget)")
            .ShouldSucceedPrinting("true", "5 50");
    }

    /// <summary>A3 "fractions allowed": a tiny positive amount is accepted.</summary>
    [Fact]
    public void AC6_A3_a_small_fraction_is_accepted()
    {
        var city = City.Make(city => city.Economy.Budget = 50);
        UtilitiesScript.Run(city, "A3 0.25", "print(Utilities.buy(0.25), Utilities.ordered)").ShouldSucceedPrinting("true 0.25");
    }

    // ---- AC-7 ----

    [Fact]
    public void AC7_set_surplus_SELL_returns_true_and_surplus_mode_prints_SurplusMode_SELL()
    {
        var city = City.Make();
        UtilitiesScript.Run(city, "AC-7", "print(Utilities.set_surplus(SurplusMode.SELL))", "print(Utilities.surplus_mode)")
            .ShouldSucceedPrinting("true", "SurplusMode.SELL");

        Assert.Equal(SurplusMode.Sell, city.Utilities.SurplusMode);
    }

    [Fact]
    public void AC7_set_surplus_WASTE_sets_it_back()
    {
        var city = City.Make(city => city.Utilities.SurplusMode = SurplusMode.Sell);
        UtilitiesScript.Run(city, "AC-7 WASTE", "print(Utilities.set_surplus(SurplusMode.WASTE), Utilities.surplus_mode)")
            .ShouldSucceedPrinting("true SurplusMode.WASTE");

        Assert.Equal(SurplusMode.Waste, city.Utilities.SurplusMode);
    }

    [Theory]
    [InlineData("Utilities.set_surplus(\"sell\")")]
    [InlineData("Utilities.set_surplus(TaxType.HOUSING)")]
    [InlineData("Utilities.set_surplus(1)")]
    [InlineData("Utilities.set_surplus(null)")]
    // Changed by spec 036 (A4): SurplusList names the three members (the test was named ..._listing_the_two_members_...).
    public void AC7_any_other_argument_is_a_runtime_error_listing_the_three_members_and_surplus_mode_is_unchanged(string call)
    {
        var city = City.Make(city => city.Utilities.SurplusMode = SurplusMode.Sell);
        var outcome = UtilitiesScript.Run(city, $"AC-7 {call}", call)
            .ShouldFail(ScriptErrorKind.Runtime, line: UtilitiesScript.Line(1), messageContains: [UtilitiesScript.SurplusList], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(SurplusMode.Sell, city.Utilities.SurplusMode);
    }

    // ---- AC-8 ----

    [Fact]
    public void AC8_a_second_run_on_the_same_city_sees_the_plant_and_the_order_of_the_first()
    {
        var city = City.Make(city =>
        {
            city.Economy.Budget = 5000;
            city.Economy.UtilityImportPrice = 15;
        });
        UtilitiesScript.Run(city, "AC-8 first run", "Utilities.build_plant()", "Utilities.buy(10)").ShouldSucceed();

        UtilitiesScript.Run(city, "AC-8 second run", "print(Utilities.plant_count, Utilities.ordered)").ShouldSucceedPrinting("1 10");
        Assert.Equal(2850, city.Economy.Budget);
    }

    /// <summary>A4 "every file sees them": a class file of the project reads and changes the same values.</summary>
    [Fact]
    public void AC8_A4_a_class_file_sees_the_same_Utilities_values()
    {
        var city = City.Make(city => city.Economy.Budget = 5000);
        Project.Run(
                [
                    Project.MainFile(Script.Listing("import Utilities", "import Grid", "Utilities.buy(4)", "Grid.more()", "print(Utilities.ordered)")),
                    Project.File("Grid.ai", Script.Listing(
                        "import Utilities",
                        "class Grid:",
                        "    function more():",
                        "        print(Utilities.ordered)",
                        "        Utilities.buy(1)")),
                ],
                City.Options(city),
                "035 A4 class file")
            .ShouldSucceedPrinting("4", "5");

        Assert.Equal(5, city.Utilities.Ordered);
    }

    // ---- AC-17 (buy) ----

    [Fact]
    public void AC17_with_UtilityImportPrice_30_set_by_the_host_buy_10_costs_300()
    {
        var city = City.Make(city =>
        {
            city.Economy.Budget = 1000;
            city.Economy.UtilityImportPrice = 30;
        });
        UtilitiesScript.Run(city, "AC-17", "print(Utilities.buy(10))", "print(Economy.budget, Economy.utility_import_price)")
            .ShouldSucceedPrinting("true", "700 30");
    }
}

/// <summary>Spec 035 AC-24: the descriptions of table F5.</summary>
public class UtilitiesDescriptionTests
{
    /// <summary>Table F5 (shortened on 2026-11-27): the Utilities module and its members, and the Economy texts. Plain text.</summary>
    public static readonly (string Module, string Member, string Text)[] ModuleTexts =
    [
        ("Utilities", "", "The city's energy and water as one resource. Buildings use it and plants make it; short of it, the city works less."),
        ("Utilities", "consumption", "Utility the city's buildings used this month, in units."),
        ("Utilities", "production", "Utility the city's plants made this month, in units."),
        ("Utilities", "imported", "Utility bought from outside and used this month, in units, including what was bought by itself before the first plant."),
        ("Utilities", "exported", "Utility sold this month, in units."),
        ("Utilities", "wasted", "Utility left over this month that was neither used, sold nor stored, in units."), // changed by spec 036 (D3)
        ("Utilities", "shortage", "Utility the city needed this month but did not have, in units. 0 when there was enough."),
        ("Utilities", "supply", "Percentage of utility need met this month for all but essential buildings, 0 to 100. Shops and industry work at it."),
        ("Utilities", "essential_supply", "Percentage of utility need met this month for hospitals, fire and police stations, 0 to 100. They are served first."),
        ("Utilities", "self_supplied", "False until the first utility plant is built. Until then, missing utility is bought by itself and paid in expenses."),
        ("Utilities", "ordered", "Utility already bought for the next month, in units."),
        ("Utilities", "plant_count", "Number of utility plants."),
        ("Utilities", "plant_cost", "What one utility plant costs to build."),
        ("Utilities", "surplus_mode", "What happens to utility left over: SurplusMode.WASTE, SurplusMode.SELL or SurplusMode.STORE."), // changed by spec 036 (D3)
        ("Utilities", "export_revenue", "Money made this month by selling utility."),
        ("Utilities", "build_plant", "Builds a plant not next to a house, on grid cell (x, z) if given. Returns false if no cell fits or money is short."), // restated by spec 056 (D2)
        ("Utilities", "remove_plant", "Removes one utility plant. Returns false if there is none."),
        ("Utilities", "buy", "Buys utility at Economy.utility_import_price, paid now, used next month only. Returns false if the budget is too small."),
        ("Utilities", "set_surplus", "Chooses what happens to utility left over: SurplusMode.SELL sells it, STORE keeps it in storage, WASTE lets it go."), // changed by spec 036 (D3)
        ("Economy", "utility_import_price", "Money paid for each unit of utility bought from outside."),
        ("Economy", "utility_export_price", "Money received for each unit of utility sold."),
        ("Economy", "income", "The money that came into the city last month, from taxes, utility sold and tourists."), // restated by spec 048 (D5)
        ("Economy", "expenses", "The money the city spent last month: building upkeep, services, utility bought by itself and marketing campaigns."), // restated by spec 040 (G6): police; restated by spec 041 (G6): fire service; restated by spec 048 (D5)
    ];

    public static readonly (string Enum, string Member, string Text)[] EnumTexts =
    [
        ("SurplusMode", "", "What happens to utility left over each month. Use one with Utilities.set_surplus."),
        ("SurplusMode", "WASTE", "Left-over utility is not used and is lost."),
        ("SurplusMode", "SELL", "Left-over utility is sold at Economy.utility_export_price."),
        ("SurplusMode", "STORE", "Left-over utility is kept in storage as far as it fits; the rest is lost. It is used when the city runs short."), // changed by spec 036 (D3)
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
    public void AC24_CityModules_Describe_returns_the_F5_text(string module, string member, string text)
        => Assert.Equal(text, member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member));

    [Theory]
    [MemberData(nameof(EnumRows))]
    public void AC24_BuiltinEnums_Describe_returns_the_F5_text(string name, string member, string text)
        => Assert.Equal(text, member == "" ? BuiltinEnums.Describe(name) : BuiltinEnums.Describe(name, member));

    /// <summary>Spec 009's limit, on the texts the implementation returns: one line, at most 120 characters.</summary>
    [Fact]
    public void AC24_every_F5_text_is_one_line_of_at_most_120_characters()
    {
        var problems = ModuleTexts.Select(row => (Item1: $"{row.Module}.{row.Member}", Text: row.Member == "" ? CityModules.Describe(row.Module) : CityModules.Describe(row.Module, row.Member)))
            .Concat(EnumTexts.Select(row => (Item1: $"{row.Enum}.{row.Member}", Text: row.Member == "" ? BuiltinEnums.Describe(row.Enum) : BuiltinEnums.Describe(row.Enum, row.Member))))
            .Where(row => row.Text.Length > 120 || row.Text.Contains('\n') || row.Text.Contains('\r'))
            .Select(row => $"{row.Item1}: {row.Text.Length} characters")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    /// <summary>The table itself keeps spec 009's limit, so the texts above can be returned as written.</summary>
    [Fact]
    public void AC24_the_F5_texts_of_the_spec_are_at_most_120_characters()
        => Assert.All(ModuleTexts.Select(row => row.Text).Concat(EnumTexts.Select(row => row.Text)), text => Assert.True(text.Length <= 120, $"{text.Length}: {text}"));

    [Theory]
    [InlineData("Utilities", "plants")]
    [InlineData("Utilities", "SUPPLY")]
    [InlineData("Utilities", "store")]
    public void AC24_an_unknown_member_of_Utilities_throws_ArgumentException(string module, string member)
    {
        // Only meaningful once Utilities exists: CityModules.Describe("Utilities") must not throw.
        Assert.Equal(ModuleTexts[0].Text, CityModules.Describe(module));
        Assert.ThrowsAny<ArgumentException>(() => CityModules.Describe(module, member));
    }

    [Theory]
    [InlineData("SurplusMode", "KEEP")] // changed by spec 036 (A4): STORE is a member now
    [InlineData("SurplusMode", "store")]
    [InlineData("SurplusMode", "sell")]
    public void AC24_an_unknown_member_of_SurplusMode_throws_ArgumentException(string name, string member)
    {
        // Only meaningful once SurplusMode exists.
        Assert.Equal(EnumTexts[0].Text, BuiltinEnums.Describe(name));
        Assert.ThrowsAny<ArgumentException>(() => BuiltinEnums.Describe(name, member));
    }
}

/// <summary>Spec 035 AC-25: Tuning has the constants of table G (with PlantHouseDistance, added to table G by D-116).</summary>
public class UtilitiesTuningTests
{
    public static TheoryData<string, double> TableG() => new()
    {
        { "UtilityPerHouse", 1 },
        { "UtilityPerShop", 3 },
        { "UtilityPerWorkshop", 6 },
        { "UtilityPerHospital", 10 },
        { "UtilityPlantOutput", 20 },
        { "UtilityPlantCost", 2000 },
        { "UtilityPlantUpkeep", 20 },
        { "UtilityImportPrice", 15 },
        { "UtilityExportPrice", 5 },
        { "PlantHouseDistance", 2 },
    };

    /// <summary>Read by name, so the test compiles before the constants exist and names the missing ones.</summary>
    [Theory]
    [MemberData(nameof(TableG))]
    public void AC25_Tuning_has_the_constant_with_the_value_of_table_G(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 035 table G: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 035 table G gives {value}.");
    }

    /// <summary>plant_cost is "constant: UtilityPlantCost", never a value of the city.</summary>
    [Fact]
    public void AC25_A2_plant_cost_reads_the_constant_whatever_the_city()
    {
        var city = City.Make(city =>
        {
            city.Utilities.PlantCount = 7;
            city.Economy.Budget = 1;
            city.Economy.UtilityImportPrice = 99;
        });

        Assert.Equal("2000", CityModules.ReadText(city, "Utilities", "plant_cost"));
    }
}
