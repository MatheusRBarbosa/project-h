using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Editor;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.Tests.Education;
using ProjectH.Scripting.Tests.Emergency;
using ProjectH.Scripting.Tests.ForeignEvents;
using ProjectH.Scripting.Tests.Game;
using ProjectH.Scripting.World;
using static ProjectH.Scripting.Tests.Assist;

namespace ProjectH.Scripting.Tests.ServiceBudgets;

// Spec 059 - Service budgets: money per building makes hospitals, police, fire crews and schools do more; one salary for all
// service staff; patients in hospital are off work. The Scripting criteria (AC-1 to AC-14 and AC-16 to AC-20, and AC-15's
// code assistance) and the edges of sections A to C the spec states are here; the game (AC-15, AC-11's Godot check) is in
// Game/ServiceBudgetsGameTests.cs (game/tests/godot/spec059_service_budgets.gd).
//
// As the spec says: "Script examples import the modules they use and run on a new CityState() unless said otherwise. 'Step'
// is one CitySimulation.Step with a scripted random source answering every draw with its upper limit unless said otherwise.
// 'Enough utility' means Utilities.Ordered set to the month's consumption. Needs are set by the host as in spec 055 (month
// count 6). Chance events are on (the default) unless said otherwise; with every draw at its upper limit none happens. A
// criterion that answers a draw lower than its upper limit turns chance events off (D-171), so the Step asks only M2's draws."
// "Enough utility" is Utility.OrderConsumption right before the Step.
//
// Earlier tests restated by this spec (its note for the qa-agent), each with a "changed by spec 059" comment:
// - HealthState.BaseSalary: CityModules/ReadingTests (AC1, AC2 contract list, AC3, AC4), CityModules/ModuleDescriptionTests
//   (the city of spec 006 AC-1, AC3 operational_cost 2600), Simulation/CitySimulationTests.AC13,
//   Administration/AdministrationModuleTests (LivedIn), the comment of CityModules/HealthModuleTests.AC11 (whose
//   operational cost now follows the staff at 100 each); the Godot checks spec007, spec011 (sandbox and editor alone),
//   spec015, spec016, spec017, spec018 and spec019 (the City node's Health properties, and the cost 1200 -> 1300, 1900 -> 2600).
// - Health staff cost money: Simulation/CitySimulationVerifyTests.AC1_M7 (budget 1630 -> 1330).
// - Member lists, counts and texts: Enums/BuiltinEnumsTests (ServiceType's four members and texts),
//   CodeAssistance/EnumCodeAssistTests (set_budget's four options, ServiceType.), DescriptionsTests.TableD,
//   EconomyVariablesTests (employment_rate's text, off_work last), Security/Emergency/EducationCodeAssistTests (24, 22, 22
//   members), the AC1_ variable lists of Security, Emergency, Education, Health (AC12), Needs (AC5) and ChanceFireTests (AC9),
//   the three operational_cost texts, BuildCostsTests.AC9, SuggestionsTests.AC16_S12, StorageModuleTests (197 variables),
//   ModuleDescriptionTests.AC2 (197), EducationModuleTests.AC28 (ServiceType.EDUCATION now exists, renamed), and the
//   "ServiceType gains no member" tests of Environment, NaturalEvents and Tourism (now the four members).
// - Patients in rooms: no built month-step test of specs 016, 018, 040, 052 or 055 reads a value this changes (measured on a
//   prototype of this spec: every one of them still holds; their cities either have nobody left in a room or read nothing
//   that follows the employment rate), so they are unchanged.

/// <summary>Helpers shared by the spec 059 tests.</summary>
internal static class Budget059
{
    /// <summary>Table E, written here from the spec so the tests do not read the values under test.</summary>
    public const double BudgetStep = 100;
    public const double BudgetBonusPerStep = 5;
    public const double BudgetBonusMax = 50;
    public const double ServiceSalary = 100;

    /// <summary>A1's wrong-option list.</summary>
    public const string Options = "ServiceType.HEALTH, ServiceType.SECURITY, ServiceType.EMERGENCY or ServiceType.EDUCATION";

    /// <summary>Every draw answered with its upper limit: no chance event, health demand 5 and each new patient's care 4.</summary>
    public sealed class Upper : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => maxInclusive;
    }

    /// <summary>Every draw answered with its lower limit (for cities with chance events off).</summary>
    public sealed class Lower : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => minInclusive;
    }

    /// <summary>A source that fails the test if any draw is asked (AC-18).</summary>
    public sealed class Throwing : IRandomSource
    {
        public int Next(int minInclusive, int maxInclusive) => throw new InvalidOperationException($"A draw ({minInclusive}, {maxInclusive}) was asked.");
    }

    /// <summary>One Step with <paramref name="random"/>, every draw's upper limit when null.</summary>
    public static CityState Step(CityState city, IRandomSource? random = null)
    {
        new CitySimulation(random ?? new Upper()).Step(city);
        return city;
    }

    /// <summary>"Enough utility", then a Step.</summary>
    public static CityState StepWithEnoughUtility(CityState city, IRandomSource? random = null) => Step(Utility.OrderConsumption(city), random);

    /// <summary>Spec 055: the health need set by the host, month count 6.</summary>
    public static CityState NeedH(CityState city)
    {
        city.Needs.Health = true;
        city.Needs.HealthMonths = 6;
        return city;
    }

    /// <summary>Spec 055: the security need set by the host, month count 6.</summary>
    public static CityState NeedS(CityState city)
    {
        city.Needs.Security = true;
        city.Needs.SecurityMonths = 6;
        return city;
    }

    /// <summary>Runs a script on <paramref name="city"/>: the imports first, then <paramref name="lines"/>.</summary>
    public static RunOutcome Run(CityState city, string label, string[] imports, params string[] lines)
        => Script.Run(Script.Listing([.. imports.Select(module => $"import {module}"), .. lines]), City.Options(city), $"059 {label}");

    /// <summary>Runs <c>Economy.set_budget(ServiceType.&lt;service&gt;, amount)</c> on the city, failing the test unless it prints true.</summary>
    public static CityState SetBudget(CityState city, string service, double amount)
    {
        Run(city, $"set_budget({service}, {N(amount)})", ["Economy"], $"print(Economy.set_budget(ServiceType.{service}, {N(amount)}))")
            .ShouldSucceedPrinting("true");
        return city;
    }

    /// <summary>What a script reads, or the exception, so a mismatch is listed rather than thrown.</summary>
    public static string Reads(CityState city, string module, string name)
    {
        try
        {
            return CityModules.ReadText(city, module, name);
        }
        catch (Exception exception)
        {
            return $"<{exception.GetType().Name}: {exception.Message}>";
        }
    }

    /// <summary>A value read through the contract, or the exception a stub throws.</summary>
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

    public static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>The city of AC-12: 100 people, 20 houses, 1 hospital with 1 staff, 2 shops with 20 jobs, housing tax 10 and the other rates 0.</summary>
    public static CityState Ac12City(bool hospital = true, bool needH = true)
        => City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            if (hospital)
            {
                city.Health.BuildingCount = 1;
                city.Health.StaffCount = 1;
            }

            city.Commercial.BuildingCount = 2;
            city.Commercial.Jobs = 20;
            city.Economy.HousingTaxRate = 10;
            city.Economy.CommercialTaxRate = 0;
            city.Economy.IndustryTaxRate = 0;
            city.Economy.OfficeTaxRate = 0;
            if (needH)
            {
                NeedH(city);
            }
        });

    /// <summary>Collects every mismatch of one criterion and fails once, listing them all.</summary>
    public sealed class Expect(string when)
    {
        private readonly List<string> _problems = [];

        public Expect Reads(CityState city, string module, string name, string expected)
            => Text($"{module}.{name} as a script reads it", Budget059.Reads(city, module, name), expected);

        public Expect Text(string what, string actual, string expected)
        {
            if (actual != expected)
            {
                _problems.Add($"{what}: expected \"{expected}\", got \"{actual}\".");
            }

            return this;
        }

        public Expect Number(string what, Func<double> actual, double expected)
        {
            double value;
            try
            {
                value = actual();
            }
            catch (Exception exception)
            {
                _problems.Add($"{what}: expected {N(expected)}, but reading it threw {exception.GetType().Name}.");
                return this;
            }

            if (!(Math.Abs(value - expected) <= 0.001))
            {
                _problems.Add($"{what}: expected {N(expected)} (within 0.001), got {N(value)}.");
            }

            return this;
        }

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }
}

/// <summary>Spec 059 AC-1 to AC-3: the enum, the new members and set_budget.</summary>
public class ServiceBudgetMembersTests
{
    // ---- AC-1 ----

    [Fact]
    public void AC1_ServiceType_has_the_members_HEALTH_SECURITY_EMERGENCY_EDUCATION()
    {
        var service = BuiltinEnums.All.SingleOrDefault(info => info.Name == "ServiceType");
        Assert.True(service is not null, "BuiltinEnums.All has no ServiceType.");

        Assert.Equal(["HEALTH", "SECURITY", "EMERGENCY", "EDUCATION"], service.Members.ToArray());
    }

