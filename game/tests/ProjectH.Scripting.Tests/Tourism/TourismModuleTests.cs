using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Tourism;

// Spec 048 - Tourism: hotels, attractions and marketing campaigns bring paying tourists, and too many of them lower
// happiness. The Scripting criteria of "Module" (AC-1, AC-2), "Building and removing" (AC-3), the script part of
// "Campaigns" (AC-5), the descriptions (AC-17) and the constants (AC-18, AC-25), with the Contract, are here. The month step
// (AC-4, AC-5's Step, AC-6 to AC-11, AC-19 to AC-24, section B) is in TourismMonthStepTests.cs, the grid (C1, the contract
// of BuildingType) in World/TourismPlacementTests.cs, code assistance (AC-16) in CodeAssistance/TourismCodeAssistTests.cs
// and the game (AC-12 to AC-15, the models) in Game/TourismGameTests.cs.
//
// As the spec says: "Script examples start with import Tourism (and the other modules they use) and run on a new
// CityState() unless said otherwise." Every run here starts with import Tourism and import Economy (TourismScript.Run), so
// the first line of an example is line 3. Message parts are compared ignoring case (spec 001).
//
// Earlier tests restated by this spec (a seventeenth module, two new building types, day visitors who bring money in any
// city of 20 people or more, and the texts of D5):
// - spec 006/007: ModuleDescriptionTests (M1 gains Tourism; 148 variables, 70 methods; start_campaign's valid argument);
// - spec 009: DescriptionsTests.TableD (the D4 rows and the D5 texts), Assist.ModuleNames, SuggestionsTests' module sets;
//   spec 016: EconomyVariablesTests (income, expenses); spec 018: HealthModuleTests (happiness); spec 035, 040, 041:
//   UtilitiesModuleTests, SecurityModuleTests, EmergencyModuleTests (their copies of the D5 texts);
// - spec 021: EnumCodeAssistTests (import-line sets);
// - spec 035: UtilityPlantPlacementTests.E1, spec 046: LeisureGridTests.Contract_ and spec 047:
//   CleaningStationPlacementTests.Contract_ (BuildingType gains Attraction and Hotel);
// - the module lists of AdministrationModuleAndEnumTests, UtilitiesModuleTests, TelecomModuleTests, OfficesModuleTests,
//   SecurityModuleTests, EmergencyModuleTests, EducationModuleTests, TransportModuleTests, LeisureModuleTests,
//   EnvironmentModuleTests and StreetsTests.AC15, and the import-line sets of every module's code-assist tests;
// - the money of the month-step tests whose cities have 20 people or more (the note for the qa-agent): CitySimulationTests
//   AC1, AC2, AC3, AC4, AC9 and AC10, CitySimulationVerifyTests.AC1, PopulationGrowthTests.AC1 and UtilitiesMonthStepTests.AC18
//   (UtilitiesMonthStepTests.AC11_D4, named by the note, has no people and keeps its values); Support/Utility.cs orders the
//   attractions' and hotels' utility too;
// - the Godot checks listed in Game/TourismGameTests.cs.

/// <summary>Helpers shared by the spec 048 tests.</summary>
internal static class TourismScript
{
    /// <summary>"Script examples start with import Tourism (and the other modules they use)": Tourism and Economy, always.</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Tourism", "import Economy", .. lines]), Tests.City.Options(city), $"048 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the two imports.</summary>
    public static int Line(int n) => n + 2;

    /// <summary>The variables of AC-1, in order.</summary>
    public static readonly string[] Variables =
    [
        "tourists", "potential_tourists", "organic_tourists", "paid_tourists", "attraction_tourists", "beds", "revenue", "crowding",
        "happiness_penalty", "campaign_count", "campaign_spending", "capacity", "building_count", "hotel_count", "build_cost", "hotel_cost",
    ];

    /// <summary>The methods of AC-1, with their parameters, in order.</summary>
    /// <summary>Restated by spec 056 (A1, AC-19): expand and build_hotel take an optional cell, x? and z?.</summary>
    public static readonly string[] Methods = ["expand(x?, z?)", "contract()", "build_hotel(x?, z?)", "remove_hotel()", "start_campaign(value)"];

    /// <summary>Table E, written here from the spec so the tests do not read the values under test.</summary>
    public const double OrganicTouristsPerPerson = 0.05;
    public const double TouristsPerAttraction = 15;
    public const double BedsPerHotel = 20;
    public const double SpendPerTourist = 20;
    public const double CampaignCostPerTourist = 60;
    public const double CampaignMonths = 6;
    public const double CrowdingThreshold = 25;
    public const double CrowdingPenaltyPerPoint = 0.5;
    public const double CrowdingMaxPenalty = 10;
    public const double AttractionCost = 2000;
    public const double AttractionUpkeep = 30;
    public const double HotelCost = 1500;
    public const double HotelUpkeep = 20;
    public const double UtilityPerAttraction = 4;
    public const double UtilityPerHotel = 3;
    public const double OrganicLeisureBonus = 50;
    public const double OrganicTransportBonus = 25;
    public const double OrganicCrimeThreshold = 50;
    public const double OrganicCrimeMaxCut = 50;
    public const double TouristsPerAttractionNearby = 20;
    public const double AttractionBonusReach = 5;

