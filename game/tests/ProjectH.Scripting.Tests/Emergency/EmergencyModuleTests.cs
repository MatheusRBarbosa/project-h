using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Emergency;

// Spec 041 - Emergency: fire stations, crewed fire trucks, the incident list and the priority order.
// The Scripting criteria of "Module and methods" (AC-1 to AC-6), the descriptions of AC-27, the constants (AC-28) and the
// whole-number edges of AC-31 are here. Incidents, trucks and the priority order (AC-7 to AC-15, AC-29, AC-32) are in
// EmergencyIncidentTests.cs, the month step (AC-16 to AC-20, AC-A1, AC-30) in EmergencyMonthStepTests.cs, the grid
// (AC-21, AC-22) in World/FireStationPlacementTests.cs, code assistance (AC-27) in
// CodeAssistance/EmergencyCodeAssistTests.cs and the game (AC-23 to AC-26, AC-33) in Game/EmergencyGameTests.cs.
//
// As the spec says: "Script examples start with import Emergency (and the other modules they use) and run on a new
// CityState() unless said otherwise." Every run here starts with import Emergency and import Economy (EmergencyScript.Run),
// so the first line of an example is line 3. Message parts are compared ignoring case (spec 001).
//
// Earlier tests restated by this spec (a twelfth module, a building type, two description texts, fire stations' utility):
// - spec 006/007: ModuleDescriptionTests (M1 gains Emergency; 99 variables, 38 methods);
// - spec 009: DescriptionsTests.TableD (the G6 rows and the new texts of Population.happiness and Economy.expenses),
//   Assist.ModuleNames, SuggestionsTests' module sets;
// - spec 016: EconomyVariablesTests.D1AndD2 (expenses); spec 018: HealthModuleTests.D1AndD2 (happiness);
// - spec 021: EnumCodeAssistTests (import-line sets);
// - spec 033: AdministrationModuleAndEnumTests.AC1, AdministrationCodeAssistTests (import-line set);
// - spec 035: UtilitiesModuleAndEnumTests.AC1, UtilitiesModuleTests' text of Economy.expenses, UtilitiesCodeAssistTests,
//   UtilityPlantPlacementTests.E1 (BuildingType gains FireStation);
// - spec 037: TelecomModuleTests.AC1, TelecomCodeAssistTests; spec 039: OfficesModuleTests.AC1, OfficesCodeAssistTests;
// - spec 040: SecurityModuleTests.AC1, SecurityDescriptionsAndTuningTests.TableG6 (happiness, expenses),
//   SecurityCodeAssistTests (import-line sets); spec 053: StreetsTests.AC15;
// - Support/Utility.cs: the utility a month-step test orders counts fire stations (F5);
// - the Godot checks listed in Game/EmergencyGameTests.cs.

/// <summary>Helpers shared by the spec 041 tests.</summary>
internal static class EmergencyScript
{
    /// <summary>"Script examples start with import Emergency (and the other modules they use)": Emergency and Economy, always.</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Emergency", "import Economy", .. lines]), Tests.City.Options(city), $"041 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the two imports.</summary>
    public static int Line(int n) => n + 2;

    /// <summary>The variables of AC-1, in order.</summary>
    public static readonly string[] Variables =
    [
        "capacity", "building_count", "staff_count", "truck_count", "trucks_on_duty", "trucks_busy", "incidents", "fires",
        "fires_put_out", "houses_lost", "operational_cost", "build_cost",
    ];

    /// <summary>The methods of AC-1, in order, with their parameters.</summary>
    /// <summary>Restated by spec 056 (A1, AC-19): expand takes an optional cell, x? and z?.</summary>
    public static readonly string[] Methods =
    [
        "expand(x?, z?)", "contract()", "hire_staff()", "fire_staff()", "prioritize(id)", "incident_id(index)", "incident_stage(id)",
        "incident_has_truck(id)",
    ];

    /// <summary>"print(Emergency.capacity, ...)" of the twelve variables in AC-1's order.</summary>
    public static string PrintAll() => "print(" + string.Join(", ", Variables.Select(name => "Emergency." + name)) + ")";

    /// <summary>Table H, written here from the spec so the tests do not read the values under test.</summary>
    public const double FireStationCost = 2500;
    public const double FireStationUpkeep = 60;
    public const int TrucksPerStation = 2;
    public const int FirefightersPerTruck = 3;
    public const double ServiceSalary = 100;

    /// <summary>A new CityState() with these values set by the host.</summary>
    public static CityState City(
        int people = 0,
        int houses = 0,
        int stations = 0,
        int firefighters = 0,
        double budget = 0,
        Action<CityState>? more = null)
        => Tests.City.Make(city =>
        {
            city.Population.Count = people;
            city.Housing.BuildingCount = houses;
            city.Emergency.BuildingCount = stations;
            city.Emergency.StaffCount = firefighters;
            city.Economy.Budget = budget;
            more?.Invoke(city);
        });