    [Theory]
    [InlineData("EDUCATION")]
    [InlineData("SECURITY")]
    [InlineData("EMERGENCY")]
    public void AC1_print_of_a_new_member_prints_its_full_name_without_any_import(string member)
        => Script.Run(Script.Listing($"print(ServiceType.{member})"), City.Options(new CityState()), $"059 AC-1 print {member}")
            .ShouldSucceedPrinting($"ServiceType.{member}");

    /// <summary>Contract: there is no C# enum ProjectH.Scripting.API.ServiceType; ServiceType is only the built-in enum.</summary>
    [Fact]
    public void AC1_Contract_there_is_no_CSharp_enum_ServiceType()
        => Assert.Null(typeof(CityState).Assembly.GetType("ProjectH.Scripting.API.ServiceType"));

    // ---- AC-2 ----

    [Fact]
    public void AC2_Health_lists_its_variables_as_before_with_budget_bonus_right_after_budget()
        => Assert.Equal(
            ["demand", "capacity", "building_count", "staff_count", "waiting_time", "unattended_patients", "budget", "budget_bonus",
                "operational_cost", "rooms", "treatment_rate", "build_cost", "needed", "happiness_bonus"],
            CityModules.All.Single(module => module.Name == "Health").Variables.ToArray());

    [Fact]
    public void AC2_Security_lists_its_variables_as_before_then_budget_and_budget_bonus()
        => Assert.Equal(
            ["crime", "capacity", "building_count", "staff_count", "car_count", "cars_on_duty", "prison_count", "prison_places",
                "prisoners", "arrests", "let_go", "operational_cost", "build_cost", "prison_cost", "needed", "happiness_bonus",
                "budget", "budget_bonus"],
            CityModules.All.Single(module => module.Name == "Security").Variables.ToArray());

    [Fact]
    public void AC2_Emergency_lists_its_variables_as_before_then_budget_and_budget_bonus()
        => Assert.Equal(
            ["capacity", "building_count", "staff_count", "truck_count", "trucks_on_duty", "trucks_busy", "incidents", "fires",
                "fires_put_out", "houses_lost", "operational_cost", "build_cost", "budget", "budget_bonus"],
            CityModules.All.Single(module => module.Name == "Emergency").Variables.ToArray());

    [Fact]
    public void AC2_Education_lists_its_variables_as_before_then_budget_and_budget_bonus()
        => Assert.Equal(
            ["education_level", "uneducated", "basic_educated", "middle_educated", "advanced_educated", "capacity", "building_count",
                "staff_count", "graduates", "operational_cost", "happiness_bonus", "budget", "budget_bonus",
                "research_centres", "research_cost", "research_bonus"], // changed by spec 060 (C2): the three readings after budget_bonus
            CityModules.All.Single(module => module.Name == "Education").Variables.ToArray());

    [Fact]
    public void AC2_Population_lists_its_variables_as_before_then_off_work()
        => Assert.Equal(
            ["count", "growth", "happiness", "employment_rate", "needs", "next_need_at", "off_work", "children"], // changed by spec 061 (F1): children right after off_work
            CityModules.All.Single(module => module.Name == "Population").Variables.ToArray());

    [Fact]
    public void AC2_no_module_gains_a_method()
    {
        foreach (var name in new[] { "Health", "Security", "Emergency", "Education", "Population", "Economy" })
        {
            var methods = CityModules.All.Single(module => module.Name == name).Methods.Select(method => method.Name);
            Assert.DoesNotContain(methods, method => method.Contains("budget_bonus", StringComparison.Ordinal) || method == "off_work");
        }
    }

    [Theory]
    [InlineData("Health", "budget_bonus")]
    [InlineData("Security", "budget")]
    [InlineData("Security", "budget_bonus")]
    [InlineData("Emergency", "budget")]
    [InlineData("Emergency", "budget_bonus")]
    [InlineData("Education", "budget")]
    [InlineData("Education", "budget_bonus")]
    [InlineData("Population", "off_work")]
    public void AC2_assigning_a_new_variable_is_a_runtime_error_naming_it_and_read_only(string module, string name)
    {
        var city = new CityState();
        var before = string.Join(" ", Budget059.Reads(city, "Security", "budget"), Budget059.Reads(city, "Emergency", "budget"),
            Budget059.Reads(city, "Education", "budget"), Budget059.Reads(city, "Population", "off_work"));

        var outcome = Budget059.Run(city, $"AC-2 {module}.{name} = 5", [module], $"{module}.{name} = 5")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        var after = string.Join(" ", Budget059.Reads(city, "Security", "budget"), Budget059.Reads(city, "Emergency", "budget"),
            Budget059.Reads(city, "Education", "budget"), Budget059.Reads(city, "Population", "off_work"));
        Assert.Equal(before, after);
    }

    [Fact]
    public void AC2_A2_on_a_new_city_every_new_variable_prints_0()
        => Budget059.Run(new CityState(), "AC-2 new city", ["Health", "Security", "Emergency", "Education", "Population"],
                "print(Health.budget_bonus, Security.budget, Security.budget_bonus, Emergency.budget, Emergency.budget_bonus)",
                "print(Education.budget, Education.budget_bonus, Population.off_work)")
            .ShouldSucceedPrinting("0 0 0 0 0", "0 0 0");

    // ---- AC-3 ----

    [Fact]
    public void AC3_set_budget_SECURITY_500_returns_true_and_sets_Security_budget_alone()
    {
        var city = new CityState();

        Budget059.Run(city, "AC-3 SECURITY 500", ["Economy", "Health", "Security", "Emergency", "Education"],
                "print(Economy.set_budget(ServiceType.SECURITY, 500))",
                "print(Security.budget, Health.budget, Emergency.budget, Education.budget)")
            .ShouldSucceedPrinting("true", "500 0 0 0");

        Assert.Equal("500", Budget059.Safe(() => city.Security.Budget));
    }

    /// <summary>A1: each member sets its own module's budget, fractions allowed, every other budget left as it is.</summary>
    [Theory]
    [InlineData("HEALTH", "250.5 0 0 0")]
    [InlineData("SECURITY", "0 250.5 0 0")]
    [InlineData("EMERGENCY", "0 0 250.5 0")]
    [InlineData("EDUCATION", "0 0 0 250.5")]
    public void AC3_A1_each_ServiceType_sets_its_modules_budget_fractions_allowed(string member, string prints)
        => Budget059.Run(new CityState(), $"AC-3 {member} 250.5", ["Economy", "Health", "Security", "Emergency", "Education"],
                $"print(Economy.set_budget(ServiceType.{member}, 250.5))",
                "print(Health.budget, Security.budget, Emergency.budget, Education.budget)")
            .ShouldSucceedPrinting("true", prints);

    /// <summary>A1: "with every rule it has today": 0 is allowed and replaces an earlier budget.</summary>
    [Fact]
    public void AC3_A1_a_later_set_budget_replaces_the_earlier_one_and_0_is_allowed()
        => Budget059.Run(new CityState(), "AC-3 replace", ["Economy", "Emergency"],
                "Economy.set_budget(ServiceType.EMERGENCY, 700)",
                "print(Economy.set_budget(ServiceType.EMERGENCY, 0), Emergency.budget)")
            .ShouldSucceedPrinting("true 0");

    [Fact]
    public void AC3_set_budget_EMERGENCY_minus_1_is_a_runtime_error_and_the_budget_stays_0()
    {
        var city = new CityState();

        Budget059.Run(city, "AC-3 EMERGENCY -1", ["Economy"], "Economy.set_budget(ServiceType.EMERGENCY, -1)")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, prints: []);

        Assert.Equal("0", Budget059.Reads(city, "Emergency", "budget"));
        Assert.Equal("0", Budget059.Safe(() => city.Emergency.Budget));
    }

    /// <summary>A1: "there is no string form of the new members": "security", "emergency" and "education" are errors.</summary>
    [Theory]
    [InlineData("security")]
    [InlineData("emergency")]
    [InlineData("education")]
    [InlineData("SECURITY")]
    public void AC3_A1_a_string_other_than_health_is_a_runtime_error_listing_the_four_options(string text)
    {
        var city = new CityState();

        Budget059.Run(city, $"AC-3 \"{text}\"", ["Economy"], $"Economy.set_budget(\"{text}\", 5)")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: [Budget059.Options], prints: []);

        Assert.Equal("0 0 0 0", string.Join(" ", Budget059.Reads(city, "Health", "budget"), Budget059.Reads(city, "Security", "budget"),
            Budget059.Reads(city, "Emergency", "budget"), Budget059.Reads(city, "Education", "budget")));
    }

    [Fact]
    public void AC3_the_old_string_health_still_sets_Health_budget()
        => Budget059.Run(new CityState(), "AC-3 \"health\" 300", ["Economy", "Health"],
                "print(Economy.set_budget(\"health\", 300))", "print(Health.budget)")
            .ShouldSucceedPrinting("true", "300");

    /// <summary>A1: a wrong option of another enum names the four ServiceType options too.</summary>
    [Fact]
    public void AC3_A1_a_TaxType_is_a_runtime_error_listing_the_four_options()
        => Budget059.Run(new CityState(), "AC-3 TaxType", ["Economy"], "Economy.set_budget(TaxType.HOUSING, 5)")
            .ShouldFail(ScriptErrorKind.Runtime, line: 2, messageContains: [Budget059.Options], prints: []);
}