    /// <summary>A value read through the contract, or the exception a stub throws, so a mismatch is listed rather than thrown.</summary>
    public static string Safe<T>(Func<T> read)
    {
        try
        {
            return Convert.ToString(read(), CultureInfo.InvariantCulture) ?? "null";
        }
        catch (Exception exception)
        {
            return $"<{exception.GetType().Name}>";
        }
    }

    /// <summary>What a script reads: CityModules.ReadText(city, "Tourism", name), or the exception.</summary>
    public static string Reads(CityState city, string name) => Safe(() => CityModules.ReadText(city, "Tourism", name));

    /// <summary>Everything a Tourism method may change, in one line: the counts, the campaigns and the budget.</summary>
    public static string Values(CityState city)
        => string.Create(
            CultureInfo.InvariantCulture,
            $"building_count {city.Tourism.BuildingCount} hotel_count {city.Tourism.HotelCount} campaigns {city.Tourism.Campaigns.Count} pending {city.Tourism.PendingCampaignCost} budget {city.Economy.Budget}");
}

/// <summary>Spec 048 AC-1, AC-2 and the Contract: the module and its variables.</summary>
public class TourismModuleTests
{
    // ---- AC-1 ----

    [Fact]
    public void AC1_CityModules_All_lists_the_sixteen_modules_as_before_then_Tourism()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    [Fact]
    public void AC1_Tourism_has_the_sixteen_variables_in_order()
    {
        var tourism = CityModules.All.SingleOrDefault(module => module.Name == "Tourism");
        Assert.True(tourism is not null, "CityModules.All has no module Tourism.");

        Assert.Equal(TourismScript.Variables, tourism.Variables.ToArray());
    }

    [Fact]
    public void AC1_Tourism_has_the_five_methods_in_order_start_campaign_with_the_parameter_value()
    {
        var tourism = CityModules.All.SingleOrDefault(module => module.Name == "Tourism");
        Assert.True(tourism is not null, "CityModules.All has no module Tourism.");

        Assert.Equal(
            TourismScript.Methods,
            tourism.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());
    }

