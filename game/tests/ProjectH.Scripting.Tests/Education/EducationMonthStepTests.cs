using System.Globalization;
using ProjectH.Scripting.API;
using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.Tests.Education;

/// <summary>
/// Spec 043 "Learning" (AC-8 to AC-17, AC-29, AC-30), "Money, utility and jobs" (AC-18 to AC-21) and the month-step rules
/// of sections C and D they rest on, on the public contract <see cref="CitySimulation"/>. "Step" is one CitySimulation.Step
/// with a random source that answers every draw with its lower limit (<see cref="LowestRandom"/>). "Enough utility" is
/// <see cref="Utility.OrderConsumption"/> (Utilities.Ordered = consumption, which counts UtilityPerBasicSchool 4,
/// UtilityPerHighSchool 5 and UtilityPerUniversity 8, D5) right before each Step. Every value not named is 0.
///
/// City E: 100 people, 20 houses, enough utility, and the host sets Population.Growth to 0 before every Step so that the
/// count stays 100 (<see cref="StepE"/>). Teachers and schools are set by the host (EducationState) unless a script is
/// named. students(level) is read as a script reads it (<see cref="EducationScript.Calls"/>); the variables through
/// CityModules.ReadText.
///
/// AC-21 ("With no school and no teacher, every existing month-step test gives its expected values") is the existing
/// month-step suites (Simulation/, Utilities/, Telecom/, Offices/, Security/, Emergency/), none of which changes. D6 ("nothing
/// outside Education reads the levels") is restated by spec 044: offices hire people at ADVANCED and only NONE and BASIC
/// commit crimes; the AC17_D6_ tests below follow it, and Education/EducationFeedsOfficesAndSecurityTests.cs is spec 044.
/// </summary>
public class EducationMonthStepTests
{
    private const double Tolerance = 0.001;

    /// <summary>
    /// Every draw gets its lower limit, except Q3's earthquake chance (restated by spec 049, its note for the qa-agent: the
    /// one draw from 1 to 100 these cities ask, after the health draws, is answered 100, so no earthquake is forecast).
    /// </summary>
    private sealed class LowestRandom : IRandomSource
    {
        // Changed by spec 057 (its note for the qa-agent): the chance fire draw of every emergency tick (1 to FireDrawMax,
        // 1,000,000) is answered with its upper limit, so no fire starts by chance and every expected value holds.
        public int Next(int minInclusive, int maxInclusive)
            => (minInclusive, maxInclusive) is (1, 100) or (1, 1_000_000) ? maxInclusive : minInclusive;
    }

    private static CityState Step(CityState city)
    {
        new CitySimulation(new LowestRandom()).Step(city);
        return city;
    }

    /// <summary>"Enough utility", then a Step.</summary>
    private static CityState StepWithEnoughUtility(CityState city) => Step(Utility.OrderConsumption(city));

    /// <summary>City E's Step: Population.Growth 0 set by the host, enough utility, then a Step.</summary>
    private static CityState StepE(CityState city)
    {
        city.Population.Growth = 0;
        return StepWithEnoughUtility(city);
    }

    /// <summary>City E's Steps 1 to <paramref name="count"/>, calling <paramref name="after"/> with the Step's number after each.</summary>
    private static void StepsE(CityState city, int count, Action<int>? after = null)
    {
        for (var step = 1; step <= count; step++)
        {
            StepE(city);
            after?.Invoke(step);
        }
    }

    /// <summary>City E: 100 people and 20 houses, with <paramref name="more"/> set by the host.</summary>
    private static CityState CityE(int basicSchools = 0, int highSchools = 0, int universities = 0, int basicTeachers = 0, int middleTeachers = 0,
        int advancedTeachers = 0, Action<CityState>? more = null)
        => EducationScript.City(people: 100, houses: 20, basicSchools: basicSchools, highSchools: highSchools, universities: universities,
            basicTeachers: basicTeachers, middleTeachers: middleTeachers, advancedTeachers: advancedTeachers, more: more);

    /// <summary>Collects every mismatch of one criterion and fails once, listing them all.</summary>
    private sealed class Expect(string when)
    {
        private readonly List<string> _problems = [];

        public Expect Number(string what, double actual, double expected)
        {
            if (!(Math.Abs(actual - expected) <= Tolerance))
            {
                _problems.Add($"{what}: expected {expected.ToString(CultureInfo.InvariantCulture)} (within {Tolerance}), got {actual.ToString(CultureInfo.InvariantCulture)}.");
            }

            return this;
        }

        public Expect Text(string what, string actual, string expected)
        {
            if (actual != expected)
            {
                _problems.Add($"{what}: expected \"{expected}\", got \"{actual}\".");
            }

            return this;
        }

        /// <summary>What a script reads: CityModules.ReadText(city, module, name).</summary>
        public Expect Reads(CityState city, string module, string name, string expected)
            => Text($"ReadText(\"{module}\", \"{name}\")", EducationScript.Safe(() => CityModules.ReadText(city, module, name)), expected);

        /// <summary>The four levels, NONE to ADVANCED, as scripts read them.</summary>
        public Expect Levels(CityState city, string expected) => Text("The levels NONE BASIC MIDDLE ADVANCED", EducationScript.Levels(city), expected);

        /// <summary>A script's print of Education.&lt;call&gt;.</summary>
        public Expect Calls(CityState city, string call, string expected) => Text($"Education.{call}", EducationScript.Calls(city, call), expected);

        public void Check() => Assert.True(_problems.Count == 0, $"{when}:\n  " + string.Join("\n  ", _problems));
    }

    // ---- AC-8: newcomers ----

    [Fact]
    public void AC8_city_E_with_no_school_has_100_uneducated_after_a_Step()
    {
        var city = CityE();

        StepE(city);

        new Expect("City E with no school, after a Step")
            .Levels(city, "100 0 0 0")
            .Reads(city, "Education", "education_level", "0")
            .Number("Population.Count", city.Population.Count, 100)
            .Check();
    }

