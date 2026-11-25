using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 006 (built-in city modules), "Methods": AC-7 to AC-12, plus the M5 rule that the arguments of a call with
/// the wrong number of arguments are evaluated first.
/// </summary>
public class MethodsTests
{
    private static RunOutcome RunWith(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(lines), City.Options(city), label);

    [Fact]
    public void AC7_expand_and_contract_change_building_count_and_contract_at_0_returns_false()
    {
        var city = City.Make(city =>
        {
            city.Housing.BuildingCount = 2;
            city.Commercial.BuildingCount = 0;
            city.Industry.BuildingCount = 1;
            city.Health.BuildingCount = 1;

            // Spec 017 ("Changes to earlier specs"): expand() now pays its build cost. Two houses, one commercial building
            // and one hospital cost 2 x 500 + 1000 + 3000 = 5000.
            city.Economy.Budget = 10000;
        });
        var before = City.Snapshot(city);

        var outcome = RunWith(city, "006 AC-7",
            "import Housing",
            "import Commercial",
            "import Industry",
            "import Health",
            "print(Housing.expand(), Housing.expand(), Housing.contract(), Housing.building_count)",
            "print(Commercial.contract(), Commercial.building_count, Commercial.expand(), Commercial.building_count)",
            "print(Industry.contract(), Industry.contract(), Industry.building_count)",
            "print(Health.expand(), Health.contract(), Health.contract(), Health.contract(), Health.building_count)");

        outcome.ShouldSucceedPrinting("true true true 3", "false 0 true 1", "true false 0", "true true true false 0");
        outcome.Verify(City.AfterwardsProblems(before, city,
            ("Housing.BuildingCount", 3),
            ("Commercial.BuildingCount", 1),
            ("Industry.BuildingCount", 0),
            ("Health.BuildingCount", 0),
            ("Economy.Budget", 5000)));
    }

    [Fact]
    public void AC8_hire_staff_and_fire_staff_change_staff_count_and_fire_staff_at_0_returns_false()
    {
        // Spec 018 ("Changes to earlier specs"): hire_staff() needs a free hospital job and someone out of work, so the
        // city has one hospital and ten people.
        var city = City.Make(city =>
        {
            city.Health.StaffCount = 1;
            city.Health.BuildingCount = 1;
            city.Population.Count = 10;
        });
        var before = City.Snapshot(city);

        var outcome = RunWith(city, "006 AC-8",
            "import Health",
            "print(Health.fire_staff(), Health.fire_staff(), Health.staff_count, Health.hire_staff(), Health.staff_count)");

        outcome.ShouldSucceedPrinting("true false 0 true 1");

        // StaffCount ends where it started (1), and OperationalCost follows it (all other inputs 0): unchanged too.
        outcome.Verify(City.AfterwardsProblems(before, city, ("Health.StaffCount", 1)));
    }

    [Fact]
    public void AC9_set_tax_rate_sets_each_rate_including_0_100_and_fractions()
    {
        var city = City.Make(city =>
        {
            city.Economy.HousingTaxRate = 5;
            city.Economy.CommercialTaxRate = 5;
            city.Economy.IndustryTaxRate = 5;
            city.Economy.TaxRevenue = 300;
            city.Economy.Budget = 5000;
        });
        var before = City.Snapshot(city);

        var outcome = RunWith(city, "006 AC-9",
            "import Economy",
            "print(Economy.set_tax_rate(\"housing\", 0), Economy.set_tax_rate(\"commercial\", 12.5), Economy.set_tax_rate(\"industry\", 100))",
            "print(Economy.housing_tax_rate, Economy.commercial_tax_rate, Economy.industry_tax_rate)");

        outcome.ShouldSucceedPrinting("true true true", "0 12.5 100");
        outcome.Verify(City.AfterwardsProblems(before, city,
            ("Economy.HousingTaxRate", 0),
            ("Economy.CommercialTaxRate", 12.5),
            ("Economy.IndustryTaxRate", 100)));
    }

    [Theory]
    [MemberData(nameof(CityFailingPrograms.Rows), "006 AC-10", MemberType = typeof(CityFailingPrograms))]
    public void AC10_set_tax_rate_refuses_typos_and_changes_nothing(string program)
    {
        CityFailingPrograms.Check(program);
    }

    [Fact]
    public void AC11_set_budget_sets_the_health_budget_only()
    {
        var city = City.Make(city =>
        {
            city.Health.Budget = 100;
            city.Economy.Budget = 5000;
        });
        var before = City.Snapshot(city);

        var outcome = RunWith(city, "006 AC-11",
            "import Economy",
            "import Health",
            "print(Economy.set_budget(\"health\", 0), Health.budget, Economy.set_budget(\"health\", 75.5), Health.budget, Economy.budget)");

        outcome.ShouldSucceedPrinting("true 0 true 75.5 5000");

        // Health.Budget 75.5, Economy.Budget and Health.Capacity unchanged (M4: nothing else changes, except
        // OperationalCost, which follows Budget: 0 + 0 * 0 + 75.5).
        outcome.Verify(City.AfterwardsProblems(before, city,
            ("Health.Budget", 75.5),
            ("Health.OperationalCost", 75.5)));
    }

    [Theory]
    [MemberData(nameof(CityFailingPrograms.Rows), "006 AC-11", MemberType = typeof(CityFailingPrograms))]
    public void AC11_set_budget_refuses_typos_and_changes_nothing(string program)
    {
        CityFailingPrograms.Check(program);
    }

    [Theory]
    [MemberData(nameof(CityFailingPrograms.Rows), "006 AC-12", MemberType = typeof(CityFailingPrograms))]
    public void AC12_methods_without_parameters_refuse_arguments(string program)
    {
        CityFailingPrograms.Check(program);
    }

    [Fact]
    public void M5_a_call_with_the_wrong_number_of_arguments_evaluates_them_first()
    {
        // Prints "x", then fails with Runtime in main.ai at line 2, column 9 (expand); nothing changes.
        CityFailingPrograms.Check("006 rule M5 arguments evaluated first");
    }
}
