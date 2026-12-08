using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Offices;

// Spec 039 - Offices: office buildings for a higher-level revenue, empty until Education exists.
// The Scripting criteria of "Module and enums" (AC-1 to AC-3), "Methods and tax rate" (AC-4 to AC-6), the descriptions
// (AC-24) and the constants (AC-25) are here. The month step (AC-7 to AC-13, C1) is in OfficesMonthStepTests.cs, the grid
// (AC-14 to AC-18) and the district colour (AC-26's DistrictLayout part) in World/OfficePlacementTests.cs, code assistance
// (AC-23) in CodeAssistance/OfficesCodeAssistTests.cs and the game (AC-19 to AC-22, AC-26's stage part, F2) in
// Game/OfficesGameTests.cs.
//
// As the spec says: "Script examples start with import Offices (and the other modules they use) and run on a new
// CityState() unless said otherwise." Every run here starts with import Offices and import Economy (OfficesScript.Run), so
// the first line of an example is line 3. Message parts are compared ignoring case (spec 001), except where a criterion
// gives an exact list.
//
// Nobody is educated until Education exists (B1), so hiring, office revenue and office salaries cannot be observed here:
// see the report of the RED pass. Restated by spec 044: they are checked with people at ADVANCED in
// Education/EducationFeedsOfficesAndSecurityTests.cs; the G5 texts of Offices, demand, jobs and ZoneType.OFFICE below follow
// spec 044's table C.
//
// Earlier tests restated by this spec (a tenth module, OFFICE in TaxType and ZoneType, office_tax_rate):
// - spec 006/007: ModuleDescriptionTests (M1 gains Offices and office_tax_rate; 73 variables, 24 methods);
// - spec 009: DescriptionsTests.TableD (the G5 rows, Commercial's new text), Assist.ModuleNames, SuggestionsTests' module sets;
// - spec 020: Enums.TaxTypeMembers (the four options), BuiltinEnumsListTests (TaxType's new text, the two OFFICE rows,
//   the members of TaxType and ZoneType);
// - spec 021: EnumCodeAssistTests (TaxOptions, TaxMembers and the import-line sets);
// - spec 033: AdministrationModuleAndEnumTests (AC-1, AC-2 members, the zone message lists), AdministrationCodeAssistTests
//   (ZoneMembers, the import-line set);
// - spec 035: UtilitiesModuleAndEnumTests.AC1, UtilitiesCodeAssistTests (import-line set; Economy's members);
// - spec 037: TelecomModuleTests.AC1, TelecomCodeAssistTests (import-line sets);
// - spec 053: StreetsTests.AC15;
// - Support/Utility.cs: the utility a month-step test orders counts the offices (C2);
// - the Godot checks listed in Game/OfficesGameTests.cs.

/// <summary>Helpers shared by the spec 039 tests.</summary>
internal static class OfficesScript
{
    /// <summary>"Script examples start with import Offices (and the other modules they use)": Offices and Economy, always.</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Offices", "import Economy", .. lines]), Tests.City.Options(city), $"039 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the two imports.</summary>
    public static int Line(int n) => n + 2;

    /// <summary>The variables of AC-1, in order.</summary>
    public static readonly string[] Variables = ["demand", "capacity", "building_count", "jobs", "revenue", "build_cost"];

    /// <summary>The methods of AC-1, in order, with their parameters.</summary>
    public static readonly string[] Methods = ["expand()", "contract()"];

    /// <summary>Table H, written here from the spec so the tests do not read the values under test.</summary>
    public const int JobsPerBuilding = 15;
    public const int HiresPerBuilding = 5;
    public const double RevenuePerWorker = 250;
    public const double Salary = 200;
    public const double Cost = 2500;
    public const double Upkeep = 40;
    public const double UtilityPerOffice = 4;

    /// <summary>A new CityState() with <paramref name="offices"/> offices and <paramref name="budget"/>, set by the host.</summary>
    public static CityState City(int offices = 0, double budget = 0, Action<CityState>? more = null)
        => Tests.City.Make(city =>
        {
            city.Offices.BuildingCount = offices;
            city.Economy.Budget = budget;
            more?.Invoke(city);
        });

