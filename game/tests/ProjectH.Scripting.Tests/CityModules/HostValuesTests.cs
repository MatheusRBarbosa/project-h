using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 007, "Host values in Scripting" (H1 to H3), added after spec 006 was VERIFIED: AC-27 to AC-29. They apply to
/// every host. A main.ai criterion runs through <see cref="AiScript.Run"/> with new ScriptOptions(City: city).
/// </summary>
public class HostValuesTests
{
    // ---- AC-27 (H1) ----

    private static CityState CountsAtTheTop() => City.Make(city =>
    {
        city.Housing.BuildingCount = int.MaxValue;
        city.Commercial.BuildingCount = int.MaxValue;
        city.Industry.BuildingCount = int.MaxValue;
        city.Health.BuildingCount = int.MaxValue;
        city.Health.StaffCount = int.MaxValue;

        // Spec 017 B3: enough money for every expand(), so false comes from the count (H1), and nothing is spent.
        city.Economy.Budget = 1_000_000;
    });

    [Fact]
    public void AC27_expand_and_hire_staff_at_int_MaxValue_return_false_and_change_nothing()
    {
        var city = CountsAtTheTop();
        var before = City.Snapshot(city);

        var outcome = Script.Run(Script.Listing(
                "import Housing",
                "import Commercial",
                "import Industry",
                "import Health",
                "print(Housing.expand(), Commercial.expand(), Industry.expand(), Health.expand(), Health.hire_staff())",
                "print(Housing.building_count)"),
            City.Options(city), "007 AC-27");

        outcome.ShouldSucceedPrinting("false false false false false", "2147483647");
        outcome.Verify(City.AfterwardsProblems(before, city));
    }

    [Fact]
    public void AC27_contract_from_int_MaxValue_returns_true_and_leaves_one_less()
    {
        var city = CountsAtTheTop();
        Script.Run(Script.Listing(
                "import Housing",
                "import Commercial",
                "import Industry",
                "import Health",
                "print(Housing.expand(), Commercial.expand(), Industry.expand(), Health.expand(), Health.hire_staff())",
                "print(Housing.building_count)"),
            City.Options(city), "007 AC-27, first run");

        var before = City.Snapshot(city);
        var outcome = Script.Run(Script.Listing("import Housing", "print(Housing.contract())"), City.Options(city), "007 AC-27, contract");

        outcome.ShouldSucceedPrinting("true");
        outcome.Verify(City.AfterwardsProblems(before, city, ("Housing.BuildingCount", 2147483646)));
    }

    // ---- AC-28 (H2) ----

    public static TheoryData<string, double, string, string> NonFiniteRows => new()
    {
        { "NaN to set_tax_rate", double.NaN, "Economy.set_tax_rate(\"housing\", Economy.budget)", "0 to 100" },
        { "+Infinity to set_tax_rate", double.PositiveInfinity, "Economy.set_tax_rate(\"housing\", Economy.budget)", "0 to 100" },
        { "NaN to set_budget", double.NaN, "Economy.set_budget(\"health\", Economy.budget)", "0 or more" },
        { "+Infinity to set_budget", double.PositiveInfinity, "Economy.set_budget(\"health\", Economy.budget)", "0 or more" },
    };

    [Theory]
    [MemberData(nameof(NonFiniteRows))]
    public void AC28_a_non_finite_number_from_the_host_is_refused_and_nothing_changes(string row, double economyBudget, string line2, string fragment)
    {
        var city = City.Make(city =>
        {
            city.Economy.HousingTaxRate = 5;
            city.Economy.CommercialTaxRate = 5;
            city.Economy.IndustryTaxRate = 5;
            city.Health.Budget = 100;
            city.Economy.Budget = economyBudget;
        });

        var outcome = Script.Run(Script.Listing("import Economy", line2), City.Options(city), $"007 AC-28, {row}");

        outcome.ShouldFail(ScriptErrorKind.Runtime, line: 2, column: 9, messageContains: [fragment]);

        var problems = new List<string>();
        foreach (var (what, value) in new[]
                 {
                     ("Economy.HousingTaxRate", city.Economy.HousingTaxRate),
                     ("Economy.CommercialTaxRate", city.Economy.CommercialTaxRate),
                     ("Economy.IndustryTaxRate", city.Economy.IndustryTaxRate),
                 })
        {
            if (!value.Equals(5.0))
            {
                problems.Add($"Afterwards: expected city.{what} == 5, but it is {value}.");
            }
        }

        if (!city.Health.Budget.Equals(100.0))
        {
            problems.Add($"Afterwards: expected city.Health.Budget == 100, but it is {city.Health.Budget}.");
        }

        outcome.Verify(problems);
    }

    // ---- AC-29 (H3) ----

    [Fact]
    public void AC29_minus_zero_is_stored_as_zero_by_set_tax_rate_and_set_budget()
    {
        var city = City.Make(city =>
        {
            city.Economy.HousingTaxRate = 5;
            city.Health.Budget = 100;
        });

        var outcome = Script.Run(Script.Listing(
                "import Economy",
                "Economy.set_tax_rate(\"housing\", -0)",
                "Economy.set_budget(\"health\", -0)"),
            City.Options(city), "007 AC-29");

        outcome.ShouldSucceed();

        var problems = new List<string>();
        foreach (var (what, value) in new[] { ("Economy.HousingTaxRate", city.Economy.HousingTaxRate), ("Health.Budget", city.Health.Budget) })
        {
            if (value != 0 || double.IsNegative(value))
            {
                problems.Add($"Afterwards: expected city.{what} == 0 and not negative zero, but it is {(double.IsNegative(value) && value == 0 ? "-0" : value.ToString(System.Globalization.CultureInfo.InvariantCulture))}.");
            }
        }

        outcome.Verify(problems);
    }
}
