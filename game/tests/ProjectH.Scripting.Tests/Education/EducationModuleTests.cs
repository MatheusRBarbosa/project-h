using System.Globalization;
using System.Reflection;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Education;

// Spec 043 - Education: four levels, schools with teachers, seats and months of study.
// The Scripting criteria of "Module, enum and methods" (AC-1 to AC-7) and the descriptions and constants of AC-28 are here.
// Learning (AC-8 to AC-17, AC-29, AC-30's seats), money, utility and jobs (AC-18 to AC-21) and the D rules are in
// EducationMonthStepTests.cs, the grid (AC-22, AC-23, AC-30's placement) in World/SchoolPlacementTests.cs, code assistance
// (AC-27) in CodeAssistance/EducationCodeAssistTests.cs and the game (AC-24 to AC-26) in Game/EducationGameTests.cs.
//
// As the spec says: "Script examples start with import Education (and the other modules they use) and run on a new
// CityState() unless said otherwise." Every run here starts with import Education and import Economy
// (EducationScript.Run), so the first line of an example is line 3. Message parts are compared ignoring case (spec 001).
//
// Earlier tests restated by this spec (a thirteenth module, a fifth enum, three building types, schools' utility, the
// guards of spec 040 AC-20):
// - spec 006/007: ModuleDescriptionTests (M1 gains Education; 109 variables, 47 methods);
// - spec 009: DescriptionsTests.TableD (the E5 rows), Assist.ModuleNames, SuggestionsTests' module and enum sets;
// - spec 020: BuiltinEnumsListTests (EducationLevel fifth, its E5 texts);
// - spec 021: EnumCodeAssistTests (import-line sets, enum-name sets);
// - spec 033: AdministrationModuleAndEnumTests.AC1 and AC2, AdministrationCodeAssistTests;
// - spec 035: UtilitiesModuleAndEnumTests.AC1 and AC2 (SurplusMode is fourth, no longer last), UtilitiesCodeAssistTests,
//   UtilityPlantPlacementTests.E1 (BuildingType gains School, HighSchool, University);
// - spec 037: TelecomModuleTests.AC1, TelecomCodeAssistTests; spec 039: OfficesModuleTests.AC1, OfficesCodeAssistTests;
// - spec 040: SecurityModuleTests.AC1, SecurityCodeAssistTests, and the AC-20 guards (they leave out the Education module
//   and keep guarding every other module object, OfficesState, SecurityState, PopulationState and Prisoner);
// - spec 041: EmergencyModuleTests.AC1, EmergencyCodeAssistTests; spec 053: StreetsTests.AC15;
// - Support/Utility.cs: the utility a month-step test orders counts schools, high schools and universities (D5);
// - the Godot checks listed in Game/EducationGameTests.cs.
// No existing test spells out the jobs step's let-go order past firefighters (offices hire nobody while nobody is
// educated), so D2 restates none; AC-20 below checks where teachers come.

/// <summary>Helpers shared by the spec 043 tests.</summary>
internal static class EducationScript
{
    /// <summary>"Script examples start with import Education (and the other modules they use)": Education and Economy, always.</summary>
    public static RunOutcome Run(CityState city, string label, params string[] lines)
        => Script.Run(Script.Listing(["import Education", "import Economy", .. lines]), Tests.City.Options(city), $"043 {label}");

    /// <summary>The line number of the n-th line of an example (1-based), after the two imports.</summary>
    public static int Line(int n) => n + 2;

    /// <summary>The variables of AC-1, in order.</summary>
    public static readonly string[] Variables =
    [
        "education_level", "uneducated", "basic_educated", "middle_educated", "advanced_educated", "capacity", "building_count",
        "staff_count", "graduates", "operational_cost",
    ];

    /// <summary>The methods of AC-1, in order.</summary>
    public static readonly string[] MethodNames =
        ["build_school", "remove_school", "hire_staff", "fire_staff", "schools", "seats", "students", "teachers", "school_cost"];

    /// <summary>The three taught levels as the player writes them.</summary>
    public static readonly string[] TaughtLevels = ["EducationLevel.BASIC", "EducationLevel.MIDDLE", "EducationLevel.ADVANCED"];

    /// <summary>B5: what every message about a wrong level contains.</summary>
    public const string LevelOptions = "EducationLevel.BASIC, EducationLevel.MIDDLE or EducationLevel.ADVANCED";

    /// <summary>"print(Education.education_level, ...)" of the ten variables in AC-1's order.</summary>
    public static string PrintAll() => "print(" + string.Join(", ", Variables.Select(name => "Education." + name)) + ")";

    /// <summary>Table F, written here from the spec so the tests do not read the values under test.</summary>
    public const double BasicSchoolCost = 2000;
    public const double HighSchoolCost = 3000;
    public const double UniversityCost = 5000;
    public const int TeachersPerSchool = 3;
    public const int StudentsPerTeacher = 10;
    public const int SchoolRadius = 5;
    public const double ServiceSalary = 100;

    /// <summary>A new CityState() with these values set by the host.</summary>
    public static CityState City(
        int people = 0,
        int houses = 0,
        int basicSchools = 0,
        int highSchools = 0,
        int universities = 0,
        int basicTeachers = 0,
        int middleTeachers = 0,
        int advancedTeachers = 0,
        double budget = 0,
        Action<CityState>? more = null)
        => Tests.City.Make(city =>
        {
            city.Population.Count = people;
            city.Housing.BuildingCount = houses;
            city.Education.BasicSchools = basicSchools;
            city.Education.MiddleSchools = highSchools;
            city.Education.AdvancedSchools = universities;
            city.Education.BasicTeachers = basicTeachers;
            city.Education.MiddleTeachers = middleTeachers;
            city.Education.AdvancedTeachers = advancedTeachers;
            city.Economy.Budget = budget;
            more?.Invoke(city);
        });

    /// <summary><paramref name="count"/> students, each with <paramref name="monthsLeft"/> months to go.</summary>
    public static List<Student> Students(int count, int monthsLeft)
        => Enumerable.Range(0, count).Select(_ => new Student(monthsLeft)).ToList();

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

    /// <summary>What a script reads: CityModules.ReadText(city, "Education", name), or the exception.</summary>
    public static string Reads(CityState city, string name) => Safe(() => CityModules.ReadText(city, "Education", name));

    /// <summary>The four levels as scripts read them, NONE to ADVANCED: "100 0 0 0".</summary>
    public static string Levels(CityState city)
        => string.Join(" ", new[] { "uneducated", "basic_educated", "middle_educated", "advanced_educated" }.Select(name => Reads(city, name)));