/// <summary>Spec 059 AC-4 to AC-8 and A3, A4: the bonus and what it raises.</summary>
public class BudgetBonusTests
{
    // ---- AC-4 ----

    [Theory]
    [InlineData(199, "0")]
    [InlineData(200, "5")]
    [InlineData(2000, "50")]
    [InlineData(4000, "50")]
    [InlineData(1000, "25")]
    [InlineData(250, "5")]
    public void AC4_two_hospitals_give_5_for_every_full_100_per_hospital_up_to_50(double budget, string bonus)
    {
        var city = City.Make(city =>
        {
            city.Health.BuildingCount = 2;
            city.Health.Budget = budget;
        });

        Assert.Equal(bonus, Budget059.Reads(city, "Health", "budget_bonus"));
        Assert.Equal(bonus, Budget059.Safe(() => city.Health.BudgetBonus));
    }

    [Fact]
    public void AC4_with_no_hospital_and_budget_1000_the_bonus_is_0()
    {
        var city = City.Make(city => city.Health.Budget = 1000);

        Assert.Equal("0", Budget059.Reads(city, "Health", "budget_bonus"));
    }

    [Fact]
    public void AC4_Education_with_3_schools_of_any_levels_and_budget_900_gives_15()
    {
        var city = City.Make(city =>
        {
            city.Education.BasicSchools = 1;
            city.Education.MiddleSchools = 1;
            city.Education.AdvancedSchools = 1;
            city.Education.Budget = 900;
        });

        Assert.Equal("15", Budget059.Reads(city, "Education", "budget_bonus"));
    }

    /// <summary>A3: the buildings are police stations (not prisons), fire stations and schools of every level.</summary>
    [Theory]
    [InlineData("Security", 1000, "50")] // 1 station; its 3 prisons do not count
    [InlineData("Emergency", 1000, "25")] // 2 fire stations
    [InlineData("Education", 1000, "10")] // 4 schools (2 basic, 2 universities): 250 each, two full steps
    [InlineData("Security", 0, "0")]
    [InlineData("Emergency", 99.99, "0")]
    public void AC4_A3_the_buildings_counted_for_each_bonus(string module, double budget, string bonus)
    {
        var city = City.Make(city =>
        {
            city.Security.BuildingCount = 1;
            city.Security.PrisonCount = 3;
            city.Emergency.BuildingCount = 2;
            city.Education.BasicSchools = 2;
            city.Education.AdvancedSchools = 2;
            switch (module)
            {
                case "Security": city.Security.Budget = budget; break;
                case "Emergency": city.Emergency.Budget = budget; break;
                default: city.Education.Budget = budget; break;
            }
        });

        Assert.Equal(bonus, Budget059.Reads(city, module, "budget_bonus"));
    }

    /// <summary>A3: "0 when the module has no building", for each of the three new budgets.</summary>
    [Theory]
    [InlineData("SECURITY", "Security")]
    [InlineData("EMERGENCY", "Emergency")]
    [InlineData("EDUCATION", "Education")]
    public void AC4_A3_with_no_building_a_budget_gives_no_bonus(string member, string module)
        => Budget059.Run(new CityState(), $"AC-4 {member} no building", ["Economy", module],
                $"Economy.set_budget(ServiceType.{member}, 1000)", $"print({module}.budget, {module}.budget_bonus)")
            .ShouldSucceedPrinting("1000 0");

    [Fact]
    public void AC4_the_bonus_changes_at_once_after_set_budget_and_after_expand()
    {
        var city = City.Make(city =>
        {
            city.Health.BuildingCount = 1;
            city.Economy.Budget = 100000;
        });

        Budget059.Run(city, "AC-4 at once", ["Economy", "Health"],
                "print(Health.budget_bonus)",
                "Economy.set_budget(ServiceType.HEALTH, 1000)",
                "print(Health.budget_bonus)",
                "Health.expand()",
                "print(Health.building_count, Health.budget_bonus)",
                "Economy.set_budget(ServiceType.HEALTH, 400)",
                "print(Health.budget_bonus)")
            .ShouldSucceedPrinting("0", "50", "2 25", "10");
    }

    [Fact]
    public void AC4_the_Security_bonus_changes_at_once_after_set_budget_and_after_expand()
    {
        var city = City.Make(city =>
        {
            city.Security.BuildingCount = 1;
            city.Economy.Budget = 100000;
        });

        Budget059.Run(city, "AC-4 Security at once", ["Economy", "Security"],
                "Economy.set_budget(ServiceType.SECURITY, 600)",
                "print(Security.budget_bonus)",
                "Security.expand()",
                "print(Security.building_count, Security.budget_bonus)")
            .ShouldSucceedPrinting("30", "2 15");
    }

    // ---- AC-5: Health, care points ----