    [Fact]
    public void AC8_ten_newcomers_to_90_people_with_45_and_45_make_the_levels_50_48_1_1()
    {
        var city = EducationScript.City(people: 90, houses: 20, more: city =>
        {
            city.Population.Growth = 10;
            city.Education.Uneducated = 45;
            city.Education.BasicEducated = 45;
        });

        StepWithEnoughUtility(city);

        new Expect("90 people, 20 houses, Growth 10, Uneducated 45 and BasicEducated 45 set by the host, after a Step")
            .Number("Population.Count", city.Population.Count, 100)
            .Levels(city, "50 48 1 1")
            .Number("Education.ArrivalCount", city.Education.ArrivalCount, 10)
            .Check();
    }

    // ---- AC-29: the cycle ----

    [Fact]
    public void AC29_seven_arrivals_make_4_2_1_0_and_five_more_make_6_4_1_1()
    {
        var city = EducationScript.City(houses: 2, more: city => city.Population.Growth = 7);

        StepWithEnoughUtility(city);

        new Expect("0 people, 2 houses, Growth 7, after a Step")
            .Number("Population.Count", city.Population.Count, 7)
            .Levels(city, "4 2 1 0")
            .Number("Education.ArrivalCount", city.Education.ArrivalCount, 7)
            .Check();

        city.Population.Growth = 5;
        city.Housing.BuildingCount = 4;
        StepWithEnoughUtility(city);

        new Expect("Then Growth 5 and 4 houses, after a second Step")
            .Number("Population.Count", city.Population.Count, 12)
            .Levels(city, "6 4 1 1")
            .Number("Education.ArrivalCount", city.Education.ArrivalCount, 12)
            .Check();
    }

    [Fact]
    public void AC29_city_E_keeps_100_0_0_0_after_any_number_of_Steps()
    {
        var city = CityE();

        StepsE(city, 6, step => new Expect($"City E, after Step {step}").Levels(city, "100 0 0 0").Check());
    }

    /// <summary>D-128: "Every 10 arrivals give 5, 3, 1 and 1": 20 arrivals in one month, from a city of nobody.</summary>
    [Fact]
    public void AC29_D128_every_ten_arrivals_give_5_3_1_1()
    {
        var city = EducationScript.City(houses: 4, more: city => city.Population.Growth = 20);

        StepWithEnoughUtility(city);

        new Expect("0 people, 4 houses, Growth 20, after a Step")
            .Number("Population.Count", city.Population.Count, 20)
            .Levels(city, "10 6 2 2")
            .Check();
    }

    /// <summary>
    /// C step 1: the arrivals take the cycle (at most the difference); "the rest of the difference joins uneducated". The
    /// host set 50 people and no level: 10 arrive, take the cycle, and the 50 others join NONE.
    /// </summary>
    [Fact]
    public void AC29_C1_the_people_above_the_levels_who_did_not_arrive_this_month_join_NONE()
    {
        var city = EducationScript.City(people: 50, houses: 20, more: city => city.Population.Growth = 10);

        StepWithEnoughUtility(city);

        new Expect("50 people and no level set, 20 houses, Growth 10, after a Step")
            .Number("Population.Count", city.Population.Count, 60)
            .Levels(city, "55 3 1 1")
            .Number("Education.ArrivalCount", city.Education.ArrivalCount, 10)
            .Check();
    }

    /// <summary>
    /// C step 1 (amended 2026-11-28): "arrivals in a month where count is not above total (possible only when the host has set
    /// the levels) take no level and do not move it". The host set 100 at NONE for 90 people; 10 arrive, count 100 is not
    /// above 100: nobody takes a level and ArrivalCount stays 0. The next month's 10 arrivals start the cycle from its start.
    /// </summary>
    [Fact]
    public void AC29_C1_arrivals_in_a_month_when_count_is_not_above_the_levels_take_no_level_and_do_not_move_the_cycle()
    {
        var city = EducationScript.City(people: 90, houses: 20, more: city =>
        {
            city.Population.Growth = 10;
            city.Education.Uneducated = 100;
        });

        StepWithEnoughUtility(city);

        new Expect("90 people, Uneducated 100 set by the host, Growth 10, after a Step")
            .Number("Population.Count", city.Population.Count, 100)
            .Levels(city, "100 0 0 0")
            .Number("Education.ArrivalCount", city.Education.ArrivalCount, 0)
            .Check();

        city.Population.Growth = 10;
        city.Housing.BuildingCount = 22;
        StepWithEnoughUtility(city);

        new Expect("Then Growth 10 and 22 houses, after a second Step")
            .Number("Population.Count", city.Population.Count, 110)
            .Levels(city, "105 3 1 1")
            .Number("Education.ArrivalCount", city.Education.ArrivalCount, 10)
            .Check();
    }

    /// <summary>
    /// C step 1: "at most the difference" take the cycle: the host set 95 at NONE for 90 people; 10 arrive, count 100 is 5
    /// above 95, so 5 take the cycle (NONE, BASIC, NONE, MIDDLE, NONE) and ArrivalCount is 5.
    /// </summary>
    [Fact]
    public void AC29_C1_only_as_many_arrivals_as_the_difference_take_the_cycle()
    {
        var city = EducationScript.City(people: 90, houses: 20, more: city =>
        {
            city.Population.Growth = 10;
            city.Education.Uneducated = 95;
        });

        StepWithEnoughUtility(city);

        new Expect("90 people, Uneducated 95 set by the host, Growth 10, after a Step")
            .Levels(city, "98 1 1 0")
            .Number("Education.ArrivalCount", city.Education.ArrivalCount, 5)
            .Check();
    }

    // ---- AC-9 to AC-14: learning ----

    [Fact]
    public void AC9_a_basic_course_takes_three_months()
    {
        var city = CityE(basicSchools: 1, basicTeachers: 3);

        StepsE(city, 3, step => new Expect($"City E with 1 school and 3 basic teachers, after Step {step}")
            .Calls(city, "students(EducationLevel.BASIC)", "30")
            .Levels(city, "100 0 0 0")
            .Reads(city, "Education", "graduates", "0")
            .Reads(city, "Population", "employment_rate", "3.75") // changed by spec 061 (B3): 3 teachers of the 80 adults (was 3)
            .Check());

        StepE(city);

        new Expect("City E with 1 school and 3 basic teachers, after Step 4")
            .Reads(city, "Education", "graduates", "30")
            .Reads(city, "Education", "basic_educated", "30")
            .Reads(city, "Education", "uneducated", "70")
            .Calls(city, "students(EducationLevel.BASIC)", "30")
            .Reads(city, "Education", "education_level", "10")
            .Check();
    }