    /// <summary>
    /// What a script prints for these Education expressions on the city, in one line ("30 0"), or the error. A run of
    /// methods that only read (schools, seats, students, teachers, school_cost) changes nothing but the grid.
    /// </summary>
    public static string Calls(CityState city, params string[] expressions)
    {
        var outcome = Script.Run(
            Script.Listing("import Education", "print(" + string.Join(", ", expressions.Select(expression => "Education." + expression)) + ")"),
            Tests.City.Options(city));
        return outcome.Result is { Success: true } && outcome.Printed.Count == 1
            ? outcome.Printed[0]
            : $"<{outcome.Result?.Error?.Kind}: {outcome.Result?.Error?.Message}>";
    }

    /// <summary>students(level) of the three taught levels, BASIC to ADVANCED, as a script prints them: "30 0 0".</summary>
    public static string StudentsByLevel(CityState city)
        => Calls(city, "students(EducationLevel.BASIC)", "students(EducationLevel.MIDDLE)", "students(EducationLevel.ADVANCED)");

    /// <summary>Everything an Education method may change, in one line, so "changes nothing" compares the whole.</summary>
    public static string Values(CityState city)
    {
        var education = city.Education;
        return string.Create(CultureInfo.InvariantCulture,
            $"schools {education.BasicSchools} {education.MiddleSchools} {education.AdvancedSchools} teachers {education.BasicTeachers} {education.MiddleTeachers} {education.AdvancedTeachers} students {education.BasicStudents.Count} {education.MiddleStudents.Count} {education.AdvancedStudents.Count} levels {education.Uneducated} {education.BasicEducated} {education.MiddleEducated} {education.AdvancedEducated} budget {city.Economy.Budget} health_staff {city.Health.StaffCount} officers {city.Security.StaffCount} firefighters {city.Emergency.StaffCount}");
    }
}

/// <summary>Spec 043 AC-1 to AC-3: the module, the enum and the variables.</summary>
public class EducationModuleTests
{
    // ---- AC-1 ----

    [Fact]
    public void AC1_CityModules_All_lists_the_twelve_modules_as_before_then_Education()
        => Assert.Equal(
            ["Population", "Economy", "Housing", "Commercial", "Industry", "Health", "Administration", "Utilities", "Telecom", "Offices", "Security", "Emergency", "Education", "Transport", "Leisure", "Environment", "Tourism", "NaturalEvents", "ForeignEvents", "InternalEvents"], // restated by spec 045 (B1): Transport fourteenth; restated by spec 046 (B1): Leisure fifteenth; restated by spec 047 (A1): Environment sixteenth; restated by spec 048 (A1): Tourism seventeenth; restated by spec 049 (A1): NaturalEvents eighteenth; restated by spec 051 (A1): ForeignEvents nineteenth; restated by spec 052 (A1): InternalEvents twentieth
            CityModules.All.Select(module => module.Name).ToArray());

    [Fact]
    public void AC1_Education_has_the_ten_variables_in_order()
    {
        var education = CityModules.All.SingleOrDefault(module => module.Name == "Education");
        Assert.True(education is not null, "CityModules.All has no module Education.");

        // Changed by spec 055 (AC-5): its variables as before, followed by happiness_bonus. Changed by spec 059 (AC-2): then
        // budget and budget_bonus. Changed by spec 060 (C2, AC-11): then research_centres, research_cost and research_bonus.
        Assert.Equal([.. EducationScript.Variables, "happiness_bonus", "budget", "budget_bonus", "research_centres", "research_cost", "research_bonus"],
            education.Variables.ToArray());
    }

    /// <summary>Restated by spec 056 (A1, AC-19): build_school takes an optional cell after the level, (level, x?, z?).</summary>
    [Fact]
    public void AC1_Education_has_the_nine_methods_in_order_each_with_the_parameter_level()
    {
        var education = CityModules.All.SingleOrDefault(module => module.Name == "Education");
        Assert.True(education is not null, "CityModules.All has no module Education.");

        // Changed by spec 060 (C2, AC-11): then build_research_centre(x?, z?) and remove_research_centre(), which take no level.
        Assert.Equal(
            [.. EducationScript.MethodNames.Select(name => name == "build_school" ? "build_school(level, x?, z?)" : $"{name}(level)"),
                "build_research_centre(x?, z?)", "remove_research_centre()"],
            education.Methods.Select(method => $"{method.Name}({string.Join(", ", method.Parameters)})").ToArray());
    }

    /// <summary>B1 / spec 006: a file cannot be named after the module either.</summary>
    [Fact]
    public void AC1_B1_NameNewFile_refuses_Education_as_a_module_name()
    {
        var result = ProjectFiles.NameNewFile("education", ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, "NameNewFile(\"education\") accepted the name of the built-in module Education.");
        Assert.Contains("Education", result.Problem ?? "", StringComparison.Ordinal);
    }

    // ---- AC-2 ----

    [Fact]
    public void AC2_BuiltinEnums_All_has_EducationLevel_fifth_with_NONE_BASIC_MIDDLE_ADVANCED()
    {
        var all = BuiltinEnums.All;

        Assert.Equal(["TaxType", "ServiceType", "ZoneType", "SurplusMode", "EducationLevel", "TransportMode", "LeisureType", "IndustryTier", "WorldEconomy"], all.Select(info => info.Name).ToArray()); // restated by spec 050 (A1, Contract): IndustryTier last; // restated by spec 045 (B2): TransportMode sixth; restated by spec 046 (B2): LeisureType seventh; restated by spec 051 (A2): and WorldEconomy
        Assert.Equal(["NONE", "BASIC", "MIDDLE", "ADVANCED"], all[4].Members.ToArray());
    }

    [Fact]
    public void AC2_print_EducationLevel_MIDDLE_without_any_import_prints_EducationLevel_MIDDLE()
        => Script.Run(Script.Listing("print(EducationLevel.MIDDLE)"), label: "043 AC-2 print")
            .ShouldSucceedPrinting("EducationLevel.MIDDLE");

    [Fact]
    public void AC2_EducationLevel_BASIC_equals_itself_and_not_the_text_basic()
        => Script.Run(Script.Listing("print(EducationLevel.BASIC == EducationLevel.BASIC, EducationLevel.BASIC == \"basic\")"), label: "043 AC-2 equality")
            .ShouldSucceedPrinting("true false");