    /// <summary>
    /// AC-5's city: 100 people, 20 houses, 1 hospital with 5 staff, enough utility (30), need H; every draw at its upper limit,
    /// so 5 new patients needing 4 care each, all admitted (5 rooms).
    /// </summary>
    private static CityState Ac5City(double budget)
    {
        var city = Budget059.NeedH(City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
        }));
        if (budget > 0)
        {
            Budget059.SetBudget(city, "HEALTH", budget);
        }

        Assert.Equal(30, Utility.Consumption(city));
        return Budget059.StepWithEnoughUtility(city);
    }

    /// <summary>
    /// AC-5: treatment_rate = floor(round(5 x 100 / 100 x 2 x (100 + bonus) / 100, 9)). A4: rooms, admission and the order of
    /// care do not change: the 5 patients (4 care each) are in rooms and the points go to them in admission order, so with 15
    /// points 3 are cured and the 4th keeps 1 (2 left), with 12 3 are cured (2 left), with 10 2 are cured and the 3rd keeps 2
    /// (3 left).
    /// </summary>
    [Theory]
    [InlineData(1000, "15", 2)]
    [InlineData(500, "12", 2)]
    [InlineData(0, "10", 3)]
    public void AC5_the_budget_raises_the_care_points_of_the_month(double budget, string rate, int leftInRooms)
    {
        var city = Ac5City(budget);

        new Budget059.Expect($"AC-5 city with budget {budget}, after the Step")
            .Reads(city, "Health", "treatment_rate", rate)
            .Reads(city, "Health", "rooms", "5")
            .Reads(city, "Health", "unattended_patients", "0")
            .Number("patients left in rooms", () => city.Health.InRooms.Count, leftInRooms)
            .Check();
    }

    [Fact]
    public void AC5_A4_with_budget_1000_care_goes_in_admission_order_and_the_fourth_patient_keeps_1()
    {
        var city = Ac5City(1000);

        Assert.Equal("1 4", string.Join(" ", city.Health.InRooms.Select(patient => patient.CareNeeded)));
    }

    // ---- AC-6: Security, arrests ----

    /// <summary>
    /// City H of spec 040 AC-14: 100 people, 20 houses, 1 hospital with 5 staff, 1 station with 6 officers and 1 prison,
    /// Security.Crime 50 set by the host, needs H and S, Population.Happiness 50, chance events off; enough utility (43); health
    /// draws answered 1 (every draw its lower limit).
    /// </summary>
    private static CityState CityH(double budget)
    {
        var city = Budget059.NeedS(Budget059.NeedH(City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 6;
            city.Security.PrisonCount = 1;
            city.Security.Crime = 50;
            city.Population.Happiness = 50;
            city.ChanceEventsOn = false;
        })));
        if (budget > 0)
        {
            Budget059.SetBudget(city, "SECURITY", budget);
        }

        Assert.Equal(43, Utility.Consumption(city));
        return Budget059.StepWithEnoughUtility(city, new Budget059.Lower());
    }

    /// <summary>AC-6: arrests = min(89, floor(round(3 x 2 x (100 + bonus) / 100 x 50 / 100, 9))).</summary>
    [Theory]
    [InlineData(1000, "50", "4")]
    [InlineData(0, "0", "3")]
    [InlineData(400, "20", "3")]
    [InlineData(700, "35", "4")] // floor(4.05)
    public void AC6_the_budget_raises_the_arrests_and_every_arrest_goes_to_prison(double budget, string bonus, string arrests)
    {
        var city = CityH(budget);

        new Budget059.Expect($"City H with 1 station, 6 officers, 1 prison, crime 50 and budget {budget}, after the Step")
            .Reads(city, "Security", "budget_bonus", bonus)
            .Reads(city, "Security", "arrests", arrests)
            .Reads(city, "Security", "prisoners", arrests)
            .Reads(city, "Security", "let_go", "0")
            .Check();
    }

    // ---- AC-7: Emergency, truck speed ----

    /// <summary>
    /// AC-7's city: City T of spec 042 (City F with Emergency.Capacity 100, chance events off), a script with Economy.budget
    /// 2500 that runs Emergency.expand(11, 0) and, when <paramref name="budgetBefore"/>, set_budget(EMERGENCY, 1000); the host
    /// syncs the grid (as the game does each frame, so the station stands on (11, 0)), sets Emergency.StaffCount 3 (one crewed
    /// truck) and starts a fire on the house at (1, 0), 10 cells from the station. Trip 0.5 + 0.25 x 10 = 3 s, x 100 / 150 = 2 s
    /// with the bonus; the fight takes 2 s; ticks are 0.5 s.
    /// </summary>
    private static (CityState City, CitySimulation Simulation) CityT(bool budgetBefore)
    {
        var city = FireClock.CityT(city => city.Economy.Budget = 2500);
        Budget059.Run(city, "AC-7 expand", ["Emergency", "Economy"],
                ["print(Emergency.expand(11, 0))", .. budgetBefore ? new[] { "print(Economy.set_budget(ServiceType.EMERGENCY, 1000))" } : []])
            .ShouldSucceedPrinting(budgetBefore ? ["true", "true"] : ["true"]);
        city.Grid.Sync(city);
        Assert.True(city.Grid.Buildings.Any(building => building.Type == BuildingType.FireStation && building.Cell == new GridCell(11, 0)),
            "Setup: after Emergency.expand(11, 0) and Sync no fire station stands on (11, 0).");
        city.Emergency.StaffCount = 3;
        FireClock.Fire(city, 1, 0, 1);
        return (city, FireClock.Simulation());
    }

    [Fact]
    public void AC7_with_budget_1000_the_trip_is_2_seconds_and_the_fire_is_out_after_Advance_4()
    {
        var (city, simulation) = CityT(budgetBefore: true);
        Assert.Equal("50", Budget059.Reads(city, "Emergency", "budget_bonus"));

        simulation.Advance(city, 3.5);
        Assert.Equal("0", Budget059.Reads(city, "Emergency", "fires_put_out"));

        simulation.Advance(city, 0.5);
        Assert.Equal("1", Budget059.Reads(city, "Emergency", "fires_put_out"));
    }

    [Fact]
    public void AC7_with_no_budget_the_fire_is_still_burning_after_Advance_4_5()
    {
        var (city, simulation) = CityT(budgetBefore: false);

        simulation.Advance(city, 4.5);

        Assert.Equal("0", Budget059.Reads(city, "Emergency", "fires_put_out"));
        Assert.Equal("1", Budget059.Reads(city, "Emergency", "fires"));
    }

    [Fact]
    public void AC7_with_no_budget_the_fire_is_out_after_Advance_5()
    {
        var (city, simulation) = CityT(budgetBefore: false);

        simulation.Advance(city, 5);

        Assert.Equal("1", Budget059.Reads(city, "Emergency", "fires_put_out"));
    }

    /// <summary>A4: "A trip already under way keeps its time when the budget changes".</summary>
    [Fact]
    public void AC7_a_trip_under_way_keeps_its_time_when_the_budget_is_set_after_the_truck_is_sent()
    {
        var (city, simulation) = CityT(budgetBefore: false);
        Assert.Equal("1", Budget059.Reads(city, "Emergency", "trucks_busy"));
        Budget059.SetBudget(city, "EMERGENCY", 1000);
        Assert.Equal("50", Budget059.Reads(city, "Emergency", "budget_bonus"));

        simulation.Advance(city, 4.5);

        Assert.Equal("0", Budget059.Reads(city, "Emergency", "fires_put_out"));
    }

    /// <summary>
    /// A4: a trip under way keeps its time when the stations change: a second fire station added after the truck is sent
    /// halves the bonus (1000 over 2 stations, 25) but the truck sent at 50 still arrives at tick 4.
    /// </summary>
    [Fact]
    public void AC7_a_trip_under_way_keeps_its_time_when_the_stations_change()
    {
        var (city, simulation) = CityT(budgetBefore: true);
        city.Economy.Budget = 2500;
        Budget059.Run(city, "AC-7 second station", ["Emergency"], "print(Emergency.expand(11, 6))").ShouldSucceedPrinting("true");
        city.Grid.Sync(city);
        Assert.Equal("25", Budget059.Reads(city, "Emergency", "budget_bonus"));

        simulation.Advance(city, 4);

        Assert.Equal("1", Budget059.Reads(city, "Emergency", "fires_put_out"));
    }

    /// <summary>
    /// A4: "a truck recalled and sent again gets a new trip at the bonus of that moment": the truck sent with no budget is
    /// recalled (the host lets the crew go for a tick), then the budget is set and the crew comes back: the new trip is 2 s,
    /// so 4.5 s later the fire is out (sent at the next tick, 4 ticks of trip, 4 of fight); with no budget it still burns.
    /// </summary>
    [Theory]
    [InlineData(true, "1")]
    [InlineData(false, "0")]
    public void AC7_a_truck_recalled_and_sent_again_gets_a_trip_at_the_bonus_of_that_moment(bool budget, string putOut)
    {
        var (city, simulation) = CityT(budgetBefore: false);
        simulation.Advance(city, 0.5);
        city.Emergency.StaffCount = 0;
        simulation.Advance(city, 0.5);
        Assert.Equal("0", Budget059.Reads(city, "Emergency", "trucks_busy"));
        if (budget)
        {
            Budget059.SetBudget(city, "EMERGENCY", 1000);
        }

        city.Emergency.StaffCount = 3;
        simulation.Advance(city, 4.5);

        Assert.Equal(putOut, Budget059.Reads(city, "Emergency", "fires_put_out"));
    }

    // ---- AC-8: Education, seats ----

    /// <summary>City E of spec 043: 100 people, 20 houses, 1 school with 3 basic teachers, growth 0 before the Step.</summary>
    private static CityState CityE(double budget)
    {
        var city = EducationScript.City(people: 100, houses: 20, basicSchools: 1, basicTeachers: 3);
        if (budget > 0)
        {
            Budget059.SetBudget(city, "EDUCATION", budget);
        }

        return city;
    }

    [Theory]
    [InlineData(1000, "45")]
    [InlineData(500, "37")]
    [InlineData(0, "30")]
    public void AC8_the_budget_raises_the_seats_read_live(double budget, string seats)
        => Assert.Equal(seats, EducationScript.Calls(CityE(budget), "seats(EducationLevel.BASIC)"));

    [Theory]
    [InlineData(1000, "45")]
    [InlineData(500, "37")]
    public void AC8_after_a_Step_the_students_fill_the_raised_seats(double budget, string students)
    {
        var city = CityE(budget);
        city.Population.Growth = 0;

        Budget059.StepWithEnoughUtility(city, new Budget059.Lower());

        Assert.Equal(students, EducationScript.Calls(city, "students(EducationLevel.BASIC)"));
    }

    /// <summary>A4: "With no house placed, seats(level) = floor(round(teachers x StudentsPerTeacher x (100 + bonus) / 100, 9))".</summary>
    [Fact]
    public void AC8_A4_with_no_house_placed_the_seats_are_teachers_x_10_raised_by_the_bonus()
    {
        var city = EducationScript.City(people: 0, houses: 0, basicSchools: 1, basicTeachers: 1);
        Budget059.SetBudget(city, "EDUCATION", 300);

        Assert.Equal("11", EducationScript.Calls(city, "seats(EducationLevel.BASIC)")); // floor(10 x 1.15)
    }

    /// <summary>A4: "One bonus for the three levels": 2 schools (1 basic, 1 high school), budget 1000, bonus 25.</summary>
    [Fact]
    public void AC8_A4_one_bonus_raises_the_seats_of_every_level()
    {
        var city = EducationScript.City(people: 0, houses: 0, basicSchools: 1, highSchools: 1, basicTeachers: 3, middleTeachers: 2);
        Budget059.SetBudget(city, "EDUCATION", 1000);

        Assert.Equal("37 25", EducationScript.Calls(city, "seats(EducationLevel.BASIC)", "seats(EducationLevel.MIDDLE)"));
    }
}

/// <summary>Spec 059 AC-9 to AC-11 and A5, B1 to B3: the money.</summary>
public class ServiceMoneyTests
{
    // ---- AC-9 ----

    [Fact]
    public void AC9_Security_operational_cost_is_600_then_1600_right_after_set_budget_1000()
    {
        var city = City.Make(city =>
        {
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 6;
        });

        Budget059.Run(city, "AC-9 Security", ["Economy", "Security"],
                "print(Security.operational_cost)",
                "Economy.set_budget(ServiceType.SECURITY, 1000)",
                "print(Security.operational_cost)")
            .ShouldSucceedPrinting("600", "1600");
    }

    [Fact]
    public void AC9_Education_with_1_school_3_teachers_and_budget_1000_costs_1300()
    {
        var city = EducationScript.City(basicSchools: 1, basicTeachers: 3);
        Budget059.SetBudget(city, "EDUCATION", 1000);

        Assert.Equal("1300", Budget059.Reads(city, "Education", "operational_cost"));
    }

    [Fact]
    public void AC9_Emergency_with_1_fire_station_3_firefighters_and_budget_200_costs_500()
    {
        var city = City.Make(city =>
        {
            city.Emergency.BuildingCount = 1;
            city.Emergency.StaffCount = 3;
        });
        Budget059.SetBudget(city, "EMERGENCY", 200);

        Assert.Equal("500", Budget059.Reads(city, "Emergency", "operational_cost"));
    }