    /// <summary>C step 4: "graduates is the number who graduated in this step": after Step 5 nobody did.</summary>
    [Fact]
    public void AC9_C4_graduates_is_0_again_the_step_after()
    {
        var city = CityE(basicSchools: 1, basicTeachers: 3);

        StepsE(city, 5);

        new Expect("City E with 1 school and 3 basic teachers, after Step 5")
            .Reads(city, "Education", "graduates", "0")
            .Levels(city, "70 30 0 0")
            .Check();
    }

    /// <summary>C step 5 and B6: new students join the end of the list with BasicStudyMonths (3) months to go; one less each Step.</summary>
    [Fact]
    public void AC9_C5_new_students_get_3_months_and_lose_one_at_each_step()
    {
        var city = CityE(basicSchools: 1, basicTeachers: 3);

        StepE(city);
        Assert.Equal("30 x 3", MonthsLeft(city.Education.BasicStudents));
        StepE(city);
        Assert.Equal("30 x 2", MonthsLeft(city.Education.BasicStudents));
    }

    [Fact]
    public void AC10_one_basic_teacher_gives_10_students()
    {
        var city = CityE(basicSchools: 1, basicTeachers: 1);

        StepE(city);

        new Expect("City E with 1 school and 1 basic teacher, after a Step")
            .Calls(city, "students(EducationLevel.BASIC)", "10")
            .Calls(city, "seats(EducationLevel.BASIC)", "10")
            .Check();
    }

    [Fact]
    public void AC11_a_high_school_in_a_city_with_nobody_at_BASIC_has_no_students()
    {
        var city = CityE(highSchools: 1, middleTeachers: 3);

        StepE(city);

        new Expect("City E with 1 high school and 3 middle teachers, after a Step")
            .Calls(city, "students(EducationLevel.MIDDLE)", "0")
            .Calls(city, "seats(EducationLevel.MIDDLE)", "30")
            .Levels(city, "100 0 0 0")
            .Check();
    }

    [Fact]
    public void AC11_with_20_at_BASIC_a_middle_course_takes_six_months()
    {
        var city = CityE(highSchools: 1, middleTeachers: 3, more: city =>
        {
            city.Education.Uneducated = 80;
            city.Education.BasicEducated = 20;
        });

        StepE(city);
        new Expect("City E with 1 high school, 3 middle teachers, 80 at NONE and 20 at BASIC, after Step 1")
            .Calls(city, "students(EducationLevel.MIDDLE)", "20")
            .Check();

        StepsE(city, 5);
        new Expect("After Step 6")
            .Reads(city, "Education", "middle_educated", "0")
            .Calls(city, "students(EducationLevel.MIDDLE)", "20")
            .Check();

        StepE(city);
        new Expect("After Step 7")
            .Reads(city, "Education", "middle_educated", "20")
            .Reads(city, "Education", "basic_educated", "0")
            .Reads(city, "Education", "graduates", "20")
            .Levels(city, "80 0 20 0")
            .Check();
    }

    [Fact]
    public void AC12_the_whole_path_from_NONE_to_ADVANCED_takes_21_months_after_the_first_enrolment()
    {
        // Restated by spec 068 (A3, A4): City E starts at budget 0 and pays its schools and teachers, so after some months its
        // budget ends below -5000 six months in a row and the city fails, standing still from then on. The budget plays no
        // part in learning, so this city starts with enough money to stay above the line for the 22 steps.
        var city = CityE(basicSchools: 1, highSchools: 1, universities: 1, basicTeachers: 3, middleTeachers: 3, advancedTeachers: 3,
            more: city => city.Economy.Budget = 1000000);

        StepsE(city, 4, step =>
        {
            if (step == 1)
            {
                new Expect("City E with one school of each level and 3 teachers each, after Step 1")
                    .Reads(city, "Utilities", "consumption", "37")
                    .Check();
            }
        });
        new Expect("After Step 4")
            .Reads(city, "Education", "basic_educated", "30")
            .Calls(city, "students(EducationLevel.MIDDLE)", "30")
            .Check();

        StepsE(city, 6);
        new Expect("After Step 10")
            .Reads(city, "Education", "middle_educated", "30")
            .Calls(city, "students(EducationLevel.ADVANCED)", "30")
            .Check();

        StepsE(city, 11);
        new Expect("After Step 21").Reads(city, "Education", "advanced_educated", "0").Check();

        StepE(city);
        new Expect("After Step 22").Reads(city, "Education", "advanced_educated", "30").Check();
    }

    [Fact]
    public void AC13_a_utility_shortage_slows_studies()
    {
        var city = CityE(basicSchools: 1, basicTeachers: 3, more: city => city.Utilities.SelfSupplied = true);

        StepE(city);
        new Expect("City E self-supplied with 1 school and 3 basic teachers, after Step 1 with enough utility")
            .Reads(city, "Utilities", "consumption", "24")
            .Calls(city, "students(EducationLevel.BASIC)", "30")
            .Check();

        city.Population.Growth = 0;
        city.Utilities.Ordered = 12;
        Step(city);
        new Expect("After Step 2 with Utilities.Ordered 12")
            .Reads(city, "Education", "capacity", "50")
            .Reads(city, "Utilities", "supply", "50")
            .Reads(city, "Utilities", "essential_supply", "100")
            .Check();

        StepE(city);
        StepE(city);
        new Expect("After Step 4 (Steps 3 and 4 with enough utility)")
            .Reads(city, "Education", "graduates", "15")
            .Reads(city, "Education", "basic_educated", "15")
            .Calls(city, "students(EducationLevel.BASIC)", "30")
            .Check();

        StepE(city);
        new Expect("After Step 5")
            .Reads(city, "Education", "graduates", "15")
            .Reads(city, "Education", "basic_educated", "30")
            .Check();
    }

    /// <summary>C step 4: in a shortage "the first floor(students x capacity / 100) students in enrolment order" progress.</summary>
    [Fact]
    public void AC13_C4_in_a_shortage_the_first_enrolled_make_progress()
    {
        var city = CityE(basicSchools: 1, basicTeachers: 3, more: city => city.Utilities.SelfSupplied = true);
        StepE(city);

        city.Population.Growth = 0;
        city.Utilities.Ordered = 12;
        Step(city);

        Assert.Equal("15 x 2, 15 x 3", MonthsLeft(city.Education.BasicStudents));
    }