    /// <summary>Everything an Offices method may change, in one line, so "changes nothing" compares the whole.</summary>
    public static string Values(CityState city)
        => string.Create(CultureInfo.InvariantCulture,
            $"building_count {city.Offices.BuildingCount} jobs {city.Offices.Jobs} demand {city.Offices.Demand} capacity {city.Offices.Capacity} revenue {city.Offices.Revenue} budget {city.Economy.Budget}");

    /// <summary>The four tax rates, in one line.</summary>
    public static string Rates(CityState city)
        => string.Create(CultureInfo.InvariantCulture,
            $"housing {city.Economy.HousingTaxRate} commercial {city.Economy.CommercialTaxRate} industry {city.Economy.IndustryTaxRate} office {city.Economy.OfficeTaxRate}");
}

/// <summary>Spec 039 AC-1 to AC-3: the module and the enums.</summary>
public class OfficesModuleTests
{
    // ---- AC-1 ----

    /// <summary>Restated by spec 040 (A1): Security comes eleventh, after Offices. Restated by spec 041 (A1): Emergency twelfth. Restated by spec 043 (B1): Education thirteenth.</summary>
    [Fact]
    public void AC1_CityModules_All_lists_the_nine_modules_as_before_then_Offices()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 045 (B1): Transport fourteenth; restated by spec 046 (B1): Leisure fifteenth; restated by spec 047 (A1): Environment sixteenth; restated by spec 048 (A1): Tourism seventeenth; restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    [Fact]
    public void AC1_Offices_has_the_six_variables_in_order()
    {
        var offices = CityModules.All.SingleOrDefault(module => module.Name == "Offices");
        Assert.True(offices is not null, "CityModules.All has no module Offices.");

        Assert.Equal(OfficesScript.Variables, offices.Variables.ToArray());
    }

    [Fact]
    public void AC1_Offices_has_the_methods_expand_and_contract_without_parameters()
    {
        var offices = CityModules.All.SingleOrDefault(module => module.Name == "Offices");
        Assert.True(offices is not null, "CityModules.All has no module Offices.");

        Assert.Equal(
            OfficesScript.Methods,
            offices.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());
    }

    [Fact]
    public void AC1_D1_Economy_lists_office_tax_rate_right_after_industry_tax_rate()
    {
        var economy = CityModules.All.Single(module => module.Name == "Economy");
        var variables = economy.Variables.ToArray();
        var industry = Array.IndexOf(variables, "industry_tax_rate");

        Assert.True(industry >= 0, $"Economy has no industry_tax_rate: [{string.Join(", ", variables)}].");
        Assert.True(
            industry + 1 < variables.Length && variables[industry + 1] == "office_tax_rate",
            $"Economy's variables are [{string.Join(", ", variables)}]: office_tax_rate does not come right after industry_tax_rate.");
        Assert.Single(variables, name => name == "office_tax_rate");
    }

    /// <summary>A1 / spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_A1_NameNewFile_refuses_Offices_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("offices", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"offices\") accepted the name of the built-in module Offices.");
        Assert.Contains("Offices", result.Problem ?? "", StringComparison.Ordinal);
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_TaxType_and_ZoneType_end_with_OFFICE()
    {
        var all = BuiltinEnums.All;
        var taxType = all.Single(info => info.Name == "TaxType");
        var zoneType = all.Single(info => info.Name == "ZoneType");

        Assert.Equal(["HOUSING", "COMMERCIAL", "INDUSTRY", "OFFICE"], taxType.Members.ToArray());
        Assert.Equal(["HOUSING", "COMMERCIAL", "INDUSTRY", "OFFICE"], zoneType.Members.ToArray());
    }

