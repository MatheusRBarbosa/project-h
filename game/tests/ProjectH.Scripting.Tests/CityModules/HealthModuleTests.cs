using ProjectH.Scripting.API;

namespace ProjectH.Scripting.Tests;

/// <summary>
/// Spec 018 (health queue and happiness), the script side: AC-11 (hire_staff() needs a free hospital job and someone out of
/// work) and AC-12 (the new read-only variables rooms and treatment_rate, their place in CityModules.All and the
/// descriptions of tables D1 and D2). Runs go through <see cref="AiScript.Run"/> with new ScriptOptions(City: city).
/// Spec 009's table D in CodeAssistance/DescriptionsTests.cs holds the same texts, so its checks cover them too.
/// </summary>
public class HealthModuleTests
{
    // ---- AC-11 ----

    public static TheoryData<int, int, int, int, string> AC11Rows() => new()
    {
        // Population, Hospitals, StaffCount, Commercial Jobs, Prints
        { 10, 1, 4, 0, "true 5" },
        { 10, 1, 5, 0, "false 5" },
        { 10, 2, 5, 0, "true 6" },
        { 10, 2, 4, 6, "false 4" },
        { 0, 1, 0, 0, "false 0" },
        { 10, 0, 0, 0, "false 0" },
    };

    [Theory]
    [MemberData(nameof(AC11Rows))]
    public void AC11_hire_staff_needs_a_free_hospital_job_and_someone_out_of_work(
        int population, int hospitals, int staff, int commercialJobs, string prints)
    {
        var city = City.Make(city =>
        {
            city.Population.Count = population;
            city.Health.BuildingCount = hospitals;
            city.Health.StaffCount = staff;
            city.Commercial.Jobs = commercialJobs;
        });
        var before = City.Snapshot(city);
        var hired = prints.StartsWith("true", StringComparison.Ordinal);
        var staffAfter = int.Parse(prints.Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture);

        var outcome = Script.Run(Script.Listing("import Health", "print(Health.hire_staff(), Health.staff_count)"),
            City.Options(city), $"018 AC-11 population {population}, hospitals {hospitals}, staff {staff}, commercial jobs {commercialJobs}");

        outcome.ShouldSucceedPrinting(prints);

        // "Otherwise false, nothing changes": only StaffCount (and OperationalCost, which follows it) moves. Changed by spec 059
        // (B1): health staff earn ServiceSalary (100), so with no base cost and no budget OperationalCost is staff x 100.
        outcome.Verify(hired
            ? City.AfterwardsProblems(before, city, ("Health.StaffCount", staffAfter), ("Health.OperationalCost", staffAfter * 100.0))
            : City.AfterwardsProblems(before, city));
    }

    /// <summary>
    /// The rule of the spec ("population − (commercial jobs + industry jobs + staff) &gt; 0") also counts industry jobs,
    /// which no AC-11 row sets.
    /// Changed by spec 061 (B1): children are not unemployed, so the two edges move from 10 and 11 people (no adult free, one
    /// free) to 12 and 13 (2 children each: 10 and 11 adults for the 10 employed).
    /// </summary>
    [Theory]
    [InlineData(12, 6, "false 4")]
    [InlineData(13, 6, "true 5")]
    public void AC11_rule_industry_jobs_count_as_employed_too(int population, int industryJobs, string prints)
    {
        var city = City.Make(city =>
        {
            city.Population.Count = population;
            city.Health.BuildingCount = 2;
            city.Health.StaffCount = 4;
            city.Industry.Jobs = industryJobs;
        });

        Script.Run(Script.Listing("import Health", "print(Health.hire_staff(), Health.staff_count)"),
                City.Options(city), $"018 AC-11 rule, population {population}, industry jobs {industryJobs}")
            .ShouldSucceedPrinting(prints);
    }

