using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Security;

// Spec 040 - Security: police stations, crewed patrol cars, prisons and a crime index that lowers happiness.
// The Scripting criteria of "Module and methods" (AC-1 to AC-7), AC-20 (restated by spec 044), the descriptions of AC-29, the
// constants (AC-30) and "Prisons next to police stations" as scripts see it (AC-31, AC-32, AC-37's run) are here. The month
// step (AC-8 to AC-19, AC-21 to AC-23, AC-34 to AC-36) is in SecurityMonthStepTests.cs, the grid (AC-24, AC-25, AC-33,
// AC-37's grid, AC-38) in World/SecurityPlacementTests.cs, code assistance (AC-29) in
// CodeAssistance/SecurityCodeAssistTests.cs and the game (AC-26 to AC-28) in Game/SecurityGameTests.cs.
//
// As the spec says: "Script examples start with import Security (and the other modules they use) and run on a new
// CityState() unless said otherwise." Every run here starts with import Security and import Economy (SecurityScript.Run),
// so the first line of an example is line 3. Message parts are compared ignoring case (spec 001).
//
// Earlier tests restated by this spec (an eleventh module, two building types, three description texts, crime in
// happiness):
// - spec 006/007: ModuleDescriptionTests (M1 gains Security; 87 variables, 30 methods);
// - spec 009: DescriptionsTests.TableD (the G6 rows and the new texts of Population.happiness, Economy.expenses and
//   Health.capacity), Assist.ModuleNames, SuggestionsTests' module sets;
// - spec 016: EconomyVariablesTests.D1AndD2 (expenses, Health.capacity); spec 018: HealthModuleTests.D1AndD2 (happiness)
//   and HealthQueueTests.AC2_no_hospital_the_queue_grows_second_month (the first month's crime lowers the second month's
//   happiness by 0.2 x 29);
// - spec 021: EnumCodeAssistTests (import-line sets);
// - spec 033: AdministrationModuleAndEnumTests.AC1, AdministrationCodeAssistTests (import-line set);
// - spec 035: UtilitiesModuleAndEnumTests.AC1, UtilitiesModuleTests' text of Economy.expenses, UtilitiesCodeAssistTests,
//   UtilityPlantPlacementTests.E1 (BuildingType gains PoliceStation and Prison);
// - spec 037: TelecomModuleTests.AC1, TelecomCodeAssistTests (import-line sets);
// - spec 039: OfficesModuleTests.AC1, OfficesCodeAssistTests (import-line sets);
// - spec 053: StreetsTests.AC15;
// - Support/Utility.cs: the utility a month-step test orders counts police stations and prisons (F2);
// - the Godot checks listed in Game/SecurityGameTests.cs.

/// <summary>Helpers shared by the spec 040 tests.</summary>
internal static class SecurityScript
{
    /// <summary>"Script examples start with import Security (and the other modules they use)": Security and Economy, always.</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Security", "import Economy", .. lines]), Tests.City.Options(city), $"040 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the two imports.</summary>
    public static int Line(int n) => n + 2;

    /// <summary>The variables of AC-1, in order.</summary>
    public static readonly string[] Variables =
    [
        "crime", "capacity", "building_count", "staff_count", "car_count", "cars_on_duty", "prison_count", "prison_places",
        "prisoners", "arrests", "let_go", "operational_cost", "build_cost", "prison_cost",
    ];

    /// <summary>The methods of AC-1, in order, with their parameters.</summary>
    /// <summary>Restated by spec 056 (A1, AC-19): expand and build_prison take an optional cell, x? and z?.</summary>
    public static readonly string[] Methods =
        ["expand(x?, z?)", "contract()", "hire_staff()", "fire_staff()", "build_prison(x?, z?)", "remove_prison()"];

    /// <summary>"print(Security.crime, ...)" of the fourteen variables in AC-1's order.</summary>
    public static string PrintAll() => "print(" + string.Join(", ", Variables.Select(name => "Security." + name)) + ")";

    /// <summary>Table H, written here from the spec so the tests do not read the values under test.</summary>
    public const double StationCost = 2500;
    public const double StationUpkeep = 60;
    public const double PrisonCost = 4000;
    public const double PrisonUpkeep = 120;
    public const int CarsPerStation = 3;
    public const int OfficersPerCar = 2;
    public const double ServiceSalary = 100;
    public const int PrisonPlaces = 20;
    public const int PrisonSentence = 6;

    /// <summary>
    /// A new CityState() with these values set by the host. <paramref name="prisoners"/> prisoners with
    /// <paramref name="monthsLeft"/> months left each are put in the hidden list.
    /// </summary>
    public static CityState City(
        int people = 0,
        int houses = 0,
        int stations = 0,
        int officers = 0,
        int prisons = 0,
        int prisoners = 0,
        int monthsLeft = PrisonSentence,
        double budget = 0,
        Action<CityState>? more = null)
        => Tests.City.Make(city =>
        {
            city.Population.Count = people;
            city.Housing.BuildingCount = houses;
            city.Security.BuildingCount = stations;
            city.Security.StaffCount = officers;
            city.Security.PrisonCount = prisons;
            for (var index = 0; index < prisoners; index++)
            {
                city.Security.Inmates.Add(new Prisoner(monthsLeft));
            }

            city.Economy.Budget = budget;
            more?.Invoke(city);
        });