    /// <summary>A1 / spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_A1_NameNewFile_refuses_Tourism_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("tourism", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"tourism\") accepted the name of the built-in module Tourism.");
        Assert.Contains("Tourism", result.Problem ?? "", StringComparison.Ordinal);
    }

    /// <summary>A6: no staff, budget, tax or ServiceType for Tourism: ServiceType keeps HEALTH alone and TaxType gains nothing.</summary>
    [Fact]
    public void AC1_A6_ServiceType_and_TaxType_gain_no_member_for_Tourism()
    {
        Assert.Equal(["HEALTH", "SECURITY", "EMERGENCY", "EDUCATION"], BuiltinEnums.All.Single(info => info.Name == "ServiceType").Members.ToArray()); // changed by spec 059 (A1): its four members, none for Tourism
        Assert.DoesNotContain("TOURISM", BuiltinEnums.All.Single(info => info.Name == "TaxType").Members);
    }

    /// <summary>A6: "There is no hire_staff()": neither among the methods nor as a variable of staff or budget.</summary>
    [Fact]
    public void AC1_A6_Tourism_has_no_staff_budget_or_tax_member()
    {
        var tourism = CityModules.All.SingleOrDefault(module => module.Name == "Tourism");
        Assert.True(tourism is not null, "CityModules.All has no module Tourism.");

        var members = tourism.Variables.Concat(tourism.Methods.Select(method => method.Name)).ToArray();
        Assert.DoesNotContain(members, member => member.Contains("staff", StringComparison.Ordinal)
            || member.Contains("budget", StringComparison.Ordinal) || member.Contains("tax", StringComparison.Ordinal));
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_on_a_new_city_print_gives_0_0_0_0_0_2000_1500()
        => Script.Run(
                Script.Listing(
                    "import Tourism",
                    "print(Tourism.tourists, Tourism.beds, Tourism.crowding, Tourism.building_count, Tourism.hotel_count, Tourism.build_cost, Tourism.hotel_cost)"),
                City.Options(City.Make()),
                "048 AC-2 print")
            .ShouldSucceedPrinting("0 0 0 0 0 2000 1500");

    /// <summary>A3: "In a new CityState every variable reads 0 except build_cost (2000) and hotel_cost (1500)."</summary>
    [Theory]
    [InlineData("tourists", "0")]
    [InlineData("potential_tourists", "0")]
    [InlineData("organic_tourists", "0")]
    [InlineData("paid_tourists", "0")]
    [InlineData("attraction_tourists", "0")]
    [InlineData("beds", "0")]
    [InlineData("revenue", "0")]
    [InlineData("crowding", "0")]
    [InlineData("happiness_penalty", "0")]
    [InlineData("campaign_count", "0")]
    [InlineData("campaign_spending", "0")]
    [InlineData("capacity", "0")]
    [InlineData("building_count", "0")]
    [InlineData("hotel_count", "0")]
    [InlineData("build_cost", "2000")]
    [InlineData("hotel_cost", "1500")]
    public void AC2_A3_a_new_city_reads_each_variable_as_the_spec_gives(string name, string expected)
        => Assert.Equal(expected, TourismScript.Reads(new CityState(), name));

    [Theory]
    [InlineData("Tourism.tourists = 5", "tourists")]
    [InlineData("Tourism.potential_tourists = 5", "potential_tourists")]
    [InlineData("Tourism.organic_tourists = 5", "organic_tourists")]
    [InlineData("Tourism.paid_tourists = 5", "paid_tourists")]
    [InlineData("Tourism.attraction_tourists = 5", "attraction_tourists")]
    [InlineData("Tourism.beds = 5", "beds")]
    [InlineData("Tourism.revenue = 5", "revenue")]
    [InlineData("Tourism.crowding = 5", "crowding")]
    [InlineData("Tourism.happiness_penalty = 0", "happiness_penalty")]
    [InlineData("Tourism.campaign_count = 1", "campaign_count")]
    [InlineData("Tourism.campaign_spending = 0", "campaign_spending")]
    [InlineData("Tourism.capacity = 50", "capacity")]
    [InlineData("Tourism.building_count = 3", "building_count")]
    [InlineData("Tourism.hotel_count = 3", "hotel_count")]
    [InlineData("Tourism.build_cost = 1", "build_cost")]
    [InlineData("Tourism.hotel_cost = 1", "hotel_cost")]
    public void AC2_A3_assigning_a_variable_is_a_runtime_error_naming_it_read_only(string line, string name)
    {
        var city = City.Make(c => c.Economy.Budget = 2000);
        var outcome = TourismScript.Run(city, $"AC-2 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: TourismScript.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("building_count 0 hotel_count 0 campaigns 0 pending 0 budget 2000", TourismScript.Values(city));
        Assert.Equal("0", TourismScript.Reads(city, "tourists"));
    }

    [Fact]
    public void AC2_without_import_Tourism_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "048 AC-2 Housing");
        var tourism = Script.Run(Script.Listing("print(Tourism.building_count)"), City.Options(City.Make()), "048 AC-2 Tourism");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(tourism.Result?.Success ?? true, "Tourism without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = tourism.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expected.Message.Replace("Housing", "Tourism", StringComparison.Ordinal), actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same kind of line reads the value.</summary>
    [Fact]
    public void AC2_with_import_Tourism_the_module_is_read()
        => Script.Run(Script.Listing("import Tourism", "print(Tourism.building_count)"), City.Options(City.Make()), "048 AC-2 with import")
            .ShouldSucceedPrinting("0");

    /// <summary>A3 "Kind: set": building_count and hotel_count read the counts the host set (the inspector's properties).</summary>
    [Fact]
    public void AC2_A3_building_count_and_hotel_count_read_the_counts_the_host_set()
        => Script.Run(
                Script.Listing("import Tourism", "print(Tourism.building_count, Tourism.hotel_count)"),
                City.Options(City.Make(c =>
                {
                    c.Tourism.BuildingCount = 2;
                    c.Tourism.HotelCount = 3;
                })),
                "048 A3 set")
            .ShouldSucceedPrinting("2 3");

    /// <summary>A3: the computed values read what the month step (or the host) left in the state, as print shows them.</summary>
    [Fact]
    public void AC2_A3_the_computed_variables_read_the_state()
    {
        var city = City.Make(c =>
        {
            c.Tourism.Tourists = 25;
            c.Tourism.PotentialTourists = 35;
            c.Tourism.OrganicTourists = 5;
            c.Tourism.PaidTourists = 10;
            c.Tourism.AttractionTourists = 20;
            c.Tourism.Beds = 20;
            c.Tourism.Revenue = 500;
            c.Tourism.Crowding = 25.5;
            c.Tourism.HappinessPenalty = 0.25;
            c.Tourism.CampaignSpending = 600;
            c.Tourism.Capacity = 50;
        });

        Script.Run(
                Script.Listing(
                    "import Tourism",
                    "print(Tourism.tourists, Tourism.potential_tourists, Tourism.organic_tourists, Tourism.paid_tourists, Tourism.attraction_tourists, Tourism.beds)",
                    "print(Tourism.revenue, Tourism.crowding, Tourism.happiness_penalty, Tourism.campaign_spending, Tourism.capacity)"),
                City.Options(city),
                "048 A3 computed")
            .ShouldSucceedPrinting("25 35 5 10 20 20", "500 25.5 0.25 600 50");
    }

    /// <summary>A3 "campaign_count, read live": the campaigns in the state, counted on every read.</summary>
    [Fact]
    public void AC2_A3_campaign_count_is_the_number_of_campaigns_in_the_state()
    {
        var city = City.Make();
        city.Tourism.Campaigns.Add(new TourismCampaign { TouristsPerMonth = 10, MonthsLeft = 6 });
        city.Tourism.Campaigns.Add(new TourismCampaign { TouristsPerMonth = 5, MonthsLeft = 2 });

        Assert.Equal("2", TourismScript.Safe(() => city.Tourism.CampaignCount));
        Assert.Equal("2", TourismScript.Reads(city, "campaign_count"));
    }

    // ---- Contract ----

    /// <summary>Contract: a new CityState has no attraction, hotel or campaign, and every value 0.</summary>
    [Fact]
    public void Contract_a_new_CityState_has_no_attraction_hotel_or_campaign_and_every_value_0()
    {
        var tourism = new CityState().Tourism;

        Assert.NotNull(tourism);
        Assert.Equal(
            "attractions 0 hotels 0 campaigns 0 count 0 tourists 0 0 0 0 0 beds 0 revenue 0 crowding 0 penalty 0 capacity 0 spending 0 pending 0",
            $"attractions {tourism.BuildingCount} hotels {tourism.HotelCount} campaigns {tourism.Campaigns.Count} count {TourismScript.Safe(() => tourism.CampaignCount)} "
                + $"tourists {tourism.Tourists} {tourism.PotentialTourists} {tourism.OrganicTourists} {tourism.PaidTourists} {tourism.AttractionTourists} "
                + $"beds {tourism.Beds} revenue {tourism.Revenue} crowding {tourism.Crowding} penalty {tourism.HappinessPenalty} capacity {tourism.Capacity} "
                + $"spending {tourism.CampaignSpending} pending {tourism.PendingCampaignCost}");
    }

    /// <summary>Contract: the members of TourismState with the types the spec names; CampaignCount is read-only.</summary>
    [Theory]
    [InlineData("BuildingCount", typeof(int))]
    [InlineData("HotelCount", typeof(int))]
    [InlineData("Tourists", typeof(int))]
    [InlineData("PotentialTourists", typeof(int))]
    [InlineData("OrganicTourists", typeof(int))]
    [InlineData("PaidTourists", typeof(int))]
    [InlineData("AttractionTourists", typeof(int))]
    [InlineData("Beds", typeof(int))]
    [InlineData("Revenue", typeof(double))]
    [InlineData("Crowding", typeof(double))]
    [InlineData("HappinessPenalty", typeof(double))]
    [InlineData("Capacity", typeof(double))]
    [InlineData("Campaigns", typeof(List<TourismCampaign>))]
    [InlineData("CampaignCount", typeof(int))]
    [InlineData("CampaignSpending", typeof(double))]
    [InlineData("PendingCampaignCost", typeof(double))]
    public void Contract_TourismState_has_the_member_with_its_type(string name, Type type)
    {
        var property = typeof(TourismState).GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        Assert.True(property is not null, $"TourismState has no public property {name}.");
        Assert.Equal(type, property!.PropertyType);
        if (name == "CampaignCount")
        {
            Assert.True(property.SetMethod is null || !property.SetMethod.IsPublic, "TourismState.CampaignCount can be set; the Contract makes it read-only.");
        }
    }

    /// <summary>Contract: PendingCampaignCost is hidden from scripts: no variable of Tourism reads it.</summary>
    [Fact]
    public void Contract_PendingCampaignCost_is_not_a_script_variable()
    {
        var tourism = CityModules.All.SingleOrDefault(module => module.Name == "Tourism");
        Assert.True(tourism is not null, "CityModules.All has no module Tourism.");

        Assert.DoesNotContain(tourism.Variables, variable => variable.StartsWith("pending", StringComparison.Ordinal));
        var city = City.Make(c => c.Tourism.PendingCampaignCost = 600);
        Assert.Equal("0", TourismScript.Reads(city, "campaign_spending"));
    }

    // ---- AC-17 ----

    [Fact]
    public void AC17_Describe_returns_exactly_the_texts_of_table_D4()
    {
        var rows = DescriptionsTests.TableD.Where(row => row.Module == "Tourism").ToArray();
        Assert.Equal(22, rows.Length);

        var problems = new List<string>();
        foreach (var (module, member, text) in rows)
        {
            var actual = TourismScript.Safe(() => member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member));
            if (actual != text)
            {
                problems.Add($"Describe(\"Tourism\"{(member == "" ? "" : $", \"{member}\"")}): expected \"{text}\", got \"{actual}\".");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>D5: the descriptions of Economy.income, Economy.expenses and Population.happiness, updated by this spec.</summary>
    [Theory]
    [InlineData("Economy", "income", "The money that came into the city last month, from taxes, utility sold and tourists.")]
    [InlineData("Economy", "expenses", "The money the city spent last month: building upkeep, services, utility bought by itself and marketing campaigns.")]
    [InlineData("Population", "happiness", "How happy people are, from 0 to 100. Services raise it; hospital waits, crime, fires and too many tourists lower it.")]
    public void AC17_D5_Describe_returns_exactly_the_new_text(string module, string member, string text)
        => Assert.Equal(text, CityModules.Describe(module, member));

    /// <summary>AC-17: "as plain text; none is longer than 120 characters" (D4 and D5).</summary>
    [Fact]
    public void AC17_every_text_of_D4_and_D5_is_plain_and_at_most_120_characters()
    {
        var texts = DescriptionsTests.TableD
            .Where(row => row.Module == "Tourism"
                || (row.Module == "Economy" && row.Member is "income" or "expenses")
                || (row.Module == "Population" && row.Member == "happiness"))
            .Select(row => (What: $"{row.Module}.{row.Member}", Text: TourismScript.Safe(() => row.Member == "" ? CityModules.Describe(row.Module) : CityModules.Describe(row.Module, row.Member))))
            .ToArray();
        Assert.Equal(25, texts.Length);

        var problems = texts
            .Where(t => t.Text.Length > 120 || t.Text.Contains('\n') || t.Text.Contains('`') || t.Text.Contains('*') || t.Text.StartsWith('<'))
            .Select(t => $"{t.What}: \"{t.Text}\" ({t.Text.Length} characters)")
            .ToArray();
        Assert.True(problems.Length == 0, string.Join("\n", problems));
    }

    // ---- AC-18, AC-25 ----

    public static TheoryData<string, double> TableE() => new()
    {
        { "OrganicTouristsPerPerson", TourismScript.OrganicTouristsPerPerson },
        { "TouristsPerAttraction", TourismScript.TouristsPerAttraction },
        { "BedsPerHotel", TourismScript.BedsPerHotel },
        { "SpendPerTourist", TourismScript.SpendPerTourist },
        { "CampaignCostPerTourist", TourismScript.CampaignCostPerTourist },
        { "CampaignMonths", TourismScript.CampaignMonths },
        { "CrowdingThreshold", TourismScript.CrowdingThreshold },
        { "CrowdingPenaltyPerPoint", TourismScript.CrowdingPenaltyPerPoint },
        { "CrowdingMaxPenalty", TourismScript.CrowdingMaxPenalty },
        { "AttractionCost", TourismScript.AttractionCost },
        { "AttractionUpkeep", TourismScript.AttractionUpkeep },
        { "HotelCost", TourismScript.HotelCost },
        { "HotelUpkeep", TourismScript.HotelUpkeep },
        { "UtilityPerAttraction", TourismScript.UtilityPerAttraction },
        { "UtilityPerHotel", TourismScript.UtilityPerHotel },
    };

    /// <summary>AC-25: the six constants added by the review of tourists (D-123).</summary>
    public static TheoryData<string, double> NewConstants() => new()
    {
        { "OrganicLeisureBonus", TourismScript.OrganicLeisureBonus },
        { "OrganicTransportBonus", TourismScript.OrganicTransportBonus },
        { "OrganicCrimeThreshold", TourismScript.OrganicCrimeThreshold },
        { "OrganicCrimeMaxCut", TourismScript.OrganicCrimeMaxCut },
        { "TouristsPerAttractionNearby", TourismScript.TouristsPerAttractionNearby },
        { "AttractionBonusReach", TourismScript.AttractionBonusReach },
    };

    [Theory]
    [MemberData(nameof(TableE))]
    public void AC18_Tuning_has_the_constant_of_table_E_with_its_value(string name, double value) => ShouldBeConstant(name, value);

    [Theory]
    [MemberData(nameof(NewConstants))]
    public void AC25_Tuning_has_the_new_constant_with_its_value(string name, double value) => ShouldBeConstant(name, value);

    /// <summary>Rough check: CrowdingMaxPenalty is reached at 45 % crowding (25 + 10 / 0.5).</summary>
    [Fact]
    public void AC18_the_largest_penalty_is_reached_at_45_percent_crowding()
        => Assert.Equal(45, Constant("CrowdingThreshold") + Constant("CrowdingMaxPenalty") / Constant("CrowdingPenaltyPerPoint"), 9);

    private static void ShouldBeConstant(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 048 table E: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {actual}; spec 048 table E gives {value}.");
    }

    private static double Constant(string name)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);
        Assert.True(field is not null, $"Tuning has no public static field {name}.");
        return Convert.ToDouble(field!.GetRawConstantValue(), CultureInfo.InvariantCulture);
    }
}

