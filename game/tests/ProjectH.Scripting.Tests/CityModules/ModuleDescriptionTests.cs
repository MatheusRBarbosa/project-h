using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 007 (city-state node and modules panel), "Module description (Scripting)": AC-1 to AC-3, on the public
/// contract <see cref="CityModules.All"/> and <see cref="CityModules.ReadText"/>.
/// </summary>
public class ModuleDescriptionTests
{
    /// <summary>
    /// Spec 006 M1, as AC-1 states it: module, variables in order, methods in order with their parameter names.
    /// Spec 016 AC-18 adds employment_rate last in Population, stock last in Commercial and revenue last in Industry.
    /// Spec 017 AC-9 adds build_cost last in Housing, Commercial, Industry and Health.
    /// Spec 018 AC-12 adds rooms then treatment_rate after Health's other variables, before build_cost.
    /// Spec 019 AC-10 adds availability after building_count, before build_cost, in Housing.
    /// Spec 033 AC-1 adds Administration seventh: district_count; create_district(name, x1, z1, x2, z2, ...zones) and
    /// set_zones(name, ...zones).
    /// Spec 035 AC-1 adds utility_import_price and utility_export_price after Economy's maintenance_cost, and Utilities
    /// eighth: 14 variables; build_plant(), remove_plant(), buy(amount), set_surplus(mode).
    /// Spec 037 AC-1 adds Telecom ninth: tower_count, tower_cost, tower_radius, covered_houses, coverage, happiness_bonus;
    /// expand(), contract(), build_tower(x, z), remove_tower(x, z).
    /// Spec 039 AC-1 adds office_tax_rate right after Economy's industry_tax_rate, and Offices tenth: demand, capacity,
    /// building_count, jobs, revenue, build_cost; expand(), contract().
    /// Spec 040 AC-1 adds Security eleventh: its 14 variables; expand(), contract(), hire_staff(), fire_staff(),
    /// build_prison(), remove_prison().
    /// Spec 041 AC-1 adds Emergency twelfth: its 12 variables; expand(), contract(), hire_staff(), fire_staff(), prioritize(id),
    /// incident_id(index), incident_stage(id), incident_has_truck(id).
    /// Spec 043 AC-1 adds Education thirteenth: its 10 variables; nine methods, each with one parameter, level.
    /// Spec 045 AC-1 adds Transport fourteenth: its 9 variables; create_line(name, mode), remove_line(name), add_stop(name, x, z),
    /// remove_stop(name, x, z), line_name(index), line_mode(name), line_stop_count(name), stop_x(name, index), stop_z(name, index).
    /// Spec 046 AC-1 adds Leisure fifteenth: building_count, covered_houses, coverage, happiness_bonus; build(type, x, z),
    /// remove(x, z), expand(type), contract(type), count(type), cost(type), radius(type).
    /// Spec 047 AC-1 adds Environment sixteenth: air_quality, water_quality, air_emissions, water_emissions, cleaning,
    /// leisure_cleaning, capacity, sickness_bonus, building_count, build_cost; expand(), contract().
    /// Spec 048 AC-1 adds Tourism seventeenth: its 16 variables; expand(), contract(), build_hotel(), remove_hotel(),
    /// start_campaign(value).
    /// Spec 049 AC-1 adds NaturalEvents eighteenth: earthquake, earthquake_strength, earthquake_count, buildings_lost,
    /// earthquake_forecast, forecast_strength; no methods.
    /// Spec 051 AC-1 adds ForeignEvents nineteenth: world_economy, forecast, price_factor, immigrants, tourism_factor; no
    /// methods.
    /// Spec 052 AC-1 adds InternalEvents twentieth: economic_crisis, crisis_forecast, production_cut, outbreak,
    /// outbreak_forecast, extra_sickness, festival, festival_forecast; no methods.
    /// Restated by spec 055 (AC-5): Population gains needs, next_need_at last; Transport, Telecom and Leisure gain needed last;
    /// Health and Security gain needed, happiness_bonus last; Education gains happiness_bonus last; methods unchanged.
    /// Restated by spec 056 (A1, C, AC-19): the build methods of A1 take an optional cell (x?, z?, after level for
    /// build_school), and houses_in_range is added last to Administration (x, z, radius), Telecom (x, z), Transport
    /// (mode, x, z) and Leisure (type, x, z).
    /// Restated by spec 050 (AC-1, G3): Economy gains basic_export_price, intermediate_export_price and high_tech_export_price
    /// last; Industry's methods are expand(tier?), contract(tier?), buildings(tier), workers(tier), output(tier),
    /// exported(tier), tier_demand(tier), cost(tier); Commercial gains stock_of(tier) and sold(tier).
    /// Restated by spec 068 (A5, AC-10): Economy gains debt_months and debt_limit last, after high_tech_export_price.
    /// Changed by spec 059 (AC-2): Health gains budget_bonus right after budget; Security, Emergency and Education gain budget
    /// and budget_bonus last; Population gains off_work last.
    /// </summary>
    private static readonly (string Name, string[] Variables, (string Name, string[] Parameters)[] Methods)[] M1 =
    [
        ("Population", ["count", "growth", "happiness", "employment_rate", "needs", "next_need_at", "off_work", "children"], []), // changed by spec 055 (AC-5); changed by spec 059 (AC-2); changed by spec 061 (F1): children last
        ("Economy",
            ["budget", "income", "expenses", "profit", "housing_tax_rate", "commercial_tax_rate", "industry_tax_rate", "office_tax_rate", "tax_revenue", "maintenance_cost",
                "utility_import_price", "utility_export_price", "basic_export_price", "intermediate_export_price", "high_tech_export_price",
                "debt_months", "debt_limit"], // restated by spec 068 (A5, AC-10)
            [("set_tax_rate", ["module", "rate"]), ("set_budget", ["module", "amount"])]),
        ("Housing", ["demand", "capacity", "building_count", "availability", "build_cost"], [("expand", []), ("contract", [])]),
        ("Commercial", ["demand", "capacity", "building_count", "jobs", "revenue", "stock", "build_cost"],
            [("expand", []), ("contract", []), ("stock_of", ["tier"]), ("sold", ["tier"])]),
        ("Industry", ["demand", "capacity", "building_count", "production", "jobs", "revenue", "build_cost"],
            [("expand", ["tier?"]), ("contract", ["tier?"]), ("buildings", ["tier"]), ("workers", ["tier"]), ("output", ["tier"]),
                ("exported", ["tier"]), ("tier_demand", ["tier"]), ("cost", ["tier"])]),
        ("Health",
            ["demand", "capacity", "building_count", "staff_count", "waiting_time", "unattended_patients", "budget", "budget_bonus", "operational_cost",
                "rooms", "treatment_rate", "build_cost", "needed", "happiness_bonus"], // changed by spec 055 (AC-5); changed by spec 059 (AC-2): budget_bonus
            [("expand", ["x?", "z?"]), ("contract", []), ("hire_staff", []), ("fire_staff", [])]),
        ("Administration", ["district_count"],
            [("create_district", ["name", "x1", "z1", "x2", "z2", "...zones"]), ("set_zones", ["name", "...zones"]),
                ("houses_in_range", ["x", "z", "radius"])]),
        ("Utilities",
            ["consumption", "production", "imported", "exported", "wasted", "shortage", "supply", "essential_supply", "self_supplied",
                "ordered", "plant_count", "plant_cost", "surplus_mode", "export_revenue",
                "storage_count", "storage_capacity", "stored", "drawn", "storage_cost"], // changed by spec 036 (A1, AC-1)
            [("build_plant", ["x?", "z?"]), ("remove_plant", []), ("buy", ["amount"]), ("set_surplus", ["mode"]),
                ("build_storage", ["x?", "z?"]), ("remove_storage", [])]), // changed by spec 036 (A2, AC-1)
        ("Telecom",
            ["tower_count", "tower_cost", "tower_radius", "covered_houses", "coverage", "happiness_bonus", "needed"], // changed by spec 055 (AC-5)
            [("expand", []), ("contract", []), ("build_tower", ["x", "z"]), ("remove_tower", ["x", "z"]), ("houses_in_range", ["x", "z"])]),
        ("Offices", ["demand", "capacity", "building_count", "jobs", "revenue", "build_cost"], [("expand", []), ("contract", [])]),
        ("Security",
            ["crime", "capacity", "building_count", "staff_count", "car_count", "cars_on_duty", "prison_count", "prison_places", "prisoners",
                "arrests", "let_go", "operational_cost", "build_cost", "prison_cost", "needed", "happiness_bonus", "budget", "budget_bonus"], // changed by spec 055 (AC-5); changed by spec 059 (AC-2)
            [("expand", ["x?", "z?"]), ("contract", []), ("hire_staff", []), ("fire_staff", []), ("build_prison", ["x?", "z?"]), ("remove_prison", [])]),
        ("Emergency",
            ["capacity", "building_count", "staff_count", "truck_count", "trucks_on_duty", "trucks_busy", "incidents", "fires",
                "fires_put_out", "houses_lost", "operational_cost", "build_cost", "budget", "budget_bonus"], // changed by spec 059 (AC-2)
            [("expand", ["x?", "z?"]), ("contract", []), ("hire_staff", []), ("fire_staff", []), ("prioritize", ["id"]), ("incident_id", ["index"]),
                ("incident_stage", ["id"]), ("incident_has_truck", ["id"])]),
        ("Education",
            ["education_level", "uneducated", "basic_educated", "middle_educated", "advanced_educated", "capacity", "building_count",
                "staff_count", "graduates", "operational_cost", "happiness_bonus", "budget", "budget_bonus",
                "research_centres", "research_cost", "research_bonus"], // changed by spec 055 (AC-5); changed by spec 059 (AC-2); changed by spec 060 (C2)
            [("build_school", ["level", "x?", "z?"]), ("remove_school", ["level"]), ("hire_staff", ["level"]), ("fire_staff", ["level"]),
                ("schools", ["level"]), ("seats", ["level"]), ("students", ["level"]), ("teachers", ["level"]), ("school_cost", ["level"]),
                ("build_research_centre", ["x?", "z?"]), ("remove_research_centre", [])]), // changed by spec 060 (C2)
        ("Transport",
            ["line_count", "stop_count", "bus_stop_cost", "metro_station_cost", "bus_stop_radius", "metro_station_radius", "covered_houses",
                "coverage", "happiness_bonus", "needed"], // changed by spec 055 (AC-5)
            [("create_line", ["name", "mode"]), ("remove_line", ["name"]), ("add_stop", ["name", "x", "z"]), ("remove_stop", ["name", "x", "z"]),
                ("line_name", ["index"]), ("line_mode", ["name"]), ("line_stop_count", ["name"]), ("stop_x", ["name", "index"]),
                ("stop_z", ["name", "index"]), ("houses_in_range", ["mode", "x", "z"])]),
        ("Leisure",
            ["building_count", "covered_houses", "coverage", "happiness_bonus", "needed"], // changed by spec 055 (AC-5)
            [("build", ["type", "x", "z"]), ("remove", ["x", "z"]), ("expand", ["type"]), ("contract", ["type"]), ("count", ["type"]),
                ("cost", ["type"]), ("radius", ["type"]), ("houses_in_range", ["type", "x", "z"])]),
        ("Environment",
            ["air_quality", "water_quality", "air_emissions", "water_emissions", "cleaning", "leisure_cleaning", "capacity",
                "sickness_bonus", "building_count", "build_cost"],
            [("expand", ["x?", "z?"]), ("contract", [])]),
        ("Tourism",
            ["tourists", "potential_tourists", "organic_tourists", "paid_tourists", "attraction_tourists", "beds", "revenue", "crowding",
                "happiness_penalty", "campaign_count", "campaign_spending", "capacity", "building_count", "hotel_count", "build_cost", "hotel_cost"],
            [("expand", ["x?", "z?"]), ("contract", []), ("build_hotel", ["x?", "z?"]), ("remove_hotel", []), ("start_campaign", ["value"])]),
        ("NaturalEvents",
            ["earthquake", "earthquake_strength", "earthquake_count", "buildings_lost", "earthquake_forecast", "forecast_strength"],
            []),
        ("ForeignEvents", ["world_economy", "forecast", "price_factor", "immigrants", "tourism_factor",
            "energy_crisis", "energy_crisis_forecast"], []), // restated by spec 051 (A1): ForeignEvents nineteenth; changed by spec 058 (A1): two values after tourism_factor
        ("InternalEvents",
            ["economic_crisis", "crisis_forecast", "production_cut", "outbreak", "outbreak_forecast", "extra_sickness", "festival", "festival_forecast"],
            []), // restated by spec 052 (A1, D-123 amendment): InternalEvents twentieth
    ];