    /// <summary>
    /// City F: 100 people, 20 houses placed on the city's grid with CityGrid.Sync (no districts), nothing else. In fill order
    /// its houses stand on (0, 0), (0, -1), (-1, 0), (1, 0), (0, 1), ... and the twentieth on (-1, 2). The random source of
    /// City F (upper limit) is the month-step tests' business.
    /// Changed by spec 057 (its note for the qa-agent): chance events are off (CityState.ChanceEventsOn false, D-171), so no
    /// tick asks a chance fire draw and the scripted answers of specs 041 and 042 go to the draws they are about.
    /// <paramref name="more"/> runs after, so a test about chance fires turns them back on there or after the builder.
    /// </summary>
    public static CityState CityF(Action<CityState>? more = null)
    {
        var city = City(people: 100, houses: 20, more: city =>
        {
            city.ChanceEventsOn = false;
            more?.Invoke(city);
        });
        city.Grid.Sync(city);
        return city;
    }

    /// <summary>City F crewed: City F plus 1 fire station (on (1, 2) after Sync), StaffCount 6 and Capacity <paramref name="capacity"/> (100 in the spec) set by the host.</summary>
    public static CityState CityFCrewed(double capacity = 100)
        => CityF(city =>
        {
            city.Emergency.BuildingCount = 1;
            city.Emergency.StaffCount = 6;
            city.Emergency.Capacity = capacity;
        });

    /// <summary>CitySimulation.StartFire on a cell.</summary>
    public static int Fire(CityState city, int x, int z) => CitySimulation.StartFire(city, x, z);

    /// <summary>The three fires of AC-11 (and AC-8): 1 on (0, 0), 2 on (0, -1), 3 on (-1, 0). Fails the test unless they get ids 1, 2 and 3.</summary>
    public static void ThreeFires(CityState city)
    {
        var ids = new[] { Fire(city, 0, 0), Fire(city, 0, -1), Fire(city, -1, 0) };
        Assert.True(ids.SequenceEqual([1, 2, 3]), $"Setup: StartFire on (0, 0), (0, -1) and (-1, 0) returned {string.Join(", ", ids)}; expected 1, 2, 3.");
    }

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

    /// <summary>The dispatch order, as the ids of ActiveIncidents: "1 2 3".</summary>
    public static string Order(CityState city)
        => Safe(() => string.Join(" ", city.Emergency.ActiveIncidents.Select(incident => incident.Id)));

    /// <summary>The ids of the incidents that have a truck, in dispatch order: "1 2".</summary>
    public static string WithTruck(CityState city)
        => Safe(() => string.Join(" ", city.Emergency.ActiveIncidents.Where(incident => incident.HasTruck).Select(incident => incident.Id)));

    /// <summary>What a script reads: CityModules.ReadText(city, "Emergency", name), or the exception.</summary>
    public static string Reads(CityState city, string name) => Safe(() => CityModules.ReadText(city, "Emergency", name));

    /// <summary>Everything an Emergency method may change, in one line, so "changes nothing" compares the whole.</summary>
    public static string Values(CityState city)
        => string.Create(CultureInfo.InvariantCulture,
            $"building_count {city.Emergency.BuildingCount} staff_count {city.Emergency.StaffCount} budget {city.Economy.Budget} order [{Order(city)}] with_truck [{WithTruck(city)}] health_staff {city.Health.StaffCount} officers {city.Security.StaffCount}");
}

/// <summary>Spec 041 AC-1 and AC-2: the module and its variables.</summary>
public class EmergencyModuleTests
{
    // ---- AC-1 ----

    /// <summary>Restated by spec 043 (B1): Education comes thirteenth, after Emergency.</summary>
    [Fact]
    public void AC1_CityModules_All_lists_the_eleven_modules_as_before_then_Emergency()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 045 (B1): Transport fourteenth; restated by spec 046 (B1): Leisure fifteenth; restated by spec 047 (A1): Environment sixteenth; restated by spec 048 (A1): Tourism seventeenth; restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    [Fact]
    public void AC1_Emergency_has_the_twelve_variables_in_order()
    {
        var emergency = CityModules.All.SingleOrDefault(module => module.Name == "Emergency");
        Assert.True(emergency is not null, "CityModules.All has no module Emergency.");

        // Changed by spec 059 (AC-2): its variables as before, followed by budget and budget_bonus.
        Assert.Equal([.. EmergencyScript.Variables, "budget", "budget_bonus"], emergency.Variables.ToArray());
    }

