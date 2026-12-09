using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 006 (built-in city modules), "Reading" and "Read-only": AC-1 to AC-6, plus the M1 rule that the members
/// of the table are all the members. A main.ai criterion runs through <see cref="AiScript.Run"/> with
/// new ScriptOptions(City: city).
/// </summary>
public class ReadingTests
{
    private static RunOutcome Run(string source, CityState? city, string label)
        => Script.Run(source, city is null ? null : City.Options(city), label);

    /// <summary>AC-1's city.</summary>
    private static CityState Ac1City() => City.Make(city =>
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
    public void AC1_every_variable_of_every_module_reads_the_city_and_reading_changes_nothing()
    {
        var city = Ac1City();
        var before = City.Snapshot(city);

        var outcome = Run(Script.Listing(
            "import Population",
            "import Economy",
            "import Housing",
            "import Commercial",
            "import Industry",
            "import Health",
            "print(Population.count, Population.growth, Population.happiness)",
            "print(Economy.budget, Economy.income, Economy.expenses, Economy.profit)",
            "print(Economy.housing_tax_rate, Economy.commercial_tax_rate, Economy.industry_tax_rate, Economy.tax_revenue, Economy.maintenance_cost)",
            "print(Housing.demand, Housing.capacity, Housing.building_count)",
            "print(Commercial.demand, Commercial.capacity, Commercial.building_count, Commercial.jobs, Commercial.revenue)",
            "print(Industry.demand, Industry.capacity, Industry.building_count, Industry.production, Industry.jobs)",
            "print(Health.demand, Health.capacity, Health.building_count, Health.staff_count, Health.waiting_time, Health.unattended_patients, Health.budget, Health.operational_cost)"),
            city, "006 AC-1");

        outcome.ShouldSucceedPrinting(
            "1200 15 72.5",
            "5000 900 650 250",
            "10 12.5 8 300 120",
            "40 85 30",
            "25 60 12 340 410.5",
            "18 70 6 950 210",
            "33 90 2 14 3.5 7 200 2600"); // changed by spec 059 (B1): 1000 + 14 x 100 + 200 (was 1000 + 14 x 50 + 200)
        outcome.Verify(City.AfterwardsProblems(before, city));
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_without_a_city_everything_reads_0()
    {
        Run(Script.Listing(
                "import Population",
                "import Economy",
                "import Health",
                "print(Population.count, Economy.profit, Health.budget, Health.operational_cost)"),
            city: null, "006 AC-2")
            .ShouldSucceedPrinting("0 0 0 0");
    }

    [Fact]
    public void AC2_a_new_CityState_has_six_module_objects_and_every_settable_property_is_0()
    {
        var city = new CityState();
        var problems = new List<string>();

        // Restated by spec 050 (A5): "Every city, new CityState() included, starts them at ExportPrice, IntermediateExportPrice
        // and HighTechExportPrice": the three export prices are the settable values that are not 0.
        var starting = new Dictionary<string, double>
        {
            ["Economy.BasicExportPrice"] = 50,
            ["Economy.IntermediateExportPrice"] = 120,
            ["Economy.HighTechExportPrice"] = 300,
        };

        foreach (var module in City.Modules)
        {
            var moduleObject = City.Module(city, module);
            foreach (var property in City.PropertiesOf(moduleObject).Where(property => property.SetMethod?.IsPublic == true))
            {
                var value = Convert.ToDouble(property.GetValue(moduleObject), System.Globalization.CultureInfo.InvariantCulture);
                var expected = starting.GetValueOrDefault($"{module}.{property.Name}");
                if (value != expected)
                {
                    problems.Add($"new CityState().{module}.{property.Name} is {value}, expected {expected}.");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void AC2_the_contract_lists_these_settable_properties()
    {
        // The settable properties of the Contract, so AC-2's "every settable property" cannot pass on fewer.
        // Spec 016 adds Population.EmploymentRate, Commercial.Stock and Industry.Revenue (its AC-2 note: still 0 in a new CityState).
        // Spec 018 adds Health.Rooms and Health.TreatmentRate (its patient lists, Queue and InRooms, have no setter).
        // Spec 019 adds Housing.Availability (its Contract), still 0 in a new CityState.
        // Spec 035 (C1, C2) adds Economy.UtilityImportPrice and Economy.UtilityExportPrice, 0 in a new CityState. Its
        // Utilities values are on CityState.Utilities, a module object of its own (tested in Utilities/).
        // Spec 039 (D1, Contract) adds Economy.OfficeTaxRate, 0 in a new CityState. Its Offices values are on
        // CityState.Offices, a module object of its own (tested in Offices/).
        // Spec 050 (Contract) adds Economy's three export prices (A5), Commercial's IntermediateStock, HighTechStock, SoldBasic,
        // SoldIntermediate and SoldHighTech, and Industry's Exported and the five values of each upper tier.
        // Spec 055 (Contract) adds Health.HappinessBonus, a plain get/set property (0 in a new CityState).
        // Spec 068 (A2, Contract) adds Economy.DebtMonths (0 in a new CityState) and Economy.Failed (false), plain get/set
        // properties the host may set; neither is a script variable (Economy.debt_months is read-only).
        // Changed by spec 059 (B2, Contract): Health.BaseSalary is removed; Population.OffWork is added, a plain get/set
        // property the host may set (0 in a new CityState). Health.BudgetBonus is read-only, so it is not listed.
        var expected = new[]
        {
            "Population.Count", "Population.Growth", "Population.Happiness", "Population.EmploymentRate", "Population.OffWork",
            "Economy.Budget", "Economy.Income", "Economy.Expenses", "Economy.HousingTaxRate", "Economy.CommercialTaxRate",
            "Economy.IndustryTaxRate", "Economy.TaxRevenue", "Economy.MaintenanceCost",
            "Economy.UtilityImportPrice", "Economy.UtilityExportPrice", "Economy.OfficeTaxRate",
            "Economy.DebtMonths", "Economy.Failed",
            "Housing.Demand", "Housing.Capacity", "Housing.BuildingCount",
            "Commercial.Demand", "Commercial.Capacity", "Commercial.BuildingCount", "Commercial.Jobs", "Commercial.Revenue", "Commercial.Stock",
            "Industry.Demand", "Industry.Capacity", "Industry.BuildingCount", "Industry.Production", "Industry.Jobs", "Industry.Revenue",
            "Health.Demand", "Health.Capacity", "Health.BuildingCount", "Health.StaffCount", "Health.WaitingTime",
            "Health.UnattendedPatients", "Health.Budget", "Health.BaseCost",
            "Health.Rooms", "Health.TreatmentRate",
            "Health.HappinessBonus",
            "Housing.Availability",
            "Economy.BasicExportPrice", "Economy.IntermediateExportPrice", "Economy.HighTechExportPrice",
            "Commercial.IntermediateStock", "Commercial.HighTechStock", "Commercial.SoldBasic", "Commercial.SoldIntermediate", "Commercial.SoldHighTech",
            "Industry.Exported",
            "Industry.IntermediateBuildingCount", "Industry.IntermediateJobs", "Industry.IntermediateProduction", "Industry.IntermediateDemand", "Industry.IntermediateExported",
            "Industry.HighTechBuildingCount", "Industry.HighTechJobs", "Industry.HighTechProduction", "Industry.HighTechDemand", "Industry.HighTechExported",
        };

        var city = new CityState();
        var settable = City.Modules
            .SelectMany(module => City.PropertiesOf(City.Module(city, module))
                .Where(property => property.SetMethod?.IsPublic == true)
                .Select(property => $"{module}.{property.Name}"))
            .ToArray();

        Assert.Equal(expected.OrderBy(name => name, StringComparer.Ordinal), settable.OrderBy(name => name, StringComparer.Ordinal));
    }

    // ---- AC-3 ----

    [Fact]
    public void AC3_calculated_values_follow_their_inputs()
    {
        var city = City.Make(city =>
        {
            city.Economy.Income = 100;
            city.Economy.Expenses = 250;
            city.Health.BaseCost = 1000;
            city.Health.StaffCount = 2; // changed by spec 059 (B1, B2): no BaseSalary; each staff member earns ServiceSalary 100
            city.Health.Budget = 0;

            // Spec 018 ("Changes to earlier specs"): hire_staff() needs a free hospital job and someone out of work.
            city.Health.BuildingCount = 1;
            city.Population.Count = 10;
        });

        var outcome = Run(Script.Listing(
                "import Economy",
                "import Health",
                "print(Economy.profit)",
                "print(Health.operational_cost)",
                "Health.hire_staff()",
                "print(Health.operational_cost)",
                "Economy.set_budget(\"health\", 250)",
                "print(Health.operational_cost, Health.budget)",
                "Health.fire_staff()",
                "print(Health.operational_cost)"),
            city, "006 AC-3");

        // Changed by spec 059 (B1): 1000 + 2 x 100, 1000 + 3 x 100, + 250, 1000 + 2 x 100 + 250 (were 1100, 1150, 1400, 1350).
        outcome.ShouldSucceedPrinting("-150", "1200", "1300", "1550 250", "1450");
        Assert.Equal(1450, city.Health.OperationalCost);
        Assert.Equal(2, city.Health.StaffCount);
        Assert.Equal(250, city.Health.Budget);
    }

    // ---- AC-4 ----

    [Fact]
    public void AC4_profit_is_income_minus_expenses_on_the_host_side()
    {
        var city = new CityState();
        city.Economy.Income = 40;
        city.Economy.Expenses = 15;

        Assert.Equal(25, city.Economy.Profit);
    }

    [Fact]
    public void AC4_operational_cost_is_base_cost_plus_staff_times_salary_plus_budget_on_the_host_side()
    {
        var city = new CityState();
        // Changed by spec 059 (B1, B2): the salary is ServiceSalary (100), not the host's BaseSalary (removed; it was 2.5 here,
        // giving 21.5 and 26.5).
        city.Health.BaseCost = 10;
        city.Health.StaffCount = 3;
        city.Health.Budget = 4;

        Assert.Equal(314, city.Health.OperationalCost);

        city.Health.StaffCount = 5;

        Assert.Equal(514, city.Health.OperationalCost);
    }

    [Fact]
    public void AC4_M2_the_host_cannot_set_either_calculated_value()
    {
        // M2: "Neither calculated value is stored, and the host cannot set either of them directly."
        Assert.Null(typeof(EconomyState).GetProperty(nameof(EconomyState.Profit))!.SetMethod);
        Assert.Null(typeof(HealthState).GetProperty(nameof(HealthState.OperationalCost))!.SetMethod);
    }

    // ---- AC-5 ----

    [Theory]
    [MemberData(nameof(CityFailingPrograms.Rows), "006 AC-5", MemberType = typeof(CityFailingPrograms))]
    public void AC5_the_hidden_inputs_are_not_members(string program)
    {
        CityFailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(CityFailingPrograms.Rows), "006 rule M1", MemberType = typeof(CityFailingPrograms))]
    public void M1_a_member_of_another_module_is_an_unknown_member(string program)
    {
        CityFailingPrograms.Check(program);
    }

    // ---- AC-6 ----

    [Theory]
    [MemberData(nameof(CityFailingPrograms.Rows), "006 AC-6", MemberType = typeof(CityFailingPrograms))]
    public void AC6_module_variables_cannot_be_assigned_and_keep_their_value(string program)
    {
        CityFailingPrograms.Check(program);
    }
}
