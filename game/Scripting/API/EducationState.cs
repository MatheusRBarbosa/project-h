using ProjectH.Scripting.Simulation;
using ProjectH.Scripting.World;

namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 043: the city's schools (basic schools, high schools, universities), their teachers, the people at each education
/// level and the hidden lists of students. The script methods of the Education module and the month step (M0, item D, M4,
/// M7, E) change it. new CityState(): every value 0, no student.
/// The values the host sets are plain properties; the read-only ones are worked out from them on every read, except
/// EducationLevelIndex, which item D sets.
/// </summary>
public sealed class EducationState
{
    // Seats read the city's grid (the houses each school reaches, B3).
    private readonly CityState _city;

    internal EducationState(CityState city)
    {
        _city = city;
    }

    /// <summary>How hard the schools work: Capacity x Utilities.supply / 100 (M0).</summary>
    public double Capacity { get; set; }

    /// <summary>People at NONE.</summary>
    public int Uneducated { get; set; }

    /// <summary>People at BASIC.</summary>
    public int BasicEducated { get; set; }

    /// <summary>People at MIDDLE.</summary>
    public int MiddleEducated { get; set; }

    /// <summary>People at ADVANCED.</summary>
    public int AdvancedEducated { get; set; }

    /// <summary>People who finished a level at the last month step (item D step 4).</summary>
    public int Graduates { get; set; }

    /// <summary>Schools (teach BASIC).</summary>
    public int BasicSchools { get; set; }

    /// <summary>High schools (teach MIDDLE).</summary>
    public int MiddleSchools { get; set; }

    /// <summary>Universities (teach ADVANCED).</summary>
    public int AdvancedSchools { get; set; }

    public int BasicTeachers { get; set; }

    public int MiddleTeachers { get; set; }

    public int AdvancedTeachers { get; set; }

    /// <summary>B6: the people studying for BASIC, in enrolment order (first enrolled first). Hidden from scripts.</summary>
    public List<Student> BasicStudents { get; set; } = [];

    /// <summary>B6: the people studying for MIDDLE, in enrolment order. Hidden from scripts.</summary>
    public List<Student> MiddleStudents { get; set; } = [];

    /// <summary>B6: the people studying for ADVANCED, in enrolment order. Hidden from scripts.</summary>
    public List<Student> AdvancedStudents { get; set; } = [];

    /// <summary>C step 1 (D-128): arrivals that took a level from the 10-place cycle since launch. Hidden, not saved.</summary>
    public int ArrivalCount { get; set; }

    /// <summary>Schools of all three levels.</summary>
    public int BuildingCount => (int)Math.Clamp((long)BasicSchools + MiddleSchools + AdvancedSchools, 0, int.MaxValue);

    /// <summary>Teachers of all three levels.</summary>
    public int StaffCount => (int)Math.Clamp((long)BasicTeachers + MiddleTeachers + AdvancedTeachers, 0, int.MaxValue);

    /// <summary>Spec 059 A2: the extra money put into the schools each month (budget), 0 in a new CityState.</summary>
    public double Budget { get; set; }

    /// <summary>
    /// Spec 060 A3, A8: research centres standing (research_centres), set by the host and by build_research_centre and
    /// remove_research_centre; read as written. A count below 0 counts as 0 everywhere else.
    /// </summary>
    public int ResearchCentres { get; set; }

    /// <summary>
    /// Spec 060 A3, A4, A8: research_bonus, read live: ResearchBonus x capacity / 100 while one centre or more stands, else 0;
    /// capacity clamped to 0..100, a value that is not a number counting as 0. More centres add nothing.
    /// </summary>
    public double ResearchBonus => ResearchCentres <= 0 || double.IsNaN(Capacity)
        ? 0
        : Tuning.ResearchBonus * Math.Clamp(Capacity, 0, Tuning.Capacity) / Tuning.Capacity;

    /// <summary>Spec 059 A3: budget_bonus, read live from Budget and the buildings.</summary>
    public double BudgetBonus => ServiceBudget.Bonus(Budget, Math.Max(0L, BasicSchools) + Math.Max(0L, MiddleSchools) + Math.Max(0L, AdvancedSchools));

    /// <summary>Spec 059 A5: StaffCount x ServiceSalary + Budget.</summary>
    public double OperationalCost => StaffCount * Tuning.ServiceSalary + Budget;

    /// <summary>The city's education level, 0 to 100, as worked out at the last item D (C step 6).</summary>
    public double EducationLevelIndex { get; internal set; }

    /// <summary>Spec 055 B6: Education.happiness_bonus, worked out at M3. Contract written by the qa-agent at RED (plain value).</summary>
    public double HappinessBonus { get; set; }