    /// <summary>A1 "equals only itself": not another member, not another enum's member, not a number, not its own text.</summary>
    [Fact]
    public void AC2_A1_an_EducationLevel_value_equals_only_itself()
        => Script.Run(Script.Listing(
                    "print(EducationLevel.NONE == EducationLevel.NONE)",
                    "print(EducationLevel.NONE == EducationLevel.BASIC)",
                    "print(EducationLevel.BASIC == TaxType.HOUSING)",
                    "print(EducationLevel.NONE == 0)",
                    "print(EducationLevel.ADVANCED == \"EducationLevel.ADVANCED\")",
                    "print(EducationLevel.MIDDLE != EducationLevel.ADVANCED)"),
                label: "043 A1 equality")
            .ShouldSucceedPrinting("true", "false", "false", "false", "false", "true");

    /// <summary>A1 "prints as written", every member, in a class file and with a city too, without an import.</summary>
    [Fact]
    public void AC2_A1_every_member_prints_as_written_in_a_class_file_too()
        => Project.Run(
                [
                    Project.MainFile(Script.Listing("import Plan", "Plan.show()")),
                    Project.File("Plan.ai", Script.Listing(
                        "class Plan:",
                        "    function show():",
                        "        print(EducationLevel.NONE, EducationLevel.BASIC, EducationLevel.MIDDLE, EducationLevel.ADVANCED)")),
                ],
                City.Options(City.Make()),
                "043 A1 class file")
            .ShouldSucceedPrinting("EducationLevel.NONE EducationLevel.BASIC EducationLevel.MIDDLE EducationLevel.ADVANCED");

    [Fact]
    public void AC2_var_EducationLevel_gives_the_same_kind_of_error_as_var_TaxType()
    {
        var tax = Script.Run(Script.Listing("var TaxType = 1"), label: "043 AC-2 var TaxType");
        Assert.False(tax.Result?.Success ?? true, "Setup: var TaxType = 1 succeeded.");

        Script.Run(Script.Listing("var EducationLevel = 1"), label: "043 AC-2 var EducationLevel")
            .ShouldFail(tax.Result!.Error!.Kind, line: 1, column: tax.Result.Error.Column, ["EducationLevel", "built-in"], prints: []);
    }

    /// <summary>A1 "like the other built-in enums": a member it does not have is the error TaxType.HOUSE gives, listing the four.</summary>
    [Fact]
    public void AC2_A1_EducationLevel_HIGH_gives_the_same_kind_of_error_as_TaxType_HOUSE_listing_the_four_members()
    {
        var tax = Script.Run(Script.Listing("print(TaxType.HOUSE)"), label: "043 A1 TaxType.HOUSE");
        Assert.False(tax.Result?.Success ?? true, "Setup: print(TaxType.HOUSE) succeeded.");

        var outcome = Script.Run(Script.Listing("print(EducationLevel.HIGH)"), label: "043 A1 EducationLevel.HIGH")
            .ShouldFail(tax.Result!.Error!.Kind, line: 1, column: 22,
                ["EducationLevel.NONE", "EducationLevel.BASIC", "EducationLevel.MIDDLE", "EducationLevel.ADVANCED"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));
    }

    [Fact]
    public void AC2_A1_import_EducationLevel_is_a_parse_error_like_import_TaxType()
    {
        var tax = Script.Run(Script.Listing("import TaxType"), label: "043 A1 import TaxType");
        Assert.Equal(ScriptErrorKind.Parse, tax.Result?.Error?.Kind);

        Script.Run(Script.Listing("import EducationLevel"), label: "043 A1 import EducationLevel")
            .ShouldFail(ScriptErrorKind.Parse, line: 1, column: tax.Result!.Error!.Column, ["EducationLevel", "needs no import"], prints: []);
    }

