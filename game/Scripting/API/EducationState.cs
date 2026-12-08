namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 043: the city's schools (basic schools, high schools, universities), their teachers, the people at each education
/// level and the hidden lists of students. The script methods of the Education module and the month step (M0, item D, M4,
/// M7, E) change it. new CityState(): every value 0, no student.
/// Contract written by the qa-agent at RED: the values the host sets are plain properties (no rule lives here); the values
/// worked out from them are stubs for the game-agent.
/// </summary>
public sealed class EducationState
{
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
    public int BuildingCount => throw new NotImplementedException();

    /// <summary>Teachers of all three levels.</summary>
    public int StaffCount => throw new NotImplementedException();

    /// <summary>StaffCount x ServiceSalary.</summary>
    public double OperationalCost => throw new NotImplementedException();

    /// <summary>The city's education level, 0 to 100, as worked out at the last item D (C step 6).</summary>
    public double EducationLevelIndex => throw new NotImplementedException();

    /// <summary>
    /// B3: seats of a taught level: floor(sum over its schools of teachers x StudentsPerTeacher x reach share), on the grid
    /// as it is now.
    /// </summary>
    public int Seats(EducationLevel level) => throw new NotImplementedException();
}

/// <summary>Spec 043 B6: one student of a hidden list, with the months left of its course.</summary>
public sealed record Student(int MonthsLeft);
