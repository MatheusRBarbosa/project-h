using System.Collections.ObjectModel;
using System.Globalization;

namespace ProjectH.Scripting.Simulation;

/// <summary>
/// The game's clock (spec 012): the date as month and year, the speed, and whether it is paused. The host moves it on
/// by real seconds with <see cref="Advance"/>; time inside a month is kept across calls, speed changes and pauses.
/// It knows nothing of the city (T8). Texts are the same whatever the current culture (T4, T5).
/// </summary>
public sealed class GameClock
{
    /// <summary>Real seconds one month lasts at speed 1 (T2).</summary>
    public const double SecondsPerMonth = 10;

    private const int StartYear = 2100;

    private static readonly string[] MonthNames =
    [
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December",
    ];

    // ReadOnlyCollection: every write through IList<double> throws NotSupportedException.
    private static readonly ReadOnlyCollection<double> SpeedList = Array.AsReadOnly(new[] { 0.5, 1.0, 2.0, 4.0 });

    private const int StartSpeedIndex = 1;

    private long _monthsPassed;
    private int _speedIndex = StartSpeedIndex;

    // Seconds of the current month done, measured at speed 1: always in [0, SecondsPerMonth).
    private double _monthProgress;

    /// <summary>The speeds, slowest first: 0.5, 1, 2, 4 (T5). Read-only even when cast.</summary>
    public static IReadOnlyList<double> Speeds => SpeedList;

    /// <summary>January 2100, speed 1, running (T1).</summary>
    public GameClock()
    {
    }

    public int Year => (int)(StartYear + _monthsPassed / 12);

    /// <summary>1 = January … 12 = December.</summary>
    public int Month => (int)(_monthsPassed % 12) + 1;

    public double Speed => SpeedList[_speedIndex];

    public bool IsPaused { get; private set; }

    /// <summary>
    /// Spec 013 P1: the part of the current month already done, 0 at the start of a month, always &gt;= 0 and &lt; 1.
    /// Moves with Advance at the current speed; kept across speed changes and pauses; unchanged by a bad Advance.
    /// </summary>
    public double MonthProgress => _monthProgress / SecondsPerMonth;

    public bool CanSlowDown => _speedIndex > 0;

    public bool CanSpeedUp => _speedIndex < SpeedList.Count - 1;

    /// <summary>The full English month name and the year in plain digits (T4).</summary>
    public string DateText => DateTextMonthsAgo(0);

    /// <summary>
    /// The date text, as <see cref="DateText"/>, of the month that began <paramref name="monthsAgo"/> months before the
    /// current one (0: the current month). Lets the host name each month an <see cref="Advance"/> moved past (spec 015 A2).
    /// Clamped to January 2100. A negative <paramref name="monthsAgo"/> throws <see cref="ArgumentOutOfRangeException"/>.
    /// </summary>
    public string DateTextMonthsAgo(int monthsAgo)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(monthsAgo);

        var months = Math.Max(0, _monthsPassed - monthsAgo);
        var year = StartYear + months / 12;
        return MonthNames[months % 12] + " " + year.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Spec 054 C6: a month written as the clock writes its date (<c>January 2100</c>), for any year of 1 or more.
    /// A month outside 1 to 12 throws <see cref="ArgumentOutOfRangeException"/>.
    /// </summary>
    public static string MonthText(int year, int month)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(month, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(month, 12);
        return MonthNames[month - 1] + " " + year.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The speed with a dot as decimal separator, followed by U+00D7 (T5).</summary>
    public string SpeedText => Speed.ToString(CultureInfo.InvariantCulture) + "×";

    /// <summary>
    /// Spec 068 B1: true once <see cref="Stop"/> was called; false on a new clock. Stub written by the qa-agent at RED.
    /// </summary>
    public bool IsStopped => throw new NotImplementedException();

    /// <summary>
    /// Spec 068 B1: stops the clock for good: Advance returns 0 and changes nothing, TogglePause, SlowDown and SpeedUp
    /// change nothing, CanSlowDown and CanSpeedUp read false; the date, speed and MonthProgress keep their values. Stub
    /// written by the qa-agent at RED.
    /// </summary>
    public void Stop() => throw new NotImplementedException();

    public void SlowDown()
    {
        if (CanSlowDown)
        {
            _speedIndex--;
        }
    }

    public void SpeedUp()
    {
        if (CanSpeedUp)
        {
            _speedIndex++;
        }
    }

    public void TogglePause() => IsPaused = !IsPaused;

    /// <summary>
    /// Moves the clock on by <paramref name="realSeconds"/> of real time at the current speed and returns how many
    /// months began (T2, T3). Returns 0 and changes nothing while paused. A negative, NaN or infinite value throws
    /// <see cref="ArgumentOutOfRangeException"/> and changes nothing (T7); -0.0 counts as zero.
    /// </summary>
    public int Advance(double realSeconds)
    {
        if (realSeconds < 0 || !double.IsFinite(realSeconds))
        {
            throw new ArgumentOutOfRangeException(nameof(realSeconds), realSeconds, "Real seconds must be a finite number, zero or more.");
        }

        if (IsPaused || realSeconds == 0)
        {
            return 0;
        }

        var progress = _monthProgress + realSeconds * Speed;
        var months = (int)Math.Floor(progress / SecondsPerMonth);
        _monthProgress = Math.Max(0, progress - months * SecondsPerMonth);
        if (_monthProgress >= SecondsPerMonth)
        {
            // Rounding left a whole month in the remainder.
            months++;
            _monthProgress = 0;
        }

        _monthsPassed += months;
        return months;
    }
}