    /// <summary>A1 "its name cannot be reused", with spec 020 N5: a new file cannot be named after the enum, in any case.</summary>
    [Theory]
    [InlineData("EducationLevel")]
    [InlineData("education level")]
    [InlineData("educationlevel.ai")]
    public void AC2_A1_NameNewFile_refuses_EducationLevel_in_any_case_as_built_in(string typed)
    {
        var result = ProjectFiles.NameNewFile(typed, ["main.ai"]);

        Assert.NotNull(result);
        Assert.False(result.IsValid, $"NameNewFile(\"{typed}\") accepted the name of the built-in enum EducationLevel.");
        Assert.Contains("EducationLevel", result.Problem ?? "", StringComparison.Ordinal);
        Assert.Contains("built-in", result.Problem ?? "", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A1 "There is no string form": a text is not a level (B5 gives the message), checked here for the enum itself.</summary>
    [Fact]
    public void AC2_A1_the_text_BASIC_is_not_EducationLevel_BASIC()
        => Script.Run(Script.Listing("print(EducationLevel.BASIC == \"BASIC\", \"EducationLevel.BASIC\" == EducationLevel.BASIC)"), label: "043 A1 no string form")
            .ShouldSucceedPrinting("false false");

    /// <summary>Contract: the C# enum the host uses has the four levels in order.</summary>
    [Fact]
    public void AC2_Contract_the_EducationLevel_enum_has_None_Basic_Middle_Advanced()
        => Assert.Equal(["None", "Basic", "Middle", "Advanced"], Enum.GetNames<EducationLevel>());

    // ---- AC-3 ----

    [Fact]
    public void AC3_on_a_new_city_the_ten_variables_print_0()
        => EducationScript.Run(new CityState(), "AC-3", EducationScript.PrintAll())
            .ShouldSucceedPrinting("0 0 0 0 0 0 0 0 0 0");

    [Fact]
    public void AC3_school_cost_of_BASIC_MIDDLE_and_ADVANCED_prints_2000_3000_5000()
        => EducationScript.Run(new CityState(), "AC-3 school_cost",
                "print(Education.school_cost(EducationLevel.BASIC), Education.school_cost(EducationLevel.MIDDLE), Education.school_cost(EducationLevel.ADVANCED))")
            .ShouldSucceedPrinting("2000 3000 5000");

    [Theory]
    [InlineData("schools")]
    [InlineData("seats")]
    [InlineData("students")]
    [InlineData("teachers")]
    public void AC3_on_a_new_city_the_method_prints_0_for_each_level(string method)
        => EducationScript.Run(new CityState(), $"AC-3 {method}",
                $"print(Education.{method}(EducationLevel.BASIC), Education.{method}(EducationLevel.MIDDLE), Education.{method}(EducationLevel.ADVANCED))")
            .ShouldSucceedPrinting("0 0 0");

    /// <summary>B4: "All are 0 in a new CityState", through ReadText as hosts read them.</summary>
    [Fact]
    public void AC3_B4_ReadText_of_every_variable_of_a_new_city_is_0()
    {
        var city = new CityState();
        var problems = EducationScript.Variables
            .Select(name => (name, actual: EducationScript.Reads(city, name)))
            .Where(read => read.actual != "0")
            .Select(read => $"ReadText(new CityState(), \"Education\", \"{read.name}\"): expected \"0\", got \"{read.actual}\".")
            .ToList();

        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>Contract: a new CityState has its EducationState, every value 0 and no student (B6: every launch starts with none).</summary>
    [Fact]
    public void AC3_Contract_a_new_CityState_has_every_Education_value_0_and_no_student()
    {
        var education = new CityState().Education;

        Assert.NotNull(education);
        Assert.Equal(
            "capacity 0 levels 0 0 0 0 graduates 0 schools 0 0 0 teachers 0 0 0 students 0 0 0 arrivals 0 building_count 0 staff_count 0 operational_cost 0 index 0",
            string.Create(CultureInfo.InvariantCulture,
                $"capacity {education.Capacity} levels {education.Uneducated} {education.BasicEducated} {education.MiddleEducated} {education.AdvancedEducated} graduates {education.Graduates} schools {education.BasicSchools} {education.MiddleSchools} {education.AdvancedSchools} teachers {education.BasicTeachers} {education.MiddleTeachers} {education.AdvancedTeachers} students {education.BasicStudents.Count} {education.MiddleStudents.Count} {education.AdvancedStudents.Count} arrivals {education.ArrivalCount} building_count {EducationScript.Safe(() => education.BuildingCount)} staff_count {EducationScript.Safe(() => education.StaffCount)} operational_cost {EducationScript.Safe(() => education.OperationalCost)} index {EducationScript.Safe(() => education.EducationLevelIndex)}"));
    }

    /// <summary>
    /// B4, B5: the variables and methods read the values the host set: building_count 1 + 2 + 1, staff_count 3 + 4 + 2,
    /// operational_cost 9 x ServiceSalary, the per-level methods each level's own value, the students the lists' lengths.
    /// </summary>
    [Fact]
    public void AC3_B4_the_variables_and_methods_read_the_values_the_host_set()
    {
        var city = EducationScript.City(basicSchools: 1, highSchools: 2, universities: 1, basicTeachers: 3, middleTeachers: 4, advancedTeachers: 2, more: city =>
        {
            city.Education.Capacity = 75.5;
            city.Education.Uneducated = 40;
            city.Education.BasicEducated = 30;
            city.Education.MiddleEducated = 20;
            city.Education.AdvancedEducated = 10;
            city.Education.Graduates = 7;
            city.Education.BasicStudents = EducationScript.Students(5, 2);
            city.Education.MiddleStudents = EducationScript.Students(6, 4);
            city.Education.AdvancedStudents = EducationScript.Students(1, 9);
        });

        EducationScript.Run(city, "B4 host values",
                "print(Education.uneducated, Education.basic_educated, Education.middle_educated, Education.advanced_educated, Education.capacity, Education.building_count, Education.staff_count, Education.graduates, Education.operational_cost)",
                "print(Education.schools(EducationLevel.BASIC), Education.schools(EducationLevel.MIDDLE), Education.schools(EducationLevel.ADVANCED))",
                "print(Education.teachers(EducationLevel.BASIC), Education.teachers(EducationLevel.MIDDLE), Education.teachers(EducationLevel.ADVANCED))",
                "print(Education.students(EducationLevel.BASIC), Education.students(EducationLevel.MIDDLE), Education.students(EducationLevel.ADVANCED))")
            .ShouldSucceedPrinting("40 30 20 10 75.5 4 9 7 900", "1 2 1", "3 4 2", "5 6 1");
    }

    /// <summary>Contract: the read-only values of EducationState follow the set ones (B4).</summary>
    [Theory]
    [InlineData(0, 0, 0, 0, 0, 0, 0, 0, 0)]
    [InlineData(1, 0, 0, 3, 0, 0, 1, 3, 300)]
    [InlineData(2, 1, 3, 1, 2, 5, 6, 8, 800)]
    [InlineData(0, 0, 0, 2, 0, 0, 0, 2, 200)]
    public void AC3_Contract_the_live_values_of_EducationState(int basic, int high, int universities, int basicTeachers, int middleTeachers, int advancedTeachers, int buildings, int staff, double cost)
    {
        var city = EducationScript.City(basicSchools: basic, highSchools: high, universities: universities,
            basicTeachers: basicTeachers, middleTeachers: middleTeachers, advancedTeachers: advancedTeachers);
        var education = city.Education;

        Assert.Equal(
            $"building_count {buildings} staff_count {staff} operational_cost {cost}",
            $"building_count {EducationScript.Safe(() => education.BuildingCount)} staff_count {EducationScript.Safe(() => education.StaffCount)} operational_cost {EducationScript.Safe(() => education.OperationalCost)}");
    }

    [Fact]
    public void AC3_assigning_uneducated_is_a_runtime_error_naming_it_read_only()
    {
        var city = EducationScript.City(budget: 1000);
        var outcome = EducationScript.Run(city, "AC-3 uneducated = 5", "Education.uneducated = 5")
            .ShouldFail(ScriptErrorKind.Runtime, line: EducationScript.Line(1), messageContains: ["uneducated", "read-only"], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(0, city.Education.Uneducated);
    }

    /// <summary>B4: "read-only like every module variable", every one of the ten.</summary>
    [Theory]
    [InlineData("education_level")]
    [InlineData("basic_educated")]
    [InlineData("middle_educated")]
    [InlineData("advanced_educated")]
    [InlineData("capacity")]
    [InlineData("building_count")]
    [InlineData("staff_count")]
    [InlineData("graduates")]
    [InlineData("operational_cost")]
    public void AC3_B4_assigning_any_variable_is_a_runtime_error_naming_it_read_only(string name)
    {
        var line = $"Education.{name} = 1";
        var city = EducationScript.City(budget: 1000);
        var before = EducationScript.Values(city);

        EducationScript.Run(city, $"B4 {line}", line)
            .ShouldFail(ScriptErrorKind.Runtime, line: EducationScript.Line(1), messageContains: [name, "read-only"], prints: []);

        Assert.Equal(before, EducationScript.Values(city));
    }

    [Fact]
    public void AC3_without_import_Education_gives_the_same_error_as_Housing_without_its_import()
    {
        var housing = Script.Run(Script.Listing("print(Housing.building_count)"), City.Options(City.Make()), "043 AC-3 Housing");
        var education = Script.Run(Script.Listing("print(Education.building_count)"), City.Options(City.Make()), "043 AC-3 Education");

        Assert.False(housing.Result?.Success ?? true, "Setup: Housing without its import succeeded.");
        Assert.False(education.Result?.Success ?? true, "Education without its import succeeded.");
        var expected = housing.Result!.Error!;
        var actual = education.Result!.Error!;
        Assert.Equal(expected.Kind, actual.Kind);
        Assert.Equal(expected.Line, actual.Line);
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expected.Message.Replace("Housing", "Education", StringComparison.Ordinal), actual.Message);
    }

    /// <summary>Only meaningful once the module exists: with its import, the same kind of line reads the value.</summary>
    [Fact]
    public void AC3_with_import_Education_the_module_is_read()
        => Script.Run(Script.Listing("import Education", "print(Education.building_count)"), City.Options(City.Make()), "043 AC-3 with import")
            .ShouldSucceedPrinting("0");

    /// <summary>B6: the students are hidden lists, and ArrivalCount is hidden: no script variable reaches them.</summary>
    [Theory]
    [InlineData("basic_students")]
    [InlineData("students_list")]
    [InlineData("arrival_count")]
    public void AC3_B6_the_hidden_values_are_not_script_variables(string name)
    {
        var education = CityModules.All.SingleOrDefault(module => module.Name == "Education");
        Assert.True(education is not null, "CityModules.All has no module Education.");

        Assert.DoesNotContain(name, education.Variables);
        EducationScript.Run(EducationScript.City(), $"B6 {name}", $"print(Education.{name})")
            .ShouldFail(ScriptErrorKind.Runtime, line: EducationScript.Line(1), messageContains: [name]);
    }
}

/// <summary>Spec 043 AC-4 to AC-7: the methods and the city across runs.</summary>
public class EducationMethodsTests
{
    // ---- AC-4: arguments ----

    [Theory]
    [InlineData("Education.build_school(EducationLevel.NONE)", "build_school")]
    [InlineData("Education.build_school(\"basic\")", "build_school")]
    [InlineData("Education.hire_staff(TaxType.HOUSING)", "hire_staff")]
    [InlineData("Education.seats(1)", "seats")]
    public void AC4_a_wrong_level_is_a_runtime_error_naming_the_method_and_the_three_levels(string call, string method)
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1, budget: 10000);
        var before = EducationScript.Values(city);

        var outcome = EducationScript.Run(city, $"AC-4 {call}", $"print({call})")
            .ShouldFail(ScriptErrorKind.Runtime, line: EducationScript.Line(1), messageContains: [method, EducationScript.LevelOptions], prints: []);
        outcome.Verify(Project.ErrorFieldProblems(outcome));

        Assert.Equal(before, EducationScript.Values(city));
    }

    /// <summary>B5: "Every method takes one argument, a taught level": NONE and other values are the error for all nine.</summary>
    [Theory]
    [InlineData("build_school", "EducationLevel.NONE")]
    [InlineData("remove_school", "EducationLevel.NONE")]
    [InlineData("hire_staff", "EducationLevel.NONE")]
    [InlineData("fire_staff", "EducationLevel.NONE")]
    [InlineData("schools", "EducationLevel.NONE")]
    [InlineData("seats", "EducationLevel.NONE")]
    [InlineData("students", "EducationLevel.NONE")]
    [InlineData("teachers", "EducationLevel.NONE")]
    [InlineData("school_cost", "EducationLevel.NONE")]
    [InlineData("students", "null")]
    [InlineData("teachers", "true")]
    [InlineData("school_cost", "ZoneType.HOUSING")]
    [InlineData("remove_school", "\"EducationLevel.BASIC\"")]
    [InlineData("fire_staff", "2")]
    [InlineData("schools", "SurplusMode.SELL")]
    public void AC4_B5_any_argument_but_a_taught_level_is_a_runtime_error_for_every_method(string method, string argument)
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1, basicTeachers: 1, budget: 10000);
        var before = EducationScript.Values(city);