/// <summary>Spec 048 AC-3 and A4: expand, contract, build_hotel and remove_hotel.</summary>
public class TourismMethodsTests
{
    // ---- AC-3 ----

    [Fact]
    public void AC3_with_budget_4000_an_attraction_and_a_hotel_are_built_then_neither_and_both_are_removed_with_no_money_back()
    {
        var city = City.Make(c => c.Economy.Budget = 4000);

        TourismScript.Run(city, "AC-3",
                "print(Tourism.expand())",
                "print(Tourism.building_count, Economy.budget)",
                "print(Tourism.build_hotel())",
                "print(Tourism.hotel_count, Economy.budget)",
                "print(Tourism.build_hotel(), Tourism.expand())",
                "print(Tourism.building_count, Tourism.hotel_count, Economy.budget)",
                "print(Tourism.contract(), Tourism.remove_hotel())",
                "print(Tourism.building_count, Tourism.hotel_count, Economy.budget)",
                "print(Tourism.contract(), Tourism.remove_hotel())",
                "print(Tourism.building_count, Tourism.hotel_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 2000", "true", "1 500", "false false", "1 1 500", "true true", "0 0 500", "false false", "0 0 500");

        Assert.Equal("building_count 0 hotel_count 0 campaigns 0 pending 0 budget 500", TourismScript.Values(city));
    }

