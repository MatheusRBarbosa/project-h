using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.IndustryTiers;

// Spec 050, "Code" (AC-1 to AC-4), "Unchanged, descriptions and constants" (AC-16, AC-17), AC-23, the built-in enum
// IndustryTier (A1, "like TaxType", D-067), the readings and totals of A3 to A6 and the Contract. As the spec says: "Script
// examples import the modules they use and run on a new CityState() unless said otherwise." Message parts are compared
// ignoring case (spec 001).
//
// Earlier tests restated by this spec (its note for the qa-agent: "the member lists of CityModules.All for Industry,
// Commercial and Economy; the module offers of code assistance and the Modules panel; and the descriptions of
// Industry.demand, building_count, production, Commercial.stock, Industry.expand and contract, which change to table G4"),
// each marked "restated by spec 050" where it stands:
// - spec 006/007: ModuleDescriptionTests (M1: Industry's eight methods, Commercial's four, Economy's three new variables;
//   157 variables, 82 methods; valid arguments for the new methods);
// - spec 009: DescriptionsTests.TableD (the G4 rows); spec 016: EconomyVariablesTests (D1/D2 rows of Commercial.stock,
//   Industry.demand and production; the members after Commercial. and Industry.); spec 017: BuildCostsTests (Industry.expand's
//   text; the members after Commercial. and Industry.); spec 023: DemandEasesTests.AC9 (Industry.demand's text);
// - spec 006 verify: VerifyGapsTests.M5 (Industry.expand(1) and contract(1) are now the wrong-tier error, not "takes no
//   argument");
// - spec 020/021: BuiltinEnumsTests (All gains IndustryTier last; its N7 rows), the enum lists of AdministrationModuleTests,
//   UtilitiesModuleTests, EducationModuleTests, TransportModuleTests and LeisureModuleTests, and the EnumNames sets of
//   EnumCodeAssistTests, SuggestionsTests and every module's code-assist tests;
// - spec 056: ServicePlacementCodeAssistTests (Industry's expand and contract take an optional tier, not a cell);
// - Support/Utility.Consumption counts the upper-tier workshops (F);
// - the Godot checks listed in Game/IndustryTiersGameTests.cs.

/// <summary>Spec 050 AC-1 to AC-4, AC-16, AC-17, AC-23, A1, A3 to A6 and the Contract.</summary>
public class IndustryTiersModuleTests
{
    private static ModuleInfo Module(string name)
    {
        var module = CityModules.All.SingleOrDefault(candidate => candidate.Name == name);
        Assert.True(module is not null, $"CityModules.All has no module {name}.");
        return module;
    }

    private static string[] MethodsOf(string name)
        => Module(name).Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray();

    /// <summary>The counts and budget a script changes, as one line: "B I H budget".</summary>
    private static string Counts(CityState city)
        => string.Create(CultureInfo.InvariantCulture,
            $"{city.Industry.BuildingCount} {city.Industry.IntermediateBuildingCount} {city.Industry.HighTechBuildingCount} {city.Economy.Budget}");

    // ---- AC-1 ----

    [Fact]
    public void AC1_Industry_keeps_its_variables_and_has_the_eight_methods_in_order()
    {
        var industry = Module("Industry");

        Assert.Equal(["demand", "capacity", "building_count", "production", "jobs", "revenue", "build_cost"], industry.Variables.ToArray());
        Assert.Equal(
            ["expand(tier?)", "contract(tier?)", "buildings(tier)", "workers(tier)", "output(tier)", "exported(tier)", "tier_demand(tier)", "cost(tier)"],
            MethodsOf("Industry"));
    }

    [Fact]
    public void AC1_Commercial_keeps_its_variables_and_has_expand_contract_stock_of_and_sold()
    {
        var commercial = Module("Commercial");

        Assert.Equal(["demand", "capacity", "building_count", "jobs", "revenue", "stock", "build_cost"], commercial.Variables.ToArray());
        Assert.Equal(["expand()", "contract()", "stock_of(tier)", "sold(tier)"], MethodsOf("Commercial"));
    }