    /// <summary>The city of spec 006 AC-1.</summary>
    private static CityState Spec006Ac1City() => City.Make(city =>
    {
        city.Population.Count = 1200;
        city.Population.Growth = 15;
        city.Population.Happiness = 72.5;

        city.Economy.Budget = 5000;
        city.Economy.Income = 900;
        city.Economy.Expenses = 650;
        city.Economy.HousingTaxRate = 10;
        city.Economy.CommercialTaxRate = 12.5;
        city.Economy.IndustryTaxRate = 8;
        city.Economy.TaxRevenue = 300;
        city.Economy.MaintenanceCost = 120;

        city.Housing.Demand = 40;
        city.Housing.Capacity = 85;
        city.Housing.BuildingCount = 30;

        city.Commercial.Demand = 25;
        city.Commercial.Capacity = 60;
        city.Commercial.BuildingCount = 12;
        city.Commercial.Jobs = 340;
        city.Commercial.Revenue = 410.5;

        city.Industry.Demand = 18;
        city.Industry.Capacity = 70;
        city.Industry.BuildingCount = 6;
        city.Industry.Production = 950;
        city.Industry.Jobs = 210;

        city.Health.Demand = 33;
        city.Health.Capacity = 90;
        city.Health.BuildingCount = 2;
        city.Health.StaffCount = 14;
        city.Health.WaitingTime = 3.5;
        city.Health.UnattendedPatients = 7;
        city.Health.Budget = 200;
        city.Health.BaseCost = 1000;
        // Changed by spec 059 (B2): HealthState.BaseSalary is gone; health staff earn ServiceSalary (100).
    });