    /// <summary>"fire_staff() is unchanged": it needs no hospital and no population.</summary>
    [Fact]
    public void AC11_rule_fire_staff_is_unchanged()
    {
        var city = City.Make(city => city.Health.StaffCount = 2);

        Script.Run(Script.Listing("import Health", "print(Health.fire_staff(), Health.staff_count)"), City.Options(city), "018 fire_staff")
            .ShouldSucceedPrinting("true 1");
    }

    // ---- AC-12 ----

    [Fact]
    public void AC12_rooms_and_treatment_rate_read_the_city()
    {
        var city = City.Make(city =>
        {
            city.Health.Rooms = 15;
            city.Health.TreatmentRate = 8;
        });

        Script.Run(Script.Listing("import Health", "print(Health.rooms, Health.treatment_rate)"), City.Options(city), "018 AC-12")
            .ShouldSucceedPrinting("15 8");
    }

    [Theory]
    [InlineData("Health.rooms = 1", "rooms")]
    [InlineData("Health.treatment_rate = 1", "treatment_rate")]
    public void AC12_assigning_rooms_or_treatment_rate_is_a_read_only_Runtime_error(string line2, string name)
    {
        var city = City.Make(city =>
        {
            city.Health.Rooms = 15;
            city.Health.TreatmentRate = 8;
        });
        var before = City.Snapshot(city);

        var outcome = Script.Run(Script.Listing("import Health", line2), City.Options(city), $"018 AC-12 {line2}");

        outcome.ShouldFail(ScriptErrorKind.Runtime, line: 2, column: 8, messageContains: [name, "read-only"], file: "main.ai");
        outcome.Verify(City.AfterwardsProblems(before, city));
    }

    [Fact]
    public void AC12_All_lists_rooms_then_treatment_rate_after_Healths_other_variables_before_build_cost()
    {
        var health = CityModules.All.Single(module => module.Name == "Health");

        Assert.Equal(
            ["demand", "capacity", "building_count", "staff_count", "waiting_time", "unattended_patients", "budget", "budget_bonus", "operational_cost",
                "rooms", "treatment_rate", "build_cost", "needed", "happiness_bonus"], // changed by spec 055 (AC-5): needed, happiness_bonus last; changed by spec 059 (AC-2): budget_bonus after budget
            health.Variables);
    }

    public static TheoryData<string, string, string> D1AndD2() => new()
    {
        // D1
        { "Health", "rooms", "How many hospital rooms there are. A sick person needs a free room to be treated." },
        { "Health", "treatment_rate", "How much care the health staff give each month. More staff treat people faster." },
        // D2
        { "Health", "demand", "The percentage of people who fell ill this month." },
        { "Health", "waiting_time", "How many months, on average, the people in the queue have been waiting." },
        { "Health", "unattended_patients", "How many sick people are waiting for a free hospital room." },
        { "Health", "hire_staff", "Hires one more health care worker. Gives back false when no hospital job is free or nobody is out of work." },
        // Restated by spec 040 (G6): the happiness text names Telecom signal and crime.
        { "Population", "happiness", "How happy people are, from 0 to 100. Services raise it; hospital waits, crime, fires and too many tourists lower it." }, // restated by spec 041 (G6): fires; restated by spec 048 (D5)
    };

    [Theory]
    [MemberData(nameof(D1AndD2))]
    public void AC12_Describe_gives_the_text_of_tables_D1_and_D2(string module, string member, string text)
    {
        Assert.Equal(text, CityModules.Describe(module, member));
    }

    [Theory]
    [InlineData("rooms")]
    [InlineData("treatment_rate")]
    public void AC12_the_new_variables_are_suggested_after_Health_dot_with_their_description(string name)
    {
        var suggestion = Assist.Suggest("import Health\nHealth.|").SingleOrDefault(candidate => candidate.Name == name);

        Assert.True(suggestion is not null, $"No suggestion named {name} after Health.");
        Assert.Equal(CityModules.Describe("Health", name), suggestion!.Description);
    }
}