    [Fact]
    public void AC2_print_TaxType_OFFICE_and_ZoneType_OFFICE_without_any_import()
        => Script.Run(Script.Listing("print(TaxType.OFFICE, ZoneType.OFFICE)"), label: "039 AC-2 print")
            .ShouldSucceedPrinting("TaxType.OFFICE ZoneType.OFFICE");

    /// <summary>Contract: ZoneType.Office comes after Industry in the host enum, in the order of the script enum.</summary>
    [Fact]
    public void AC2_Contract_ZoneType_Office_follows_Industry_and_a_district_can_allow_it()
    {
        Assert.Equal([ZoneType.Housing, ZoneType.Commercial, ZoneType.Industry, ZoneType.Office], Enum.GetValues<ZoneType>());

        var city = new CityState();
        Script.Run(
                Script.Listing("import Administration", "print(Administration.create_district(\"Negocios\", 6, -2, 9, 2, ZoneType.OFFICE))"),
                City.Options(city),
                "039 AC-2 create_district OFFICE")
            .ShouldSucceedPrinting("true");

        var district = Assert.Single(city.Administration.Districts);
        Assert.True(district.Allows(ZoneType.Office), "The district made with ZoneType.OFFICE does not allow ZoneType.Office.");
        Assert.False(district.Allows(ZoneType.Housing), "The district made with ZoneType.OFFICE alone allows ZoneType.Housing.");
        Assert.Equal([ZoneType.Office], district.Zones.ToArray());
    }

    // ---- AC-3 ----

    [Fact]
    public void AC3_on_a_new_city_the_six_values_print_0_0_0_0_0_2500()
        => OfficesScript.Run(new CityState(), "AC-3",
                "print(Offices.demand, Offices.capacity, Offices.building_count, Offices.jobs, Offices.revenue, Offices.build_cost)")
            .ShouldSucceedPrinting("0 0 0 0 0 2500");