        EducationScript.Run(city, $"B5 {method}({argument})", $"print(Education.{method}({argument}))")
            .ShouldFail(ScriptErrorKind.Runtime, line: EducationScript.Line(1), messageContains: [method, EducationScript.LevelOptions], prints: []);

        Assert.Equal(before, EducationScript.Values(city));
    }

    /// <summary>
    /// "the error any module method gives for a wrong number of arguments" (D-031): the same program shape with
    /// Utilities.buy(amount), a method with one parameter, its names replaced.
    /// </summary>
    // Restated by spec 056 (A3, AC-7): build_school() is no longer the error of buy(); it names the optional cell. See
    // AC4_spec056_build_school_with_0_2_or_4_values_names_the_optional_cell below.
    [Theory]
    [InlineData("Education.students(EducationLevel.BASIC, 1)", "Utilities.buy(1, 2)")]
    [InlineData("Education.hire_staff(EducationLevel.BASIC, EducationLevel.BASIC)", "Utilities.buy(1, 1)")]
    [InlineData("Education.school_cost()", "Utilities.buy()")]
    public void AC4_a_wrong_number_of_arguments_gives_the_error_any_module_method_gives_and_changes_nothing(string call, string earlierCall)
    {
        var earlier = Script.Run(
            Script.Listing("import Utilities", "import Economy", earlierCall),
            City.Options(City.Make(city => { city.Economy.Budget = 10000; city.Economy.UtilityImportPrice = 1; })),
            $"043 AC-4 {earlierCall}");
        Assert.False(earlier.Result?.Success ?? true, $"Setup: {earlierCall} succeeded.");
        var expected = earlier.Result!.Error!;
        Assert.Equal(EducationScript.Line(1), expected.Line);
        Assert.Contains("'buy'", expected.Message, StringComparison.Ordinal);
        Assert.Contains("(amount)", expected.Message, StringComparison.Ordinal);
        var method = call[(call.IndexOf('.') + 1)..call.IndexOf('(')];
        var expectedMessage = expected.Message.Replace("'buy'", $"'{method}'", StringComparison.Ordinal).Replace("(amount)", "(level)", StringComparison.Ordinal);

        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1, budget: 10000);
        var before = EducationScript.Values(city);

        var outcome = EducationScript.Run(city, $"AC-4 {call}", call).ShouldFail(expected.Kind, line: expected.Line, prints: []);
        var actual = outcome.Result!.Error!;
        // The error points at the method name: Education is as long as Utilities.
        Assert.Equal(expected.Column, actual.Column);
        Assert.Equal(expectedMessage, actual.Message);

        Assert.Equal(before, EducationScript.Values(city));
    }

    /// <summary>Restated by spec 056 (A3, AC-7): "'build_school' takes 1 or 3 values (level, x?, z?)", and nothing changes.</summary>
    [Theory]
    [InlineData("Education.build_school()", 0)]
    [InlineData("Education.build_school(EducationLevel.BASIC, 3)", 2)]
    [InlineData("Education.build_school(EducationLevel.BASIC, 3, 4, 5)", 4)]
    public void AC4_spec056_build_school_with_0_2_or_4_values_names_the_optional_cell(string call, int given)
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1, budget: 10000);
        var before = EducationScript.Values(city);

        var outcome = EducationScript.Run(city, $"AC-4 {call}", call).ShouldFail(ScriptErrorKind.Runtime, line: EducationScript.Line(1), prints: []);
        Assert.Equal($"'build_school' takes 1 or 3 values (level, x?, z?), but it was given {given}.", outcome.Result!.Error!.Message);

        Assert.Equal(before, EducationScript.Values(city));
    }

    // ---- AC-5: build_school and remove_school ----

    [Fact]
    public void AC5_with_budget_10000_one_school_of_each_level_leaves_8000_5000_and_0()
    {
        var city = EducationScript.City(budget: 10000);
        EducationScript.Run(city, "AC-5",
                "print(Education.build_school(EducationLevel.BASIC))",
                "print(Education.schools(EducationLevel.BASIC), Education.building_count, Economy.budget)",
                "print(Education.build_school(EducationLevel.MIDDLE), Economy.budget)",
                "print(Education.build_school(EducationLevel.ADVANCED), Economy.budget, Education.building_count)")
            .ShouldSucceedPrinting("true", "1 1 8000", "true 5000", "true 0 3");

        Assert.Equal("1 1 1", $"{city.Education.BasicSchools} {city.Education.MiddleSchools} {city.Education.AdvancedSchools}");
        Assert.Equal(0, city.Economy.Budget);
    }

    [Fact]
    public void AC5_with_budget_0_build_school_returns_false_and_changes_nothing()
    {
        var city = EducationScript.City(basicSchools: 1, highSchools: 1, universities: 1);
        var before = EducationScript.Values(city);

        EducationScript.Run(city, "AC-5 budget 0", "print(Education.build_school(EducationLevel.BASIC), Education.building_count)")
            .ShouldSucceedPrinting("false 3");

        Assert.Equal(before, EducationScript.Values(city));
    }

    [Fact]
    public void AC5_remove_school_MIDDLE_returns_true_once_then_false_with_no_money_back()
    {
        var city = EducationScript.City(basicSchools: 1, highSchools: 1, universities: 1);
        EducationScript.Run(city, "AC-5 remove",
                "print(Education.remove_school(EducationLevel.MIDDLE))",
                "print(Education.schools(EducationLevel.MIDDLE), Economy.budget)",
                "print(Education.remove_school(EducationLevel.MIDDLE))")
            .ShouldSucceedPrinting("true", "0 0", "false");

        Assert.Equal("1 0 1", $"{city.Education.BasicSchools} {city.Education.MiddleSchools} {city.Education.AdvancedSchools}");
        Assert.Equal(0, city.Economy.Budget);
    }

    /// <summary>B5: "When Economy.budget ≥ school_cost(level)": exactly the cost is enough; one less is not.</summary>
    [Theory]
    [InlineData("EducationLevel.BASIC", 2000, "true 0")]
    [InlineData("EducationLevel.BASIC", 1999, "false 1999")]
    [InlineData("EducationLevel.MIDDLE", 3000, "true 0")]
    [InlineData("EducationLevel.MIDDLE", 2999.5, "false 2999.5")]
    [InlineData("EducationLevel.ADVANCED", 5000, "true 0")]
    [InlineData("EducationLevel.ADVANCED", 4999, "false 4999")]
    public void AC5_B5_the_budget_must_reach_the_school_cost(string level, double budget, string printed)
        => EducationScript.Run(EducationScript.City(budget: budget), $"B5 build {level} at {budget}", $"print(Education.build_school({level}), Economy.budget)")
            .ShouldSucceedPrinting(printed);

    /// <summary>B5: remove_school takes away only its own level; the teachers above the jobs left go at the next month step, not at once.</summary>
    [Fact]
    public void AC5_B5_remove_school_keeps_the_teachers_until_the_next_month_step()
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1, highSchools: 1, basicTeachers: 3, middleTeachers: 2);
        EducationScript.Run(city, "B5 remove keeps teachers",
                "print(Education.remove_school(EducationLevel.BASIC))",
                "print(Education.schools(EducationLevel.BASIC), Education.schools(EducationLevel.MIDDLE), Education.teachers(EducationLevel.BASIC), Education.staff_count)")
            .ShouldSucceedPrinting("true", "0 1 3 5");

        Assert.Equal(3, city.Education.BasicTeachers);
    }

    // ---- AC-6: hire_staff and fire_staff ----

    [Fact]
    public void AC6_with_10_people_and_one_school_hire_staff_returns_true_three_times_and_false_the_fourth()
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1);
        EducationScript.Run(city, "AC-6",
                "for i in range(0, 4):",
                "    print(Education.hire_staff(EducationLevel.BASIC))",
                "print(Education.teachers(EducationLevel.BASIC), Education.staff_count, Education.seats(EducationLevel.BASIC), Education.operational_cost)",
                "print(Education.hire_staff(EducationLevel.MIDDLE))")
            .ShouldSucceedPrinting("true", "true", "true", "false", "3 3 30 300", "false");

        Assert.Equal("3 0 0", $"{city.Education.BasicTeachers} {city.Education.MiddleTeachers} {city.Education.AdvancedTeachers}");
    }

    [Fact]
    public void AC6_after_one_fire_staff_2_teachers_and_20_seats_and_fire_staff_MIDDLE_returns_false()
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1, basicTeachers: 3);
        EducationScript.Run(city, "AC-6 fire",
                "print(Education.fire_staff(EducationLevel.BASIC))",
                "print(Education.teachers(EducationLevel.BASIC), Education.seats(EducationLevel.BASIC))",
                "print(Education.fire_staff(EducationLevel.MIDDLE))")
            .ShouldSucceedPrinting("true", "2 20", "false");

        Assert.Equal("2 0 0", $"{city.Education.BasicTeachers} {city.Education.MiddleTeachers} {city.Education.AdvancedTeachers}");
    }

    /// <summary>AC-6: teachers count as employed (D1), so with 2 people hiring stops at 2, not at 3.</summary>
    [Fact]
    public void AC6_with_2_people_one_house_and_one_school_hire_staff_returns_true_twice_then_false()
    {
        var city = EducationScript.City(people: 2, houses: 1, basicSchools: 1);
        EducationScript.Run(city, "AC-6 two people",
                "for i in range(0, 3):",
                "    print(Education.hire_staff(EducationLevel.BASIC))")
            .ShouldSucceedPrinting("true", "true", "false");

        Assert.Equal(2, city.Education.BasicTeachers);
    }

    /// <summary>B5: hire_staff needs a free teacher job of that level: teachers &lt; schools x TeachersPerSchool; two schools give six.</summary>
    [Fact]
    public void AC6_B5_two_high_schools_give_six_middle_teacher_jobs()
    {
        var city = EducationScript.City(people: 20, houses: 4, highSchools: 2, basicSchools: 1);
        EducationScript.Run(city, "B5 two high schools",
                "for i in range(0, 7):",
                "    print(Education.hire_staff(EducationLevel.MIDDLE))",
                "print(Education.teachers(EducationLevel.MIDDLE), Education.teachers(EducationLevel.BASIC))")
            .ShouldSucceedPrinting("true", "true", "true", "true", "true", "true", "false", "6 0");
    }

    /// <summary>
    /// D1: the other workers count as employed when teachers are hired: 6 people, 2 health staff and 2 firefighters leave 2.
    /// Changed by spec 061 (B1): 7 people, 1 of them a child, so the 4 workers still leave 2 adults free.
    /// </summary>
    [Fact]
    public void AC6_D1_health_staff_officers_and_firefighters_count_as_employed_when_teachers_are_hired()
    {
        var city = EducationScript.City(people: 7, houses: 2, basicSchools: 1, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 1;
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 1;
            city.Emergency.BuildingCount = 1;
            city.Emergency.StaffCount = 2;
        });
        EducationScript.Run(city, "D1 other workers",
                "for i in range(0, 3):",
                "    print(Education.hire_staff(EducationLevel.BASIC))")
            .ShouldSucceedPrinting("true", "true", "false");

        Assert.Equal(2, city.Education.BasicTeachers);
    }

    /// <summary>D1: "Health's, Security's and Emergency's hire_staff() read the shared unemployed term, so teachers are not available to them."</summary>
    [Fact]
    public void AC6_D1_Health_Security_and_Emergency_hire_staff_count_teachers_as_employed()
    {
        var city = EducationScript.City(people: 3, houses: 1, basicSchools: 1, highSchools: 1, basicTeachers: 2, middleTeachers: 1, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Security.BuildingCount = 1;
            city.Emergency.BuildingCount = 1;
        });
        Script.Run(Script.Listing("import Health", "import Security", "import Emergency", "print(Health.hire_staff(), Security.hire_staff(), Emergency.hire_staff())"),
                City.Options(city), "043 D1 other modules")
            .ShouldSucceedPrinting("false false false");

        Assert.Equal("0 0 0", $"{city.Health.StaffCount} {city.Security.StaffCount} {city.Emergency.StaffCount}");
    }

    /// <summary>A4 and D1: prisoners count in the people but cannot work (spec 040 C1): 3 people, 1 of them in prison, leave 2.</summary>
    [Fact]
    public void AC6_D1_prisoners_are_not_hired_as_teachers()
    {
        var city = EducationScript.City(people: 3, houses: 1, basicSchools: 1, more: city => city.Security.Inmates.Add(new Prisoner(5)));
        EducationScript.Run(city, "D1 prisoners",
                "for i in range(0, 3):",
                "    print(Education.hire_staff(EducationLevel.BASIC))")
            .ShouldSucceedPrinting("true", "true", "false");
    }

    /// <summary>B5: hiring and firing change only that level's teachers, and teachers work at their own level's schools only.</summary>
    [Fact]
    public void AC6_B5_each_level_has_its_own_teachers()
    {
        var city = EducationScript.City(people: 20, houses: 4, basicSchools: 1, highSchools: 1, universities: 1, basicTeachers: 3);
        EducationScript.Run(city, "B5 levels apart",
                "print(Education.hire_staff(EducationLevel.BASIC), Education.hire_staff(EducationLevel.ADVANCED), Education.fire_staff(EducationLevel.MIDDLE))",
                "print(Education.teachers(EducationLevel.BASIC), Education.teachers(EducationLevel.MIDDLE), Education.teachers(EducationLevel.ADVANCED), Education.staff_count)",
                "print(Education.seats(EducationLevel.BASIC), Education.seats(EducationLevel.MIDDLE), Education.seats(EducationLevel.ADVANCED))")
            .ShouldSucceedPrinting("false true false", "3 0 1 4", "30 0 10");
    }

    /// <summary>B5: "Never automatic": a month step with a school and people out of work hires no teacher.</summary>
    [Fact]
    public void AC6_B5_teachers_are_never_hired_automatically()
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1);

        new CitySimulation(new SeededRandom(43)).Step(Utility.OrderConsumption(city));

        Assert.Equal("0 0 0", $"{city.Education.BasicTeachers} {city.Education.MiddleTeachers} {city.Education.AdvancedTeachers}");
        Assert.Equal("0 10", $"{EducationScript.Reads(city, "staff_count")} {EducationScript.Reads(city, "uneducated")}");
    }

    // ---- AC-7: the city across runs ----

    [Fact]
    public void AC7_a_second_run_on_the_same_city_sees_the_school_of_the_first()
    {
        var city = EducationScript.City(budget: 5000);
        EducationScript.Run(city, "AC-7 first run", "Education.build_school(EducationLevel.BASIC)").ShouldSucceed();

        Script.Run(Script.Listing("import Education", "print(Education.schools(EducationLevel.BASIC))"), City.Options(city), "043 AC-7 second run")
            .ShouldSucceedPrinting("1");
    }

    /// <summary>B6: the students belong to the city too: a second run reads the students the host set before the first.</summary>
    [Fact]
    public void AC7_B6_a_second_run_on_the_same_city_reads_the_same_students()
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1, basicTeachers: 3, more: city => city.Education.BasicStudents = EducationScript.Students(4, 2));
        EducationScript.Run(city, "B6 first run", "print(Education.students(EducationLevel.BASIC))").ShouldSucceedPrinting("4");

        Script.Run(Script.Listing("import Education", "print(Education.students(EducationLevel.BASIC), Education.teachers(EducationLevel.BASIC))"), City.Options(city), "043 B6 second run")
            .ShouldSucceedPrinting("4 3");
    }
}