    [Fact]
    public void AC1_Emergency_has_the_eight_methods_in_order_with_their_parameters()
    {
        var emergency = CityModules.All.SingleOrDefault(module => module.Name == "Emergency");
        Assert.True(emergency is not null, "CityModules.All has no module Emergency.");

        Assert.Equal(
            EmergencyScript.Methods,
            emergency.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());
    }

    /// <summary>A1 / spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_A1_NameNewFile_refuses_Emergency_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("emergency", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"emergency\") accepted the name of the built-in module Emergency.");
        Assert.Contains("Emergency", result.Problem ?? "", StringComparison.Ordinal);
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_on_a_new_city_the_twelve_variables_print_0_except_build_cost_2500()
        => EmergencyScript.Run(new CityState(), "AC-2", EmergencyScript.PrintAll())
            .ShouldSucceedPrinting("0 0 0 0 0 0 0 0 0 0 0 2500");

    /// <summary>A2: "All are 0 in a new CityState except build_cost", through ReadText as hosts read them.</summary>
    [Fact]
    public void AC2_A2_ReadText_of_every_variable_of_a_new_city()
    {
        var city = new CityState();
        var problems = new List<string>();
        foreach (var name in EmergencyScript.Variables)
        {
            var expected = name == "build_cost" ? "2500" : "0";
            var actual = EmergencyScript.Reads(city, name);
            if (actual != expected)
            {
                problems.Add($"ReadText(new CityState(), \"Emergency\", \"{name}\"): expected \"{expected}\", got \"{actual}\".");
            }
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>
    /// A2: the variables read the city's values: the five set ones, and the live ones worked out from them: truck_count =
    /// 2 x 2, trucks_on_duty = min(4, floor(5 / 3)), operational_cost = 5 x 100. No incident, so trucks_busy, incidents and
    /// fires are 0.
    /// </summary>
    [Fact]
    public void AC2_A2_the_variables_read_the_values_the_host_set_and_the_live_ones_follow()
    {
        var city = EmergencyScript.City(stations: 2, firefighters: 5, budget: 1, more: city =>
        {
            city.Emergency.Capacity = 75.5;
            city.Emergency.FiresPutOut = 3;
            city.Emergency.HousesLost = 1;
        });

        EmergencyScript.Run(city, "A2 host values", EmergencyScript.PrintAll())
            .ShouldSucceedPrinting("75.5 2 5 4 1 0 0 0 3 1 500 2500");
    }

    /// <summary>Contract: the read-only values of EmergencyState follow the set ones (A2).</summary>
    [Theory]
    [InlineData(0, 0, 0, 0, 0)]
    [InlineData(1, 6, 2, 2, 600)]
    [InlineData(1, 5, 2, 1, 500)]
    [InlineData(2, 3, 4, 1, 300)]
    [InlineData(1, 9, 2, 2, 900)]
    [InlineData(0, 3, 0, 0, 300)]
    public void AC2_Contract_the_live_values_of_EmergencyState(int stations, int firefighters, int trucks, int onDuty, double cost)
    {
        var city = EmergencyScript.City(stations: stations, firefighters: firefighters);
        var emergency = city.Emergency;

        Assert.Equal(
            $"truck_count {trucks} trucks_on_duty {onDuty} trucks_busy 0 incidents 0 fires 0 operational_cost {cost} active []",
            $"truck_count {EmergencyScript.Safe(() => emergency.TruckCount)} trucks_on_duty {EmergencyScript.Safe(() => emergency.TrucksOnDuty)} trucks_busy {EmergencyScript.Safe(() => emergency.TrucksBusy)} incidents {EmergencyScript.Safe(() => emergency.Incidents)} fires {EmergencyScript.Safe(() => emergency.Fires)} operational_cost {EmergencyScript.Safe(() => emergency.OperationalCost)} active [{EmergencyScript.Order(city)}]");
    }

    /// <summary>Contract: a new CityState has its EmergencyState, every value 0 and no incident (A4: every launch starts with none).</summary>
    [Fact]
    public void AC2_Contract_a_new_CityState_has_every_Emergency_value_0_and_no_incident()
    {
        var city = new CityState();

        Assert.NotNull(city.Emergency);
        Assert.Equal(
            "capacity 0 building_count 0 staff_count 0 fires_put_out 0 houses_lost 0 active [] count 0",
            string.Create(CultureInfo.InvariantCulture,
                $"capacity {city.Emergency.Capacity} building_count {city.Emergency.BuildingCount} staff_count {city.Emergency.StaffCount} fires_put_out {city.Emergency.FiresPutOut} houses_lost {city.Emergency.HousesLost} active [{EmergencyScript.Order(city)}] count {EmergencyScript.Safe(() => city.Emergency.ActiveIncidents.Count)}"));
    }

    [Theory]
    [InlineData("capacity")]
    [InlineData("building_count")]
    [InlineData("staff_count")]
    [InlineData("truck_count")]
    [InlineData("trucks_on_duty")]
    [InlineData("trucks_busy")]
    [InlineData("incidents")]
    [InlineData("fires")]
    [InlineData("fires_put_out")]
    [InlineData("houses_lost")]
    [InlineData("operational_cost")]
    [InlineData("build_cost")]
    public void AC2_assigning_a_variable_is_a_runtime_error_naming_it_read_only(string name)
    {
        var line = $"Emergency.{name} = 1";
        var city = EmergencyScript.City(budget: 1000);
        var outcome = EmergencyScript.Run(city, $"AC-2 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: EmergencyScript.Line(1), messageContains: [name, "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(0, city.Emergency.BuildingCount);
        Assert.Equal(1000, city.Economy.Budget);
    }

    [Fact]
    public void AC2_without_import_Emergency_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "041 AC-2 Housing");
        var emergency = Script.Run(Script.Listing("print(Emergency.building_count)"), City.Options(City.Make()), "041 AC-2 Emergency");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(emergency.Result?.Success ?? true, "Emergency without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = emergency.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expected.Message.Replace("Housing", "Emergency", StringComparison.Ordinal), actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same kind of line reads the value.</summary>
    [Fact]
    public void AC2_with_import_Emergency_the_module_is_read()
        => Script.Run(Script.Listing("import Emergency", "print(Emergency.building_count)"), City.Options(City.Make()), "041 AC-2 with import")
            .ShouldSucceedPrinting("0");

    /// <summary>A4: the incidents are a hidden list: not a script variable; scripts reach them only through the methods of D.</summary>
    [Fact]
    public void AC2_A4_the_hidden_list_of_incidents_is_not_a_script_variable()
    {
        var emergency = CityModules.All.SingleOrDefault(module => module.Name == "Emergency");
        Assert.True(emergency is not null, "CityModules.All has no module Emergency.");

        Assert.DoesNotContain("active_incidents", emergency.Variables);
        EmergencyScript.Run(EmergencyScript.City(), "A4 active_incidents", "print(Emergency.active_incidents)")
            .ShouldFail(ScriptErrorKind.Runtime, line: EmergencyScript.Line(1), messageContains: ["active_incidents"]);
    }
}

/// <summary>Spec 041 AC-3 to AC-6: the methods and the city across runs.</summary>
public class EmergencyMethodsTests
{
    // ---- AC-3: expand and contract ----

    [Fact]
    public void AC3_with_budget_5000_expand_returns_true_one_station_two_trucks_budget_2500()
    {
        var city = EmergencyScript.City(budget: 5000);
        EmergencyScript.Run(city, "AC-3", "print(Emergency.expand())", "print(Emergency.building_count, Emergency.truck_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 2 2500");

        Assert.Equal(1, city.Emergency.BuildingCount);
        Assert.Equal(2500, city.Economy.Budget);
    }

    [Fact]
    public void AC3_with_budget_2499_expand_returns_false_and_changes_nothing()
    {
        var city = EmergencyScript.City(budget: 2499);
        var before = City.Snapshot(city);

        EmergencyScript.Run(city, "AC-3 2499", "print(Emergency.expand())", "print(Emergency.building_count, Economy.budget)")
            .ShouldSucceedPrinting("false", "0 2499");

        var problems = City.AfterwardsProblems(before, city);
        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.Equal("building_count 0 staff_count 0 budget 2499 order [] with_truck [] health_staff 0 officers 0", EmergencyScript.Values(city));
    }

    /// <summary>A3: "as Health's and Security's expand()": exactly the cost is enough and leaves 0.</summary>
    [Fact]
    public void AC3_A3_a_budget_of_exactly_2500_builds_one_station_and_leaves_0()
    {
        var city = EmergencyScript.City(budget: 2500);
        EmergencyScript.Run(city, "A3 2500", "print(Emergency.expand(), Emergency.expand())").ShouldSucceedPrinting("true false");

        Assert.Equal(1, city.Emergency.BuildingCount);
        Assert.Equal(0, city.Economy.Budget);
    }

    [Fact]
    public void AC3_with_2_stations_and_budget_100_contract_returns_true_leaves_1_and_the_budget_100()
    {
        var city = EmergencyScript.City(stations: 2, budget: 100);
        EmergencyScript.Run(city, "AC-3 contract", "print(Emergency.contract())", "print(Emergency.building_count, Economy.budget)")
            .ShouldSucceedPrinting("true", "1 100");

        Assert.Equal(1, city.Emergency.BuildingCount);
        Assert.Equal(100, city.Economy.Budget);
    }

    [Fact]
    public void AC3_at_0_stations_contract_returns_false_and_changes_nothing()
    {
        var city = EmergencyScript.City(stations: 1, budget: 100);
        EmergencyScript.Run(city, "AC-3 contract to 0", "print(Emergency.contract(), Emergency.contract())", "print(Emergency.building_count)")
            .ShouldSucceedPrinting("true false", "0");

        Assert.Equal("building_count 0 staff_count 0 budget 100 order [] with_truck [] health_staff 0 officers 0", EmergencyScript.Values(city));
    }

    /// <summary>A3: "Firefighters above the new jobs leave at the next month step (M4)": not at once.</summary>
    [Fact]
    public void AC3_A3_contract_leaves_the_firefighters_until_the_next_month_step()
    {
        var city = EmergencyScript.City(people: 10, houses: 2, stations: 1, firefighters: 6, budget: 100);
        EmergencyScript.Run(city, "A3 contract keeps firefighters", "print(Emergency.contract())", "print(Emergency.building_count, Emergency.staff_count)")
            .ShouldSucceedPrinting("true", "0 6");

        Assert.Equal(6, city.Emergency.StaffCount);
    }

    // ---- AC-4: hire_staff and fire_staff ----

    [Fact]
    public void AC4_with_10_people_and_one_station_hire_staff_returns_true_six_times_and_false_the_seventh()
    {
        var city = EmergencyScript.City(people: 10, houses: 2, stations: 1);
        EmergencyScript.Run(city, "AC-4",
                "for i in range(0, 7):",
                "    print(Emergency.hire_staff())",
                "print(Emergency.staff_count, Emergency.trucks_on_duty, Emergency.operational_cost)")
            .ShouldSucceedPrinting("true", "true", "true", "true", "true", "true", "false", "6 2 600");

        Assert.Equal(6, city.Emergency.StaffCount);
    }

    [Fact]
    public void AC4_after_one_fire_staff_5_firefighters_and_1_truck_on_duty()
    {
        var city = EmergencyScript.City(people: 10, houses: 2, stations: 1, firefighters: 6);
        EmergencyScript.Run(city, "AC-4 fire", "print(Emergency.fire_staff())", "print(Emergency.staff_count, Emergency.trucks_on_duty)")
            .ShouldSucceedPrinting("true", "5 1");

        Assert.Equal(5, city.Emergency.StaffCount);
    }

    [Fact]
    public void AC4_with_no_station_hire_staff_returns_false_and_changes_nothing()
    {
        var city = EmergencyScript.City(people: 10, houses: 2, budget: 50);
        EmergencyScript.Run(city, "AC-4 no station", "print(Emergency.hire_staff())").ShouldSucceedPrinting("false");

        Assert.Equal("building_count 0 staff_count 0 budget 50 order [] with_truck [] health_staff 0 officers 0", EmergencyScript.Values(city));
    }

    [Fact]
    public void AC4_with_no_firefighter_fire_staff_returns_false_and_changes_nothing()
    {
        var city = EmergencyScript.City(people: 10, houses: 2, stations: 1, budget: 50);
        EmergencyScript.Run(city, "AC-4 fire at 0", "print(Emergency.fire_staff())").ShouldSucceedPrinting("false");

        Assert.Equal("building_count 1 staff_count 0 budget 50 order [] with_truck [] health_staff 0 officers 0", EmergencyScript.Values(city));
    }

    /// <summary>AC-4: firefighters count as employed (A2, F3), so with 3 people hiring stops at 3, not at 6.</summary>
    [Fact]
    public void AC4_with_3_people_one_house_and_one_station_hire_staff_returns_true_three_times_then_false()
    {
        var city = EmergencyScript.City(people: 3, houses: 1, stations: 1);
        EmergencyScript.Run(city, "AC-4 three people",
                "for i in range(0, 4):",
                "    print(Emergency.hire_staff())")
            .ShouldSucceedPrinting("true", "true", "true", "false");

        Assert.Equal(3, city.Emergency.StaffCount);
    }

    /// <summary>
    /// F3: the other workers count too; 6 people, 2 of them police officers and 2 health staff, leave 2 to hire.
    /// Changed by spec 061 (B1): 7 people, 1 of them a child, so the 4 workers still leave 2 adults to hire.
    /// </summary>
    [Fact]
    public void AC4_F3_officers_and_health_staff_count_as_employed_when_firefighters_are_hired()
    {
        var city = EmergencyScript.City(people: 7, houses: 2, stations: 1, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 2;
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 2;
        });
        EmergencyScript.Run(city, "F3 other workers",
                "for i in range(0, 3):",
                "    print(Emergency.hire_staff())")
            .ShouldSucceedPrinting("true", "true", "false");

        Assert.Equal(2, city.Emergency.StaffCount);
    }

    /// <summary>F3 (feature Health, "hire_staff() reads the shared unemployed term"): firefighters are employed, so a city whose people are all firefighters has nobody for a hospital or a police station.</summary>
    [Fact]
    public void AC4_F3_Health_and_Security_hire_staff_count_firefighters_as_employed()
    {
        var city = EmergencyScript.City(people: 2, houses: 1, stations: 1, firefighters: 2, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Security.BuildingCount = 1;
        });
        Script.Run(Script.Listing("import Health", "import Security", "print(Health.hire_staff(), Security.hire_staff())"), City.Options(city), "041 F3 Health and Security")
            .ShouldSucceedPrinting("false false");

        Assert.Equal(0, city.Health.StaffCount);
        Assert.Equal(0, city.Security.StaffCount);
    }

    /// <summary>A3: "Never hired automatically": a month step with a station, people out of work and no firefighter hires none.</summary>
    [Fact]
    public void AC4_A3_firefighters_are_never_hired_automatically()
    {
        var city = EmergencyScript.City(people: 10, houses: 2, stations: 1);

        new CitySimulation(new SeededRandom(41)).Step(Utility.OrderConsumption(city));

        Assert.Equal(0, city.Emergency.StaffCount);
        Assert.Equal("0 2", $"{EmergencyScript.Reads(city, "trucks_on_duty")} {EmergencyScript.Reads(city, "truck_count")}");
    }

    // ---- AC-5: arguments ----

    /// <summary>
    /// "the error any module method gives for a wrong number of arguments" (D-031): the same program shape with Health's
    /// methods (no parameter) and Utilities.buy(amount) (one parameter), its names replaced.
    /// </summary>
    [Theory]
    [InlineData("Emergency.expand(1)", "Health.expand(1)", "", "")]
    [InlineData("Emergency.hire_staff(1, 2)", "Health.hire_staff(1, 2)", "", "")]
    [InlineData("Emergency.contract(\"x\")", "Health.contract(\"x\")", "", "")]
    [InlineData("Emergency.prioritize()", "Utilities.buy()", "(amount)", "(id)")]
    [InlineData("Emergency.incident_id(1, 2)", "Utilities.buy(1, 2)", "(amount)", "(index)")]
    [InlineData("Emergency.incident_stage()", "Utilities.buy()", "(amount)", "(id)")]
    [InlineData("Emergency.incident_has_truck(1, 2)", "Utilities.buy(1, 2)", "(amount)", "(id)")]
    public void AC5_a_wrong_number_of_arguments_gives_the_error_any_module_method_gives_and_changes_nothing(
        string call, string earlierCall, string earlierParameters, string parameters)
    {
        var module = earlierCall[..earlierCall.IndexOf('.')];
        var earlier = Script.Run(
            Script.Listing($"import {module}", "import Economy", earlierCall),
            City.Options(City.Make(city => { city.Economy.Budget = 10000; city.Health.BuildingCount = 2; city.Economy.UtilityImportPrice = 1; })),
            $"041 AC-5 {earlierCall}");
        Assert.False(earlier.Result?.Success ?? true, $"Setup: {earlierCall} succeeded.");
        var expected = earlier.Result!.Error!;
        Assert.Equal(EmergencyScript.Line(1), expected.Line);
        var earlierMethod = earlierCall[(earlierCall.IndexOf('.') + 1)..earlierCall.IndexOf('(')];
        var method = call[(call.IndexOf('.') + 1)..call.IndexOf('(')];
        Assert.Contains($"'{earlierMethod}'", expected.Message, StringComparison.Ordinal);
        var expectedMessage = expected.Message.Replace($"'{earlierMethod}'", $"'{method}'", StringComparison.Ordinal);
        if (earlierParameters != "")
        {
            Assert.Contains(earlierParameters, expected.Message, StringComparison.Ordinal);
            expectedMessage = expectedMessage.Replace(earlierParameters, parameters, StringComparison.Ordinal);
        }

        var city = EmergencyScript.CityFCrewed();
        city.Economy.Budget = 10000;
        EmergencyScript.Fire(city, 0, 0);
        var before = EmergencyScript.Values(city);

        var outcome = EmergencyScript.Run(city, $"AC-5 {call}", call).ShouldFail(expected.Kind, line: expected.Line, prints: []);
        var actual = outcome.Result!.Error!;
        // The error points at the method name: Emergency is as long as Utilities and three letters longer than Health.
        Assert.Equal(expected.Column + ("Emergency".Length - module.Length), actual.Column);
        Assert.Equal(expectedMessage, actual.Message);

        Assert.Equal(before, EmergencyScript.Values(city));
    }

    /// <summary>A3: "any other argument (text, a fraction, null) is a Runtime error naming the method and saying it takes a whole number".</summary>
    [Theory]
    [InlineData("Emergency.prioritize(1.5)", "prioritize")]
    [InlineData("Emergency.incident_stage(\"1\")", "incident_stage")]
    [InlineData("Emergency.incident_has_truck(null)", "incident_has_truck")]
    [InlineData("Emergency.incident_id(0.5)", "incident_id")]
    [InlineData("Emergency.prioritize(true)", "prioritize")]
    [InlineData("Emergency.incident_id(\"0\")", "incident_id")]
    public void AC5_a_non_whole_argument_is_a_runtime_error_naming_the_method_and_whole_number(string call, string method)
    {
        var city = EmergencyScript.CityFCrewed();
        EmergencyScript.Fire(city, 0, 0);
        EmergencyScript.Fire(city, 0, -1);
        var before = EmergencyScript.Values(city);

        EmergencyScript.Run(city, $"AC-5 {call}", $"print({call})")
            .ShouldFail(ScriptErrorKind.Runtime, line: EmergencyScript.Line(1), messageContains: [method, "whole number"], prints: []);

        Assert.Equal(before, EmergencyScript.Values(city));
    }

    // ---- AC-6: the city across runs ----

    [Fact]
    public void AC6_a_second_run_on_the_same_city_sees_the_station_of_the_first()
    {
        var city = EmergencyScript.City(budget: 5000);
        EmergencyScript.Run(city, "AC-6 first run", "Emergency.expand()").ShouldSucceed();

        Script.Run(Script.Listing("import Emergency", "print(Emergency.building_count)"), City.Options(city), "041 AC-6 second run")
            .ShouldSucceedPrinting("1");
    }

    /// <summary>A4: the incidents belong to the city too: a second run reads the fire the host started before the first.</summary>
    [Fact]
    public void AC6_A4_a_second_run_on_the_same_city_reads_the_same_incidents()
    {
        var city = EmergencyScript.CityF();
        Assert.Equal(1, EmergencyScript.Fire(city, 0, 0));
        EmergencyScript.Run(city, "A4 first run", "print(Emergency.incidents)").ShouldSucceedPrinting("1");

        Script.Run(Script.Listing("import Emergency", "print(Emergency.incidents, Emergency.incident_id(0))"), City.Options(city), "041 A4 second run")
            .ShouldSucceedPrinting("1 1");
    }
}

/// <summary>Spec 041 AC-31: whole numbers (A3).</summary>
public class EmergencyWholeNumberTests
{
    /// <summary>City F with fires 1 on (0, 0) and 2 on (0, -1), no station.</summary>
    private static CityState CityWithTwoFires()
    {
        var city = EmergencyScript.CityF();
        var ids = new[] { EmergencyScript.Fire(city, 0, 0), EmergencyScript.Fire(city, 0, -1) };
        Assert.True(ids.SequenceEqual([1, 2]), $"Setup: StartFire on (0, 0) and (0, -1) returned {string.Join(", ", ids)}; expected 1, 2.");
        return city;
    }