    /// <summary>A4 "when Economy.budget is below the cost": a budget of exactly the cost is enough; a cent less is not.</summary>
    [Theory]
    [InlineData("expand", 2000, "true", "building_count 1 hotel_count 0 campaigns 0 pending 0 budget 0")]
    [InlineData("expand", 1999.99, "false", "building_count 0 hotel_count 0 campaigns 0 pending 0 budget 1999.99")]
    [InlineData("build_hotel", 1500, "true", "building_count 0 hotel_count 1 campaigns 0 pending 0 budget 0")]
    [InlineData("build_hotel", 1499.99, "false", "building_count 0 hotel_count 0 campaigns 0 pending 0 budget 1499.99")]
    public void AC3_A4_a_building_needs_a_budget_of_at_least_its_cost(string method, double budget, string printed, string after)
    {
        var city = City.Make(c => c.Economy.Budget = budget);

        TourismScript.Run(city, $"A4 {method} budget {budget}", $"print(Tourism.{method}())").ShouldSucceedPrinting(printed);

        Assert.Equal(after, TourismScript.Values(city));
    }

    /// <summary>A4: contract() removes attractions only and remove_hotel() hotels only.</summary>
    [Fact]
    public void AC3_A4_contract_and_remove_hotel_each_remove_their_own_building()
    {
        var city = City.Make(c =>
        {
            c.Tourism.BuildingCount = 2;
            c.Tourism.HotelCount = 3;
        });

        TourismScript.Run(city, "A4 own building", "print(Tourism.contract())", "print(Tourism.building_count, Tourism.hotel_count)",
                "print(Tourism.remove_hotel())", "print(Tourism.building_count, Tourism.hotel_count)")
            .ShouldSucceedPrinting("true", "1 3", "true", "1 2");
    }