    [Fact]
    public void AC1_Economy_lists_its_variables_as_before_then_the_three_export_prices_and_keeps_its_methods()
    {
        var economy = Module("Economy");

        Assert.Equal(
            ["budget", "income", "expenses", "profit", "housing_tax_rate", "commercial_tax_rate", "industry_tax_rate", "office_tax_rate",
                "tax_revenue", "maintenance_cost", "utility_import_price", "utility_export_price",
                "basic_export_price", "intermediate_export_price", "high_tech_export_price",
                "debt_months", "debt_limit"], // restated by spec 068 (A5, AC-10): the two deep-debt variables last
            economy.Variables.ToArray());
        Assert.Equal(["set_tax_rate(module, rate)", "set_budget(module, amount)"], MethodsOf("Economy"));
    }

    /// <summary>G3: "The panel and code assistance name the parameter tier"; it is optional on expand and contract only.</summary>
    [Fact]
    public void AC1_G3_the_tier_parameter_is_optional_on_expand_and_contract_and_required_on_every_reading()
    {
        var optional = CityModules.All
            .Where(module => module.Name is "Industry" or "Commercial")
            .SelectMany(module => module.Methods.Where(method => method.Parameters.Contains("tier?")).Select(method => $"{module.Name}.{method.Name}"))
            .ToArray();

        Assert.Equal(["Industry.expand", "Industry.contract"], optional);
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_expand_without_a_tier_builds_basic_then_HIGH_TECH_then_contract_of_an_absent_tier_is_false_and_contract_removes_basic()
    {
        var city = City.Make(c => c.Economy.Budget = 10000);

        Tiers.Run(city, "AC-2",
                "print(Industry.expand())",
                "print(Industry.buildings(IndustryTier.BASIC), Industry.building_count, Economy.budget)",
                "print(Industry.expand(IndustryTier.HIGH_TECH))",
                "print(Industry.buildings(IndustryTier.HIGH_TECH), Industry.building_count, Economy.budget)",
                "print(Industry.contract(IndustryTier.INTERMEDIATE))",
                "print(Industry.building_count, Economy.budget)",
                "print(Industry.contract())",
                "print(Industry.buildings(IndustryTier.BASIC), Industry.buildings(IndustryTier.HIGH_TECH), Industry.building_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 1 8500", "true", "1 2 5500", "false", "2 5500", "true", "0 1 1 5500");

        Assert.Equal("0 0 1 5500", Counts(city));
    }

    /// <summary>A2: expand(tier) builds one workshop of that tier at its tier's cost; contract(tier) removes one, no refund.</summary>
    [Fact]
    public void AC2_A2_expand_and_contract_of_each_tier_change_only_that_tiers_count()
    {
        var city = City.Make(c => c.Economy.Budget = 10000);

        Tiers.Run(city, "A2 each tier",
                "print(Industry.expand(IndustryTier.BASIC), Industry.expand(IndustryTier.INTERMEDIATE), Industry.expand(IndustryTier.HIGH_TECH))",
                "print(Industry.buildings(IndustryTier.BASIC), Industry.buildings(IndustryTier.INTERMEDIATE), Industry.buildings(IndustryTier.HIGH_TECH), Economy.budget)",
                "print(Industry.contract(IndustryTier.HIGH_TECH), Industry.contract(IndustryTier.HIGH_TECH))",
                "print(Industry.contract(IndustryTier.INTERMEDIATE), Industry.contract(IndustryTier.BASIC))",
                "print(Industry.building_count, Economy.budget)")
            .ShouldSucceedPrinting("true true true", "1 1 1 3250", "true false", "true true", "0 3250");

        Assert.Equal("0 0 0 3250", Counts(city));
    }

    /// <summary>A2: "Without an argument both act on the basic tier": contract() is false while only upper-tier workshops stand.</summary>
    [Fact]
    public void AC2_A2_contract_without_a_tier_does_not_remove_an_upper_tier_workshop()
    {
        var city = City.Make(c =>
        {
            c.Industry.IntermediateBuildingCount = 1;
            c.Industry.HighTechBuildingCount = 1;
        });

        Tiers.Run(city, "A2 contract() with upper tiers only", "print(Industry.contract(), Industry.building_count)")
            .ShouldSucceedPrinting("false 2");

        Assert.Equal("0 1 1 0", Counts(city));
    }

    /// <summary>A2: "with today's money rules": a tier whose cost is above the budget builds nothing.</summary>
    [Fact]
    public void AC2_A2_expand_HIGH_TECH_with_2999_returns_false_and_changes_nothing()
    {
        var city = City.Make(c => c.Economy.Budget = 2999);

        Tiers.Run(city, "A2 HIGH_TECH 2999", "print(Industry.expand(IndustryTier.HIGH_TECH))").ShouldSucceedPrinting("false");

        Assert.Equal("0 0 0 2999", Counts(city));
    }

    // ---- AC-3 ----

    public static TheoryData<string> WrongTierCalls() => new()
    {
        "Industry.expand(2)",
        "Industry.expand(TaxType.INDUSTRY)",
        "Industry.buildings()",
        // A2, A3: "An argument that is not an IndustryTier is a Runtime error ... (same error otherwise)", for every method.
        "Industry.contract(2)",
        "Industry.contract(\"BASIC\")",
        "Industry.expand(\"HIGH_TECH\")",
        "Industry.expand(EducationLevel.BASIC)",
        "Industry.buildings(1)",
        "Industry.workers(LeisureType.PARK)",
        "Industry.output(true)",
        "Industry.exported(null)",
        "Industry.tier_demand(ZoneType.INDUSTRY)",
        "Industry.cost(0)",
        "Commercial.stock_of(\"INTERMEDIATE\")",
        "Commercial.sold(TaxType.COMMERCIAL)",
        // G3: "A reading called with no argument is the wrong-argument-count Runtime error, and its message lists BASIC,
        // INTERMEDIATE and HIGH_TECH (AC-3)."
        "Industry.workers()",
        "Industry.output()",
        "Industry.exported()",
        "Industry.tier_demand()",
        "Commercial.stock_of()",
        "Commercial.sold()",
    };

    [Theory]
    [MemberData(nameof(WrongTierCalls))]
    public void AC3_a_call_without_an_IndustryTier_is_a_runtime_error_listing_the_three_tiers_and_changes_nothing(string call)
    {
        var city = City.Make(c =>
        {
            c.Economy.Budget = 10000;
            c.Industry.BuildingCount = 1;
            c.Industry.IntermediateBuildingCount = 1;
            c.Industry.HighTechBuildingCount = 1;
        });

        var outcome = Tiers.Run(city, $"AC-3 {call}", call)
            .ShouldFail(ScriptErrorKind.Runtime, line: Tiers.Line(1), messageContains: Tiers.Members, prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("1 1 1 10000", Counts(city));
    }

    /// <summary>A2: "a Runtime error at the method name", as every module method's errors (spec 006 M5: column of the name).</summary>
    [Theory]
    [InlineData("Industry.expand(2)", 10)]
    [InlineData("Industry.contract(TaxType.INDUSTRY)", 10)]
    [InlineData("Industry.buildings()", 10)]
    [InlineData("Industry.tier_demand(1)", 10)]
    [InlineData("Commercial.stock_of(1)", 12)]
    [InlineData("Commercial.sold()", 12)]
    public void AC3_A2_the_error_points_at_the_method_name(string call, int column)
        => Tiers.Run(new CityState(), $"AC-3 column {call}", call)
            .ShouldFail(ScriptErrorKind.Runtime, line: Tiers.Line(1), column: column, messageContains: Tiers.Members, prints: []);

    /// <summary>A2: a tier given to expand with one argument too many is a runtime error too, and builds nothing.</summary>
    [Theory]
    [InlineData("Industry.expand(IndustryTier.BASIC, 1)")]
    [InlineData("Industry.contract(IndustryTier.BASIC, IndustryTier.BASIC)")]
    [InlineData("Industry.buildings(IndustryTier.BASIC, 1)")]
    public void AC3_A2_too_many_arguments_is_a_runtime_error_and_changes_nothing(string call)
    {
        // Only meaningful once the tier argument exists: with one argument the call succeeds.
        Tiers.Run(new CityState(), "AC-3 setup", "print(Industry.buildings(IndustryTier.BASIC))").ShouldSucceedPrinting("0");

        var city = City.Make(c =>
        {
            c.Economy.Budget = 10000;
            c.Industry.BuildingCount = 1;
        });

        Tiers.Run(city, $"AC-3 {call}", call).ShouldFail(ScriptErrorKind.Runtime, line: Tiers.Line(1), prints: []);

        Assert.Equal("1 0 0 10000", Counts(city));
    }

    /// <summary>A2: an error ends the run; the lines before it have run, those after it do not.</summary>
    [Fact]
    public void AC3_A2_after_the_error_nothing_more_runs()
    {
        var city = City.Make(c => c.Economy.Budget = 10000);

        Tiers.Run(city, "AC-3 error ends the run",
                "print(Industry.expand(IndustryTier.INTERMEDIATE))",
                "Industry.expand(2)",
                "print(Industry.expand(IndustryTier.HIGH_TECH))")
            .ShouldFail(ScriptErrorKind.Runtime, line: Tiers.Line(2), messageContains: Tiers.Members, prints: ["true"]);

        Assert.Equal("0 1 0 7750", Counts(city));
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_a_new_city_prints_the_export_prices_50_120_300()
        => Tiers.Run(new CityState(), "AC-4",
                "print(Economy.basic_export_price, Economy.intermediate_export_price, Economy.high_tech_export_price)")
            .ShouldSucceedPrinting("50 120 300");

    [Theory]
    [InlineData("Economy.high_tech_export_price = 1", "high_tech_export_price")]
    [InlineData("Economy.basic_export_price = 1", "basic_export_price")]
    [InlineData("Economy.intermediate_export_price = 1", "intermediate_export_price")]
    public void AC4_assigning_an_export_price_is_a_runtime_error_naming_it_and_read_only(string line, string name)
    {
        var city = new CityState();
        var before = Prices(city);
        var outcome = Tiers.Run(city, $"AC-4 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: Tiers.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(before, Prices(city));
    }

    private static string Prices(CityState city)
        => string.Create(CultureInfo.InvariantCulture,
            $"{city.Economy.BasicExportPrice} {city.Economy.IntermediateExportPrice} {city.Economy.HighTechExportPrice}");

    /// <summary>A5: "Every city, new CityState() included, starts them at ExportPrice, IntermediateExportPrice and HighTechExportPrice."</summary>
    [Fact]
    public void AC4_A5_a_new_CityState_starts_the_three_prices_at_the_Tuning_values()
    {
        var economy = new CityState().Economy;

        new Expect("A new CityState()")
            .Number("Economy.BasicExportPrice", () => economy.BasicExportPrice, Tiers.ExportPrice)
            .Number("Economy.IntermediateExportPrice", () => economy.IntermediateExportPrice, Tiers.IntermediateExportPrice)
            .Number("Economy.HighTechExportPrice", () => economy.HighTechExportPrice, Tiers.HighTechExportPrice)
            .Check();
    }

    /// <summary>A5: "kept in the city state so that events can change them later": the variables read the state.</summary>
    [Fact]
    public void AC4_A5_the_variables_read_the_prices_the_city_holds()
    {
        var city = City.Make(c =>
        {
            c.Economy.BasicExportPrice = 55;
            c.Economy.IntermediateExportPrice = 130.5;
            c.Economy.HighTechExportPrice = 0;
        });

        Tiers.Run(city, "A5 read the state",
                "print(Economy.basic_export_price, Economy.intermediate_export_price, Economy.high_tech_export_price)")
            .ShouldSucceedPrinting("55 130.5 0");
    }

    // ---- A1: IndustryTier, a built-in enum like TaxType (D-067) ----

    /// <summary>Restated by spec 051 (A2, Contract): WorldEconomy now comes last, right after IndustryTier.</summary>
    [Fact]
    public void AC1_A1_IndustryTier_is_last_in_BuiltinEnums_All_with_BASIC_INTERMEDIATE_HIGH_TECH()
    {
        var all = BuiltinEnums.All;

        Assert.Equal(["IndustryTier", "WorldEconomy"], all.TakeLast(2).Select(info => info.Name).ToArray());
        Assert.Equal(Tiers.Members, all[^2].Members.ToArray());
    }

    [Fact]
    public void AC1_A1_usable_without_import_it_prints_as_written_and_equals_only_itself()
        => Script.Run(Script.Listing(
                    "print(IndustryTier.BASIC, IndustryTier.INTERMEDIATE, IndustryTier.HIGH_TECH)",
                    "print(IndustryTier.BASIC == IndustryTier.BASIC, IndustryTier.BASIC == IndustryTier.HIGH_TECH)",
                    "print(IndustryTier.BASIC == TaxType.INDUSTRY, IndustryTier.BASIC == 0, IndustryTier.BASIC == \"BASIC\")"),
                label: "050 A1 print and equality")
            .ShouldSucceedPrinting("IndustryTier.BASIC IndustryTier.INTERMEDIATE IndustryTier.HIGH_TECH", "true false", "false false false");

    [Fact]
    public void AC1_A1_usable_in_a_class_file_without_import()
        => Project.Run(
                [
                    Project.MainFile(Script.Listing("import Plan", "Plan.show()")),
                    Project.File("Plan.ai", Script.Listing(
                        "class Plan:",
                        "    function show():",
                        "        print(IndustryTier.HIGH_TECH)")),
                ],
                City.Options(City.Make()),
                "050 A1 class file")
            .ShouldSucceedPrinting("IndustryTier.HIGH_TECH");

    [Fact]
    public void AC1_A1_an_unknown_member_gives_the_same_kind_of_error_as_TaxType_listing_the_three_members()
    {
        var tax = Script.Run(Script.Listing("print(TaxType.HOUSE)"), label: "050 A1 TaxType.HOUSE");
        Assert.False(tax.Result?.Success ?? true, "Setup: print(TaxType.HOUSE) succeeded.");

        // The member starts 5 columns later after "IndustryTier." than after "TaxType.".
        var outcome = Script.Run(Script.Listing("print(IndustryTier.MIDDLE)"), label: "050 A1 IndustryTier.MIDDLE")
            .ShouldFail(tax.Result!.Error!.Kind, line: 1, column: tax.Result.Error.Column + ("IndustryTier".Length - "TaxType".Length),
                ["IndustryTier.BASIC", "IndustryTier.INTERMEDIATE", "IndustryTier.HIGH_TECH"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    [Fact]
    public void AC1_A1_import_IndustryTier_is_a_parse_error_like_import_TaxType()
    {
        var tax = Script.Run(Script.Listing("import TaxType"), label: "050 A1 import TaxType");
        Assert.Equal(ScriptErrorKind.Parse, tax.Result?.Error?.Kind);

        Script.Run(Script.Listing("import IndustryTier"), label: "050 A1 import IndustryTier")
            .ShouldFail(ScriptErrorKind.Parse, line: 1, column: tax.Result!.Error!.Column, ["IndustryTier", "needs no import"], prints: []);
    }

    [Fact]
    public void AC1_A1_var_IndustryTier_gives_the_same_kind_of_error_as_var_TaxType()
    {
        var tax = Script.Run(Script.Listing("var TaxType = 1"), label: "050 A1 var TaxType");
        Assert.False(tax.Result?.Success ?? true, "Setup: var TaxType = 1 succeeded.");

        Script.Run(Script.Listing("var IndustryTier = 1"), label: "050 A1 var IndustryTier")
            .ShouldFail(tax.Result!.Error!.Kind, line: 1, column: tax.Result.Error.Column, ["IndustryTier", "built-in"], prints: []);
    }

    /// <summary>A1 with spec 020 N5: the name is reserved, so no new file of that name.</summary>
    [Theory]
    [InlineData("IndustryTier")]
    [InlineData("industry tier")]
    [InlineData("industrytier.ai")]
    public void AC1_A1_NameNewFile_refuses_IndustryTier_in_any_case_as_built_in(string typed)
    {
        var result = ProjectFiles.NameNewFile(typed, ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, $"NameNewFile(\"{typed}\") accepted the name of the built-in enum IndustryTier.");
        Assert.Contains("IndustryTier", result.Problem ?? "", StringComparison.Ordinal);
        Assert.Contains("built-in", result.Problem ?? "", StringComparison.OrdinalIgnoreCase);
    }

    // ---- A3, A4, A6: readings and totals ----

    /// <summary>A3, A6: each reading reads its tier's value of the state; A4: building_count, jobs, production and revenue are totals.</summary>
    [Fact]
    public void A3_A4_the_readings_read_each_tier_and_the_variables_are_totals()
    {
        var city = City.Make(c =>
        {
            c.Industry.BuildingCount = 1;
            c.Industry.IntermediateBuildingCount = 2;
            c.Industry.HighTechBuildingCount = 3;
            c.Industry.Jobs = 4;
            c.Industry.IntermediateJobs = 5;
            c.Industry.HighTechJobs = 6;
            c.Industry.Production = 7;
            c.Industry.IntermediateProduction = 8;
            c.Industry.HighTechProduction = 9;
            c.Industry.Exported = 10;
            c.Industry.IntermediateExported = 11;
            c.Industry.HighTechExported = 12;
            c.Industry.Demand = 13;
            c.Industry.IntermediateDemand = 14;
            c.Industry.HighTechDemand = 15;
            c.Industry.Revenue = 16;
            c.Commercial.Stock = 17;
            c.Commercial.IntermediateStock = 18;
            c.Commercial.HighTechStock = 19;
            c.Commercial.SoldBasic = 20;
            c.Commercial.SoldIntermediate = 21;
            c.Commercial.SoldHighTech = 22;
        });
        var before = City.Snapshot(city);

        new Expect("A city with every tier's value set by the host")
            .Reads(city,
                ("Industry.buildings(IndustryTier.BASIC), Industry.buildings(IndustryTier.INTERMEDIATE), Industry.buildings(IndustryTier.HIGH_TECH)", "1 2 3"),
                ("Industry.workers(IndustryTier.BASIC), Industry.workers(IndustryTier.INTERMEDIATE), Industry.workers(IndustryTier.HIGH_TECH)", "4 5 6"),
                ("Industry.output(IndustryTier.BASIC), Industry.output(IndustryTier.INTERMEDIATE), Industry.output(IndustryTier.HIGH_TECH)", "7 8 9"),
                ("Industry.exported(IndustryTier.BASIC), Industry.exported(IndustryTier.INTERMEDIATE), Industry.exported(IndustryTier.HIGH_TECH)", "10 11 12"),
                ("Industry.tier_demand(IndustryTier.BASIC), Industry.tier_demand(IndustryTier.INTERMEDIATE), Industry.tier_demand(IndustryTier.HIGH_TECH)", "13 14 15"),
                ("Commercial.stock_of(IndustryTier.BASIC), Commercial.stock_of(IndustryTier.INTERMEDIATE), Commercial.stock_of(IndustryTier.HIGH_TECH)", "17 18 19"),
                ("Commercial.sold(IndustryTier.BASIC), Commercial.sold(IndustryTier.INTERMEDIATE), Commercial.sold(IndustryTier.HIGH_TECH)", "20 21 22"),
                ("Industry.building_count, Industry.jobs, Industry.production, Industry.revenue", "6 15 24 16"),
                ("Industry.demand", "13"),
                ("Commercial.stock", "54"))
            .Check();

        Assert.Empty(City.AfterwardsProblems(before, city));
    }

    /// <summary>A4: "With only basic workshops, every value reads as today."</summary>
    [Fact]
    public void A4_with_only_basic_values_the_variables_read_as_today()
    {
        var city = City.Make(c =>
        {
            c.Industry.BuildingCount = 6;
            c.Industry.Jobs = 210;
            c.Industry.Production = 950;
            c.Industry.Demand = 18;
            c.Commercial.Stock = 120;
        });

        new Expect("Spec 006 AC-1's industry with spec 016's stock")
            .Reads(city,
                ("Industry.building_count, Industry.jobs, Industry.production, Industry.demand", "6 210 950 18"),
                ("Commercial.stock", "120"),
                ("Industry.buildings(IndustryTier.BASIC), Industry.workers(IndustryTier.BASIC), Industry.output(IndustryTier.BASIC)", "6 210 950"))
            .Check();
    }

    // ---- AC-16 ----

    /// <summary>Table G4, written here from the spec.</summary>
    public static readonly (string Module, string Member, string Text)[] TableG4Modules =
    [
        ("Industry", "expand", "Builds one more workshop of the given kind (basic if you give none). Returns false if the city cannot pay its cost."),
        ("Industry", "contract", "Removes one workshop of the given kind (basic if you give none). No money back."),
        ("Industry", "buildings", "Workshops of the given kind."),
        ("Industry", "workers", "People working in workshops of the given kind."),
        ("Industry", "output", "Goods of the given kind made last month."),
        ("Industry", "exported", "Goods of the given kind sold to other cities last month: what the city did not use or store."),
        ("Industry", "tier_demand", "Demand for workshops of the given kind, from 0 to 100."),
        ("Industry", "demand", "Demand for basic workshops, from 0 to 100."),
        ("Industry", "cost", "What one workshop of the given kind costs to build."),
        ("Industry", "building_count", "Workshops of every kind."),
        ("Industry", "production", "Goods of every kind made last month."),
        ("Commercial", "stock", "Goods of every kind in the shops."),
        ("Commercial", "stock_of", "Goods of the given kind in the shops."),
        ("Commercial", "sold", "Goods of the given kind the shops sold last month."),
        ("Economy", "basic_export_price", "Money the city gets for each basic good sold to other cities."),
        ("Economy", "intermediate_export_price", "Money the city gets for each processed good sold to other cities."),
        ("Economy", "high_tech_export_price", "Money the city gets for each high-tech product sold to other cities."),
    ];

    public static readonly (string Enum, string Member, string Text)[] TableG4Enum =
    [
        ("IndustryTier", "", "The three kinds of industry. Each one needs the goods of the one below."),
        ("IndustryTier", "BASIC", "Basic industry: raw goods such as grain, ore and wood. Anyone can work there."),
        ("IndustryTier", "INTERMEDIATE", "Processing industry: turns basic goods into processed goods. Needs workers who finished at least high school."),
        ("IndustryTier", "HIGH_TECH", "High-tech industry: turns processed goods into high-value products. Needs workers who finished university."),
    ];

    [Fact]
    public void AC16_CityModules_Describe_returns_exactly_the_texts_of_table_G4()
    {
        var problems = TableG4Modules
            .Select(row => (row, actual: Tiers.Safe(() => CityModules.Describe(row.Module, row.Member))))
            .Where(pair => pair.actual != pair.row.Text)
            .Select(pair => $"Describe(\"{pair.row.Module}\", \"{pair.row.Member}\"): expected \"{pair.row.Text}\", got \"{pair.actual}\".")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC16_BuiltinEnums_Describe_returns_exactly_the_texts_of_table_G4()
    {
        var problems = TableG4Enum
            .Select(row => (row, actual: Tiers.Safe(() => row.Member == "" ? BuiltinEnums.Describe(row.Enum) : BuiltinEnums.Describe(row.Enum, row.Member))))
            .Where(pair => pair.actual != pair.row.Text)
            .Select(pair => $"Describe(\"{pair.row.Enum}\"{(pair.row.Member == "" ? "" : $", \"{pair.row.Member}\"")}): expected \"{pair.row.Text}\", got \"{pair.actual}\".")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    /// <summary>AC-16 "as plain text"; spec 009: none is longer than 120 characters (the amended expand text is 115).</summary>
    [Fact]
    public void AC16_every_G4_text_returned_is_plain_and_at_most_120_characters()
    {
        var texts = TableG4Modules.Select(row => ($"{row.Module}.{row.Member}", Tiers.Safe(() => CityModules.Describe(row.Module, row.Member))))
            .Concat(TableG4Enum.Select(row => ($"{row.Enum}.{row.Member}",
                Tiers.Safe(() => row.Member == "" ? BuiltinEnums.Describe(row.Enum) : BuiltinEnums.Describe(row.Enum, row.Member)))))
            .ToArray();

        var problems = texts
            .Where(t => t.Item2.Length > 120 || t.Item2.Contains('\n') || t.Item2.Contains('`') || t.Item2.Contains('*') || t.Item2.StartsWith('<'))
            .Select(t => $"{t.Item1}: \"{t.Item2}\" ({t.Item2.Length} characters)")
            .ToArray();
        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    // ---- AC-17 ----

    public static TheoryData<string, double> TableH() => new()
    {
        { "InputPerItem", Tiers.InputPerItem },
        { "IntermediateBoughtPerPerson", Tiers.IntermediateBoughtPerPerson },
        { "HighTechBoughtPerPerson", Tiers.HighTechBoughtPerPerson },
        { "IntermediateItemPrice", Tiers.IntermediateItemPrice },
        { "HighTechItemPrice", Tiers.HighTechItemPrice },
        { "IntermediateExportPrice", Tiers.IntermediateExportPrice },
        { "HighTechExportPrice", Tiers.HighTechExportPrice },
        { "IntermediateRevenuePerWorker", Tiers.IntermediateRevenuePerWorker },
        { "HighTechRevenuePerWorker", Tiers.HighTechRevenuePerWorker },
        { "IntermediateSalary", Tiers.IntermediateSalary },
        { "HighTechSalary", Tiers.HighTechSalary },
        { "IntermediateIndustryCost", Tiers.IntermediateIndustryCost },
        { "HighTechIndustryCost", Tiers.HighTechIndustryCost },
    };

    [Theory]
    [MemberData(nameof(TableH))]
    public void AC17_Tuning_has_the_constant_of_table_H_with_its_value(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 050 table H: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 050 table H gives {value}.");
    }

    // ---- AC-23 ----

    [Fact]
    public void AC23_cost_of_each_tier_and_build_cost_print_1500_2250_3000_1500()
        => Tiers.Run(new CityState(), "AC-23 costs",
                "print(Industry.cost(IndustryTier.BASIC), Industry.cost(IndustryTier.INTERMEDIATE), Industry.cost(IndustryTier.HIGH_TECH), Industry.build_cost)")
            .ShouldSucceedPrinting("1500 2250 3000 1500");

    [Fact]
    public void AC23_with_budget_2249_expand_INTERMEDIATE_returns_false_and_changes_nothing()
    {
        var city = City.Make(c => c.Economy.Budget = 2249);

        Tiers.Run(city, "AC-23 2249", "print(Industry.expand(IndustryTier.INTERMEDIATE))").ShouldSucceedPrinting("false");

        Assert.Equal("0 0 0 2249", Counts(city));
    }

    [Fact]
    public void AC23_with_budget_2250_expand_INTERMEDIATE_returns_true_and_the_budget_is_0()
    {
        var city = City.Make(c => c.Economy.Budget = 2250);

        Tiers.Run(city, "AC-23 2250", "print(Industry.expand(IndustryTier.INTERMEDIATE), Economy.budget)").ShouldSucceedPrinting("true 0");

        Assert.Equal("0 1 0 0", Counts(city));
    }

    [Fact]
    public void AC23_cost_without_a_tier_is_a_runtime_error_listing_the_three_tiers()
        => Tiers.Run(new CityState(), "AC-23 cost()", "print(Industry.cost())")
            .ShouldFail(ScriptErrorKind.Runtime, line: Tiers.Line(1), messageContains: Tiers.Members, prints: []);
}