    [Fact]
    public void AC14_after_firing_two_teachers_ten_students_stay()
    {
        var city = CityE(basicSchools: 1, basicTeachers: 3);
        StepE(city);
        Assert.Equal("30", EducationScript.Calls(city, "students(EducationLevel.BASIC)"));

        EducationScript.Run(city, "AC-14 fire two", "print(Education.fire_staff(EducationLevel.BASIC), Education.fire_staff(EducationLevel.BASIC))")
            .ShouldSucceedPrinting("true true");

        StepE(city);
        new Expect("City E after Step 1, two teachers let go, after Step 2")
            .Calls(city, "students(EducationLevel.BASIC)", "10")
            .Reads(city, "Education", "uneducated", "100")
            .Check();

        StepsE(city, 2);
        new Expect("After Step 4").Reads(city, "Education", "graduates", "10").Check();
    }

    [Fact]
    public void AC14_after_removing_the_school_its_teachers_and_students_go_at_the_next_Step()
    {
        var city = CityE(basicSchools: 1, basicTeachers: 3);
        StepE(city);

        EducationScript.Run(city, "AC-14 remove", "print(Education.remove_school(EducationLevel.BASIC))").ShouldSucceedPrinting("true");

        StepE(city);
        new Expect("City E after Step 1, the school removed, after Step 2")
            .Calls(city, "teachers(EducationLevel.BASIC)", "0")
            .Reads(city, "Education", "staff_count", "0")
            .Calls(city, "students(EducationLevel.BASIC)", "0")
            .Levels(city, "100 0 0 0")
            .Check();
    }

    /// <summary>C step 3: drop-outs above the seats leave "most recently enrolled first", keep their level and lose their progress.</summary>
    [Fact]
    public void AC14_C3_the_most_recently_enrolled_drop_out_first()
    {
        var city = CityE(basicSchools: 1, basicTeachers: 1, more: city =>
        {
            city.Education.Uneducated = 100;
            city.Education.BasicStudents = [.. EducationScript.Students(10, 2), .. EducationScript.Students(5, 3)];
        });

        StepE(city);

        new Expect("City E with 1 school, 1 teacher (10 seats) and 15 students (10 with 2 months, then 5 with 3), after a Step")
            .Text("MonthsLeft of the basic students", MonthsLeft(city.Education.BasicStudents), "10 x 1")
            .Levels(city, "100 0 0 0")
            .Check();
    }

    /// <summary>C step 3: students above the people of the level below leave too, most recently enrolled first.</summary>
    [Fact]
    public void AC14_C3_students_above_the_people_of_the_level_below_drop_out()
    {
        var city = CityE(highSchools: 1, middleTeachers: 3, more: city =>
        {
            city.Education.Uneducated = 95;
            city.Education.BasicEducated = 5;
            city.Education.MiddleStudents = [.. EducationScript.Students(4, 5), .. EducationScript.Students(4, 6)];
        });

        StepE(city);

        new Expect("City E with 1 high school, 3 middle teachers, 5 at BASIC and 8 middle students (4 with 5 months, then 4 with 6), after a Step")
            .Text("MonthsLeft of the middle students", MonthsLeft(city.Education.MiddleStudents), "4 x 4, 1 x 5")
            .Levels(city, "95 5 0 0")
            .Check();
    }

    // ---- AC-15, AC-16: people leaving ----

    [Fact]
    public void AC15_half_the_people_leave_in_proportion_and_six_students_drop_out()
    {
        var city = AC15City();

        Step(city);

        new Expect("AC-15's city (100 people at 50 30 15 5, 30 basic students, 1 school, 3 teachers) with 10 houses, after a Step")
            .Number("Population.Count", city.Population.Count, 50)
            .Levels(city, "24 15 8 3")
            .Calls(city, "students(EducationLevel.BASIC)", "24")
            .Text("MonthsLeft of the basic students", MonthsLeft(city.Education.BasicStudents), "24 x 2")
            .Check();
    }

    [Fact]
    public void AC16_with_no_people_left_every_level_and_the_students_are_0()
    {
        var city = AC15City();
        city.Housing.BuildingCount = 0;

        Step(city);

        new Expect("AC-15's city with 0 houses, after a Step")
            .Number("Population.Count", city.Population.Count, 0)
            .Levels(city, "0 0 0 0")
            .Calls(city, "students(EducationLevel.BASIC)", "0")
            .Reads(city, "Education", "education_level", "0")
            .Check();
    }

    /// <summary>
    /// C step 1: "the rest, one at a time, from the levels in order NONE, BASIC, MIDDLE, ADVANCED, skipping levels with
    /// nobody left": 3 people at 0 1 1 1 and 2 leave; floor(2 x 1 / 3) is 0 at every level, so BASIC and MIDDLE give one each.
    /// </summary>
    [Fact]
    public void AC16_C1_the_rest_leave_from_the_lowest_levels_skipping_empty_ones()
    {
        var city = EducationScript.City(people: 3, houses: 1, more: city =>
        {
            city.Population.Growth = -2;
            city.Education.BasicEducated = 1;
            city.Education.MiddleEducated = 1;
            city.Education.AdvancedEducated = 1;
        });

        StepWithEnoughUtility(city);

        new Expect("3 people at 0 1 1 1, Growth -2, after a Step")
            .Number("Population.Count", city.Population.Count, 1)
            .Levels(city, "0 0 0 1")
            .Check();
    }

    // ---- AC-17 and D6 (D6 restated by spec 044: offices and Security read the levels) ----