    /// <summary>
    /// "expand(1) and build_hotel(1) give the error any module method gives for a wrong number of arguments" (D-031): the
    /// same program with Health's expand, which takes the same parameters (none, or x? and z? since spec 056), its module name replaced.
    /// </summary>
    // Restated by spec 056 (A3): Health.expand(1, 2) builds a hospital on cell (1, 2) now, so the last row has three
    // values, a wrong number for both modules ("takes 0 or 2 values (x?, z?)").
    [Theory]
    [InlineData("expand(1)", "expand(1)")]
    [InlineData("contract(1)", "contract(1)")]
    [InlineData("build_hotel(1)", "expand(1)")]
    [InlineData("remove_hotel(1)", "contract(1)")]
    [InlineData("expand(1, 2, 3)", "expand(1, 2, 3)")]
    public void AC3_a_wrong_number_of_arguments_gives_the_error_any_module_method_gives_and_changes_nothing(string call, string healthCall)
    {
        var earlier = Script.Run(
            Script.Listing("import Health", "import Economy", $"Health.{healthCall}"),
            City.Options(City.Make(c =>
            {
                c.Economy.Budget = 9000;
                c.Health.BuildingCount = 1;
            })),
            $"048 AC-3 Health.{healthCall}");
        Assert.False(earlier.Result?.Success ?? true, $"Setup: Health.{healthCall} succeeded.");
        var expected = earlier.Result!.Error!;
        var method = call[..call.IndexOf('(')];
        var healthMethod = healthCall[..healthCall.IndexOf('(')];

        var city = City.Make(c =>
        {
            c.Economy.Budget = 9000;
            c.Tourism.BuildingCount = 1;
            c.Tourism.HotelCount = 1;
        });
        var outcome = TourismScript.Run(city, $"AC-3 {call}", $"Tourism.{call}").ShouldFail(expected.Kind, line: expected.Line, column: expected.Column + ("Tourism".Length - "Health".Length), prints: []);

        Assert.Equal(
            Regex.Replace(expected.Message.Replace("Health", "Tourism", StringComparison.Ordinal), $@"\b{healthMethod}\b", method),
            outcome.Result!.Error!.Message);
        Assert.Equal("building_count 1 hotel_count 1 campaigns 0 pending 0 budget 9000", TourismScript.Values(city));
    }