    // ---- AC-1 ----

    [Fact]
    public void AC1_All_lists_the_modules_in_order() // restated by spec 039: ten modules; by spec 040: eleven; by spec 041: twelve; by spec 043: thirteen; by spec 045: fourteen; by spec 046: fifteen; by spec 047: sixteen; by spec 048: seventeen; by spec 049: eighteen; by spec 051: nineteen
    {
        var names = CityModules.All.Select(module => module.Name).ToArray();

        Assert.Equal(M1.Select(module => module.Name), names);
    }

    [Fact]
    public void AC1_each_modules_variables_are_those_of_spec006_M1_in_order()
    {
        var all = CityModules.All;
        var problems = new List<string>();
        foreach (var (name, variables, _) in M1)
        {
            var module = all.SingleOrDefault(module => module.Name == name);
            if (module is null)
            {
                problems.Add($"CityModules.All has no module {name}.");
                continue;
            }

            if (!module.Variables.SequenceEqual(variables, StringComparer.Ordinal))
            {
                problems.Add($"{name}.Variables: expected [{string.Join(", ", variables)}], got [{string.Join(", ", module.Variables)}].");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void AC1_each_modules_methods_are_those_of_spec006_M1_in_order_with_their_parameter_names()
    {
        var all = CityModules.All;
        var problems = new List<string>();
        foreach (var (name, _, methods) in M1)
        {
            var module = all.SingleOrDefault(module => module.Name == name);
            if (module is null)
            {
                problems.Add($"CityModules.All has no module {name}.");
                continue;
            }

            var expected = methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray();
            var actual = module.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray();
            if (!actual.SequenceEqual(expected, StringComparer.Ordinal))
            {
                problems.Add($"{name}.Methods: expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}].");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void AC1_no_module_lists_base_cost_or_base_salary()
    {
        var hidden = CityModules.All
            .SelectMany(module => module.Variables.Concat(module.Methods.Select(method => method.Name)).Select(member => $"{module.Name}.{member}"))
            .Where(member => member.EndsWith(".base_cost", StringComparison.Ordinal) || member.EndsWith(".base_salary", StringComparison.Ordinal))
            .ToArray();

        Assert.True(hidden.Length == 0, $"CityModules.All lists host-only values: {string.Join(", ", hidden)}.");
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_every_listed_variable_prints_exactly_its_ReadText()
    {
        var all = CityModules.All;
        var problems = new List<string>();

        // So the check cannot pass on a short list: spec 006 M1 has 33 variables, spec 016 adds 3, spec 017 adds 4, spec 018 adds 2,
        // spec 019 adds 1, spec 033 adds 1, spec 035 adds 16 (2 prices, 14 Utilities variables), spec 037 adds 6, spec 039
        // adds 7 (office_tax_rate and the 6 of Offices) spec 040 adds 14 (Security), spec 041 adds 12 (Emergency) and spec 043
        // adds 10 (Education) (AC-1 checks which). Restated by spec 045: Transport adds 9. Restated by spec 046: Leisure adds 4. Restated by spec 047: Environment adds 10. Restated by spec 048: Tourism adds 16. Restated by spec 049: NaturalEvents adds 6. Restated by spec 050: Economy adds its 3 export prices. Restated by spec 051: ForeignEvents adds 5. Restated by spec 052: InternalEvents adds 8. Changed by spec 055: needs, next_need_at, five needed and three happiness_bonus add 10. Restated by spec 068 (A5): Economy adds debt_months and debt_limit.
        var count = all.Sum(module => module.Variables.Count);
        // Changed by spec 036 (A1): Utilities adds storage_count, storage_capacity, stored, drawn and storage_cost: 187.
        // Changed by spec 058 (A1): ForeignEvents adds energy_crisis and energy_crisis_forecast: 189.
        // Changed by spec 059 (AC-2): Health adds budget_bonus, Security, Emergency and Education budget and budget_bonus, and
        // Population off_work: 197.
        // Changed by spec 060 (C2): Education adds research_centres, research_cost and research_bonus: 200.
        // Changed by spec 061 (F1): Population adds children: 201.
        if (count != 201)
        {
            problems.Add($"CityModules.All lists {count} variables in all; spec 006 M1 and specs 016 to 019, 033, 035, 036, 037, 039, 040, 041, 043, 045, 046, 047, 048, 049, 050, 051, 052, 055, 058, 059, 060, 061 and 068 have 201.");
        }

        foreach (var module in all)
        {
            foreach (var variable in module.Variables)
            {
                var city = Spec006Ac1City();
                var expected = CityModules.ReadText(city, module.Name, variable);
                var outcome = Script.Run(Script.Listing($"import {module.Name}", $"print({module.Name}.{variable})"), City.Options(city));

                var printed = outcome.Printed.Count == 1 ? outcome.Printed[0] : $"({outcome.Printed.Count} lines)";
                if (outcome.Result is not { Success: true } || printed != expected)
                {
                    problems.Add($"print({module.Name}.{variable}) printed {printed} (success: {outcome.Result?.Success}, error: {outcome.Result?.Error?.Message}); ReadText gives \"{expected}\".");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void AC2_every_listed_method_can_be_called_with_valid_arguments()
    {
        var all = CityModules.All;
        var problems = new List<string>();

        // Spec 006 M1 has 12 methods; spec 033 adds create_district and set_zones, spec 035 the four of Utilities, spec 037
        // the four of Telecom, spec 039 the two of Offices, spec 040 the six of Security, spec 041 the eight of Emergency and spec
        // 043 the nine of Education (AC-1 checks which). Restated by spec 045: Transport adds nine. Restated by spec 046: Leisure adds seven. Restated by spec 047: Environment adds two. Restated by spec 048: Tourism adds five. Restated by spec 056: the four houses_in_range. Spec 049: NaturalEvents adds none. Restated by spec 050: Industry adds six readings and Commercial two.
        var count = all.Sum(module => module.Methods.Count);
        // Changed by spec 036 (A2): Utilities adds build_storage and remove_storage: 84.
        // Changed by spec 060 (C2): Education adds build_research_centre and remove_research_centre: 86.
        if (count != 86)
        {
            problems.Add($"CityModules.All lists {count} methods in all; spec 006 M1, spec 033, spec 035, spec 036, spec 037, spec 039, spec 040, spec 041, spec 043, spec 045, spec 046, spec 047, spec 048, spec 050, spec 056 and spec 060 have 86.");
        }

        foreach (var module in all)
        {
            foreach (var method in module.Methods)
            {
                var arguments = method.Name switch
                {
                    "set_tax_rate" => "\"housing\", 5",
                    "set_budget" => "\"health\", 5",
                    // Spec 033: valid arguments; set_zones of an unknown district gives back false, which is a success.
                    "create_district" => "\"A\", 0, 0, 0, 0, ZoneType.HOUSING",
                    "set_zones" => "\"A\", ZoneType.HOUSING",
                    // Spec 035: buy needs an amount above 0, set_surplus a SurplusMode.
                    "buy" => "5",
                    "set_surplus" => "SurplusMode.SELL",
                    // Spec 037: a grid cell, each coordinate from -20 to 20 (false when taken or empty is a success).
                    "build_tower" or "remove_tower" => "0, 0",
                    // Spec 041: one whole number (0 or false when it names no incident is a success).
                    "prioritize" or "incident_id" or "incident_stage" or "incident_has_truck" => "1",
                    // Spec 043: a taught level (false when the budget is short or nobody is free is a success).
                    // Changed by spec 060 (C2): the research centre's methods take no level (build_research_centre with no cell).
                    "build_research_centre" or "remove_research_centre" => "",
                    _ when module.Name == "Education" => "EducationLevel.BASIC",
                    // Spec 046: a LeisureType, and for build and remove a grid cell (false when taken, empty or short of money is a success).
                    "houses_in_range" when module.Name == "Leisure" => "LeisureType.PARK, 0, 0", // spec 056
                    "build" when module.Name == "Leisure" => "LeisureType.PARK, 0, 0",
                    "remove" when module.Name == "Leisure" => "0, 0",
                    _ when module.Name == "Leisure" => "LeisureType.PARK",
                    // Spec 045: a line name, a mode, a grid corner or an index (false or null for no such line is a success).
                    "create_line" => "\"A\", TransportMode.BUS",
                    "remove_line" or "line_mode" or "line_stop_count" => "\"A\"",
                    "add_stop" or "remove_stop" => "\"A\", 0, 0",
                    "line_name" => "0",
                    "stop_x" or "stop_z" => "\"A\", 0",
                    // Spec 048: a campaign value above 0 (false when the budget is short is a success).
                    "start_campaign" => "5",
                    // Spec 056: the four houses_in_range, each with valid arguments (a count is a success).
                    "houses_in_range" when module.Name == "Administration" => "0, 0, 1",
                    "houses_in_range" when module.Name == "Transport" => "TransportMode.BUS, 0, 0",
                    "houses_in_range" when module.Name == "Telecom" => "0, 0",
                    // Spec 050: the readings take an IndustryTier (expand and contract may too; without one they act on basic).
                    "buildings" or "workers" or "output" or "exported" or "tier_demand" or "cost" when module.Name == "Industry" => "IndustryTier.HIGH_TECH",
                    "stock_of" or "sold" when module.Name == "Commercial" => "IndustryTier.INTERMEDIATE",
                    _ => "",
                };

                var call = $"{module.Name}.{method.Name}({arguments})";
                var outcome = Script.Run(Script.Listing($"import {module.Name}", call), City.Options(Spec006Ac1City()));
                if (outcome.Result is not { Success: true })
                {
                    problems.Add($"{call} did not succeed: {outcome.Result?.Error?.Kind} {outcome.Result?.Error?.Message}");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    // ---- AC-3 ----

    [Theory]
    [InlineData("Population", "count", "1200")]
    [InlineData("Population", "happiness", "72.5")]
    [InlineData("Economy", "profit", "250")]
    [InlineData("Health", "operational_cost", "2600")] // changed by spec 059 (B1): 1000 + 14 x 100 + 200 (was 1000 + 14 x 50 + 200)
    public void AC3_ReadText_shows_the_value_as_print_would(string module, string variable, string expected)
    {
        Assert.Equal(expected, CityModules.ReadText(Spec006Ac1City(), module, variable));
    }

    [Fact]
    public void AC3_ReadText_of_a_negative_profit_is_minus_150()
    {
        var city = City.Make(city =>
        {
            city.Economy.Income = 100;
            city.Economy.Expenses = 250;
        });

        Assert.Equal("-150", CityModules.ReadText(city, "Economy", "profit"));
    }

    [Fact]
    public void AC3_ReadText_changes_nothing_in_the_city()
    {
        var city = Spec006Ac1City();
        var before = City.Snapshot(city);

        foreach (var (module, variables, _) in M1)
        {
            foreach (var variable in variables)
            {
                CityModules.ReadText(city, module, variable);
            }
        }

        var problems = City.AfterwardsProblems(before, city);
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Theory]
    [InlineData("Housing", "size")]
    [InlineData("Health", "base_cost")]
    [InlineData("housing", "demand")]
    [InlineData("Housing", "expand")]
    public void AC3_ReadText_of_an_unknown_module_or_variable_throws_ArgumentException(string module, string variable)
    {
        Assert.Throws<ArgumentException>(() => CityModules.ReadText(Spec006Ac1City(), module, variable));
    }

    [Fact]
    public void AC3_ReadText_of_a_null_city_throws_ArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => CityModules.ReadText(null!, "Population", "count"));
    }
}
