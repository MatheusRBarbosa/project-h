using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 013 (month progress bar under the clock controls), "Clock rule (Scripting)": AC-1 to AC-5, on the public
/// contract <see cref="GameClock.MonthProgress"/>. The Godot side (the bar) is in Game/MonthProgressBarTests.cs.
///
/// Numbers are compared within 0.000001, as the spec says. Tests named AC&lt;n&gt;_P1_… check a sentence of rule P1 that
/// the criterion does not spell out, under the criterion that covers it. Real time is only ever the number passed to
/// <see cref="GameClock.Advance"/>: no test waits.
/// </summary>
public class MonthProgressTests
{
    private const double Tolerance = 0.000001;

    // --- AC-1: a new clock (P1) ---

    [Fact]
    public void AC1_a_new_clock_has_MonthProgress_0()
    {
        var clock = new GameClock();

        ShouldBe(0, clock.MonthProgress, "MonthProgress of a new clock");
    }

    /// <summary>P1: "a new clock has 0", whatever another clock did before it.</summary>
    [Fact]
    public void AC1_P1_a_new_clock_has_0_whatever_another_clock_did()
    {
        var first = new GameClock();
        first.Advance(7);

        var second = new GameClock();

        ShouldBe(0, second.MonthProgress, "MonthProgress of a second new clock");
        ShouldBe(0.7, first.MonthProgress, "MonthProgress of the first clock after Advance(7)");
    }

    // --- AC-2: progress at 1x (P1) ---

    [Fact]
    public void AC2_a_quarter_then_three_quarters_then_a_new_month_starts_at_0()
    {
        var clock = new GameClock();

        clock.Advance(2.5);
        ShouldBe(0.25, clock.MonthProgress, "after Advance(2.5)");

        clock.Advance(5);
        ShouldBe(0.75, clock.MonthProgress, "after a further Advance(5)");
        Assert.Equal("January 2100", clock.DateText);

        Assert.Equal(1, clock.Advance(2.5));
        Assert.Equal("February 2100", clock.DateText);
        ShouldBe(0, clock.MonthProgress, "after a further Advance(2.5), at the start of February");
    }

    [Fact]
    public void AC2_twelve_seconds_give_February_and_0_2_then_25_more_give_April_and_0_7()
    {
        var clock = new GameClock();

        clock.Advance(12);
        Assert.Equal("February 2100", clock.DateText);
        ShouldBe(0.2, clock.MonthProgress, "after Advance(12)");

        clock.Advance(25);
        Assert.Equal("April 2100", clock.DateText);
        ShouldBe(0.7, clock.MonthProgress, "after a further Advance(25)");
    }

    // --- AC-3: other speeds (P1) ---

    [Theory]
    [InlineData(0.5, 4.0, 0.2, "January 2100")]
    [InlineData(2.0, 4.0, 0.8, "January 2100")]
    [InlineData(4.0, 1.0, 0.4, "January 2100")]
    [InlineData(4.0, 3.0, 0.2, "February 2100")]
    public void AC3_progress_moves_by_seconds_times_speed_over_10(double speed, double seconds, double progress, string date)
    {
        var clock = ClockAt(speed);

        clock.Advance(seconds);

        ShouldBe(progress, clock.MonthProgress, $"at {speed}x after Advance({seconds})");
        Assert.Equal(date, clock.DateText);
    }

    /// <summary>P1: changing the speed moves nothing by itself; 0 stays 0 at every speed.</summary>
    [Fact]
    public void AC3_P1_changing_the_speed_of_a_new_clock_leaves_it_at_0()
    {
        var clock = new GameClock();

        foreach (var step in new[] { true, true, false, false, false, true })
        {
            if (step)
            {
                clock.SpeedUp();
            }
            else
            {
                clock.SlowDown();
            }

            ShouldBe(0, clock.MonthProgress, $"after changing the speed to {clock.Speed}x");
        }
    }

    // --- AC-4: kept across speed changes, pauses and bad input (P1) ---

    [Fact]
    public void AC4_kept_across_speed_changes()
    {
        var clock = new GameClock();

        clock.Advance(5);
        ShouldBe(0.5, clock.MonthProgress, "after Advance(5) at 1x");

        clock.SpeedUp();
        ShouldBe(0.5, clock.MonthProgress, "after SpeedUp() to 2x");

        clock.Advance(1);
        ShouldBe(0.7, clock.MonthProgress, "after Advance(1) at 2x");

        clock.SlowDown();
        clock.SlowDown();
        Assert.Equal(0.5, clock.Speed);
        ShouldBe(0.7, clock.MonthProgress, "after SlowDown() twice to 0.5x");

        clock.Advance(2);
        ShouldBe(0.8, clock.MonthProgress, "after Advance(2) at 0.5x");
        Assert.Equal("January 2100", clock.DateText);
    }

