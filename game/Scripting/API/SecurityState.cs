namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 040: the city's police (stations, officers, patrol cars) and its prisons. The script methods of the Security module
/// and the month step (M0, M4, M7, item S) change it. new CityState(): every value 0, no prisoner.
/// The values the host sets are plain properties; the read-only ones are worked out from them on every read.
/// </summary>
public sealed class SecurityState
{
    /// <summary>The crime index, 0 to 100, whole (S, eased).</summary>
    public double Crime { get; set; }

    /// <summary>How hard the police works: Capacity x Utilities.essential_supply / 100 (M0).</summary>
    public double Capacity { get; set; }

    /// <summary>Police stations.</summary>
    public int BuildingCount { get; set; }

    /// <summary>Police officers.</summary>
    public int StaffCount { get; set; }

    /// <summary>Prisons.</summary>
    public int PrisonCount { get; set; }

    /// <summary>People the patrols arrested this month (S).</summary>
    public int Arrests { get; set; }

    /// <summary>People arrested this month who were let go because the prisons were full (S).</summary>
    public int LetGo { get; set; }

    /// <summary>A4: the prisoners, in admission order (oldest first). Hidden from scripts.</summary>
    public List<Prisoner> Inmates { get; set; } = new();

    /// <summary>People in prison: the number of <see cref="Inmates"/>.</summary>
    public int Prisoners => Inmates.Count;

    /// <summary>BuildingCount x CarsPerStation.</summary>
    public int CarCount => (int)Math.Clamp((long)BuildingCount * Simulation.Tuning.CarsPerStation, 0, int.MaxValue);

    /// <summary>min(car_count, floor(staff_count / OfficersPerCar)).</summary>
    public int CarsOnDuty => Math.Max(0, Math.Min(CarCount, StaffCount / Simulation.Tuning.OfficersPerCar));

    /// <summary>PrisonCount x PrisonPlaces.</summary>
    public int PrisonPlaces => (int)Math.Clamp((long)PrisonCount * Simulation.Tuning.PrisonPlaces, 0, int.MaxValue);

    /// <summary>
    /// Spec 059 A2: the extra money put into the police each month (budget), 0 in a new CityState. Contract stub written by
    /// the qa-agent at RED (plain value with a setter for the host, A7).
    /// </summary>
    public double Budget { get; set; }

    /// <summary>
    /// Spec 059 A3: budget_bonus, read live from Budget and the buildings. Contract stub written by the qa-agent at RED (a
    /// read-only plain value that never throws, A7; the game-agent works it out).
    /// </summary>
    public double BudgetBonus { get; }

    /// <summary>StaffCount x ServiceSalary.</summary>
    public double OperationalCost => StaffCount * Simulation.Tuning.ServiceSalary;

    /// <summary>Spec 055 B5: Security.happiness_bonus, worked out at M3. Contract written by the qa-agent at RED (plain value).</summary>
    public double HappinessBonus { get; set; }
}

/// <summary>Spec 040 A4: one prisoner, with the months left of its sentence.</summary>
public sealed record Prisoner(int MonthsLeft);