    [Fact]
    public void AC9_B1_Health_with_5_staff_and_nothing_else_costs_500()
    {
        var city = City.Make(city => city.Health.StaffCount = 5);

        Assert.Equal("500", Budget059.Reads(city, "Health", "operational_cost"));
        Assert.Equal(500, city.Health.OperationalCost);
    }

    [Fact]
    public void AC9_B1_Health_with_5_staff_base_cost_200_and_budget_300_costs_1000()
    {
        var city = City.Make(city =>
        {
            city.Health.StaffCount = 5;
            city.Health.BaseCost = 200;
        });
        Budget059.SetBudget(city, "HEALTH", 300);

        Assert.Equal("1000", Budget059.Reads(city, "Health", "operational_cost"));
    }

    /// <summary>
    /// AC-9 "After a Step each is part of Economy.expenses": a city of 100 people and 20 houses with 1 hospital (5 staff,
    /// base cost 200, budget 300), 1 police station (6 officers, budget 1000), 1 fire station (3 firefighters, budget 200)
    /// and 1 school (3 teachers, budget 1000), enough utility; expenses = maintenance + 1000 + 1600 + 500 + 1300.
    /// </summary>
    [Fact]
    public void AC9_A5_after_a_Step_the_four_costs_are_in_Economy_expenses()
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            city.Health.BaseCost = 200;
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 6;
            city.Emergency.BuildingCount = 1;
            city.Emergency.StaffCount = 3;
            city.Education.BasicSchools = 1;
            city.Education.BasicTeachers = 3;
        });
        Budget059.SetBudget(city, "HEALTH", 300);
        Budget059.SetBudget(city, "SECURITY", 1000);
        Budget059.SetBudget(city, "EMERGENCY", 200);
        Budget059.SetBudget(city, "EDUCATION", 1000);

        Budget059.StepWithEnoughUtility(city);

        new Budget059.Expect("AC-9 city with the four services and their budgets, after the Step")
            .Reads(city, "Health", "operational_cost", "1000")
            .Reads(city, "Security", "operational_cost", "1600")
            .Reads(city, "Emergency", "operational_cost", "500")
            .Reads(city, "Education", "operational_cost", "1300")
            .Number("Economy.expenses - Economy.maintenance_cost", () => city.Economy.Expenses - city.Economy.MaintenanceCost, 4400)
            .Check();
    }

    // ---- AC-10 ----

    [Fact]
    public void AC10_a_budget_costs_money_without_buildings()
    {
        var city = City.Make(city =>
        {
            city.Housing.BuildingCount = 20;
            city.Economy.Budget = 10000;
            city.Utilities.Ordered = 20;
        });
        Budget059.SetBudget(city, "SECURITY", 400);
        Assert.Equal("0", Budget059.Reads(city, "Security", "budget_bonus"));

        Budget059.Step(city);

        new Budget059.Expect("0 people, 20 houses, Security budget 400, after the Step")
            .Reads(city, "Economy", "expenses", "500")
            .Reads(city, "Economy", "budget", "9500")
            .Reads(city, "Security", "operational_cost", "400")
            .Check();
    }

    /// <summary>A5: the Emergency and Education budgets are paid without buildings too.</summary>
    [Theory]
    [InlineData("EMERGENCY")]
    [InlineData("EDUCATION")]
    [InlineData("HEALTH")]
    public void AC10_A5_every_budget_is_paid_without_buildings(string member)
    {
        var city = City.Make(city =>
        {
            city.Housing.BuildingCount = 20;
            city.Economy.Budget = 10000;
            city.Utilities.Ordered = 20;
        });
        Budget059.SetBudget(city, member, 400);

        Budget059.Step(city);

        new Budget059.Expect($"0 people, 20 houses, {member} budget 400, after the Step")
            .Reads(city, "Economy", "expenses", "500")
            .Reads(city, "Economy", "budget", "9500")
            .Check();
    }

    // ---- AC-11 ----

    public static TheoryData<string, double> TableE() => new()
    {
        { "BudgetStep", Budget059.BudgetStep },
        { "BudgetBonusPerStep", Budget059.BudgetBonusPerStep },
        { "BudgetBonusMax", Budget059.BudgetBonusMax },
        { "ServiceSalary", Budget059.ServiceSalary },
    };

    [Theory]
    [MemberData(nameof(TableE))]
    public void AC11_Tuning_has_the_constant_of_table_E_with_its_value(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 059 table E: {Budget059.N(value)}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        var actual = Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
        Assert.True(actual == value, $"Tuning.{name} is {Budget059.N(actual)}; spec 059 table E gives {Budget059.N(value)}.");
    }

    /// <summary>AC-11: "still ServiceSalary 100 (no other salary constant)": no salary constant of a service of its own.</summary>
    [Fact]
    public void AC11_Tuning_has_no_salary_constant_of_one_service()
    {
        var salaries = typeof(Tuning).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => field.Name)
            .Where(name => name.Contains("Salary", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToArray();

        // The worker salaries of specs 016, 039 and 050 (Salary, OfficeSalary and the two tier salaries) and ServiceSalary.
        Assert.Equal(["HighTechSalary", "IntermediateSalary", "OfficeSalary", "Salary", "ServiceSalary"], salaries);
    }

    [Fact]
    public void AC11_HealthState_has_no_BaseSalary_and_keeps_BaseCost()
    {
        Assert.Null(typeof(HealthState).GetMember("BaseSalary", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static).SingleOrDefault());
        Assert.NotNull(typeof(HealthState).GetProperty("BaseCost", BindingFlags.Public | BindingFlags.Instance));
    }

    /// <summary>AC-11: "no file under game/ outside game/tests/ names BaseSalary" (text files; Godot's cache and build output aside).</summary>
    [Fact]
    public void AC11_no_file_under_game_outside_tests_names_BaseSalary()
    {
        string[] skipped = [".godot", "tests", "bin", "obj"];
        string[] text = [".cs", ".gd", ".tscn", ".tres", ".godot", ".csproj", ".sln", ".cfg", ".json", ".import", ".sh", ".md"];
        var root = GameFiles.PathOf("");
        var found = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(GameFiles.Relative)
            .Where(path => !path.Split('/').Any(part => skipped.Contains(part, StringComparer.OrdinalIgnoreCase)))
            .Where(path => text.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .Where(path => File.ReadAllText(GameFiles.PathOf(path)).Contains("BaseSalary", StringComparison.Ordinal))
            .ToArray();

        Assert.True(found.Length == 0, "These files under game/ name BaseSalary (B2: it is removed):\n  " + string.Join("\n  ", found));
    }

    /// <summary>B2: "The starting city has no hospital, so its money does not change": a new city's Health costs nothing.</summary>
    [Fact]
    public void AC11_B2_a_new_city_pays_nothing_for_health()
        => Assert.Equal("0", Budget059.Reads(new CityState(), "Health", "operational_cost"));

    // ---- B3 ----

    /// <summary>
    /// B3: "In the housing tax, service staff count at Salary (100) as before": 100 people, 20 houses, 1 hospital with 2
    /// staff, 1 station with 6 officers, 1 fire station with 3 firefighters, 1 school with 3 teachers, housing tax 10, the
    /// other rates 0, chance events off and the lowest draws (the one patient is cured at once): 14 service workers x 100 x
    /// 10 % = 140.
    /// </summary>
    [Fact]
    public void AC11_B3_service_staff_pay_housing_tax_on_100_each()
    {
        var city = Budget059.NeedH(City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 2;
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 6;
            city.Emergency.BuildingCount = 1;
            city.Emergency.StaffCount = 3;
            city.Education.BasicSchools = 1;
            city.Education.BasicTeachers = 3;
            city.Economy.HousingTaxRate = 10;
            city.ChanceEventsOn = false;
        }));

        Budget059.StepWithEnoughUtility(city, new Budget059.Lower());

        new Budget059.Expect("14 service workers, housing tax 10, after the Step")
            .Reads(city, "Population", "off_work", "0")
            .Reads(city, "Economy", "tax_revenue", "140")
            .Check();
    }
}

/// <summary>Spec 059 AC-12 to AC-14, AC-20 and section C: patients in a room are off work.</summary>
public class OffWorkTests
{
    // ---- AC-12 ----

    [Fact]
    public void AC12_five_patients_in_rooms_put_1_worker_off_work_and_lower_the_rate_and_the_tax()
    {
        var city = Budget059.Ac12City();
        Assert.Equal(36, Utility.Consumption(city));

        Budget059.StepWithEnoughUtility(city);

        new Budget059.Expect("AC-12 city after the Step (5 in rooms, 21 employed of 100)")
            .Number("patients in rooms", () => city.Health.InRooms.Count, 5)
            .Reads(city, "Population", "off_work", "1")
            .Reads(city, "Population", "employment_rate", "25") // changed by spec 061 (B3): over the 80 adults (was 20)
            .Reads(city, "Economy", "tax_revenue", "200")
            .Number("PopulationState.OffWork", () => city.Population.OffWork, 1)
            .Check();
    }