    [Fact]
    public void AC31_whole_numbers_written_with_a_point_are_accepted()
        => EmergencyScript.Run(CityWithTwoFires(), "AC-31 1.0",
                "print(Emergency.incident_stage(1.0), Emergency.incident_id(1.0), Emergency.incident_has_truck(2.0))")
            .ShouldSucceedPrinting("1 2 false");

    [Fact]
    public void AC31_huge_and_negative_whole_numbers_name_nothing_and_give_0_or_false_with_no_error()
    {
        var city = CityWithTwoFires();

        EmergencyScript.Run(city, "AC-31 huge",
                "print(Emergency.prioritize(1000000000000), Emergency.incident_id(1000000000000), Emergency.incident_stage(-1000000000000), Emergency.incident_has_truck(1000000000000))",
                "print(Emergency.incident_id(0), Emergency.incident_id(1))")
            .ShouldSucceedPrinting("false 0 0 false", "1 2");

        Assert.Equal("1 2", EmergencyScript.Order(city));
    }

    /// <summary>A3: "(0 or false when it names nothing)": 0, negative ids and an index past the end, for every method.</summary>
    [Fact]
    public void AC31_A3_ids_and_indexes_that_name_nothing_give_0_or_false()
        => EmergencyScript.Run(CityWithTwoFires(), "A3 nothing",
                "print(Emergency.prioritize(0), Emergency.prioritize(-1), Emergency.incident_id(2), Emergency.incident_id(-1))",
                "print(Emergency.incident_stage(0), Emergency.incident_stage(3), Emergency.incident_has_truck(0), Emergency.incident_has_truck(-2))")
            .ShouldSucceedPrinting("false false 0 0", "0 0 false false");
}

/// <summary>Spec 041 AC-27 (descriptions) and AC-28 (constants).</summary>
public class EmergencyDescriptionsAndTuningTests
{
    /// <summary>Table G6 of the spec. Member "" is the module itself; the last two rows replace earlier texts.</summary>
    public static TheoryData<string, string, string> TableG6() => new()
    {
        { "Emergency", "", "The city's fire service: fire stations with crewed fire trucks. A fire left to burn grows and destroys its house." }, // spec 042 AC-21
        { "Emergency", "capacity", "How hard the fire service works, as a percentage. It follows the utility supply of essential buildings, served first." },
        { "Emergency", "building_count", "Number of fire stations." },
        { "Emergency", "staff_count", "Firefighters employed. They crew the fire trucks." },
        { "Emergency", "truck_count", "Fire trucks of all fire stations. Each station comes with its own trucks." },
        { "Emergency", "trucks_on_duty", "Fire trucks with a full crew, ready to go out." },
        { "Emergency", "trucks_busy", "Fire trucks on their way to an emergency or fighting it right now." },
        { "Emergency", "incidents", "Emergencies happening right now, such as fires." },
        { "Emergency", "fires", "Fires burning right now." },
        { "Emergency", "fires_put_out", "Fires put out since the month began." },
        { "Emergency", "houses_lost", "Houses burnt down since the month began." },
        { "Emergency", "operational_cost", "What the fire service costs each month: firefighters' salaries plus its budget." }, // changed by spec 059 (D2)
        { "Emergency", "build_cost", "What one fire station costs to build." },
        { "Emergency", "expand", "Builds a fire station, on grid cell (x, z) if given. Returns false if the cell is taken or money is short." }, // restated by spec 056 (D2)
        { "Emergency", "contract", "Removes one fire station. Returns false if there is none." },
        { "Emergency", "hire_staff", "Hires one firefighter, when a station has a free place and someone is unemployed. Returns false otherwise." },
        { "Emergency", "fire_staff", "Lets one firefighter go. Returns false if there is none." },
        { "Emergency", "prioritize", "Sends the next free fire truck to this emergency first. Returns false if the emergency is over." },
        { "Emergency", "incident_id", "The id of the emergency at this place in the order fire trucks are sent (0 is the first). Returns 0 if none." },
        { "Emergency", "incident_stage", "How big a fire is, from 1 to 3. Returns 0 if the emergency is over." }, // spec 042 AC-21
        { "Emergency", "incident_has_truck", "Whether a fire truck is on its way to this emergency or fighting it." },
        { "Population", "happiness", "How happy people are, from 0 to 100. Services raise it; hospital waits, crime, fires and too many tourists lower it." }, // restated by spec 048 (D5)
        { "Economy", "expenses", "The money the city spent last month: building upkeep, services, utility bought by itself and marketing campaigns." }, // restated by spec 048 (D5)
    };