    [Fact]
    public void AC4_kept_across_a_pause_and_still_while_paused()
    {
        var clock = new GameClock();

        clock.Advance(3);
        ShouldBe(0.3, clock.MonthProgress, "after Advance(3)");

        clock.TogglePause();
        ShouldBe(0.3, clock.MonthProgress, "after TogglePause() (paused)");

        clock.Advance(1000);
        ShouldBe(0.3, clock.MonthProgress, "after Advance(1000) while paused");

        clock.TogglePause();
        ShouldBe(0.3, clock.MonthProgress, "after TogglePause() again (running)");

        clock.Advance(1);
        ShouldBe(0.4, clock.MonthProgress, "after Advance(1) once resumed");
    }

    public static TheoryData<double> BadSeconds => new()
    {
        -1.0,
        double.NaN,
        double.PositiveInfinity,
        double.NegativeInfinity,
    };

    [Theory]
    [MemberData(nameof(BadSeconds))]
    public void AC4_a_bad_Advance_throws_and_leaves_it_unchanged(double seconds)
    {
        var clock = new GameClock();
        clock.Advance(3);

        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(seconds));

        ShouldBe(0.3, clock.MonthProgress, $"after Advance({seconds}) threw");
        Assert.Equal("January 2100", clock.DateText);
    }

    [Fact]
    public void AC4_every_bad_Advance_in_turn_leaves_it_unchanged()
    {
        var clock = new GameClock();
        clock.Advance(3);

        foreach (var seconds in new[] { -1.0, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(seconds));
            ShouldBe(0.3, clock.MonthProgress, $"after Advance({seconds}) threw");
        }

        clock.Advance(1);
        ShouldBe(0.4, clock.MonthProgress, "after Advance(1) following the bad calls");
    }

    [Fact]
    public void AC4_zero_and_negative_zero_leave_it_unchanged()
    {
        var clock = new GameClock();
        clock.Advance(3);

        Assert.Equal(0, clock.Advance(0));
        ShouldBe(0.3, clock.MonthProgress, "after Advance(0)");

        Assert.Equal(0, clock.Advance(-0.0));
        ShouldBe(0.3, clock.MonthProgress, "after Advance(-0.0)");
    }

    /// <summary>P1: "a bad Advance (T7) leaves it unchanged", paused as well as running (T7: "paused or not").</summary>
    [Theory]
    [MemberData(nameof(BadSeconds))]
    public void AC4_P1_a_bad_Advance_while_paused_leaves_it_unchanged(double seconds)
    {
        var clock = new GameClock();
        clock.Advance(3);
        clock.TogglePause();

        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(seconds));
        ShouldBe(0.3, clock.MonthProgress, $"after Advance({seconds}) threw while paused");

        clock.TogglePause();
        clock.Advance(1);
        ShouldBe(0.4, clock.MonthProgress, "after resuming and Advance(1)");
    }

    /// <summary>P1: a speed changed while paused moves nothing; on resuming it fills at the new speed from where it was.</summary>
    [Fact]
    public void AC4_P1_a_speed_changed_while_paused_moves_nothing_and_resumes_at_the_new_speed()
    {
        var clock = new GameClock();
        clock.Advance(3);
        clock.TogglePause();

        clock.SpeedUp();
        clock.SpeedUp();
        ShouldBe(0.3, clock.MonthProgress, "after speeding up to 4x while paused");
        clock.Advance(50);
        ShouldBe(0.3, clock.MonthProgress, "after Advance(50) paused at 4x");

        clock.TogglePause();
        clock.Advance(1);
        ShouldBe(0.7, clock.MonthProgress, "after resuming and Advance(1) at 4x");
        Assert.Equal("January 2100", clock.DateText);
    }

    // --- AC-5: always in range, and consistent with the date (P1) ---

    [Theory]
    [InlineData(1.0, "March 2100")]
    [InlineData(4.0, "September 2100")]
    public void AC5_1201_frames_of_a_sixtieth_stay_in_range_and_match_the_date(double speed, string date)
    {
        var clock = ClockAt(speed);
        const int frames = 1201;

        for (var frame = 1; frame <= frames; frame++)
        {
            clock.Advance(1.0 / 60);
            ShouldBeInRange(clock.MonthProgress, $"at {speed}x after frame {frame}");
        }

        Assert.Equal(date, clock.DateText);
        ShouldBe(frames * speed / 600, MonthsRun(clock), $"(Year - 2100) x 12 + (Month - 1) + MonthProgress at {speed}x after {frames} frames");
    }

    /// <summary>
    /// P1: "Put another way: at any time, (Year − 2100) × 12 + (Month − 1) + MonthProgress is the number of months the
    /// clock has run", at every speed and for frames of other lengths, checked after every call.
    /// </summary>
    [Theory]
    [InlineData(0.5, 1.0 / 144, 3000)]
    [InlineData(1.0, 1.0 / 30, 2000)]
    [InlineData(2.0, 0.1, 700)]
    [InlineData(4.0, 0.25, 300)]
    [InlineData(4.0, 0.3, 300)]
    [InlineData(2.0, 0.7, 200)]
    public void AC5_P1_the_months_run_with_fractions_match_the_seconds_after_every_call(double speed, double seconds, int calls)
    {
        var clock = ClockAt(speed);

        for (var call = 1; call <= calls; call++)
        {
            clock.Advance(seconds);
            ShouldBeInRange(clock.MonthProgress, $"at {speed}x after call {call} of Advance({seconds})");
            ShouldBe(call * seconds * speed / 10, MonthsRun(clock), $"months run at {speed}x after call {call} of Advance({seconds})");
        }
    }

    /// <summary>P1: the sum holds through a mix of speeds, pauses, zeros and bad calls.</summary>
    [Fact]
    public void AC5_P1_the_months_run_with_fractions_hold_through_speed_changes_and_pauses()
    {
        var clock = new GameClock();
        var months = 0.0;

        void Run(double seconds)
        {
            clock.Advance(seconds);
            if (!clock.IsPaused)
            {
                months += seconds * clock.Speed / 10;
            }

            ShouldBeInRange(clock.MonthProgress, $"after Advance({seconds}) at {clock.Speed}x, paused {clock.IsPaused}");
            ShouldBe(months, MonthsRun(clock), $"months run after Advance({seconds}) at {clock.Speed}x, paused {clock.IsPaused}");
        }

        Run(7.3);
        clock.SpeedUp();
        Run(4.4);
        clock.TogglePause();
        Run(33);
        clock.SpeedUp();
        Run(12);
        clock.TogglePause();
        Run(2.6);
        Run(0);
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-3));
        Run(9.95);
        clock.SlowDown();
        clock.SlowDown();
        clock.SlowDown();
        Run(13.1);
        Run(0.05);
        clock.SpeedUp();
        Run(250.25);

        Assert.True(months > 20, "Setup: the sequence should cover more than 20 months.");
    }

    /// <summary>P1: "never 1 or more", even a hair before the month ends.</summary>
    [Fact]
    public void AC5_P1_a_hair_before_the_month_ends_it_is_still_less_than_1()
    {
        var clock = new GameClock();

        clock.Advance(Math.BitDecrement(GameClock.SecondsPerMonth));

        ShouldBeInRange(clock.MonthProgress, "after Advance(just under 10 s)");
        ShouldBe(1, MonthsRun(clock), "months run after Advance(just under 10 s)");
    }

    /// <summary>P1: exactly at a month boundary the month has begun and the progress starts again from 0.</summary>
    [Theory]
    [InlineData(0.5, 20.0, "February 2100")]
    [InlineData(1.0, 10.0, "February 2100")]
    [InlineData(2.0, 5.0, "February 2100")]
    [InlineData(4.0, 2.5, "February 2100")]
    [InlineData(1.0, 1200.0, "January 2110")]
    [InlineData(4.0, 30.0, "January 2101")]
    public void AC5_P1_exactly_at_a_month_boundary_it_is_0(double speed, double seconds, string date)
    {
        var clock = ClockAt(speed);

        clock.Advance(seconds);

        Assert.Equal(date, clock.DateText);
        ShouldBeInRange(clock.MonthProgress, $"at {speed}x after Advance({seconds})");
        ShouldBe(0, clock.MonthProgress, $"at {speed}x after Advance({seconds})");
    }

    /// <summary>P1 with T4's "no end date": after thousands of months at once it is still in range and matches the seconds.</summary>
    [Fact]
    public void AC5_P1_after_many_months_at_once_it_is_still_in_range_and_matches_the_seconds()
    {
        var clock = new GameClock();

        clock.Advance(100003.5);

        // 10000.35 months: 833 years and 4 months after January 2100.
        Assert.Equal("May 2933", clock.DateText);
        ShouldBeInRange(clock.MonthProgress, "after Advance(100003.5)");
        ShouldBe(0.35, clock.MonthProgress, "after Advance(100003.5)");
    }

    // --- Helpers ---

    /// <summary>(Year − 2100) × 12 + (Month − 1) + MonthProgress (P1).</summary>
    private static double MonthsRun(GameClock clock) => (clock.Year - 2100) * 12.0 + (clock.Month - 1) + clock.MonthProgress;

    private static void ShouldBe(double expected, double actual, string what)
        => Assert.True(Math.Abs(actual - expected) <= Tolerance, $"{what}: expected {expected} (within {Tolerance}), got {actual:R}.");

    private static void ShouldBeInRange(double progress, string what)
        => Assert.True(progress >= 0 && progress < 1, $"MonthProgress {what} is {progress:R}; it must be at least 0 and less than 1.");

    /// <summary>A new clock set to <paramref name="speed"/> with SlowDown() or SpeedUp(), as AC-3 says.</summary>
    private static GameClock ClockAt(double speed)
    {
        var clock = new GameClock();
        var guard = 0;
        while (clock.Speed != speed && guard++ < 4)
        {
            if (clock.Speed < speed)
            {
                clock.SpeedUp();
            }
            else
            {
                clock.SlowDown();
            }
        }

        Assert.Equal(speed, clock.Speed);
        return clock;
    }
}