    /// <summary>C3: the tax lowered by the share off work flows into income and the budget (M7).</summary>
    [Fact]
    public void AC12_C3_the_income_follows_the_lowered_tax()
    {
        var city = Budget059.Ac12City();

        Budget059.StepWithEnoughUtility(city);

        // Income = tax 200 + the 5 day visitors of 100 people (spec 048, 20 each, untaxed) + no utility sold.
        new Budget059.Expect("AC-12 city after the Step")
            .Reads(city, "Economy", "income", "300")
            .Check();
    }

    // ---- AC-13 ----

    [Fact]
    public void AC13_patients_off_work_keep_their_jobs()
    {
        var city = Budget059.StepWithEnoughUtility(Budget059.Ac12City());

        new Budget059.Expect("AC-12 city after the Step")
            .Reads(city, "Population", "off_work", "1")
            .Reads(city, "Commercial", "jobs", "20")
            .Reads(city, "Health", "staff_count", "1")
            .Check();

        Budget059.Run(city, "AC-13 hire_staff", ["Health"], "print(Health.hire_staff(), Health.staff_count)")
            .ShouldSucceedPrinting("true 2");
    }

    // ---- AC-14 ----

    [Fact]
    public void AC14_with_no_hospital_the_new_patients_wait_and_nobody_is_off_work()
    {
        var city = Budget059.Ac12City(hospital: false);

        Budget059.StepWithEnoughUtility(city);

        new Budget059.Expect("AC-12 city with no hospital and no health staff, after the Step")
            .Reads(city, "Health", "unattended_patients", "5")
            .Reads(city, "Population", "off_work", "0")
            .Reads(city, "Population", "employment_rate", "25") // changed by spec 061 (B3): over the 80 adults (was 20)
            .Reads(city, "Economy", "tax_revenue", "200")
            .Check();
    }

    [Fact]
    public void AC14_with_the_lowest_draws_the_one_patient_is_cured_at_once_and_nobody_is_off_work()
    {
        var city = Budget059.Ac12City();
        city.ChanceEventsOn = false;

        Budget059.StepWithEnoughUtility(city, new Budget059.Lower());

        new Budget059.Expect("AC-12 city, chance events off, lowest draws, after the Step")
            .Number("patients in rooms", () => city.Health.InRooms.Count, 0)
            .Reads(city, "Population", "off_work", "0")
            .Reads(city, "Population", "employment_rate", "26.25") // changed by spec 061 (B3): 21 of the 80 adults (was 21)
            .Reads(city, "Economy", "tax_revenue", "210")
            .Check();
    }

    // ---- AC-20 ----

    [Fact]
    public void AC20_patients_a_host_puts_in_rooms_count_before_the_health_need()
    {
        var city = Budget059.Ac12City(needH: false);
        for (var i = 0; i < 5; i++)
        {
            city.Health.InRooms.Add(new Patient(4, 0));
        }

        Budget059.StepWithEnoughUtility(city);

        new Budget059.Expect("AC-12 city with no need and 5 patients (4 care each) in rooms, after the Step")
            .Number("patients in rooms", () => city.Health.InRooms.Count, 5)
            .Text("care left of the patients in rooms", string.Join(" ", city.Health.InRooms.Select(patient => patient.CareNeeded)), "2 4 4 4 4")
            .Reads(city, "Health", "unattended_patients", "0")
            .Reads(city, "Population", "off_work", "1")
            .Reads(city, "Population", "employment_rate", "25") // changed by spec 061 (B3): over the 80 adults (was 20)
            .Check();
    }

    // ---- C1, C4: edges ----

    /// <summary>C1, C4: "0 when count is 0": no people, so nobody is in a room and nobody is off work.</summary>
    [Fact]
    public void AC12_C1_with_no_people_off_work_and_the_rate_are_0()
    {
        var city = City.Make(city =>
        {
            city.Housing.BuildingCount = 20;
            city.Health.BuildingCount = 1;
            city.Health.InRooms.Add(new Patient(4, 0));
            city.Population.OffWork = 3;
        });

        Budget059.StepWithEnoughUtility(city);

        new Budget059.Expect("0 people, a patient put in a room by the host, after the Step")
            .Reads(city, "Population", "off_work", "0")
            .Reads(city, "Population", "employment_rate", "0")
            .Check();
    }

    /// <summary>
    /// C1: off_work is floor(patients in rooms x employed / count), with employed and count as M7 reads them, and it is never
    /// more than employed: 100 people all employed (4 hospitals with 4 staff, 8 shops with 80 jobs, 1 workshop with 16
    /// jobs), 20 patients put in rooms by the host (no need, 4 care each); 8 care points cure 2, 18 stay: off_work 18,
    /// employment_rate 82.
    /// Changed by spec 061 (B2, B3, B4): 20 of the 100 are children, so 20 shop jobs are let go and the 80 adults all work;
    /// off_work stays over the whole count, floor(18 x 80 / 100) = 14, and the rate is 100 x (80 - 14) / 80 = 82.5. Renamed
    /// after them.
    /// </summary>
    [Fact]
    public void AC12_C1_C4_everyone_employed_and_18_in_rooms_gives_off_work_14_and_rate_82_5()
    {
        var city = FullCity(patients: 20);

        Budget059.StepWithEnoughUtility(city);

        new Budget059.Expect("100 people all employed, 20 patients in rooms, after the Step")
            .Number("patients in rooms", () => city.Health.InRooms.Count, 18)
            .Reads(city, "Population", "off_work", "14")
            .Reads(city, "Population", "employment_rate", "82.5")
            .Check();
    }

    /// <summary>
    /// C6: M10's growth reads the lowered employment_rate: the same city with and without the 18 patients in rooms differs
    /// only in the rate (happiness reads the queue only, D-182, and the queue is empty in both).
    /// </summary>
    [Fact]
    public void AC12_C6_growth_reads_the_lowered_employment_rate()
    {
        var sick = Budget059.StepWithEnoughUtility(FullCity(patients: 20));
        var well = Budget059.StepWithEnoughUtility(FullCity(patients: 0));

        new Budget059.Expect("The city with 18 in rooms against the same city with nobody in a room, after the Step")
            .Text("Population.happiness (equal)", Budget059.Reads(sick, "Population", "happiness"), Budget059.Reads(well, "Population", "happiness"))
            .Reads(well, "Population", "employment_rate", "100")
            .Reads(sick, "Population", "employment_rate", "82.5") // changed by spec 061 (B3, B4): was 82
            .Number("growth of the well city minus growth of the sick one (spec 061: 100 x 0.1 x 17.5 / 100 = 1.75, rounded)",
                () => well.Population.Growth - sick.Population.Growth, 2)
            .Check();
    }

    /// <summary>
    /// C6: "M11's basic industry demand keeps reading the share of people without a job, 100 x (count - employed) / count":
    /// patients keep their jobs, so no workshop is wanted for them. The same pair of cities gives the same Industry.demand.
    /// </summary>
    [Fact]
    public void AC12_C6_the_basic_industry_demand_does_not_read_the_patients_off_work()
    {
        var sick = Budget059.StepWithEnoughUtility(FullCity(patients: 20));
        var well = Budget059.StepWithEnoughUtility(FullCity(patients: 0));

        Assert.Equal("14", Budget059.Reads(sick, "Population", "off_work")); // changed by spec 061 (B4): floor(18 x 80 / 100), was 18
        Assert.Equal("0", Budget059.Reads(well, "Industry", "demand"));
        Assert.Equal("0", Budget059.Reads(sick, "Industry", "demand"));
    }

    /// <summary>C2: off_work changes no job and no hiring rule: the unemployed are the same with or without patients in rooms.</summary>
    [Fact]
    public void AC12_C2_the_jobs_are_the_same_with_or_without_patients_in_rooms()
    {
        var sick = Budget059.StepWithEnoughUtility(FullCity(patients: 20));
        var well = Budget059.StepWithEnoughUtility(FullCity(patients: 0));
        Assert.Equal("14 0", $"{Budget059.Reads(sick, "Population", "off_work")} {Budget059.Reads(well, "Population", "off_work")}"); // changed by spec 061 (B4): was "18 0"

        foreach (var (module, name) in new[] { ("Commercial", "jobs"), ("Industry", "jobs"), ("Health", "staff_count"), ("Commercial", "revenue"), ("Industry", "revenue") })
        {
            Assert.Equal(Budget059.Reads(well, module, name), Budget059.Reads(sick, module, name));
        }
    }

    /// <summary>The city of the C1 and C6 tests: everyone employed, <paramref name="patients"/> put in rooms by the host.</summary>
    private static CityState FullCity(int patients)
    {
        var city = City.Make(city =>
        {
            city.Population.Count = 100;
            city.Housing.BuildingCount = 20;
            city.Health.BuildingCount = 4;
            city.Health.StaffCount = 4;
            city.Commercial.BuildingCount = 8;
            city.Commercial.Jobs = 80;
            city.Industry.BuildingCount = 1;
            city.Industry.Jobs = 16;
            city.Commercial.Stock = 10000; // goods enough on the shelves, so no workshop is wanted for the chain (spec 050 E1)
            city.Population.Happiness = 50;
        });
        for (var i = 0; i < patients; i++)
        {
            city.Health.InRooms.Add(new Patient(4, 0));
        }

        return city;
    }

