using System.Globalization;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Debt;

/// <summary>Spec 068 AC-13 and B1: <see cref="GameClock.Stop"/> stops the clock for good.</summary>
public class GameClockStopTests
{
    private static string State(GameClock clock)
        => string.Create(CultureInfo.InvariantCulture,
            $"{clock.DateText}, speed {clock.Speed}, progress {clock.MonthProgress}, paused {clock.IsPaused}");

    /// <summary>A clock in March 2100 at 2x, 0.25 into the month.</summary>
    private static GameClock Running()
    {
        var clock = new GameClock();
        clock.SpeedUp();
        clock.Advance(10 + 2.5 / 2); // 2.5 months of clock time at 2x: March 2100, a quarter in
        Assert.True(State(clock) == "March 2100, speed 2, progress 0.25, paused False", $"Setup: the clock reads {State(clock)}.");
        return clock;
    }

    [Fact]
    public void AC13_a_new_clock_is_not_stopped()
        => Assert.False(new GameClock().IsStopped);

    [Fact]
    public void AC13_after_Stop_IsStopped_is_true()
    {
        var clock = Running();

        clock.Stop();

        Assert.True(clock.IsStopped);
    }

    [Fact]
    public void AC13_Stop_keeps_the_date_the_speed_and_the_progress()
    {
        var clock = Running();
        var before = State(clock);

        clock.Stop();

        Assert.Equal(before, State(clock));
    }

    [Fact]
    public void AC13_after_Stop_Advance_100_returns_0_and_changes_nothing()
    {
        var clock = Running();
        clock.Stop();
        var before = State(clock);

        var months = clock.Advance(100);

        Assert.Equal(0, months);
        Assert.Equal(before, State(clock));
    }

    [Fact]
    public void AC13_after_Stop_TogglePause_SlowDown_and_SpeedUp_change_nothing()
    {
        var clock = Running();
        clock.Stop();
        var before = State(clock);

        clock.TogglePause();
        Assert.Equal(before, State(clock));
        clock.SlowDown();
        Assert.Equal(before, State(clock));
        clock.SpeedUp();
        Assert.Equal(before, State(clock));
    }

    [Fact]
    public void AC13_after_Stop_CanSlowDown_and_CanSpeedUp_are_false()
    {
        var clock = Running();
        Assert.True(clock.CanSlowDown && clock.CanSpeedUp, "Setup: at 2x the clock can both slow down and speed up.");

        clock.Stop();

        Assert.Equal("False False", $"{clock.CanSlowDown} {clock.CanSpeedUp}");
    }

    [Fact]
    public void AC13_B1_a_paused_clock_that_is_stopped_stays_paused_and_cannot_be_played()
    {
        var clock = Running();
        clock.TogglePause();
        clock.Stop();

        clock.TogglePause();

        Assert.True(clock.IsPaused);
        Assert.True(clock.IsStopped);
        Assert.Equal(0, clock.Advance(100));
    }

    [Fact]
    public void AC13_B1_a_new_clock_after_a_stopped_one_runs()
    {
        Running().Stop();

        var clock = new GameClock();

        Assert.False(clock.IsStopped);
        Assert.Equal(1, clock.Advance(10));
    }
}