    [Theory]
    [MemberData(nameof(TableG6))]
    public void AC27_Describe_returns_exactly_the_text_of_table_G6_plain_and_at_most_120_characters(string module, string member, string text)
    {
        var actual = member == "" ? CityModules.Describe(module) : CityModules.Describe(module, member);

        Assert.Equal(text, actual);
        Assert.True(actual.Length <= 120, $"{module}.{member}: {actual.Length} characters; spec 009 allows 120.");
        Assert.False(actual.Contains('`') || actual.Contains('*') || actual.Contains('\n'), $"{module}.{member} is not plain text: \"{actual}\".");
    }

    /// <summary>Table H. Firefighters earn ServiceSalary (D-126), whose value spec 040's AC-30 checks.</summary>
    public static TheoryData<string, double> TableH() => new()
    {
        { "FireStationCost", 2500 },
        { "FireStationUpkeep", 60 },
        { "TrucksPerStation", 2 },
        { "FirefightersPerTruck", 3 },
        { "UtilityPerFireStation", 5 },
        { "FireBurningPenalty", 2 },
        { "FirePenaltyMax", 20 },
    };

    [Theory]
    [MemberData(nameof(TableH))]
    public void AC28_Tuning_has_the_constant_with_the_value_of_table_H(string name, double value)
        => Assert.Equal(value, Constant(name, value));

    /// <summary>Contract (D-126): "there is no FirefighterSalary": firefighters earn ServiceSalary.</summary>
    [Fact]
    public void AC28_D126_there_is_no_FirefighterSalary()
        => Assert.Null(typeof(Tuning).GetField("FirefighterSalary", BindingFlags.Public | BindingFlags.Static));

    /// <summary>E2: the fire penalty can raise the crime target by at most CrimeUnhappinessWeight x FirePenaltyMax = 6 points.</summary>
    [Fact]
    public void AC28_E2_CrimeUnhappinessWeight_times_FirePenaltyMax_is_6()
        => Assert.Equal(6, Constant("CrimeUnhappinessWeight", 0.3) * Constant("FirePenaltyMax", 20), 9);

    private static double Constant(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 041 table H: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        return Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
    }
}