    /// <summary>C5: patients waiting in the queue still work: 5 patients put in the queue by the host, no hospital.</summary>
    [Fact]
    public void AC12_C5_patients_waiting_in_the_queue_still_work()
    {
        var city = Budget059.Ac12City(hospital: false, needH: false);
        for (var i = 0; i < 5; i++)
        {
            city.Health.Queue.Add(new Patient(4, 0));
        }

        Budget059.StepWithEnoughUtility(city);

        new Budget059.Expect("AC-12 city with no hospital and 5 patients in the queue, after the Step")
            .Reads(city, "Health", "unattended_patients", "5")
            .Reads(city, "Population", "off_work", "0")
            .Reads(city, "Population", "employment_rate", "25") // changed by spec 061 (B3): over the 80 adults (was 20)
            .Check();
    }
}

/// <summary>Spec 059 AC-15 (code assistance) and AC-16: the editor's offers and the descriptions.</summary>
public class ServiceBudgetEditorTests
{
    // ---- AC-15: code assistance ----

    [Theory]
    [InlineData("import Economy\nEconomy.set_budget(|")]
    [InlineData("import Economy\nEconomy.set_budget( Se|")]
    public void AC15_at_the_first_argument_of_set_budget_the_list_is_exactly_the_four_ServiceType_options(string marked)
        => Suggests("EnumMember: ServiceType.HEALTH ServiceType.SECURITY ServiceType.EMERGENCY ServiceType.EDUCATION", marked);

    [Fact]
    public void AC15_after_ServiceType_dot_the_four_members()
        => Suggests("EnumMember: HEALTH SECURITY EMERGENCY EDUCATION", "print(ServiceType.|");

    [Theory]
    [InlineData("Health", "budget_bonus")]
    [InlineData("Security", "budget")]
    [InlineData("Security", "budget_bonus")]
    [InlineData("Emergency", "budget")]
    [InlineData("Emergency", "budget_bonus")]
    [InlineData("Education", "budget")]
    [InlineData("Education", "budget_bonus")]
    [InlineData("Population", "off_work")]
    public void AC15_code_assistance_offers_the_new_variable_with_its_description(string module, string name)
    {
        var result = Suggest($"import {module}\n{module}.|");
        var offered = result.SingleOrDefault(suggestion => suggestion.Name == name);

        Assert.True(offered is not null, $"After {module}. the offers are [{string.Join(", ", result.Select(suggestion => suggestion.Name))}]; no {name}.");
        Assert.Equal(SuggestionKind.Attribute, offered.Kind);
        Assert.Equal(CityModules.Describe(module, name), offered.Description);
        Assert.Empty(offered.Parameters);
    }

    [Fact]
    public void AC15_each_ServiceType_option_has_its_description()
    {
        var result = Suggest("import Economy\nEconomy.set_budget(|");

        foreach (var suggestion in result)
        {
            Assert.Equal(SuggestionKind.EnumMember, suggestion.Kind);
            Assert.Equal(BuiltinEnums.Describe("ServiceType", suggestion.Name.Replace("ServiceType.", "", StringComparison.Ordinal)), suggestion.Description);
        }
    }

    // ---- AC-16 ----

    public static TheoryData<string, string, string> TableD2Modules() => new()
    {
        { "Security", "budget", "Extra money put into the police each month. Set it with Economy.set_budget(ServiceType.SECURITY, amount)." },
        { "Emergency", "budget", "Extra money put into the fire service each month. Set it with Economy.set_budget(ServiceType.EMERGENCY, amount)." },
        { "Education", "budget", "Extra money put into the schools each month. Set it with Economy.set_budget(ServiceType.EDUCATION, amount)." },
        { "Health", "budget_bonus", "How much more care hospitals give thanks to the budget: 5 % per 100 a month per hospital, up to 50 %." },
        { "Security", "budget_bonus", "How many more arrests patrols make thanks to the budget: 5 % per 100 a month per police station, up to 50 %." },
        { "Emergency", "budget_bonus", "How much faster fire trucks reach a fire thanks to the budget: 5 % per 100 a month per fire station, up to 50 %." },
        { "Education", "budget_bonus", "How many more seats schools have thanks to the budget: 5 % per 100 a month per school, up to 50 %." },
        { "Population", "off_work", "Workers lying in a hospital room this month. They keep their job but do not count as working." },
        { "Security", "operational_cost", "What the police costs each month: officers' salaries plus its budget." },
        { "Emergency", "operational_cost", "What the fire service costs each month: firefighters' salaries plus its budget." },
        { "Education", "operational_cost", "What the schools cost each month: teachers' salaries plus their budget." },
        { "Population", "employment_rate", "The percentage of adults working this month: those with a job, less those lying in a hospital room." }, // changed by spec 061 (F2): adults
    };

    [Theory]
    [MemberData(nameof(TableD2Modules))]
    public void AC16_CityModules_Describe_returns_exactly_the_text_of_table_D2_at_most_120_characters(string module, string member, string text)
    {
        var actual = Budget059.Safe(() => CityModules.Describe(module, member));

        Assert.Equal(text, actual);
        Assert.True(actual.Length <= 120, $"{module}.{member}: {actual.Length} characters; D2 allows 120.");
    }

    public static TheoryData<string, string> TableD2Enum() => new()
    {
        { "SECURITY", "The police: stations, patrol cars and the officers who crew them." },
        { "EMERGENCY", "The fire service: fire stations, fire trucks and the firefighters who crew them." },
        { "EDUCATION", "The schools of every level and their teachers." },
    };

    [Theory]
    [MemberData(nameof(TableD2Enum))]
    public void AC16_BuiltinEnums_Describe_returns_exactly_the_text_of_table_D2_at_most_120_characters(string member, string text)
    {
        var actual = Budget059.Safe(() => BuiltinEnums.Describe("ServiceType", member));

        Assert.Equal(text, actual);
        Assert.True(actual.Length <= 120, $"ServiceType.{member}: {actual.Length} characters; D2 allows 120.");
    }

    [Fact]
    public void AC16_the_descriptions_of_ServiceType_HEALTH_set_budget_Health_budget_and_Health_operational_cost_are_unchanged()
    {
        Assert.Equal("The city services that can get extra money. Use one with Economy.set_budget.", BuiltinEnums.Describe("ServiceType"));
        Assert.Equal("Health care: hospitals and the staff who treat sick people.", BuiltinEnums.Describe("ServiceType", "HEALTH"));
        Assert.Equal("Puts extra money, 0 or more, into a service. Example: Economy.set_budget(ServiceType.HEALTH, 250)",
            CityModules.Describe("Economy", "set_budget"));
        Assert.Equal("Extra money put into health care. Set it with Economy.set_budget(ServiceType.HEALTH, amount).",
            CityModules.Describe("Health", "budget"));
        Assert.Equal("What health care costs to run: a base cost, plus staff salaries, plus the health budget.",
            CityModules.Describe("Health", "operational_cost"));
    }

    /// <summary>D1: no new name is longer than the longest name already in its section.</summary>
    [Theory]
    [InlineData("Health")]
    [InlineData("Security")]
    [InlineData("Emergency")]
    [InlineData("Education")]
    [InlineData("Population")]
    public void AC16_D1_no_new_name_is_longer_than_the_longest_name_before_this_spec(string module)
    {
        // The longest name of each section before this spec (unattended_patients, operational_cost, incident_has_truck,
        // advanced_educated, employment_rate).
        var before = new Dictionary<string, int> { ["Health"] = 19, ["Security"] = 16, ["Emergency"] = 18, ["Education"] = 17, ["Population"] = 15 };
        var info = CityModules.All.Single(candidate => candidate.Name == module);
        // Changed by spec 060 (C2): the research centre's members are left out; build_research_centre and
        // remove_research_centre are longer than any earlier Education name, which spec 060 C2 allows (spec 067 L4 forbids only
        // values widening the Modules card).
        string[] spec060 = ["research_centres", "research_cost", "research_bonus", "build_research_centre", "remove_research_centre"];
        var names = info.Variables.Concat(info.Methods.Select(method => method.Name)).Where(name => !spec060.Contains(name)).ToArray();
        Assert.Contains(names, name => name is "budget_bonus" or "off_work");

        Assert.True(names.Max(name => name.Length) <= before[module],
            $"{module}: the longest name is now {names.MaxBy(name => name.Length)}; before spec 059 the longest had {before[module]} characters.");
    }
}

/// <summary>Spec 059 AC-17 to AC-19 and A6, A7: numbers through Tuning, a failed city, plain state.</summary>
public class ServiceBudgetStateTests
{
    // ---- AC-17 ----

