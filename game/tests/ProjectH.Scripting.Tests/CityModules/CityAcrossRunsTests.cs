namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 006 (built-in city modules), "The city across runs": AC-17 and AC-18, plus the Lex half of M7's
/// "A run with a Lex or Parse error changes nothing".
/// </summary>
public class CityAcrossRunsTests
{
    private static readonly string ExpandAndPrint = Script.Listing(
        "import Housing",
        "Housing.expand()",
        "print(Housing.building_count)");

    [Fact]
    public void AC17_changes_stay_in_the_city_and_the_next_run_starts_from_them()
    {
        // Spec 017 ("Changes to earlier specs"): every expand() pays 500, so the city gets the money for the three runs,
        // and the budget follows them.
        var city = City.Make(city => city.Economy.Budget = 1500);
        var options = City.Options(city);

        Script.Run(ExpandAndPrint, options, "006 AC-17 first run").ShouldSucceedPrinting("1");
        Script.Run(ExpandAndPrint, options, "006 AC-17 second run").ShouldSucceedPrinting("2");
        Assert.Equal(500, city.Economy.Budget, 3);

        city.Housing.BuildingCount = 10;

        Script.Run(ExpandAndPrint, options, "006 AC-17 after the host set 10").ShouldSucceedPrinting("11");
        Assert.Equal(0, city.Economy.Budget, 3);
    }

    /// <summary>
    /// Spec 006 AC-17 says this program prints 1 both times without a city. Since spec 017 a fresh all-zero city has a
    /// budget of 0, so expand() returns false (B1) and the program prints 0 both times. A run that kept the city of the
    /// run before would print 0 too, so freshness itself is checked by the next test, with a change that costs nothing.
    /// </summary>
    [Fact]
    public void AC17_without_a_city_expand_has_no_money_and_prints_0_both_times()
    {
        Script.Run(ExpandAndPrint, options: null, "006 AC-17 no city, first run").ShouldSucceedPrinting("0");
        Script.Run(ExpandAndPrint, options: null, "006 AC-17 no city, second run").ShouldSucceedPrinting("0");
    }

    [Fact]
    public void AC17_without_a_city_each_run_starts_from_a_fresh_all_zero_city()
    {
        var raiseAndPrint = Script.Listing(
            "import Economy",
            "Economy.set_tax_rate(\"housing\", Economy.housing_tax_rate + 1)",
            "print(Economy.housing_tax_rate)");

        Script.Run(raiseAndPrint, options: null, "006 AC-17 no city, first run").ShouldSucceedPrinting("1");
        Script.Run(raiseAndPrint, options: null, "006 AC-17 no city, second run").ShouldSucceedPrinting("1");
    }

    [Theory]
    [MemberData(nameof(CityFailingPrograms.Rows), "006 AC-18", MemberType = typeof(CityFailingPrograms))]
    public void AC18_changes_made_before_an_error_stay_and_a_parse_error_changes_nothing(string program)
    {
        CityFailingPrograms.Check(program);
    }

    [Fact]
    public void M7_a_lex_error_changes_nothing()
    {
        CityFailingPrograms.Check("006 rule M7 lex error");
    }
}