/// <summary>Spec 043 AC-28 (descriptions and constants).</summary>
public class EducationDescriptionsAndTuningTests
{
    /// <summary>Table E5 of the spec, the module's rows. Member "" is the module itself.</summary>
    public static TheoryData<string, string> TableE5Module() => new()
    {
        { "", "The city's schools: basic at schools, middle at high schools, advanced at universities. Each takes months of study." },
        { "education_level", "The city's education level, from 0 (nobody has studied) to 100 (everyone has finished university)." },
        { "uneducated", "People with no education." },
        { "basic_educated", "People whose highest finished level is basic." },
        { "middle_educated", "People whose highest finished level is middle." },
        { "advanced_educated", "People who have finished university." },
        { "capacity", "How hard the schools work, as a percentage. It follows the utility supply." },
        { "building_count", "Number of schools of all levels." },
        { "staff_count", "Teachers employed in all schools." },
        { "graduates", "People who finished a level at the start of this month." },
        { "operational_cost", "What the schools cost each month: teachers' salaries plus their budget." }, // changed by spec 059 (D2)
        { "build_school", "Builds a school of the level, on grid cell (x, z) if given. Returns false if the cell is taken or money is short." }, // restated by spec 056 (D2)
        { "remove_school", "Removes one school of the given level. Returns false if there is none. Students who no longer fit lose their place." },
        { "hire_staff", "Hires a teacher for the given level when its schools have room and someone is unemployed. Returns false otherwise." },
        { "fire_staff", "Lets one teacher of the given level go. Returns false if there is none." },
        { "schools", "Number of schools of the given level." },
        { "seats", "How many students the teachers of the given level can take." },
        { "students", "People studying for the given level right now." },
        { "teachers", "Teachers of the given level." },
        { "school_cost", "What one school of the given level costs to build." },
    };

