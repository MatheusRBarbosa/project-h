namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 006 (built-in city modules), "Using modules like classes": AC-13 to AC-16.
/// </summary>
public class ModulesLikeClassesTests
{
    [Theory]
    [MemberData(nameof(CityFailingPrograms.Rows), "006 AC-13", MemberType = typeof(CityFailingPrograms))]
    public void AC13_member_errors_of_spec_005_apply_to_modules(string program)
    {
        CityFailingPrograms.Check(program);
    }

    [Fact]
    public void AC14_import_Population_succeeds_and_prints_nothing()
    {
        Script.Run("import Population", options: null, "006 AC-14 import Population").ShouldSucceedPrinting();
    }

    [Theory]
    [MemberData(nameof(CityFailingPrograms.Rows), "006 AC-14", MemberType = typeof(CityFailingPrograms))]
    public void AC14_import_rules_apply_to_modules(string program)
    {
        CityFailingPrograms.Check(program);
    }

    [Fact]
    public void AC15_every_file_sees_one_city_and_changes_are_seen_at_once()
    {
        // Spec 017: the three houses Planner.grow builds cost 3 x 500.
        var city = City.Make(city =>
        {
            city.Housing.BuildingCount = 1;
            city.Economy.Budget = 1500;
        });
        var planner = Project.File("Planner.ai", Script.Listing(
            "import Housing",
            "class Planner:",
            "    function grow(times):",
            "        for i in range(times):",
            "            Housing.expand()",
            "        return Housing.building_count"));
        var main = Project.MainFile(Script.Listing(
            "import Planner",
            "import Housing",
            "print(Planner.grow(3), Housing.building_count)",
            "Housing.contract()",
            "print(Housing.building_count)"));

        Project.Run([planner, main], City.Options(city), "006 AC-15").ShouldSucceedPrinting("4 4", "3");
        Assert.Equal(3, city.Housing.BuildingCount);
        Assert.Equal(0, city.Economy.Budget, 3);
    }

    [Fact]
    public void AC16_a_built_in_name_wins_over_a_player_class_file_of_that_name()
    {
        var city = City.Make(city => city.Population.Count = 7);
        var main = Project.MainFile(Script.Joined("import Population", "print(Population.count)"));
        var player = Project.File("Population.ai", Script.Joined("class Population:", "    var count = 999"));

        Project.Run([main, player], City.Options(city), "006 AC-16 class file").ShouldSucceedPrinting("7");
    }

    [Fact]
    public void AC16_a_player_file_of_a_built_in_name_is_never_read()
    {
        var city = City.Make(city => city.Population.Count = 7);
        var main = Project.MainFile(Script.Joined("import Population", "print(Population.count)"));
        var broken = Project.File("Population.ai", "not @ code");

        Project.Run([main, broken], City.Options(city), "006 AC-16 broken file").ShouldSucceedPrinting("7");
    }
}