    /// <summary>
    /// B3: seats of a taught level: floor(sum over its schools of teachers x StudentsPerTeacher x reach share), on the grid
    /// as it is now. Teachers fill the schools in the order they were placed, TeachersPerSchool each; a school's reach share
    /// is the houses within SchoolRadius of it over the houses placed, 1 for every school while no house is placed, and 0
    /// for a school not placed on the grid. 0 for NONE, which no school teaches. Spec 059 A4: the budget bonus raises the
    /// seats before the one floor.
    /// </summary>
    public int Seats(EducationLevel level)
    {
        var (schools, teachers, type) = level switch
        {
            EducationLevel.Basic => (BasicSchools, BasicTeachers, BuildingType.School),
            EducationLevel.Middle => (MiddleSchools, MiddleTeachers, BuildingType.HighSchool),
            EducationLevel.Advanced => (AdvancedSchools, AdvancedTeachers, BuildingType.University),
            _ => (0, 0, BuildingType.School),
        };

        // Teachers at work: no more than the schools' jobs.
        var working = Math.Max(0, Math.Min(teachers, (long)Math.Max(0, schools) * Tuning.TeachersPerSchool));
        if (working == 0)
        {
            return 0;
        }

        var grid = _city.Grid;
        long houses = grid.PlacedCount(BuildingType.Housing);
        if (houses == 0)
        {
            return Floored(ServiceBudget.Raised(working * Tuning.StudentsPerTeacher, BudgetBonus));
        }

        // Exact in whole numbers: sum of teachers x StudentsPerTeacher x houses reached, over the houses placed.
        var cells = grid.CellsOf(type);
        long reached = 0;
        for (var i = 0; i < cells.Count && working > 0; i++)
        {
            var here = Math.Min(working, Tuning.TeachersPerSchool);
            working -= here;
            reached += here * Tuning.StudentsPerTeacher * (long)grid.HousesWithin(cells[i], Tuning.SchoolRadius);
        }

        return Floored(ServiceBudget.Raised(reached, BudgetBonus) / houses);
    }

    /// <summary>Spec 059 A4: the one floor of the seats, rounded to 9 decimals first, at most int.MaxValue.</summary>
    private static int Floored(double seats) => (int)Math.Clamp(Math.Floor(Math.Round(seats, 9)), 0, int.MaxValue);

    /// <summary>The students of a taught level, in enrolment order.</summary>
    internal List<Student> StudentsOf(EducationLevel level) => level switch
    {
        EducationLevel.Basic => BasicStudents,
        EducationLevel.Middle => MiddleStudents,
        _ => AdvancedStudents,
    };

    /// <summary>The people at a level.</summary>
    internal int PeopleAt(EducationLevel level) => level switch
    {
        EducationLevel.None => Uneducated,
        EducationLevel.Basic => BasicEducated,
        EducationLevel.Middle => MiddleEducated,
        _ => AdvancedEducated,
    };

    /// <summary>Sets the people at a level.</summary>
    internal void SetPeopleAt(EducationLevel level, int people)
    {
        switch (level)
        {
            case EducationLevel.None: Uneducated = people; break;
            case EducationLevel.Basic: BasicEducated = people; break;
            case EducationLevel.Middle: MiddleEducated = people; break;
            default: AdvancedEducated = people; break;
        }
    }

    /// <summary>The schools of a taught level.</summary>
    internal int SchoolsOf(EducationLevel level) => level switch
    {
        EducationLevel.Basic => BasicSchools,
        EducationLevel.Middle => MiddleSchools,
        _ => AdvancedSchools,
    };

    /// <summary>Sets the schools of a taught level.</summary>
    internal void SetSchools(EducationLevel level, int schools)
    {
        switch (level)
        {
            case EducationLevel.Basic: BasicSchools = schools; break;
            case EducationLevel.Middle: MiddleSchools = schools; break;
            default: AdvancedSchools = schools; break;
        }
    }

    /// <summary>The teachers of a taught level.</summary>
    internal int TeachersOf(EducationLevel level) => level switch
    {
        EducationLevel.Basic => BasicTeachers,
        EducationLevel.Middle => MiddleTeachers,
        _ => AdvancedTeachers,
    };

    /// <summary>Sets the teachers of a taught level.</summary>
    internal void SetTeachers(EducationLevel level, int teachers)
    {
        switch (level)
        {
            case EducationLevel.Basic: BasicTeachers = teachers; break;
            case EducationLevel.Middle: MiddleTeachers = teachers; break;
            default: AdvancedTeachers = teachers; break;
        }
    }
}

/// <summary>Spec 043 B6: one student of a hidden list, with the months left of its course.</summary>
public sealed record Student(int MonthsLeft);
