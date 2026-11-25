using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 015 Contract (added during the game-agent's pass): <see cref="GameClock.DateTextMonthsAgo"/>. 0 is DateText,
/// 1 the month before, a negative value throws ArgumentOutOfRangeException. A month before January 2100 is not
/// defined, so no test asks for one.
/// </summary>
public class GameClockDateTextMonthsAgoTests
{
    /// <summary>A clock moved on by whole months at speed 1 (10 real seconds a month, spec 012 T2).</summary>
    private static GameClock ClockAfter(int months)
    {
        var clock = new GameClock();
        clock.Advance(months * GameClock.SecondsPerMonth);
        return clock;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(14)]
    public void Contract_0_months_ago_is_DateText(int monthsPassed)
    {
        var clock = ClockAfter(monthsPassed);

        Assert.Equal(clock.DateText, clock.DateTextMonthsAgo(0));
    }

    [Fact]
    public void Contract_at_January_2100_0_months_ago_is_January_2100()
    {
        Assert.Equal("January 2100", new GameClock().DateTextMonthsAgo(0));
    }

    [Fact]
    public void Contract_1_month_ago_is_the_month_before()
    {
        var clock = ClockAfter(3); // April 2100

        Assert.Equal("April 2100", clock.DateText);
        Assert.Equal("March 2100", clock.DateTextMonthsAgo(1));
    }

    [Fact]
    public void Contract_months_ago_crosses_back_over_a_year()
    {
        var clock = ClockAfter(13); // February 2101

        Assert.Equal("January 2101", clock.DateTextMonthsAgo(1));
        Assert.Equal("December 2100", clock.DateTextMonthsAgo(2));
        Assert.Equal("January 2100", clock.DateTextMonthsAgo(13));
    }

    [Fact]
    public void Contract_part_of_a_month_does_not_change_which_month_is_named()
    {
        var clock = new GameClock();
        clock.Advance(25); // March 2100, half way through

        Assert.Equal("February 2100", clock.DateTextMonthsAgo(1));
    }

    [Fact]
    public void Contract_DateTextMonthsAgo_changes_nothing_on_the_clock()
    {
        var clock = ClockAfter(5);
        var date = clock.DateText;
        var progress = clock.MonthProgress;

        clock.DateTextMonthsAgo(2);

        Assert.Equal(date, clock.DateText);
        Assert.Equal(progress, clock.MonthProgress);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void Contract_a_negative_value_throws_ArgumentOutOfRangeException(int months)
    {
        var clock = ClockAfter(3);

        Assert.Throws<ArgumentOutOfRangeException>(() => clock.DateTextMonthsAgo(months));
    }
}