    /// <summary>
    /// A4, C1: expand() and build_hotel() never return false for want of a grid cell: with every one of the 1681 cells taken
    /// by a house, an attraction and a hotel are still built, paid and counted (they wait unplaced; see TourismPlacementTests).
    /// </summary>
    [Fact]
    public void AC3_A4_C1_expand_and_build_hotel_succeed_on_a_full_grid()
    {
        var city = City.Make(c =>
        {
            c.Housing.BuildingCount = 41 * 41;
            c.Economy.Budget = 3500;
        });
        city.Grid.Sync(city);
        Assert.False(city.Grid.Buildings.Count < 41 * 41, "Setup: the 1681 houses do not fill the grid.");

        TourismScript.Run(city, "A4 full grid", "print(Tourism.expand(), Tourism.build_hotel())", "print(Tourism.building_count, Tourism.hotel_count)")
            .ShouldSucceedPrinting("true true", "1 1");

        Assert.Equal("building_count 1 hotel_count 1 campaigns 0 pending 0 budget 0", TourismScript.Values(city));
    }

    /// <summary>A4: "A building's effect shows at the next month step": expand and build_hotel change no computed value at once.</summary>
    [Fact]
    public void AC3_A4_a_new_building_changes_no_computed_value_until_the_next_step()
    {
        var city = City.Make(c => c.Economy.Budget = 3500);

        TourismScript.Run(city, "A4 effect at the next step",
                "print(Tourism.expand(), Tourism.build_hotel())",
                "print(Tourism.tourists, Tourism.attraction_tourists, Tourism.beds, Tourism.capacity, Tourism.revenue)")
            .ShouldSucceedPrinting("true true", "0 0 0 0 0");
    }
}

/// <summary>Spec 048 AC-5 and A5: start_campaign in a run (its Step is in TourismMonthStepTests).</summary>
public class TourismCampaignMethodTests
{
    // ---- AC-5 ----

    [Fact]
    public void AC5_with_budget_1000_a_campaign_of_600_starts_at_once_and_takes_no_money_then_500_more_is_refused()
    {
        var city = City.Make(c => c.Economy.Budget = 1000);

        TourismScript.Run(city, "AC-5",
                "print(Tourism.start_campaign(600))",
                "print(Economy.budget, Tourism.campaign_count, Tourism.campaign_spending)",
                "print(Tourism.start_campaign(500))",
                "print(Economy.budget, Tourism.campaign_count)")
            .ShouldSucceedPrinting("true", "1000 1 0", "false", "1000 1");

        Assert.Equal("building_count 0 hotel_count 0 campaigns 1 pending 600 budget 1000", TourismScript.Values(city));
        Assert.Equal("10 6", $"{city.Tourism.Campaigns[0].TouristsPerMonth} {city.Tourism.Campaigns[0].MonthsLeft}");
    }

    /// <summary>A5: "below value plus the values of the campaigns started since the last month step": exactly that is enough.</summary>
    [Theory]
    [InlineData(1100, "true", 2)]
    [InlineData(1099.99, "false", 1)]
    public void AC5_A5_a_second_campaign_needs_the_budget_to_cover_both(double budget, string printed, int campaigns)
    {
        var city = City.Make(c => c.Economy.Budget = budget);

        TourismScript.Run(city, $"A5 budget {budget}", "print(Tourism.start_campaign(600))", "print(Tourism.start_campaign(500))", "print(Tourism.campaign_count)")
            .ShouldSucceedPrinting("true", printed, $"{campaigns}");

        Assert.Equal(campaigns, city.Tourism.Campaigns.Count);
        Assert.Equal(campaigns == 2 ? 1100 : 600, city.Tourism.PendingCampaignCost, 6);
        Assert.Equal(budget, city.Economy.Budget);
    }

    /// <summary>A5: a single campaign of exactly the budget starts; a cent more does not.</summary>
    [Theory]
    [InlineData(600, "true")]
    [InlineData(600.01, "false")]
    public void AC5_A5_a_campaign_of_exactly_the_budget_starts(double value, string printed)
    {
        var city = City.Make(c => c.Economy.Budget = 600);

        TourismScript.Run(city, $"A5 value {value}", $"print(Tourism.start_campaign({value.ToString(CultureInfo.InvariantCulture)}))")
            .ShouldSucceedPrinting(printed);

        Assert.Equal(printed == "true" ? 1 : 0, city.Tourism.Campaigns.Count);
    }