    /// <summary>Everything a Security method may change, in one line, so "changes nothing" compares the whole.</summary>
    public static string Values(CityState city)
        => string.Create(CultureInfo.InvariantCulture,
            $"building_count {city.Security.BuildingCount} staff_count {city.Security.StaffCount} prison_count {city.Security.PrisonCount} inmates {city.Security.Inmates.Count} crime {city.Security.Crime} arrests {city.Security.Arrests} let_go {city.Security.LetGo} budget {city.Economy.Budget} health_staff {city.Health.StaffCount}");

    /// <summary>The cells of <paramref name="type"/> on a grid, oldest placing first.</summary>
    public static GridCell[] CellsOf(CityGrid grid, BuildingType type)
        => grid.Buildings.Where(building => building.Type == type).Select(building => building.Cell).ToArray();

    public static string Show(IEnumerable<GridCell> cells) => "[" + string.Join(", ", cells.Select(cell => $"({cell.X}, {cell.Z})")) + "]";
}

/// <summary>Spec 040 AC-1 and AC-2: the module and its variables.</summary>
public class SecurityModuleTests
{
    // ---- AC-1 ----

    /// <summary>Restated by spec 041 (A1): Emergency comes twelfth, after Security. Restated by spec 043 (B1): Education thirteenth.</summary>
    [Fact]
    public void AC1_CityModules_All_lists_the_ten_modules_as_before_then_Security()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 045 (B1): Transport fourteenth; restated by spec 046 (B1): Leisure fifteenth; restated by spec 047 (A1): Environment sixteenth; restated by spec 048 (A1): Tourism seventeenth; restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    [Fact]
    public void AC1_Security_has_the_fourteen_variables_in_order()
    {
        var security = CityModules.All.SingleOrDefault(module => module.Name == "Security");
        Assert.True(security is not null, "CityModules.All has no module Security.");

        // Changed by spec 055 (AC-5): its variables as before, followed by needed, happiness_bonus. Changed by spec 059 (AC-2):
        // then budget and budget_bonus.
        Assert.Equal([.. SecurityScript.Variables, "needed", "happiness_bonus", "budget", "budget_bonus"], security.Variables.ToArray());
    }

    [Fact]
    public void AC1_Security_has_the_six_methods_in_order_without_parameters_but_the_optional_cell()
    {
        var security = CityModules.All.SingleOrDefault(module => module.Name == "Security");
        Assert.True(security is not null, "CityModules.All has no module Security.");

        Assert.Equal(
            SecurityScript.Methods,
            security.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());
    }

    /// <summary>A1 / spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_A1_NameNewFile_refuses_Security_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("security", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"security\") accepted the name of the built-in module Security.");
        Assert.Contains("Security", result.Problem ?? "", StringComparison.Ordinal);
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_on_a_new_city_the_fourteen_variables_print_0_except_the_two_costs()
        => SecurityScript.Run(new CityState(), "AC-2", SecurityScript.PrintAll())
            .ShouldSucceedPrinting("0 0 0 0 0 0 0 0 0 0 0 0 2500 4000");