    /// <summary>Table E5 of the spec, the enum's rows. Member "" is the enum itself.</summary>
    public static TheoryData<string, string> TableE5Enum() => new()
    {
        { "", "The levels of education, from none to advanced." },
        { "NONE", "No education: where the founding people start, and half of all newcomers. No school teaches it." },
        { "BASIC", "Basic education, taught at schools." },
        { "MIDDLE", "Middle education, taught at high schools. Needs basic first." },
        { "ADVANCED", "Advanced education, taught at universities. Needs middle first." },
    };

    [Theory]
    [MemberData(nameof(TableE5Module))]
    public void AC28_CityModules_Describe_returns_exactly_the_text_of_table_E5_plain_and_at_most_120_characters(string member, string text)
    {
        var actual = member == "" ? CityModules.Describe("Education") : CityModules.Describe("Education", member);

        Assert.Equal(text, actual);
        Assert.True(actual.Length <= 120, $"Education.{member}: {actual.Length} characters; spec 009 allows 120.");
        Assert.False(actual.Contains('`') || actual.Contains('*') || actual.Contains('\n'), $"Education.{member} is not plain text: \"{actual}\".");
    }

    [Theory]
    [MemberData(nameof(TableE5Enum))]
    public void AC28_BuiltinEnums_Describe_returns_exactly_the_text_of_table_E5_plain_and_at_most_120_characters(string member, string text)
    {
        var actual = member == "" ? BuiltinEnums.Describe("EducationLevel") : BuiltinEnums.Describe("EducationLevel", member);

        Assert.Equal(text, actual);
        Assert.True(actual.Length <= 120, $"EducationLevel.{member}: {actual.Length} characters; spec 009 allows 120.");
        Assert.False(actual.Contains('`') || actual.Contains('*') || actual.Contains('\n'), $"EducationLevel.{member} is not plain text: \"{actual}\".");
    }