    /// <summary>A5: "the campaign starts with TouristsPerMonth = floor(value / CampaignCostPerTourist) and CampaignMonths months left"; fractions are allowed.</summary>
    [Theory]
    [InlineData("600", 10)]
    [InlineData("650", 10)]
    [InlineData("300", 5)]
    [InlineData("30", 0)]
    [InlineData("90.5", 1)]
    [InlineData("59.99", 0)]
    public void AC5_A5_a_campaign_brings_floor_of_value_over_60_a_month_for_6_months(string value, int touristsPerMonth)
    {
        var city = City.Make(c => c.Economy.Budget = 10000);

        TourismScript.Run(city, $"A5 {value}", $"print(Tourism.start_campaign({value}))").ShouldSucceedPrinting("true");

        Assert.Single(city.Tourism.Campaigns);
        Assert.Equal($"{touristsPerMonth} 6", $"{city.Tourism.Campaigns[0].TouristsPerMonth} {city.Tourism.Campaigns[0].MonthsLeft}");
        Assert.Equal(double.Parse(value, CultureInfo.InvariantCulture), city.Tourism.PendingCampaignCost, 9);
    }

    /// <summary>
    /// AC-5: start_campaign(0), (-5) and ("big") are Runtime errors whose message contains start_campaign, at the method name
    /// (A5), and change nothing. So are the other values that are not a number above 0.
    /// </summary>
    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("\"big\"")]
    [InlineData("\"600\"")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("TaxType.HOUSING")]
    [InlineData("-0.5")]
    public void AC5_a_value_that_is_not_a_number_above_0_is_a_runtime_error_at_the_method_name_and_changes_nothing(string value)
    {
        var city = City.Make(c => c.Economy.Budget = 1000);
        var line = $"Tourism.start_campaign({value})";

        var outcome = TourismScript.Run(city, $"AC-5 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: TourismScript.Line(1), column: "Tourism.".Length + 1, messageContains: ["start_campaign"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("building_count 0 hotel_count 0 campaigns 0 pending 0 budget 1000", TourismScript.Values(city));
    }

    [Fact]
    public void AC5_start_campaign_without_an_argument_gives_the_error_for_a_wrong_number_of_arguments()
    {
        // The error any module method gives for a wrong number of arguments: Utilities.buy(), which takes one argument too.
        var earlier = Script.Run(Script.Listing("import Utilities", "import Economy", "Utilities.buy()"), City.Options(City.Make(c => c.Economy.Budget = 1000)), "048 AC-5 buy()");
        Assert.False(earlier.Result?.Success ?? true, "Setup: Utilities.buy() succeeded.");
        var expected = earlier.Result!.Error!;

        var city = City.Make(c => c.Economy.Budget = 1000);
        var outcome = TourismScript.Run(city, "AC-5 start_campaign()", "Tourism.start_campaign()")
            .ShouldFail(expected.Kind, line: expected.Line, prints: []);

        Assert.Equal(
            Regex.Replace(Regex.Replace(expected.Message.Replace("Utilities", "Tourism", StringComparison.Ordinal), @"\bbuy\b", "start_campaign"), @"\bamount\b", "value"),
            outcome.Result!.Error!.Message);
        Assert.Equal("building_count 0 hotel_count 0 campaigns 0 pending 0 budget 1000", TourismScript.Values(city));
    }

    /// <summary>A5: "Campaigns add up: several can run at once": campaign_count rises with each one.</summary>
    [Fact]
    public void AC5_A5_campaigns_add_up_and_campaign_count_rises_at_once()
    {
        var city = City.Make(c => c.Economy.Budget = 1000);

        TourismScript.Run(city, "A5 add up",
                "print(Tourism.start_campaign(100), Tourism.campaign_count)",
                "print(Tourism.start_campaign(200), Tourism.campaign_count)",
                "print(Tourism.start_campaign(300), Tourism.campaign_count)")
            .ShouldSucceedPrinting("true 1", "true 2", "true 3");

        Assert.Equal(600, city.Tourism.PendingCampaignCost, 9);
        Assert.Equal(1000, city.Economy.Budget);
    }

    /// <summary>
    /// A5: a value whose floor(value / 60) is above int.MaxValue gives a campaign of exactly int.MaxValue tourists a month,
    /// and its whole value waits to be charged.
    /// </summary>
    [Fact]
    public void AC5_A5_a_huge_value_gives_a_campaign_of_int_MaxValue_tourists_a_month()
    {
        var city = City.Make(c => c.Economy.Budget = 1e31);

        // 300000000000 / 60 = 5000000000, above int.MaxValue.
        TourismScript.Run(city, "A5 huge", "print(Tourism.start_campaign(300000000000))").ShouldSucceedPrinting("true");

        Assert.Single(city.Tourism.Campaigns);
        Assert.Equal(int.MaxValue, city.Tourism.Campaigns[0].TouristsPerMonth);
        Assert.Equal(3e11, city.Tourism.PendingCampaignCost);
    }

    /// <summary>A5, AC-5: the campaign takes no money at once, so the budget is unchanged after the run, whatever it started at.</summary>
    [Fact]
    public void AC5_A5_a_campaign_leaves_the_budget_as_it_was()
    {
        var city = City.Make(c => c.Economy.Budget = 1234.5);

        TourismScript.Run(city, "A5 budget", "print(Tourism.start_campaign(1000), Economy.budget)").ShouldSucceedPrinting("true 1234.5");

        Assert.Equal(1234.5, city.Economy.Budget);
    }
}