    /// <summary>
    /// AC-17: "Comment lines, line-end comments and string literals aside, CitySimulation.cs, CityState.cs, Security.cs,
    /// Emergency.cs and Education.cs write none of 5, 50 and 1000." The service files are the .cs files under game/Scripting/
    /// whose name starts with Security, Emergency or Education (SecurityState.cs, EmergencyState.cs and EducationState.cs as
    /// built), read each run.
    /// </summary>
    [Fact]
    public void AC17_the_step_the_city_state_and_the_service_files_write_none_of_5_50_and_1000()
    {
        var banned = new Regex(@"(?<![\w.])(5|50|1000)(\.0*)?([eE][+-]?\d+)?[dDmMfFlLuU]*(?![\w.])");
        var scripting = GameFiles.PathOf("Scripting");
        var files = Directory.EnumerateFiles(scripting, "*.cs", SearchOption.AllDirectories)
            .Select(GameFiles.Relative)
            .Where(path => !path.Contains("/bin/", StringComparison.Ordinal) && !path.Contains("/obj/", StringComparison.Ordinal))
            .Where(path => Path.GetFileName(path) is var name
                && (name.StartsWith("Security", StringComparison.Ordinal) || name.StartsWith("Emergency", StringComparison.Ordinal)
                    || name.StartsWith("Education", StringComparison.Ordinal)))
            .Append("Scripting/Simulation/CitySimulation.cs")
            .Append("Scripting/API/CityState.cs")
            .Distinct()
            .ToArray();
        Assert.Contains("Scripting/API/SecurityState.cs", files);
        Assert.Contains("Scripting/API/EmergencyState.cs", files);
        Assert.Contains("Scripting/API/EducationState.cs", files);

        var found = files.SelectMany(file => Energy.CodeOutsideCommentsAndStrings(file)
                .Where(line => banned.IsMatch(line.Code))
                .Select(line => $"  {file}:{line.Number}: {line.Code.Trim()}"))
            .ToArray();

        Assert.True(found.Length == 0, "These lines write a number of spec 059 (5, 50 or 1000) instead of reading it through Tuning:\n" + string.Join("\n", found));
    }

    [Fact]
    public void AC17_no_Godot_side_file_names_a_constant_of_table_E()
    {
        var pattern = new Regex(@"\b(BudgetStep|BudgetBonusPerStep|BudgetBonusMax|ServiceSalary)\b");
        var files = new[] { "UI", "Entities", "Stages" }.SelectMany(GameFiles.FilesUnder)
            .Where(file => file.EndsWith(".cs", StringComparison.OrdinalIgnoreCase));

        var found = files.SelectMany(file => Energy.CodeOutsideCommentsAndStrings(file).Where(line => pattern.IsMatch(line.Code))
            .Select(line => $"  {file}:{line.Number}: {line.Code.Trim()}")).ToArray();

        Assert.True(found.Length == 0, "The Godot side names a constant of spec 059 table E:\n" + string.Join("\n", found));
    }

    // ---- AC-18 ----

    [Fact]
    public void AC18_a_failed_city_pays_no_budget_and_keeps_off_work_while_the_bonus_is_read_live()
    {
        var city = City.Make(city =>
        {
            city.Economy.Failed = true;
            city.Economy.Budget = -6000;
            city.Economy.Expenses = 123;
            city.Population.OffWork = 2;
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 6;
            city.Security.Budget = 1000;
        });

        Budget059.Step(city, new Budget059.Throwing());

        new Budget059.Expect("A failed city after a Step with a source that throws on any draw")
            .Reads(city, "Economy", "budget", "-6000")
            .Reads(city, "Economy", "expenses", "123")
            .Reads(city, "Population", "off_work", "2")
            .Reads(city, "Security", "budget_bonus", "50")
            .Check();
    }

    // ---- AC-19 ----

    private static readonly (Type Type, string[] Names)[] NewMembers =
    [
        (typeof(HealthState), ["BudgetBonus"]),
        (typeof(SecurityState), ["Budget", "BudgetBonus"]),
        (typeof(EmergencyState), ["Budget", "BudgetBonus"]),
        (typeof(EducationState), ["Budget", "BudgetBonus"]),
        (typeof(PopulationState), ["OffWork"]),
    ];

    private static object Module(CityState city, Type type)
        => typeof(CityState).GetProperties(BindingFlags.Public | BindingFlags.Instance).Single(property => property.PropertyType == type).GetValue(city)!;

    /// <summary>Every public property of the five state classes, read without throwing; problems listed.</summary>
    private static List<string> ReadAll(CityState city, string when)
    {
        var problems = new List<string>();
        foreach (var (type, _) in NewMembers)
        {
            var module = Module(city, type);
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(property => property.GetIndexParameters().Length == 0))
            {
                try
                {
                    property.GetValue(module);
                }
                catch (TargetInvocationException thrown)
                {
                    problems.Add($"{when}: {type.Name}.{property.Name} threw {thrown.InnerException?.GetType().Name}.");
                }
            }
        }

        var everything = FireClock.Everything(city);
        foreach (var line in new[] { "Health.budget_bonus = ", "Security.budget = ", "Security.budget_bonus = ", "Emergency.budget = ",
                     "Emergency.budget_bonus = ", "Education.budget = ", "Education.budget_bonus = ", "Population.off_work = " })
        {
            var at = everything.Split('\n').FirstOrDefault(text => text.StartsWith(line, StringComparison.Ordinal));
            if (at is null || at.Contains('<'))
            {
                problems.Add($"{when}: the snapshot of every value (FireClock.Everything) has no readable line \"{line}…\" ({at ?? "missing"}).");
            }
        }

        return problems;
    }

    [Fact]
    public void AC19_A7_the_Contract_has_the_new_members_with_their_types()
    {
        var problems = new List<string>();
        foreach (var (type, names) in NewMembers)
        {
            foreach (var name in names)
            {
                var property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                var wanted = name == "OffWork" ? typeof(int) : typeof(double);
                if (property is null || property.PropertyType != wanted)
                {
                    problems.Add($"{type.Name} has no public {wanted.Name} property {name} (Contract).");
                    continue;
                }

                var hostSets = name is "Budget" or "OffWork";
                if (hostSets != (property.SetMethod?.IsPublic == true))
                {
                    problems.Add($"{type.Name}.{name}: {(hostSets ? "the host sets it, so it needs a public setter" : "read-only, so no public setter")} (Contract).");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    [Fact]
    public void AC19_A7_every_property_reads_without_throwing_on_a_new_city_and_after_a_Step()
    {
        var city = new CityState();
        var problems = ReadAll(city, "A new city");
        Budget059.Step(city);
        problems.AddRange(ReadAll(city, "After a Step"));

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    public static TheoryData<string, double> HostBudgets() => new()
    {
        { "Health", double.NaN },
        { "Health", -100 },
        { "Health", double.PositiveInfinity },
        { "Security", double.NaN },
        { "Security", -100 },
        { "Security", double.PositiveInfinity },
        { "Emergency", double.NaN },
        { "Emergency", -100 },
        { "Emergency", double.PositiveInfinity },
        { "Education", double.NaN },
        { "Education", -100 },
        { "Education", double.PositiveInfinity },
    };

    /// <summary>A3, AC-19: a budget a host writes that is not a finite number of 0 or more gives no bonus, and nothing throws.</summary>
    [Theory]
    [MemberData(nameof(HostBudgets))]
    public void AC19_A3_a_host_budget_that_is_not_a_finite_number_of_0_or_more_gives_bonus_0(string module, double budget)
    {
        var city = City.Make(city =>
        {
            city.Health.BuildingCount = 1;
            city.Security.BuildingCount = 1;
            city.Emergency.BuildingCount = 1;
            city.Education.BasicSchools = 1;
            switch (module)
            {
                case "Health": city.Health.Budget = budget; break;
                case "Security": city.Security.Budget = budget; break;
                case "Emergency": city.Emergency.Budget = budget; break;
                default: city.Education.Budget = budget; break;
            }
        });

        var problems = ReadAll(city, $"{module} budget {Budget059.N(budget)}");
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.Equal("0", Budget059.Reads(city, module, "budget_bonus"));
    }

    /// <summary>AC-19: a negative building count with a budget of 1000 gives no bonus, and nothing throws.</summary>
    [Theory]
    [InlineData("Health")]
    [InlineData("Security")]
    [InlineData("Emergency")]
    [InlineData("Education")]
    public void AC19_a_negative_building_count_gives_bonus_0(string module)
    {
        var city = City.Make(city =>
        {
            city.Health.Budget = 1000;
            city.Security.Budget = 1000;
            city.Emergency.Budget = 1000;
            city.Education.Budget = 1000;
            switch (module)
            {
                case "Health": city.Health.BuildingCount = -2; break;
                case "Security": city.Security.BuildingCount = -2; break;
                case "Emergency": city.Emergency.BuildingCount = -2; break;
                default: city.Education.BasicSchools = -2; break;
            }
        });

        var problems = ReadAll(city, $"{module} building count -2");
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.Equal("0", Budget059.Reads(city, module, "budget_bonus"));
    }

    /// <summary>A7: "Nothing is saved between launches" (D-046): a new CityState has every budget and off_work at 0.</summary>
    [Fact]
    public void AC19_A7_a_new_CityState_has_the_three_budgets_and_off_work_at_0()
    {
        var city = new CityState();

        Assert.Equal("0 0 0 0", string.Join(" ", Budget059.Safe(() => city.Security.Budget), Budget059.Safe(() => city.Emergency.Budget),
            Budget059.Safe(() => city.Education.Budget), Budget059.Safe(() => city.Population.OffWork)));
    }
}