    /// <summary>
    /// Changed by spec 055 (B6): education now adds happiness, a tenth of the education level. Both cities start at happiness
    /// 50 (set by the host) with no need. The plain city rests at 50 (growth 5 + round(-4.5) = 0). With 30 at BASIC the level
    /// is 10, so education adds 1: target 51, happiness 50.5, 50.75, 50.875, then within HappinessSnap of 51 at the fourth Step,
    /// and growth 5 + round(-4.4) = 1 (no house place is free, so the count stays 100). Jobs and crime stay those of the plain city.
    /// Changed by spec 061 (B3): the rate is over the 80 adults, so both cities have 4 health staff (not 5) to keep employment
    /// at 5 % and the growths 0 and 1.
    /// </summary>
    [Fact]
    public void AC17_studying_changes_nothing_else_in_city_H_but_happiness_and_growth_changed_by_055()
    {
        var plain = CityH(city =>
        {
            city.Population.Happiness = 50;
            city.Health.StaffCount = 4;
        });
        var educated = CityH(city =>
        {
            city.Population.Happiness = 50;
            city.Health.StaffCount = 4;
            city.Education.Uneducated = 70;
            city.Education.BasicEducated = 30;
        });

        for (var step = 1; step <= 4; step++)
        {
            StepWithEnoughUtility(plain);
            StepWithEnoughUtility(educated);
        }

        new Expect("City H with Uneducated 70 and BasicEducated 30 set by the host, against City H with nothing set, after 4 Steps")
            .Number("Population.Happiness of the plain city", plain.Population.Happiness, 50)
            .Number("Population.Happiness (target 50 + 0.1 x 10)", educated.Population.Happiness, 51)
            .Number("Education.HappinessBonus", educated.Education.HappinessBonus, 1)
            .Number("Population.EmploymentRate", educated.Population.EmploymentRate, plain.Population.EmploymentRate)
            .Number("Population.Growth of the plain city", plain.Population.Growth, 0)
            .Number("Population.Growth", educated.Population.Growth, 1)
            .Number("Population.Count", educated.Population.Count, 100)
            .Number("Security.Crime", educated.Security.Crime, plain.Security.Crime)
            .Levels(educated, "70 30 0 0")
            .Check();
    }

    /// <summary>
    /// D6, restated by spec 044 (its note for the qa-agent): D6 ("nothing outside Education reads the levels") no longer
    /// holds; offices hire people at ADVANCED (spec 044 A1). City E with 2 offices and 50 at ADVANCED: 10, 20 and 30 office
    /// jobs after Steps 1, 2 and 3 (OfficeHiresPerBuilding 5 a building, OfficeJobsPerBuilding 15). Was: offices hire nobody.
    /// </summary>
    [Fact]
    public void AC17_D6_restated_by_044_offices_hire_people_with_advanced_education_10_20_30()
    {
        var city = CityE(more: city =>
        {
            city.Offices.BuildingCount = 2;
            city.Education.Uneducated = 20;
            city.Education.MiddleEducated = 30;
            city.Education.AdvancedEducated = 50;
        });

        var jobs = new[] { 10, 20, 30 };
        StepsE(city, 3, step => new Expect($"City E with 2 offices and 50 at ADVANCED, after Step {step}")
            .Number("Offices.Jobs", city.Offices.Jobs, jobs[step - 1])
            .Levels(city, "20 0 30 50")
            .Check());
    }

    /// <summary>
    /// D6, restated by spec 044 (its note for the qa-agent): the D6 city uses BASIC instead of MIDDLE and ADVANCED, since
    /// those now lower crime (spec 044 B1); people at NONE and BASIC commit crimes alike, so crime and arrests are the same
    /// with 10 at NONE and 90 at BASIC as with everyone at NONE, crime 50 set by the host so that patrols arrest people. Was:
    /// 0 20 30 50 against 100 at NONE.
    /// </summary>
    [Fact]
    public void AC17_D6_restated_by_044_crime_and_arrests_are_the_same_with_BASIC_as_with_everyone_at_NONE()
    {
        static CityState Police(Action<CityState> levels) => CityE(more: city =>
        {
            city.Security.BuildingCount = 1;
            city.Security.StaffCount = 6;
            city.Security.PrisonCount = 1;
            city.Security.Crime = 50; // so the patrols arrest people from the first Step
            levels(city);
        });

        var none = Police(city => city.Education.Uneducated = 100);
        var basic = Police(city =>
        {
            city.Education.Uneducated = 10;
            city.Education.BasicEducated = 90;
        });

        for (var step = 1; step <= 4; step++)
        {
            StepE(none);
            StepE(basic);
            new Expect($"City E with police, everyone at NONE against 10 at NONE and 90 at BASIC, after Step {step}")
                .Number("Security.Crime", basic.Security.Crime, none.Security.Crime)
                .Number("Security.Arrests", basic.Security.Arrests, none.Security.Arrests)
                .Number("Population.Count", basic.Population.Count, none.Population.Count)
                .Check();
        }

        Assert.True(none.Security.Crime > 0, $"Setup: crime is {none.Security.Crime} after 4 Steps; the comparison means nothing at 0.");
        Assert.True(none.Security.Prisoners > 0, "Setup: nobody was ever arrested; the comparison of arrests means nothing.");
        new Expect("After 4 Steps").Levels(basic, "10 90 0 0").Check();
    }

    // ---- AC-18 to AC-20: money, utility and jobs ----

    [Fact]
    public void AC18_schools_use_utility_and_cost_upkeep()
    {
        var city = EducationScript.City(houses: 20, basicSchools: 1, highSchools: 1, universities: 1, budget: 10000);

        Step(city);

        // Restated by spec 051 (AC-18, D-178): a bare CityState pays its utility cover at 15 a unit from its first Step:
        // 37 x 15 = 555 on top of the upkeep.
        new Expect("Budget 10000, 20 houses, nobody, one school of each level, nothing ordered, after a Step")
            .Number("Utilities.Consumption (20 + 4 + 5 + 8)", city.Utilities.Consumption, 37)
            .Number("Economy.MaintenanceCost (20 x 5 + 40 + 60 + 100)", city.Economy.MaintenanceCost, 300)
            .Number("Economy.Expenses (300 + 37 x 15)", city.Economy.Expenses, 855)
            .Number("Economy.Budget", city.Economy.Budget, 9145)
            .Check();
    }