    /// <summary>A2: "All are 0 in a new CityState except the two costs", through ReadText as hosts read them.</summary>
    [Fact]
    public void AC2_A2_ReadText_of_every_variable_of_a_new_city()
    {
        var city = new CityState();
        var problems = new List<string>();
        foreach (var name in SecurityScript.Variables)
        {
            var expected = name switch
            {
                "build_cost" => "2500",
                "prison_cost" => "4000",
                _ => "0",
            };
            string actual;
            try
            {
                actual = CityModules.ReadText(city, "Security", name);
            }
            catch (Exception exception)
            {
                actual = $"{exception.GetType().Name}: {exception.Message}";
            }

            if (actual != expected)
            {
                problems.Add($"ReadText(new CityState(), \"Security\", \"{name}\"): expected \"{expected}\", got \"{actual}\".");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>
    /// A2: the variables read the city's values: the five set ones and the hidden list (prisoners), and the live ones worked
    /// out from them: car_count = 2 x 3, cars_on_duty = min(6, floor(5 / 2)), prison_places = 1 x 20, operational_cost = 5 x 100.
    /// </summary>
    [Fact]
    public void AC2_A2_the_variables_read_the_values_the_host_set_and_the_live_ones_follow()
    {
        var city = SecurityScript.City(stations: 2, officers: 5, prisons: 1, prisoners: 4, budget: 1, more: city =>
        {
            city.Security.Crime = 42;
            city.Security.Capacity = 75.5;
            city.Security.Arrests = 3;
            city.Security.LetGo = 1;
        });

        SecurityScript.Run(city, "A2 host values", SecurityScript.PrintAll())
            .ShouldSucceedPrinting("42 75.5 2 5 6 2 1 20 4 3 1 500 2500 4000");
    }

    /// <summary>Contract: the read-only values of SecurityState follow the set ones (A2).</summary>
    [Theory]
    [InlineData(0, 0, 0, 0, 0, 0, 0, 0)]
    [InlineData(1, 6, 1, 3, 3, 3, 20, 600)]
    [InlineData(2, 5, 1, 0, 6, 2, 20, 500)]
    [InlineData(1, 1, 3, 2, 3, 0, 60, 100)]
    [InlineData(1, 9, 0, 0, 3, 3, 0, 900)]
    public void AC2_Contract_the_live_values_of_SecurityState(
        int stations, int officers, int prisons, int prisoners, int cars, int onDuty, int places, double cost)
    {
        var city = SecurityScript.City(stations: stations, officers: officers, prisons: prisons, prisoners: prisoners);
        var security = city.Security;

        Assert.Equal(
            $"car_count {cars} cars_on_duty {onDuty} prison_places {places} prisoners {prisoners} operational_cost {cost}",
            $"car_count {security.CarCount} cars_on_duty {security.CarsOnDuty} prison_places {security.PrisonPlaces} prisoners {security.Prisoners} operational_cost {security.OperationalCost}");
    }

    /// <summary>Contract: a new CityState has its SecurityState, every value 0 and no prisoner.</summary>
    [Fact]
    public void AC2_Contract_a_new_CityState_has_every_Security_value_0_and_no_prisoner()
    {
        var city = new CityState();

        Assert.NotNull(city.Security);
        Assert.NotNull(city.Security.Inmates);
        Assert.Equal("building_count 0 staff_count 0 prison_count 0 inmates 0 crime 0 arrests 0 let_go 0 budget 0 health_staff 0", SecurityScript.Values(city));
        Assert.Equal(0, city.Security.Capacity);
        Assert.Equal(0, city.Security.Prisoners);
    }

    [Theory]
    [InlineData("crime")]
    [InlineData("capacity")]
    [InlineData("building_count")]
    [InlineData("staff_count")]
    [InlineData("car_count")]
    [InlineData("cars_on_duty")]
    [InlineData("prison_count")]
    [InlineData("prison_places")]
    [InlineData("prisoners")]
    [InlineData("arrests")]
    [InlineData("let_go")]
    [InlineData("operational_cost")]
    [InlineData("build_cost")]
    [InlineData("prison_cost")]
    public void AC2_assigning_a_variable_is_a_runtime_error_naming_it_read_only(string name)
    {
        var line = $"Security.{name} = 5";
        var city = SecurityScript.City(budget: 1000);
        var outcome = SecurityScript.Run(city, $"AC-2 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: SecurityScript.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal("building_count 0 staff_count 0 prison_count 0 inmates 0 crime 0 arrests 0 let_go 0 budget 1000 health_staff 0", SecurityScript.Values(city));
    }

    [Fact]
    public void AC2_without_import_Security_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "040 AC-2 Housing");
        var security = Script.Run(Script.Listing("print(Security.building_count)"), City.Options(City.Make()), "040 AC-2 Security");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(security.Result?.Success ?? true, "Security without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = security.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expected.Message.Replace("Housing", "Security", StringComparison.Ordinal), actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same kind of line reads the value.</summary>
    [Fact]
    public void AC2_with_import_Security_the_module_is_read()
        => Script.Run(Script.Listing("import Security", "print(Security.building_count)"), City.Options(City.Make()), "040 AC-2 with import")
            .ShouldSucceedPrinting("0");

    // ---- AC-20 ----

    /// <summary>
    /// Restated by spec 044. AC-20's second sentence ("there is no way for scripts, the inspector or the host to set
    /// educated people") no longer holds: spec 043 lets the host set the levels, and spec 044 D drops that guard. What
    /// stays is spec 044's Contract ("No new public names": offices and Security read the Education levels, they get no
    /// value of their own for them) and spec 039's guard that no property is about educated people: no public member of
    /// CityState or of any module object but Education names educated people (the inspector half is in
    /// spec040_security.gd). Restated by spec 043: the Education module (CityState.Education and EducationState) is left
    /// out; OfficesState, SecurityState, PopulationState and Prisoner are guarded by name.
    /// </summary>
    [Fact]
    public void AC20_restated_by_044_no_public_member_outside_Education_names_educated_people()
    {
        var found = new List<string>();
        var guarded = new List<Type> { typeof(OfficesState), typeof(SecurityState), typeof(PopulationState), typeof(Prisoner) };
        foreach (var module in typeof(CityState).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (module.Name == "Education")
            {
                continue;
            }

            if (module.Name.Contains("Educat", StringComparison.OrdinalIgnoreCase))
            {
                found.Add($"CityState.{module.Name}");
            }

            if (!guarded.Contains(module.PropertyType))
            {
                guarded.Add(module.PropertyType);
            }
        }

        foreach (var type in guarded)
        {
            foreach (var member in type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            {
                if (member.Name.Contains("Educat", StringComparison.OrdinalIgnoreCase))
                {
                    found.Add($"{type.Name}.{member.Name}");
                }
            }
        }

        Assert.Contains(typeof(EmergencyState), guarded);
        Assert.True(found.Count == 0, $"Members naming educated people outside the Education module: {string.Join(", ", found)}.");
    }

    /// <summary>
    /// Restated by spec 044 (Contract: no new public names): no script module but Education lists a variable or method for
    /// educated people. Restated by spec 043: every module but Education, whose members name the levels.
    /// </summary>
    [Fact]
    public void AC20_restated_by_044_no_module_but_Education_lists_a_variable_or_method_for_educated_people()
    {
        var found = CityModules.All
            .Where(module => module.Name != "Education")
            .SelectMany(module => module.Variables.Select(name => $"{module.Name}.{name}")
                .Concat(module.Methods.Select(method => $"{module.Name}.{method.Name}()")))
            .Where(name => name.Contains("educat", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Assert.Empty(found);
        Assert.Contains(CityModules.All, module => module.Name == "Security");
    }
}

/// <summary>Spec 040 AC-3 to AC-7: the methods and the city across runs.</summary>
public class SecurityMethodsTests
{
    // ---- AC-3: expand and contract ----

    [Fact]
    public void AC3_with_budget_5000_expand_returns_true_one_station_three_cars_budget_2500()
    {
        var city = SecurityScript.City(budget: 5000);
        SecurityScript.Run(city, "AC-3", "print(Security.expand())", "print(Security.building_count, Security.car_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 3 2500");

        Assert.Equal(1, city.Security.BuildingCount);
        Assert.Equal(2500, city.Economy.Budget);
    }

    [Fact]
    public void AC3_with_budget_2499_expand_returns_false_and_changes_nothing()
    {
        var city = SecurityScript.City(budget: 2499);
        var before = City.Snapshot(city);

        SecurityScript.Run(city, "AC-3 2499", "print(Security.expand())").ShouldSucceedPrinting("false");

        var problems = City.AfterwardsProblems(before, city);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.Equal("building_count 0 staff_count 0 prison_count 0 inmates 0 crime 0 arrests 0 let_go 0 budget 2499 health_staff 0", SecurityScript.Values(city));
    }

    /// <summary>A3: "as Health's expand()": exactly the cost is enough and leaves 0.</summary>
    [Fact]
    public void AC3_A3_a_budget_of_exactly_2500_builds_one_station_and_leaves_0()
    {
        var city = SecurityScript.City(budget: 2500);
        SecurityScript.Run(city, "A3 2500", "print(Security.expand(), Security.expand())").ShouldSucceedPrinting("true false");

        Assert.Equal(1, city.Security.BuildingCount);
        Assert.Equal(0, city.Economy.Budget);
    }

    [Fact]
    public void AC3_with_2_stations_and_budget_100_contract_returns_true_leaves_1_and_the_budget_100()
    {
        var city = SecurityScript.City(stations: 2, budget: 100);
        SecurityScript.Run(city, "AC-3 contract", "print(Security.contract())", "print(Security.building_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 100");

        Assert.Equal(1, city.Security.BuildingCount);
        Assert.Equal(100, city.Economy.Budget);
    }

    [Fact]
    public void AC3_at_0_stations_contract_returns_false_and_changes_nothing()
    {
        var city = SecurityScript.City(stations: 1, budget: 100);
        SecurityScript.Run(city, "AC-3 contract to 0", "print(Security.contract(), Security.contract())", "print(Security.building_count)")
            .ShouldSucceedPrinting("true false", "0");

        Assert.Equal("building_count 0 staff_count 0 prison_count 0 inmates 0 crime 0 arrests 0 let_go 0 budget 100 health_staff 0", SecurityScript.Values(city));
    }

    /// <summary>A3: "Officers above the new jobs leave at the next month step (M4 step 1)": not at once.</summary>
    [Fact]
    public void AC3_A3_contract_leaves_the_officers_until_the_next_month_step()
    {
        var city = SecurityScript.City(people: 10, houses: 2, stations: 1, officers: 6, budget: 100);
        SecurityScript.Run(city, "A3 contract keeps officers", "print(Security.contract())", "print(Security.building_count, Security.staff_count)")
            .ShouldSucceedPrinting("true", "0 6");

        Assert.Equal(6, city.Security.StaffCount);
    }

    // ---- AC-4: build_prison and remove_prison ----

    [Fact]
    public void AC4_with_one_station_and_budget_5000_build_prison_returns_true_one_prison_20_places_budget_1000()
    {
        var city = SecurityScript.City(stations: 1, budget: 5000);
        SecurityScript.Run(city, "AC-4", "print(Security.build_prison())", "print(Security.prison_count, Security.prison_places, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 20 1000");

        Assert.Equal(1, city.Security.PrisonCount);
        Assert.Equal(1000, city.Economy.Budget);
        Assert.Equal(1, city.Security.BuildingCount);
    }

    [Fact]
    public void AC4_with_one_station_and_budget_3999_build_prison_returns_false_and_changes_nothing()
    {
        var city = SecurityScript.City(stations: 1, budget: 3999);

        SecurityScript.Run(city, "AC-4 3999", "print(Security.build_prison())", "print(Security.prison_count, Economy.budget)")
            .ShouldSucceedPrinting("false", "0 3999");

        Assert.Equal("building_count 1 staff_count 0 prison_count 0 inmates 0 crime 0 arrests 0 let_go 0 budget 3999 health_staff 0", SecurityScript.Values(city));
        Assert.Empty(SecurityScript.CellsOf(city.Grid, BuildingType.Prison));
    }

    /// <summary>A3: "Economy.budget ≥ prison_cost": exactly 4000 is enough and leaves 0.</summary>
    [Fact]
    public void AC4_A3_a_budget_of_exactly_4000_builds_one_prison_and_leaves_0()
    {
        var city = SecurityScript.City(stations: 1, budget: 4000);
        SecurityScript.Run(city, "A3 4000", "print(Security.build_prison(), Security.build_prison())").ShouldSucceedPrinting("true false");

        Assert.Equal(1, city.Security.PrisonCount);
        Assert.Equal(0, city.Economy.Budget);
    }

    [Fact]
    public void AC4_with_2_prisons_remove_prison_returns_true_leaves_1_and_the_budget_unchanged()
    {
        var city = SecurityScript.City(stations: 1, prisons: 2, budget: 100);
        SecurityScript.Run(city, "AC-4 remove_prison", "print(Security.remove_prison())", "print(Security.prison_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 100");

        Assert.Equal(1, city.Security.PrisonCount);
        Assert.Equal(100, city.Economy.Budget);
    }

    [Fact]
    public void AC4_at_0_prisons_remove_prison_returns_false_and_changes_nothing()
    {
        var city = SecurityScript.City(prisons: 1, budget: 100);
        SecurityScript.Run(city, "AC-4 remove_prison to 0", "print(Security.remove_prison(), Security.remove_prison())", "print(Security.prison_count)")
            .ShouldSucceedPrinting("true false", "0");

        Assert.Equal("building_count 0 staff_count 0 prison_count 0 inmates 0 crime 0 arrests 0 let_go 0 budget 100 health_staff 0", SecurityScript.Values(city));
    }

    /// <summary>A3: "Prisoners above the places left are released at the next month step (S step 2)": not at once.</summary>
    [Fact]
    public void AC4_A3_remove_prison_keeps_the_prisoners_until_the_next_month_step()
    {
        var city = SecurityScript.City(people: 10, houses: 2, prisons: 1, prisoners: 5, budget: 100);
        SecurityScript.Run(city, "A3 remove_prison keeps prisoners", "print(Security.remove_prison())", "print(Security.prison_count, Security.prisoners)")
            .ShouldSucceedPrinting("true", "0 5");

        Assert.Equal(5, city.Security.Inmates.Count);
    }

    /// <summary>
    /// "the error any module method gives for a wrong number of arguments" (D-031): the same program shape with
    /// Health.expand, Health.hire_staff and Health.contract, its names replaced.
    /// </summary>
    [Theory]
    [InlineData("Security.expand(1)", "Health.expand(1)")]
    [InlineData("Security.build_prison(1)", "Health.expand(1)")]
    [InlineData("Security.hire_staff(1)", "Health.hire_staff(1)")]
    [InlineData("Security.remove_prison(\"x\")", "Health.contract(\"x\")")]
    [InlineData("Security.fire_staff(1, 2)", "Health.fire_staff(1, 2)")]
    [InlineData("Security.contract(1)", "Health.contract(1)")]
    public void AC4_a_wrong_number_of_arguments_gives_the_error_any_module_method_gives_and_changes_nothing(string call, string earlierCall)
    {
        var earlier = Script.Run(
            Script.Listing("import Health", "import Economy", earlierCall),
            City.Options(City.Make(city => { city.Economy.Budget = 10000; city.Health.BuildingCount = 2; })),
            $"040 AC-4 {earlierCall}");
        Assert.False(earlier.Result?.Success ?? true, $"Setup: {earlierCall} succeeded.");
        var expected = earlier.Result!.Error!;
        Assert.Equal(SecurityScript.Line(1), expected.Line);
        // The error names the method alone and points at it: Security is two letters longer than Health.
        var earlierMethod = earlierCall[(earlierCall.IndexOf('.') + 1)..earlierCall.IndexOf('(')];
        var method = call[(call.IndexOf('.') + 1)..call.IndexOf('(')];
        var expectedMessage = expected.Message.Replace($"'{earlierMethod}'", $"'{method}'", StringComparison.Ordinal);
        Assert.Contains($"'{earlierMethod}'", expected.Message, StringComparison.Ordinal);

        var city = SecurityScript.City(people: 10, houses: 2, stations: 1, prisons: 1, budget: 10000);
        var before = SecurityScript.Values(city);

        var outcome = SecurityScript.Run(city, $"AC-4 {call}", call).ShouldFail(expected.Kind, line: expected.Line, prints: []);
        var actual = outcome.Result!.Error!;
        Assert.Equal(expected.Column + ("Security".Length - "Health".Length), actual.Column);
        Assert.Equal(expectedMessage, actual.Message);

        Assert.Equal(before, SecurityScript.Values(city));
    }

    // ---- AC-5: hire_staff and fire_staff ----

    [Fact]
    public void AC5_with_10_people_and_one_station_hire_staff_returns_true_six_times_and_false_the_seventh()
    {
        var city = SecurityScript.City(people: 10, houses: 2, stations: 1);
        SecurityScript.Run(city, "AC-5",
                "for i in range(0, 7):",
                "    print(Security.hire_staff())",
                "print(Security.staff_count, Security.cars_on_duty, Security.operational_cost)")
            .ShouldSucceedPrinting("true", "true", "true", "true", "true", "true", "false", "6 3 600");

        Assert.Equal(6, city.Security.StaffCount);
    }

    [Fact]
    public void AC5_after_one_fire_staff_5_officers_and_2_cars_on_duty()
    {
        var city = SecurityScript.City(people: 10, houses: 2, stations: 1, officers: 6);
        SecurityScript.Run(city, "AC-5 fire", "print(Security.fire_staff())", "print(Security.staff_count, Security.cars_on_duty)")
            .ShouldSucceedPrinting("true", "5 2");

        Assert.Equal(5, city.Security.StaffCount);
    }

    [Fact]
    public void AC5_with_no_station_hire_staff_returns_false_and_changes_nothing()
    {
        var city = SecurityScript.City(people: 10, houses: 2, budget: 50);
        SecurityScript.Run(city, "AC-5 no station", "print(Security.hire_staff())").ShouldSucceedPrinting("false");

        Assert.Equal("building_count 0 staff_count 0 prison_count 0 inmates 0 crime 0 arrests 0 let_go 0 budget 50 health_staff 0", SecurityScript.Values(city));
    }

    [Fact]
    public void AC5_with_no_officer_fire_staff_returns_false_and_changes_nothing()
    {
        var city = SecurityScript.City(people: 10, houses: 2, stations: 1, budget: 50);
        SecurityScript.Run(city, "AC-5 fire at 0", "print(Security.fire_staff())").ShouldSucceedPrinting("false");

        Assert.Equal("building_count 1 staff_count 0 prison_count 0 inmates 0 crime 0 arrests 0 let_go 0 budget 50 health_staff 0", SecurityScript.Values(city));
    }

    /// <summary>A2 / C1: officers count as employed, so with 4 people hiring stops when nobody is unemployed, not at 6.</summary>
    [Fact]
    public void AC5_C1_officers_count_as_employed_so_hiring_stops_when_nobody_is_unemployed()
    {
        var city = SecurityScript.City(people: 4, houses: 1, stations: 1);
        SecurityScript.Run(city, "C1 four people",
                "for i in range(0, 5):",
                "    print(Security.hire_staff())")
            .ShouldSucceedPrinting("true", "true", "true", "true", "false");

        Assert.Equal(4, city.Security.StaffCount);
    }

    /// <summary>
    /// C1: the other workers count too; 6 people, 3 of them health staff, leave 3 to hire.
    /// Changed by spec 061 (B1): 7 people, 1 of them a child, so the 3 health staff still leave 3 adults to hire.
    /// </summary>
    [Fact]
    public void AC5_C1_health_staff_count_as_employed_when_officers_are_hired()
    {
        var city = SecurityScript.City(people: 7, houses: 2, stations: 1, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 3;
        });
        SecurityScript.Run(city, "C1 health staff",
                "for i in range(0, 4):",
                "    print(Security.hire_staff())")
            .ShouldSucceedPrinting("true", "true", "true", "false");

        Assert.Equal(3, city.Security.StaffCount);
    }

    /// <summary>
    /// Feature Health (hire_staff() reads the new unemployed term, C1): officers are employed, so a city whose people are
    /// all officers has nobody for a hospital.
    /// </summary>
    [Fact]
    public void AC5_C1_Health_hire_staff_counts_officers_as_employed()
    {
        var city = SecurityScript.City(people: 2, houses: 1, stations: 1, officers: 2, more: city => city.Health.BuildingCount = 1);
        Script.Run(Script.Listing("import Health", "print(Health.hire_staff())"), City.Options(city), "040 C1 Health.hire_staff")
            .ShouldSucceedPrinting("false");

        Assert.Equal(0, city.Health.StaffCount);
    }

    // ---- AC-6: prisoners cannot be hired ----

    /// <summary>
    /// Spec 040 AC-6 with 8 of 10 people in prison. Changed by spec 061 (B1, its "At RED" decision for spec 041 A3, the same
    /// case): 10 people are 2 children and 8 adults, so 6 prisoners leave the 2 free adults to hire. Renamed after them.
    /// </summary>
    [Fact]
    public void AC6_with_6_of_10_people_in_prison_and_2_children_hire_staff_returns_true_twice_then_false()
    {
        var city = SecurityScript.City(people: 10, houses: 2, stations: 1, prisons: 1, prisoners: 6);
        SecurityScript.Run(city, "AC-6",
                "print(Security.hire_staff())",
                "print(Security.hire_staff())",
                "print(Security.hire_staff())",
                "print(Security.staff_count, Security.prisoners)")
            .ShouldSucceedPrinting("true", "true", "false", "2 6");

        Assert.Equal(2, city.Security.StaffCount);
        Assert.Equal(6, city.Security.Inmates.Count);
    }

    /// <summary>C1: unemployed = count − prisoners − employed, for Health.hire_staff() too.</summary>
    [Fact]
    public void AC6_C1_Health_hire_staff_does_not_hire_prisoners()
    {
        var city = SecurityScript.City(people: 3, houses: 1, prisons: 1, prisoners: 2, more: city => city.Health.BuildingCount = 1);
        Script.Run(Script.Listing("import Health", "print(Health.hire_staff(), Health.hire_staff())"), City.Options(city), "040 C1 Health and prisoners")
            .ShouldSucceedPrinting("true false");

        Assert.Equal(1, city.Health.StaffCount);
    }

    // ---- AC-7: the city across runs ----

    [Fact]
    public void AC7_a_second_run_on_the_same_city_sees_the_station_of_the_first()
    {
        var city = SecurityScript.City(budget: 5000);
        SecurityScript.Run(city, "AC-7 first run", "Security.expand()").ShouldSucceed();

        Script.Run(Script.Listing("import Security", "print(Security.building_count)"), City.Options(city), "040 AC-7 second run")
            .ShouldSucceedPrinting("1");
    }

    /// <summary>A4: the prisoners are a hidden list: not a script variable of any module.</summary>
    [Fact]
    public void AC7_A4_the_hidden_list_of_prisoners_is_not_a_script_variable()
    {
        var security = CityModules.All.SingleOrDefault(module => module.Name == "Security");
        Assert.True(security is not null, "CityModules.All has no module Security.");

        Assert.DoesNotContain("inmates", security.Variables);
        SecurityScript.Run(SecurityScript.City(prisons: 1, prisoners: 2), "A4 inmates", "print(Security.inmates)")
            .ShouldFail(ScriptErrorKind.Runtime, line: SecurityScript.Line(1), messageContains: ["inmates"]);
    }
}

/// <summary>Spec 040 AC-31, AC-32 and AC-37: a prison only next to a police station (D-116), as scripts see it.</summary>
public class SecurityPrisonNextToStationTests
{
    // ---- AC-31 ----

    [Fact]
    public void AC31_with_no_police_station_build_prison_returns_false_and_changes_nothing()
    {
        var city = SecurityScript.City(houses: 20, budget: 10000);

        SecurityScript.Run(city, "AC-31", "print(Security.build_prison())", "print(Security.prison_count, Economy.budget)")
            .ShouldSucceedPrinting("false", "0 10000");

        Assert.Equal("building_count 0 staff_count 0 prison_count 0 inmates 0 crime 0 arrests 0 let_go 0 budget 10000 health_staff 0", SecurityScript.Values(city));
        Assert.Empty(SecurityScript.CellsOf(city.Grid, BuildingType.Prison));
    }

    // ---- AC-32 ----

    /// <summary>
    /// "With the host filling every cell around the only station": the station is synced onto (0, 0) of the city's grid
    /// first, then 8 houses take the 8 cells around it, (0, -1) to (1, 1) in fill order.
    /// </summary>
    [Fact]
    public void AC32_with_every_cell_around_the_only_station_taken_build_prison_returns_false_and_the_budget_is_unchanged()
    {
        var city = SecurityScript.City(stations: 1, budget: 10000);
        city.Grid.Sync(city);
        Assert.True(
            SecurityScript.CellsOf(city.Grid, BuildingType.PoliceStation).SequenceEqual([new GridCell(0, 0)]),
            $"Setup: the only station stands on {SecurityScript.Show(SecurityScript.CellsOf(city.Grid, BuildingType.PoliceStation))}, expected [(0, 0)].");
        city.Housing.BuildingCount = 8;
        city.Grid.Sync(city);
        var houses = SecurityScript.CellsOf(city.Grid, BuildingType.Housing);
        Assert.True(
            houses.All(cell => Math.Max(Math.Abs(cell.X), Math.Abs(cell.Z)) == 1) && houses.Length == 8,
            $"Setup: the 8 houses stand on {SecurityScript.Show(houses)}, expected the 8 cells around (0, 0).");

        SecurityScript.Run(city, "AC-32", "print(Security.build_prison())", "print(Security.prison_count, Economy.budget)")
            .ShouldSucceedPrinting("false", "0 10000");

        Assert.Equal(10000, city.Economy.Budget);
        Assert.Equal(0, city.Security.PrisonCount);
    }

    /// <summary>G1: "among the 8 cells around any police station": a second station with a free cell around it is enough.</summary>
    [Fact]
    public void AC32_G1_a_second_station_with_a_free_cell_next_to_it_takes_the_prison()
    {
        var city = SecurityScript.City(stations: 1, budget: 10000);
        city.Grid.Sync(city);
        city.Housing.BuildingCount = 8;
        city.Grid.Sync(city);
        city.Security.BuildingCount = 2;

        SecurityScript.Run(city, "G1 second station", "print(Security.build_prison())", "print(Security.prison_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 6000");

        var stations = SecurityScript.CellsOf(city.Grid, BuildingType.PoliceStation);
        var prison = Assert.Single(SecurityScript.CellsOf(city.Grid, BuildingType.Prison));
        Assert.Equal(2, stations.Length);
        Assert.True(
            Math.Max(Math.Abs(prison.X - stations[1].X), Math.Abs(prison.Z - stations[1].Z)) == 1,
            $"The prison stands on ({prison.X}, {prison.Z}), not on one of the 8 cells around the second station ({stations[1].X}, {stations[1].Z}).");
    }

    // ---- AC-37 ----

    [Fact]
    public void AC37_expand_build_prison_contract_in_one_run_leaves_the_prison_on_2_2()
    {
        var city = SecurityScript.City(houses: 20, budget: 10000);

        SecurityScript.Run(city, "AC-37", "Security.expand()", "Security.build_prison()", "Security.contract()")
            .ShouldSucceed();

        Assert.Equal(0, city.Security.BuildingCount);
        Assert.Equal(1, city.Security.PrisonCount);
        Assert.Equal(3500, city.Economy.Budget);
        var prisons = SecurityScript.CellsOf(city.Grid, BuildingType.Prison);
        Assert.True(prisons.SequenceEqual([new GridCell(2, 2)]), $"After the run, state.Grid has prisons on {SecurityScript.Show(prisons)}, expected [(2, 2)].");

        city.Grid.Sync(city);

        Assert.Empty(SecurityScript.CellsOf(city.Grid, BuildingType.PoliceStation));
        prisons = SecurityScript.CellsOf(city.Grid, BuildingType.Prison);
        Assert.True(prisons.SequenceEqual([new GridCell(2, 2)]), $"After one more Sync, the grid has prisons on {SecurityScript.Show(prisons)}, expected [(2, 2)].");
        Assert.Equal(0, city.Grid.UnplacedCount(BuildingType.Prison));
    }
}

/// <summary>Spec 040 AC-29 (descriptions) and AC-30 (constants).</summary>
public class SecurityDescriptionsAndTuningTests
{
    /// <summary>Table G6 of the spec. Member "" is the module itself; the last three rows replace earlier texts.</summary>
    public static TheoryData<string, string, string> TableG6() => new()
    {
        { "Security", "", "The city's police: stations with patrol cars, and prisons. Patrols lower crime, and crime makes people less happy." },
        { "Security", "crime", "How much crime there is, 0 to 100. Unemployment, unhappiness and city size raise it; police and education lower it." }, // restated by spec 044 (table C)
        { "Security", "capacity", "How hard the police works, as a percentage. It follows the utility supply of essential buildings, served first." },
        { "Security", "building_count", "Number of police stations." },
        { "Security", "staff_count", "Police officers employed. They crew the patrol cars." },
        { "Security", "car_count", "Patrol cars of all police stations. Each station comes with its own cars." },
        { "Security", "cars_on_duty", "Patrol cars with a full crew of officers. Every one of them patrols each month." },
        { "Security", "prison_count", "Number of prisons." },
        { "Security", "prison_places", "How many prisoners the prisons can hold." },
        { "Security", "prisoners", "People in prison. They do not work, and are released when their sentence ends." },
        { "Security", "arrests", "People the patrols arrested this month." },
        { "Security", "let_go", "People arrested this month who were let go because the prisons were full." },
        { "Security", "operational_cost", "What the police costs each month: officers' salaries plus its budget." }, // changed by spec 059 (D2)
        { "Security", "build_cost", "What one police station costs to build." },
        { "Security", "prison_cost", "What one prison costs to build." },
        { "Security", "expand", "Builds a police station, on grid cell (x, z) if given. Returns false if the cell is taken or money is short." }, // restated by spec 056 (D2)
        { "Security", "contract", "Removes one police station. Returns false if there is none." },
        { "Security", "hire_staff", "Hires one police officer, when a station has a free place and someone is unemployed. Returns false otherwise." },
        { "Security", "fire_staff", "Lets one police officer go. Returns false if there is none." },
        { "Security", "build_prison", "Builds a prison by a police station, on grid cell (x, z) if given. Returns false if no cell fits or money is short." }, // restated by spec 056 (D2)
        { "Security", "remove_prison", "Removes one prison. Returns false if there is none. Prisoners who no longer fit are released." },
        { "Population", "happiness", "How happy people are, from 0 to 100. Services raise it; hospital waits, crime, fires and too many tourists lower it." }, // restated by spec 041 (G6): fires; restated by spec 048 (D5)
        { "Economy", "expenses", "The money the city spent last month: building upkeep, services, utility bought by itself and marketing campaigns." }, // restated by spec 041 (G6): fire service; restated by spec 048 (D5)
        { "Health", "capacity", "How hard health care works, as a percentage. It follows the utility supply of essential buildings, served first." },
    };

    [Theory]
    [MemberData(nameof(TableG6))]
    public void AC29_Describe_returns_exactly_the_text_of_table_G6_plain_and_at_most_120_characters(string module, string member, string text)
    {
        var actual = member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member);

        Assert.Equal(text, actual);
        Assert.True(actual.Length <= 120, $"{module}.{member}: {actual.Length} characters; spec 009 allows 120.");
        Assert.False(actual.Contains('`') || actual.Contains('*') || actual.Contains('\n'), $"{module}.{member} is not plain text: \"{actual}\".");
    }

    /// <summary>Table H, with D-126's ServiceSalary.</summary>
    public static TheoryData<string, double> TableH() => new()
    {
        { "StationCost", 2500 },
        { "StationUpkeep", 60 },
        { "PrisonCost", 4000 },
        { "PrisonUpkeep", 120 },
        { "CarsPerStation", 3 },
        { "OfficersPerCar", 2 },
        { "ServiceSalary", 100 },
        { "PeoplePerCar", 50 },
        { "PoliceEffect", 0.8 },
        { "PoliceDeterrence", 0.5 },
        { "ArrestsPerCar", 2 },
        { "PrisonPlaces", 20 },
        { "PrisonSentence", 6 },
        { "CrimeUnemploymentWeight", 0.5 },
        { "CrimeUnhappinessWeight", 0.3 },
        { "CrimePeoplePerPoint", 100 },
        { "CrimeSizeMax", 20 },
        { "CrimePenalty", 0.2 },
        { "UtilityPerStation", 5 },
        { "UtilityPerPrison", 8 },
    };

    [Theory]
    [MemberData(nameof(TableH))]
    public void AC30_Tuning_has_the_constant_with_the_value_of_table_H(string name, double value)
        => Assert.Equal(value, Constant(name, value));

    /// <summary>E2's rule for tuning: the loop of crime and happiness is bounded only while this product is below 1.</summary>
    [Fact]
    public void AC30_E2_CrimePenalty_times_CrimeUnhappinessWeight_is_below_1()
    {
        var product = Constant("CrimePenalty", 0.2) * Constant("CrimeUnhappinessWeight", 0.3);

        Assert.True(product < 1, $"Tuning.CrimePenalty x Tuning.CrimeUnhappinessWeight is {product}; E2 needs it below 1.");
    }

    /// <summary>Contract: "There is no OfficerSalary" (D-126): officers earn ServiceSalary.</summary>
    [Fact]
    public void AC30_D126_there_is_no_OfficerSalary()
        => Assert.Null(typeof(Tuning).GetField("OfficerSalary", BindingFlags.Public | BindingFlags.Static));

    private static double Constant(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 040 table H: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        return Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
    }
}