    /// <summary>Table F.</summary>
    public static TheoryData<string, double> TableF() => new()
    {
        { "BasicSchoolCost", 2000 },
        { "BasicSchoolUpkeep", 40 },
        { "HighSchoolCost", 3000 },
        { "HighSchoolUpkeep", 60 },
        { "UniversityCost", 5000 },
        { "UniversityUpkeep", 100 },
        { "UtilityPerBasicSchool", 4 },
        { "UtilityPerHighSchool", 5 },
        { "UtilityPerUniversity", 8 },
        { "TeachersPerSchool", 3 },
        { "StudentsPerTeacher", 10 },
        { "SchoolRadius", 5 },
        { "BasicStudyMonths", 3 },
        { "MiddleStudyMonths", 6 },
        { "AdvancedStudyMonths", 12 },
    };

    [Theory]
    [MemberData(nameof(TableF))]
    public void AC28_Tuning_has_the_constant_with_the_value_of_table_F(string name, double value)
        => Assert.Equal(value, Constant(name, value));

    /// <summary>Table F and D4 (D-126): "teachers earn ServiceSalary (100, from spec 040); there is no TeacherSalary".</summary>
    [Fact]
    public void AC28_D126_teachers_earn_ServiceSalary_100_and_there_is_no_TeacherSalary()
    {
        Assert.Null(typeof(Tuning).GetField("TeacherSalary", BindingFlags.Public | BindingFlags.Static));
        Assert.Equal(100, Constant("ServiceSalary", 100));
        // Only meaningful once Education exists: its constants are in Tuning.
        Assert.NotNull(typeof(Tuning).GetField("TeachersPerSchool", BindingFlags.Public | BindingFlags.Static));
    }

    /// <summary>
    /// Spec 043's out of scope was "ServiceType.EDUCATION or an education budget". Changed by spec 059 (A1): ServiceType gains
    /// EDUCATION, last, and Education gets a budget; the test is renamed after it.
    /// </summary>
    [Fact]
    public void AC28_ServiceType_EDUCATION_comes_with_spec_059_last_of_its_members()
    {
        // Only meaningful once Education exists.
        Assert.Contains(BuiltinEnums.All, info => info.Name == "EducationLevel");

        Assert.Equal("EDUCATION", BuiltinEnums.All.Single(info => info.Name == "ServiceType").Members[^1]);
    }

    private static double Constant(string name, double value)
    {
        var field = typeof(Tuning).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is not null, $"Tuning has no public static field {name} (spec 043 table F: {value}).");
        Assert.True(field!.IsLiteral && !field.IsInitOnly, $"Tuning.{name} is not a const field.");
        return Convert.ToDouble(field.GetRawConstantValue(), CultureInfo.InvariantCulture);
    }
}