    [Fact]
    public void AC19_teachers_are_paid_the_service_salary_and_count_as_employed()
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1, basicTeachers: 3);

        StepWithEnoughUtility(city);

        new Expect("10 people, 2 houses, 1 school and 3 basic teachers, enough utility (6), after a Step")
            .Number("Utilities.Consumption", city.Utilities.Consumption, 6)
            .Reads(city, "Education", "operational_cost", "300")
            .Number("Economy.Expenses (2 x 5 + 40 + 300)", city.Economy.Expenses, 350)
            .Number("Population.EmploymentRate (changed by spec 061, B3: 3 of the 8 adults; was 30)", city.Population.EmploymentRate, 37.5)
            .Check();
    }

    /// <summary>D4: "Teachers' pay is in the housing tax base like other employed people": 3 teachers at Salary 100, tax 10 %.</summary>
    [Fact]
    public void AC19_D4_teachers_pay_is_in_the_housing_tax_base()
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1, basicTeachers: 3, more: city => city.Economy.HousingTaxRate = 10);

        StepWithEnoughUtility(city);

        new Expect("10 people, 3 basic teachers, housing tax 10, after a Step")
            .Number("Economy.TaxRevenue (10 % of 3 x 100)", city.Economy.TaxRevenue, 30)
            .Number("Economy.Income", city.Economy.Income, 30)
            .Check();
    }

    /// <summary>D4: each level's upkeep, and every teacher of every level at ServiceSalary.</summary>
    [Fact]
    public void AC19_D4_every_level_pays_its_upkeep_and_its_teachers()
    {
        var city = EducationScript.City(people: 30, houses: 6, basicSchools: 2, highSchools: 1, universities: 2, basicTeachers: 4, middleTeachers: 1, advancedTeachers: 2);

        StepWithEnoughUtility(city);

        new Expect("30 people, 6 houses, 2 schools, 1 high school, 2 universities, 7 teachers, after a Step")
            .Number("Utilities.Consumption (6 + 2 x 4 + 5 + 2 x 8)", city.Utilities.Consumption, 35)
            .Number("Economy.MaintenanceCost (6 x 5 + 2 x 40 + 60 + 2 x 100)", city.Economy.MaintenanceCost, 370)
            .Number("Economy.Expenses (370 + 7 x 100)", city.Economy.Expenses, 1070)
            .Reads(city, "Education", "staff_count", "7")
            .Check();
    }

    [Fact]
    public void AC20_when_people_leave_firefighters_go_before_teachers()
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1, basicTeachers: 3, more: city =>
        {
            city.Emergency.BuildingCount = 1;
            city.Emergency.StaffCount = 3;
        });
        city.Housing.BuildingCount = 1;

        Step(city);

        new Expect("10 people, 1 fire station with 3 firefighters, 1 school with 3 basic teachers, Housing.BuildingCount 1, after a Step")
            .Number("Population.Count", city.Population.Count, 5)
            .Number("Emergency.StaffCount (changed by spec 061, B2: 1 of the 5 is a child, so 4 adults; was 2)", city.Emergency.StaffCount, 1)
            .Calls(city, "teachers(EducationLevel.BASIC)", "3")
            .Check();
    }

    [Fact]
    public void AC20_basic_teachers_go_before_middle_teachers()
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1, highSchools: 1, basicTeachers: 3, middleTeachers: 3);
        city.Housing.BuildingCount = 1;

        Step(city);

        new Expect("10 people, 1 school and 1 high school with 3 teachers each, Housing.BuildingCount 1, after a Step")
            .Number("Population.Count", city.Population.Count, 5)
            .Calls(city, "teachers(EducationLevel.BASIC)", "1") // changed by spec 061 (B2): 4 adults of the 5 (was 2)
            .Calls(city, "teachers(EducationLevel.MIDDLE)", "3")
            .Check();
    }

    /// <summary>
    /// D2: "teachers (basic, then middle, then advanced)": with 4 too many, basic loses 3 and middle 1, advanced none.
    /// Changed by spec 061 (B2): 1 of the 5 people left is a child, so 5 too many: basic loses 3 and middle 2, advanced none.
    /// </summary>
    [Fact]
    public void AC20_D2_teachers_go_basic_then_middle_then_advanced()
    {
        var city = EducationScript.City(people: 10, houses: 2, basicSchools: 1, highSchools: 1, universities: 1, basicTeachers: 3, middleTeachers: 3, advancedTeachers: 3);
        city.Housing.BuildingCount = 1;

        Step(city);

        new Expect("10 people, 9 teachers, Housing.BuildingCount 1 (5 people), after a Step")
            .Number("Population.Count", city.Population.Count, 5)
            .Text("Teachers BASIC MIDDLE ADVANCED", $"{city.Education.BasicTeachers} {city.Education.MiddleTeachers} {city.Education.AdvancedTeachers}", "0 1 3")
            .Check();
    }

    /// <summary>C step 2: "teachers above schools x TeachersPerSchool leave", at each level, at the month step.</summary>
    [Fact]
    public void AC20_C2_teachers_above_their_schools_jobs_leave_at_the_Step()
    {
        var city = CityE(basicSchools: 1, universities: 2, basicTeachers: 5, advancedTeachers: 7, middleTeachers: 2);

        StepE(city);

        Assert.Equal("3 0 6", $"{city.Education.BasicTeachers} {city.Education.MiddleTeachers} {city.Education.AdvancedTeachers}");
    }

    // ---- D3: capacity follows the supply ----

    /// <summary>D3 (D-114): schools follow supply, not essential_supply: with a hospital served first, the schools get nothing.</summary>
    [Fact]
    public void AC13_D3_capacity_follows_the_supply_not_the_essential_supply()
    {
        var city = EducationScript.City(houses: 20, basicSchools: 1, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Utilities.SelfSupplied = true;
            city.Utilities.Ordered = 10;
        });

        Step(city);

        new Expect("Self-supplied, 20 houses, 1 hospital, 1 school, Ordered 10, after a Step")
            .Number("Utilities.Consumption (20 + 10 + 4)", city.Utilities.Consumption, 34)
            .Number("Utilities.EssentialSupply", city.Utilities.EssentialSupply, 100)
            .Number("Utilities.Supply", city.Utilities.Supply, 0)
            .Number("Health.Capacity", city.Health.Capacity, 100)
            .Number("Education.Capacity", city.Education.Capacity, 0)
            .Check();
    }

    // ---- B4, C step 6: education_level ----

    /// <summary>B4: education_level = 100 x (basic + 2 x middle + 3 x advanced) / (3 x count), not rounded.</summary>
    [Fact]
    public void AC9_B4_education_level_is_worked_out_at_the_Step_and_not_rounded()
    {
        var city = EducationScript.City(people: 3, houses: 1, more: city =>
        {
            city.Education.Uneducated = 2;
            city.Education.BasicEducated = 1;
        });

        StepWithEnoughUtility(city);

        new Expect("3 people at 2 1 0 0, after a Step")
            .Number("Population.Count", city.Population.Count, 3)
            .Number("EducationLevelIndex (100 / 9)", EducationLevelIndex(city), 100.0 / 9)
            .Number("education_level as a script reads it", ReadNumber(city, "education_level"), 100.0 / 9)
            .Check();
    }

    [Fact]
    public void AC9_B4_education_level_of_a_city_at_25()
    {
        var city = CityE(more: city =>
        {
            city.Education.Uneducated = 50;
            city.Education.BasicEducated = 30;
            city.Education.MiddleEducated = 15;
            city.Education.AdvancedEducated = 5;
        });

        StepE(city);

        new Expect("City E at 50 30 15 5, after a Step")
            .Reads(city, "Education", "education_level", "25")
            .Number("EducationLevelIndex", EducationLevelIndex(city), 25)
            .Check();
    }

    // ---- AC-30: reach ----

    [Fact]
    public void AC30_with_81_houses_the_school_reaches_32_and_has_11_seats()
    {
        var city = EducationScript.City(houses: 81, basicSchools: 1, basicTeachers: 3);

        new Expect("81 houses, 1 school and 3 basic teachers, no Step")
            .Calls(city, "seats(EducationLevel.BASIC)", "11")
            .Check();
        Assert.Equal(11, SafeSeats(city, EducationLevel.Basic));
    }

    [Fact]
    public void AC30_with_20_houses_the_school_reaches_all_and_has_30_seats()
    {
        var city = EducationScript.City(houses: 20, basicSchools: 1, basicTeachers: 3);

        new Expect("20 houses, 1 school and 3 basic teachers, no Step").Calls(city, "seats(EducationLevel.BASIC)", "30").Check();
        Assert.Equal(30, SafeSeats(city, EducationLevel.Basic));
    }

    /// <summary>B3, D-131: "the share is 1 while no house is placed".</summary>
    [Fact]
    public void AC30_B3_with_no_house_the_share_is_1()
    {
        var city = EducationScript.City(basicSchools: 1, basicTeachers: 2);

        new Expect("No house, 1 school and 2 basic teachers").Calls(city, "seats(EducationLevel.BASIC)", "20").Check();
    }

    /// <summary>
    /// B3: "Teachers fill a level's schools in the order they were placed, TeachersPerSchool each" and seats is the floor of
    /// the sum. With 60 houses on the first 60 cells, the first school stands on (3, 3) and the second on (-2, -4), and they
    /// reach different numbers of houses (31 and 29 today); 4 teachers are 3 at the first and 1 at the second. The houses
    /// each school reaches are counted here from the grid by the rule of spec 056 (the distance between cell centres at most
    /// SchoolRadius). Filled the other way round, or floored school by school, the seats would be fewer.
    /// </summary>
    [Fact]
    public void AC30_B3_teachers_fill_the_schools_in_the_order_they_were_placed_and_the_sum_is_floored()
    {
        var city = EducationScript.City(houses: 60, basicSchools: 2, basicTeachers: 4);
        city.Grid.Sync(city);
        var schools = city.Grid.Buildings.Where(building => building.Type == BuildingType.School).Select(building => building.Cell).ToArray();
        Assert.True(schools.Length == 2, $"Setup: {schools.Length} schools on the grid, expected 2.");
        var first = HousesWithin(city.Grid, schools[0]);
        var second = HousesWithin(city.Grid, schools[1]);
        var expected = (int)Math.Floor((3.0 * 10 * first + 1.0 * 10 * second) / 60);
        var reversed = (int)Math.Floor((1.0 * 10 * first + 3.0 * 10 * second) / 60);
        var schoolBySchool = (int)Math.Floor(3.0 * 10 * first / 60) + (int)Math.Floor(1.0 * 10 * second / 60);
        Assert.True(expected != reversed && expected != schoolBySchool,
            $"Setup: the schools reach {first} and {second} houses; the seats would not show the order or the floor ({expected}, {reversed}, {schoolBySchool}).");

        new Expect($"60 houses, 2 schools (reaching {first} and {second}), 4 basic teachers")
            .Calls(city, "seats(EducationLevel.BASIC)", expected.ToString(CultureInfo.InvariantCulture))
            .Check();
    }

    /// <summary>B3 (amended 2026-11-28): "A school not placed on the grid (no free cell left) reaches no house: its share is 0"; its teachers stay, are paid and count as employed.</summary>
    [Fact]
    public void AC30_B3_a_school_with_no_free_cell_has_no_seats_but_keeps_its_teachers()
    {
        var cells = CityGrid.DefaultSize * CityGrid.DefaultSize;
        var city = EducationScript.City(people: 100, houses: cells, basicSchools: 1, basicTeachers: 3);

        new Expect($"{cells} houses filling the grid, 1 school and 3 basic teachers")
            .Calls(city, "seats(EducationLevel.BASIC)", "0")
            .Check();
        Assert.Equal(1, city.Grid.UnplacedCount(BuildingType.School));

        StepWithEnoughUtility(city);

        new Expect("The same city after a Step")
            .Calls(city, "students(EducationLevel.BASIC)", "0")
            .Calls(city, "teachers(EducationLevel.BASIC)", "3")
            .Reads(city, "Education", "operational_cost", "300")
            .Number("Population.EmploymentRate (changed by spec 061, B3: 3 of the 80 adults; was 3)", city.Population.EmploymentRate, 3.75)
            .Check();
    }

    /// <summary>B3, item D: "seats() and item D bring the grid up to date first": houses added since the last sync count.</summary>
    [Fact]
    public void AC30_B3_item_D_counts_the_houses_as_they_are_at_the_Step()
    {
        var city = EducationScript.City(people: 100, houses: 20, basicSchools: 1, basicTeachers: 3);
        city.Grid.Sync(city);
        city.Housing.BuildingCount = 81;
        city.Education.Uneducated = 100;
        city.Population.Growth = 0;

        StepWithEnoughUtility(city);

        new Expect("A school on (1, 2) among 20 houses, then 81 houses, after a Step")
            .Calls(city, "students(EducationLevel.BASIC)", Calls81(city))
            .Check();
    }

    /// <summary>Contract: EducationState.Seats(level) follows the same rule, on a grid the host synced.</summary>
    [Fact]
    public void AC30_Contract_EducationState_Seats_on_a_synced_grid()
    {
        var city = EducationScript.City(houses: 20, basicSchools: 1, highSchools: 1, universities: 1, basicTeachers: 3, middleTeachers: 2, advancedTeachers: 1);
        city.Grid.Sync(city);

        Assert.Equal(
            "30 20 10",
            $"{SafeSeats(city, EducationLevel.Basic)} {SafeSeats(city, EducationLevel.Middle)} {SafeSeats(city, EducationLevel.Advanced)}");
    }

    /// <summary>
    /// Added at VERIFY. B3: "Teachers fill a level's schools in the order they were placed, TeachersPerSchool each", so
    /// teachers set by the host above the schools' jobs add no seat: 1 school and 5 basic teachers give 30 seats, not 50.
    /// </summary>
    [Fact]
    public void AC30_B3_teachers_above_the_schools_jobs_give_no_seat()
    {
        var city = EducationScript.City(houses: 20, basicSchools: 1, basicTeachers: 5);

        new Expect("20 houses, 1 school and 5 basic teachers set by the host, no Step")
            .Calls(city, "seats(EducationLevel.BASIC)", "30")
            .Check();
    }

    /// <summary>
    /// Added at VERIFY. C steps 2 and 3 in order: the teachers above the jobs leave first, then students above the seats
    /// left drop out. City E with 1 school, 5 basic teachers and 50 basic students (2 months to go) set by the host: after
    /// a Step 3 teachers and 30 students remain (step 4 then moves the first 30 to 1 month left; nobody graduates).
    /// </summary>
    [Fact]
    public void AC14_C2_C3_students_above_the_seats_left_by_the_teachers_jobs_drop_out()
    {
        var city = CityE(basicSchools: 1, basicTeachers: 5, more: city =>
        {
            city.Education.Uneducated = 100;
            city.Education.BasicStudents = EducationScript.Students(50, 2);
        });

        StepE(city);

        Assert.Equal(
            "3 30 0 1",
            $"{city.Education.BasicTeachers} {city.Education.BasicStudents.Count} {city.Education.Graduates} "
            + $"{city.Education.BasicStudents.Max(student => student.MonthsLeft)}");
    }

    // ---- Helpers ----

    /// <summary>
    /// City H of spec 040: 100 people, 20 houses, 1 hospital with 5 staff, enough utility (each Step), draws 1, with
    /// <paramref name="more"/> set by the host.
    /// </summary>
    private static CityState CityH(Action<CityState>? more = null)
        => EducationScript.City(people: 100, houses: 20, more: city =>
        {
            city.Health.BuildingCount = 1;
            city.Health.StaffCount = 5;
            more?.Invoke(city);
        });

    /// <summary>
    /// AC-15's city: 100 people, 20 houses, the host setting the levels 50 30 15 5, 1 school with 3 basic teachers and 30
    /// basic students with 3 months to go, then Housing.BuildingCount 10 and Population.Growth 0.
    /// </summary>
    private static CityState AC15City()
        => EducationScript.City(people: 100, houses: 20, basicSchools: 1, basicTeachers: 3, more: city =>
        {
            city.Education.Uneducated = 50;
            city.Education.BasicEducated = 30;
            city.Education.MiddleEducated = 15;
            city.Education.AdvancedEducated = 5;
            city.Education.BasicStudents = EducationScript.Students(30, 3);
            city.Housing.BuildingCount = 10;
            city.Population.Growth = 0;
        });

    /// <summary>The students' months left, run-length: "15 x 2, 15 x 3"; "" for none.</summary>
    private static string MonthsLeft(IEnumerable<Student> students)
    {
        var runs = new List<(int Months, int Count)>();
        foreach (var student in students)
        {
            if (runs.Count > 0 && runs[^1].Months == student.MonthsLeft)
            {
                runs[^1] = (student.MonthsLeft, runs[^1].Count + 1);
            }
            else
            {
                runs.Add((student.MonthsLeft, 1));
            }
        }

        return string.Join(", ", runs.Select(run => $"{run.Count} x {run.Months}"));
    }

    private static double EducationLevelIndex(CityState city)
    {
        try
        {
            return city.Education.EducationLevelIndex;
        }
        catch (NotImplementedException)
        {
            return double.NaN;
        }
    }

    private static int SafeSeats(CityState city, EducationLevel level)
    {
        try
        {
            return city.Education.Seats(level);
        }
        catch (NotImplementedException)
        {
            return -1;
        }
    }

    private static double ReadNumber(CityState city, string name)
        => double.TryParse(EducationScript.Reads(city, name), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : double.NaN;

    /// <summary>The houses whose cell centre is within SchoolRadius of <paramref name="cell"/>'s (spec 056's circle, Telecom's).</summary>
    private static int HousesWithin(CityGrid grid, GridCell cell)
        => grid.Buildings.Count(building => building.Type == BuildingType.Housing
            && Square(building.Cell.X - cell.X) + Square(building.Cell.Z - cell.Z) <= EducationScript.SchoolRadius * EducationScript.SchoolRadius);

    private static int Square(int value) => value * value;

    /// <summary>
    /// The students a school on (1, 2) with 3 teachers takes at its first Step among the first 81 cells' houses:
    /// floor(30 x reached / 81), the houses counted from the grid as it is after the Step.
    /// </summary>
    private static string Calls81(CityState city)
    {
        var school = city.Grid.Buildings.Where(building => building.Type == BuildingType.School).Select(building => building.Cell).ToArray();
        Assert.True(school.SequenceEqual([new GridCell(1, 2)]), "Setup: the school does not stand on (1, 2) after the Step.");
        var houses = city.Grid.Buildings.Count(building => building.Type == BuildingType.Housing);
        Assert.Equal(81, houses);
        var reached = HousesWithin(city.Grid, new GridCell(1, 2));
        Assert.True(reached < 81, $"Setup: the school on (1, 2) reaches all {reached} houses, so the test would not show the sync.");
        return ((int)Math.Floor(30.0 * reached / 81)).ToString(CultureInfo.InvariantCulture);
    }
}