    /// <summary>A2: "All are 0 in a new CityState except build_cost", through ReadText as hosts read them.</summary>
    [Fact]
    public void AC3_A2_ReadText_of_every_variable_of_a_new_city()
    {
        var city = new CityState();
        var problems = new List<string>();
        foreach (var name in OfficesScript.Variables)
        {
            var expected = name == "build_cost" ? "2500" : "0";
            string actual;
            try
            {
                actual = CityModules.ReadText(city, "Offices", name);
            }
            catch (Exception exception)
            {
                actual = $"{exception.GetType().Name}: {exception.Message}";
            }

            if (actual != expected)
            {
                problems.Add($"ReadText(new CityState(), \"Offices\", \"{name}\"): expected \"{expected}\", got \"{actual}\".");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>A2: the variables read the host's values (the module shows CityState.Offices); build_cost is the constant.</summary>
    [Fact]
    public void AC3_A2_the_variables_read_the_values_the_host_set()
    {
        var city = OfficesScript.City(offices: 3, budget: 1, more: city =>
        {
            city.Offices.Demand = 40;
            city.Offices.Capacity = 75.5;
            city.Offices.Jobs = 7;
            city.Offices.Revenue = 1250.25;
        });

        OfficesScript.Run(city, "A2 host values",
                "print(Offices.demand, Offices.capacity, Offices.building_count, Offices.jobs, Offices.revenue, Offices.build_cost)")
            .ShouldSucceedPrinting("40 75.5 3 7 1250.25 2500");
    }

    [Theory]
    [InlineData("Offices.jobs = 5", "jobs")]
    [InlineData("Offices.demand = 5", "demand")]
    [InlineData("Offices.building_count = 3", "building_count")]
    [InlineData("Offices.revenue = 1", "revenue")]
    [InlineData("Offices.capacity = 100", "capacity")]
    [InlineData("Offices.build_cost = 1", "build_cost")]
    public void AC3_assigning_a_variable_is_a_runtime_error_naming_it_read_only(string line, string name)
    {
        var city = OfficesScript.City(budget: 1000);
        var outcome = OfficesScript.Run(city, $"AC-3 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: OfficesScript.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("building_count 0 jobs 0 demand 0 capacity 0 revenue 0 budget 1000", OfficesScript.Values(city));
    }

    [Fact]
    public void AC3_without_import_Offices_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "039 AC-3 Housing");
        var offices = Script.Run(Script.Listing("print(Offices.building_count)"), City.Options(City.Make()), "039 AC-3 Offices");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(offices.Result?.Success ?? true, "Offices without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = offices.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expected.Message.Replace("Housing", "Offices", StringComparison.Ordinal), actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same kind of line reads the value.</summary>
    [Fact]
    public void AC3_with_import_Offices_the_module_is_read()
        => Script.Run(Script.Listing("import Offices", "print(Offices.building_count)"), City.Options(City.Make()), "039 AC-3 with import")
            .ShouldSucceedPrinting("0");

    /// <summary>Contract: a new CityState has its OfficesState, every value 0, and its office tax rate 0 (D2).</summary>
    [Fact]
    public void AC3_Contract_a_new_CityState_has_every_Offices_value_0_and_office_tax_rate_0()
    {
        var city = new CityState();

        Assert.NotNull(city.Offices);
        Assert.Equal("building_count 0 jobs 0 demand 0 capacity 0 revenue 0 budget 0", OfficesScript.Values(city));
        Assert.Equal(0, city.Economy.OfficeTaxRate);
        Assert.Equal("0", CityModules.ReadText(city, "Economy", "office_tax_rate"));
    }
}

/// <summary>Spec 039 AC-4 to AC-6: expand, contract, the office tax rate and the city across runs.</summary>
public class OfficesMethodsTests
{
    // ---- AC-4 ----

    [Fact]
    public void AC4_with_budget_5000_expand_returns_true_one_office_budget_2500()
    {
        var city = OfficesScript.City(budget: 5000);
        OfficesScript.Run(city, "AC-4", "print(Offices.expand())", "print(Offices.building_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 2500");

        Assert.Equal(1, city.Offices.BuildingCount);
        Assert.Equal(2500, city.Economy.Budget);
    }

    [Fact]
    public void AC4_with_budget_2499_expand_returns_false_and_changes_nothing()
    {
        var city = OfficesScript.City(budget: 2499);
        var before = City.Snapshot(city);

        OfficesScript.Run(city, "AC-4 2499", "print(Offices.expand())").ShouldSucceedPrinting("false");

        var problems = City.AfterwardsProblems(before, city);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.Equal("building_count 0 jobs 0 demand 0 capacity 0 revenue 0 budget 2499", OfficesScript.Values(city));
    }

    /// <summary>A3: false only "when the budget is below" OfficeCost, so exactly 2500 is enough and leaves 0.</summary>
    [Fact]
    public void AC4_A3_a_budget_of_exactly_2500_builds_one_office_and_leaves_0()
    {
        var city = OfficesScript.City(budget: 2500);
        OfficesScript.Run(city, "A3 2500", "print(Offices.expand(), Offices.expand())").ShouldSucceedPrinting("true false");

        Assert.Equal(1, city.Offices.BuildingCount);
        Assert.Equal(0, city.Economy.Budget);
    }

    [Fact]
    public void AC4_with_2_offices_and_budget_100_contract_returns_true_leaves_1_and_the_budget_100()
    {
        var city = OfficesScript.City(offices: 2, budget: 100);
        OfficesScript.Run(city, "AC-4 contract", "print(Offices.contract())", "print(Offices.building_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 100");

        Assert.Equal(1, city.Offices.BuildingCount);
        Assert.Equal(100, city.Economy.Budget);
    }

    [Fact]
    public void AC4_at_0_offices_contract_returns_false_and_changes_nothing()
    {
        var city = OfficesScript.City(offices: 1, budget: 100);
        OfficesScript.Run(city, "AC-4 contract to 0", "print(Offices.contract(), Offices.contract())", "print(Offices.building_count)")
            .ShouldSucceedPrinting("true false", "0");

        Assert.Equal("building_count 0 jobs 0 demand 0 capacity 0 revenue 0 budget 100", OfficesScript.Values(city));
    }

    /// <summary>
    /// "the error any module method gives for a wrong number of arguments" (D-031): the same program shape with
    /// Housing.expand and Housing.contract, its names replaced.
    /// </summary>
    [Theory]
    [InlineData("Offices.expand(1)", "Housing.expand(1)")]
    [InlineData("Offices.contract(1)", "Housing.contract(1)")]
    [InlineData("Offices.expand(1, 2)", "Housing.expand(1, 2)")]
    public void AC4_a_wrong_number_of_arguments_gives_the_error_any_module_method_gives_and_changes_nothing(string call, string earlierCall)
    {
        var earlier = Script.Run(
            Script.Listing("import Housing", "import Economy", earlierCall),
            City.Options(City.Make(city => { city.Economy.Budget = 5000; city.Housing.BuildingCount = 2; })),
            $"039 AC-4 {earlierCall}");
        Assert.False(earlier.Result?.Success ?? true, $"Setup: {earlierCall} succeeded.");
        var expected = earlier.Result!.Error!;
        Assert.Equal(OfficesScript.Line(1), expected.Line);
        var expectedMessage = expected.Message.Replace("Housing", "Offices", StringComparison.Ordinal);

        var city = OfficesScript.City(offices: 2, budget: 5000);
        var before = OfficesScript.Values(city);

        var outcome = OfficesScript.Run(city, $"AC-4 {call}", call).ShouldFail(expected.Kind, line: expected.Line, prints: []);
        var actual = outcome.Result!.Error!;
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expectedMessage, actual.Message);

        Assert.Equal(before, OfficesScript.Values(city));
    }

    // ---- AC-5 ----

    [Fact]
    public void AC5_set_tax_rate_OFFICE_12_returns_true_and_leaves_the_other_three_rates()
    {
        var city = OfficesScript.City(more: city =>
        {
            city.Economy.HousingTaxRate = 5;
            city.Economy.CommercialTaxRate = 6;
            city.Economy.IndustryTaxRate = 7;
        });

        OfficesScript.Run(city, "AC-5", "print(Economy.set_tax_rate(TaxType.OFFICE, 12))", "print(Economy.office_tax_rate)")
            .ShouldSucceedPrinting("true", "12");

        Assert.Equal("housing 5 commercial 6 industry 7 office 12", OfficesScript.Rates(city));
    }

    [Fact]
    public void AC5_set_tax_rate_OFFICE_101_is_a_runtime_error_and_the_rate_stays_12()
    {
        var city = OfficesScript.City(more: city => city.Economy.OfficeTaxRate = 12);
        var outcome = OfficesScript.Run(city, "AC-5 101", "Economy.set_tax_rate(TaxType.OFFICE, 101)")
            .ShouldFail(ScriptErrorKind.Runtime, line: OfficesScript.Line(1), messageContains: ["0 to 100"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("housing 0 commercial 0 industry 0 office 12", OfficesScript.Rates(city));
    }

    /// <summary>D1 "with every rule of the other three rates": 0, 100 and fractions are accepted; below 0 is refused.</summary>
    [Fact]
    public void AC5_D1_the_office_rate_takes_0_100_and_fractions_and_refuses_below_0()
    {
        var city = OfficesScript.City();
        OfficesScript.Run(city, "D1 limits",
                "print(Economy.set_tax_rate(TaxType.OFFICE, 100), Economy.office_tax_rate)",
                "print(Economy.set_tax_rate(TaxType.OFFICE, 0), Economy.office_tax_rate)",
                "print(Economy.set_tax_rate(TaxType.OFFICE, 8.5), Economy.office_tax_rate)")
            .ShouldSucceedPrinting("true 100", "true 0", "true 8.5");

        OfficesScript.Run(city, "D1 below 0", "Economy.set_tax_rate(TaxType.OFFICE, -0.5)")
            .ShouldFail(ScriptErrorKind.Runtime, line: OfficesScript.Line(1), messageContains: ["0 to 100"], prints: []);
        Assert.Equal(8.5, city.Economy.OfficeTaxRate);
    }

    /// <summary>"office" (D1: no string form) and ZoneType.OFFICE are wrong options; the message lists the four TaxType options.</summary>
    [Theory]
    [InlineData("Economy.set_tax_rate(\"office\", 5)")]
    [InlineData("Economy.set_tax_rate(ZoneType.OFFICE, 5)")]
    [InlineData("Economy.set_tax_rate(\"OFFICE\", 5)")]
    public void AC5_a_wrong_option_is_a_runtime_error_listing_the_four_TaxType_options(string line)
    {
        var city = OfficesScript.City(more: city => city.Economy.OfficeTaxRate = 12);
        var outcome = OfficesScript.Run(city, $"AC-5 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: OfficesScript.Line(1), prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        const string options = "TaxType.HOUSING, TaxType.COMMERCIAL, TaxType.INDUSTRY or TaxType.OFFICE";
        var message = outcome.Result!.Error!.Message;
        Assert.True(message.Contains(options, StringComparison.Ordinal), $"The message of {line} is \"{message}\"; it does not contain \"{options}\".");
        Assert.Equal("housing 0 commercial 0 industry 0 office 12", OfficesScript.Rates(city));
    }

    // ---- AC-6 ----

    [Fact]
    public void AC6_a_second_run_on_the_same_city_sees_the_office_of_the_first()
    {
        var city = OfficesScript.City(budget: 5000);
        OfficesScript.Run(city, "AC-6 first run", "Offices.expand()").ShouldSucceed();

        OfficesScript.Run(city, "AC-6 second run", "print(Offices.building_count)").ShouldSucceedPrinting("1");
    }

    /// <summary>A4: the office tax rate belongs to the city too.</summary>
    [Fact]
    public void AC6_A4_a_second_run_sees_the_office_tax_rate_set_by_the_first()
    {
        var city = OfficesScript.City();
        OfficesScript.Run(city, "A4 first run", "Economy.set_tax_rate(TaxType.OFFICE, 9)").ShouldSucceed();

        OfficesScript.Run(city, "A4 second run", "print(Economy.office_tax_rate)").ShouldSucceedPrinting("9");
    }
}

/// <summary>Spec 039 AC-24: the descriptions of table G5.</summary>
public class OfficesDescriptionTests
{
    /// <summary>Table G5's Offices rows. Member "" is the module itself. Plain text.</summary>
    public static readonly (string Member, string Text)[] OfficesRows =
    [
        ("", "Office buildings: the city's top revenue per worker. Only people who finished university work there, and earn more."), // restated by spec 044 (table C)
        ("demand", "Demand for office buildings, from 0 to 100: it grows with people who finished university and have no office job."), // restated by spec 044 (table C)
        ("capacity", "How hard the offices work, as a percentage. It follows the utility supply and drops in an economic crisis."), // restated by spec 052 (C5): the crisis lowers it too
        ("building_count", "Number of office buildings."),
        ("jobs", "People who finished university working in offices."), // restated by spec 044 (table C)
        ("revenue", "Money all office buildings made this month."),
        ("build_cost", "What one office building costs to build."),
        ("expand", "Builds one office building for its build cost. Returns false if the budget is too small."),
        ("contract", "Removes one office building. Returns false if there is none."),
    ];

    /// <summary>Table G5's other rows: (module or enum, member, text, is an enum).</summary>
    public static readonly (string Owner, string Member, string Text, bool Enum)[] OtherRows =
    [
        ("Economy", "office_tax_rate", "Tax on offices, 0 to 100 percent. Set it with Economy.set_tax_rate(TaxType.OFFICE, rate).", false),
        ("TaxType", "OFFICE", "The tax on offices.", true),
        ("TaxType", "", "The kinds of building that pay tax: houses, commercial, industry and offices. Use one with Economy.set_tax_rate.", true),
        ("Commercial", "", "Commercial buildings such as shops, where people work and the city earns money.", false),
        ("ZoneType", "OFFICE", "Office buildings, where people who finished university work.", true), // restated by spec 044 (table C)
    ];

    public static TheoryData<string, string> OfficesData()
    {
        var data = new TheoryData<string, string>();
        foreach (var (member, text) in OfficesRows)
        {
            data.Add(member, text);
        }

        return data;
    }

    public static TheoryData<string, string, string, bool> OtherData()
    {
        var data = new TheoryData<string, string, string, bool>();
        foreach (var (owner, member, text, isEnum) in OtherRows)
        {
            data.Add(owner, member, text, isEnum);
        }

        return data;
    }

    private static string Describe(string owner, string member, bool isEnum)
        => isEnum
            ? member == "" ? BuiltinEnums.Describe(owner) : BuiltinEnums.Describe(owner, member)
            : member == "" ? CityModules.Describe(owner) : CityModules.Describe(owner, member);

    [Theory]
    [MemberData(nameof(OfficesData))]
    public void AC24_CityModules_Describe_returns_the_G5_text_of_Offices(string member, string text)
        => Assert.Equal(text, Describe("Offices", member, false));

    [Theory]
    [MemberData(nameof(OtherData))]
    public void AC24_Describe_returns_the_G5_text(string owner, string member, string text, bool isEnum)
        => Assert.Equal(text, Describe(owner, member, isEnum));

    /// <summary>Every member of AC-1 has a row, and no row is missing a member.</summary>
    [Fact]
    public void AC24_table_G5_has_a_row_for_every_member_of_AC1()
        => Assert.Equal(
            OfficesScript.Variables.Concat(OfficesScript.Methods.Select(method => method[..method.IndexOf('(')])).Order(StringComparer.Ordinal),
            OfficesRows.Where(row => row.Member != "").Select(row => row.Member).Order(StringComparer.Ordinal));

    /// <summary>Spec 009's limit, on the texts the implementation returns: one line, plain text, at most 120 characters.</summary>
    [Fact]
    public void AC24_every_G5_text_returned_is_one_line_of_at_most_120_characters()
    {
        var returned = OfficesRows.Select(row => ($"Offices.{row.Member}", Describe("Offices", row.Member, false)))
            .Concat(OtherRows.Select(row => ($"{row.Owner}.{row.Member}", Describe(row.Owner, row.Member, row.Enum))));
        var problems = returned
            .Where(row => row.Item2.Length > 120 || row.Item2.Contains('\n') || row.Item2.Contains('\r') || row.Item2.Contains('`'))
            .Select(row => $"{row.Item1}: {row.Item2.Length} characters: \"{row.Item2}\"")
            .ToArray();

        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    [Theory]
    [InlineData("offices")]
    [InlineData("JOBS")]
    [InlineData("tower_count")]
    [InlineData("stock")]
    public void AC24_an_unknown_member_of_Offices_throws_ArgumentException(string member)
    {
        // Only meaningful once Offices exists: CityModules.Describe("Offices") must not throw.
        Assert.Equal(OfficesRows[0].Text, CityModules.Describe("Offices"));
        Assert.ThrowsAny<ArgumentException>(() => CityModules.Describe("Offices", member));
    }
}

/// <summary>Spec 039 AC-25: Tuning has the constants of table H.</summary>
public class OfficesTuningTests
{
    public static TheoryData<string, double> TableH() => new()
    {
        { "OfficeJobsPerBuilding", 15 },
        { "OfficeHiresPerBuilding", 5 },
        { "OfficeRevenuePerWorker", 250 },
        { "OfficeSalary", 200 },
        { "OfficeCost", 2500 },
        { "OfficeUpkeep", 40 },
        { "UtilityPerOffice", 4 },
    };

    /// <summary>Read by name, so the test compiles before the constants exist and names the missing ones.</summary>
    [Theory]
    [MemberData(nameof(TableH))]
    public void AC25_Tuning_has_the_constant_with_the_value_of_table_H(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 039 table H: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 039 table H gives {value}.");
    }
}
