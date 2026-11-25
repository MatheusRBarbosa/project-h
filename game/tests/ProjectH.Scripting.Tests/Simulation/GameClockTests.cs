using System.Globalization;
using ProjectH.Scripting.Simulation;

namespace ProjectH.Scripting.Tests.Simulation;

/// <summary>
/// Spec 012 (game clock: Month Year, speed and pause), "Clock rules (Scripting)": AC-1 to AC-9, on the public
/// contract <see cref="GameClock"/>. The Godot side of the spec (the clock bar) is in Game/GameClockBarTests.cs.
///
/// Tests named AC&lt;n&gt;_T&lt;k&gt;_… check a sentence of rule T&lt;k&gt; that the criterion does not spell out, under the
/// criterion that covers that rule. Real time is only ever the number passed to <see cref="GameClock.Advance"/>: no
/// test waits.
/// </summary>
public class GameClockTests
{
    private const string Times = "×";

    private static readonly string[] MonthNames =
    [
        "January", "February", "March", "April", "May", "June",
        "July", "August", "September", "October", "November", "December",
    ];

    // --- AC-1: a new clock (T1, T5) ---

    [Fact]
    public void AC1_a_new_clock_reads_January_2100_at_1x_running()
    {
        var clock = new GameClock();

        Assert.Equal(2100, clock.Year);
        Assert.Equal(1, clock.Month);
        Assert.Equal(1.0, clock.Speed);
        Assert.False(clock.IsPaused);
        Assert.Equal("January 2100", clock.DateText);
        Assert.Equal("1" + Times, clock.SpeedText);
        Assert.True(clock.CanSlowDown);
        Assert.True(clock.CanSpeedUp);
    }

    [Fact]
    public void AC1_Speeds_is_exactly_half_1_2_4_in_that_order_and_a_month_is_10_seconds()
    {
        Assert.Equal([0.5, 1.0, 2.0, 4.0], GameClock.Speeds.ToArray());
        Assert.Equal(10.0, GameClock.SecondsPerMonth);
    }

    /// <summary>
    /// AC-1, T5: "cast to IList&lt;double&gt;, setting an item, adding, removing or clearing throws NotSupportedException,
    /// and the list is unchanged afterwards."
    /// </summary>
    [Fact]
    public void AC1_T5_Speeds_cast_to_IList_throws_NotSupportedException_on_every_write_and_stays_unchanged()
    {
        var list = Assert.IsAssignableFrom<IList<double>>(GameClock.Speeds);

        var writes = new (string What, Action Write)[]
        {
            ("setting an item", () => list[0] = 99),
            ("adding", () => list.Add(8)),
            ("inserting", () => list.Insert(0, 0.25)),
            ("removing", () => list.Remove(4)),
            ("removing at an index", () => list.RemoveAt(0)),
            ("clearing", () => list.Clear()),
        };

        foreach (var (what, write) in writes)
        {
            var thrown = Record.Exception(write);
            Assert.True(thrown is NotSupportedException, $"{what} through IList<double> threw {thrown?.GetType().Name ?? "nothing"}, not NotSupportedException.");
        }

        Assert.Equal([0.5, 1.0, 2.0, 4.0], GameClock.Speeds.ToArray());
        Assert.Equal([0.5, 1.0, 2.0, 4.0], list.ToArray());
    }

    /// <summary>Two clocks are independent: changing one does not change the other.</summary>
    [Fact]
    public void AC1_T1_every_new_clock_starts_at_January_2100_1x_running_whatever_another_clock_did()
    {
        var first = new GameClock();
        first.SpeedUp();
        first.TogglePause();
        first.TogglePause();
        first.Advance(30);
        first.TogglePause();

        var second = new GameClock();

        Assert.Equal("January 2100", second.DateText);
        Assert.Equal(1.0, second.Speed);
        Assert.False(second.IsPaused);
        Assert.Equal("July 2100", first.DateText);
        Assert.Equal(2.0, first.Speed);
        Assert.True(first.IsPaused);
    }

    // --- AC-2: ten seconds a month at 1x (T2) ---

    [Fact]
    public void AC2_nine_seconds_is_not_a_month_and_two_more_are()
    {
        var clock = new GameClock();

        Assert.Equal(0, clock.Advance(9));
        Assert.Equal("January 2100", clock.DateText);

        Assert.Equal(1, clock.Advance(2));
        Assert.Equal("February 2100", clock.DateText);
    }

    [Fact]
    public void AC2_599_frames_of_a_sixtieth_leave_January_and_601_give_February()
    {
        var before = new GameClock();
        var monthsBefore = Frames(before, 599, 1.0 / 60);

        var after = new GameClock();
        var monthsAfter = Frames(after, 601, 1.0 / 60);

        Assert.Equal("January 2100", before.DateText);
        Assert.Equal(0, monthsBefore);
        Assert.Equal("February 2100", after.DateText);
        Assert.Equal(1, monthsAfter);
    }

    // --- AC-3: the other speeds (T2) ---

    [Theory]
    [InlineData(0.5, 19.0, 2.0)]
    [InlineData(2.0, 4.0, 2.0)]
    [InlineData(4.0, 2.0, 1.0)]
    public void AC3_a_month_lasts_10_over_the_speed_seconds(double speed, double first, double second)
    {
        var clock = ClockAt(speed);

        Assert.Equal(0, clock.Advance(first));
        Assert.Equal("January 2100", clock.DateText);

        Assert.Equal(1, clock.Advance(second));
        Assert.Equal("February 2100", clock.DateText);
    }

    [Fact]
    public void AC3_at_half_speed_1199_frames_of_a_sixtieth_leave_January_and_1201_give_February()
    {
        var before = ClockAt(0.5);
        Frames(before, 1199, 1.0 / 60);

        var after = ClockAt(0.5);
        Frames(after, 1201, 1.0 / 60);

        Assert.Equal("January 2100", before.DateText);
        Assert.Equal("February 2100", after.DateText);
    }

    /// <summary>T2's figures, each exactly at its month length: 20 s, 10 s, 5 s, 2.5 s, plus a little.</summary>
    [Theory]
    [InlineData(0.5, 20.0)]
    [InlineData(1.0, 10.0)]
    [InlineData(2.0, 5.0)]
    [InlineData(4.0, 2.5)]
    public void AC3_T2_a_month_lasts_20_10_5_and_2_5_seconds(double speed, double monthLength)
    {
        var clock = ClockAt(speed);

        Assert.Equal(0, clock.Advance(monthLength * 0.9));
        Assert.Equal("January 2100", clock.DateText);
        Assert.Equal(1, clock.Advance(monthLength * 0.2));
        Assert.Equal("February 2100", clock.DateText);
        Assert.Equal(0, clock.Advance(monthLength * 0.8));
        Assert.Equal("February 2100", clock.DateText);
        Assert.Equal(1, clock.Advance(monthLength * 0.2));
        Assert.Equal("March 2100", clock.DateText);
    }

    // --- AC-4: several months at once, and the rest is kept (T3) ---

    [Fact]
    public void AC4_25_seconds_pass_two_months_and_the_5_left_over_count_towards_the_next()
    {
        var clock = new GameClock();

        Assert.Equal(2, clock.Advance(25));
        Assert.Equal("March 2100", clock.DateText);

        Assert.Equal(0, clock.Advance(4));
        Assert.Equal("March 2100", clock.DateText);

        Assert.Equal(1, clock.Advance(2));
        Assert.Equal("April 2100", clock.DateText);
    }

    /// <summary>T3: several months at once at a speed other than 1, the rest kept: 4x, 26 s is 10.4 months.</summary>
    [Fact]
    public void AC4_T3_several_months_at_once_at_4x_and_the_rest_is_kept()
    {
        var clock = ClockAt(4.0);

        Assert.Equal(10, clock.Advance(26));
        Assert.Equal("November 2100", clock.DateText);

        Assert.Equal(0, clock.Advance(1));
        Assert.Equal("November 2100", clock.DateText);

        Assert.Equal(1, clock.Advance(0.6));
        Assert.Equal("December 2100", clock.DateText);
    }

    // --- AC-5: the calendar (T4) ---

    [Fact]
    public void AC5_ten_seconds_at_a_time_go_through_every_month_to_January_2101()
    {
        var clock = new GameClock();
        string[] expected =
        [
            "February 2100", "March 2100", "April 2100", "May 2100", "June 2100", "July 2100",
            "August 2100", "September 2100", "October 2100", "November 2100", "December 2100",
        ];

        var seen = new List<string>();
        foreach (var _ in expected)
        {
            Assert.Equal(1, clock.Advance(10));
            seen.Add(clock.DateText);
        }

        Assert.Equal(expected, seen);

        Assert.Equal(1, clock.Advance(10));
        Assert.Equal("January 2101", clock.DateText);
        Assert.Equal(2101, clock.Year);
        Assert.Equal(1, clock.Month);
    }

    [Fact]
    public void AC5_1200_seconds_at_once_are_120_months_and_give_January_2110()
    {
        var clock = new GameClock();

        Assert.Equal(120, clock.Advance(1200));
        Assert.Equal("January 2110", clock.DateText);
        Assert.Equal(2110, clock.Year);
        Assert.Equal(1, clock.Month);
    }

    /// <summary>T4: Month runs 1 to 12 with the date text, the full English month name.</summary>
    [Fact]
    public void AC5_T4_Month_and_Year_follow_the_date_text_through_two_years()
    {
        var clock = new GameClock();

        for (var step = 0; step < 24; step++)
        {
            var month = step % 12 + 1;
            var year = 2100 + step / 12;
            Assert.Equal(month, clock.Month);
            Assert.Equal(year, clock.Year);
            Assert.Equal($"{MonthNames[month - 1]} {year}", clock.DateText);
            clock.Advance(10);
        }
    }

    /// <summary>AC-5: "twelve calls of Advance(100000) each return 10000, and afterwards Year is 12100, Month 1 and DateText January 12100."</summary>
    [Fact]
    public void AC5_there_is_no_end_date_twelve_calls_of_100000_seconds_give_January_12100()
    {
        var clock = new GameClock();
        var returned = new List<int>();

        for (var call = 0; call < 12; call++)
        {
            returned.Add(clock.Advance(100000));
        }

        Assert.Equal(Enumerable.Repeat(10000, 12), returned);
        Assert.Equal(12100, clock.Year);
        Assert.Equal(1, clock.Month);
        Assert.Equal("January 12100", clock.DateText);
    }

    /// <summary>T4: a year past 9999 is still written in plain digits, with no group separator, whatever the culture.</summary>
    [Theory]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    [InlineData("en-US")]
    public void AC5_T4_a_year_past_9999_is_plain_digits_whatever_the_current_culture(string culture)
    {
        var text = "";
        WithCulture(culture, () =>
        {
            var clock = new GameClock();
            for (var call = 0; call < 12; call++)
            {
                clock.Advance(100000);
            }

            text = clock.DateText;
        });

        Assert.Equal("January 12100", text);
    }

    /// <summary>T4: "There is no end date." The same 1000 years at 4x, in steps the contract allows.</summary>
    [Fact]
    public void AC5_T4_there_is_no_end_date_at_4x_either()
    {
        var clock = ClockAt(4.0);
        var months = 0;

        for (var call = 0; call < 10; call++)
        {
            months += clock.Advance(30000);
        }

        Assert.Equal(120000, months);
        Assert.Equal("January 12100", clock.DateText);
        Assert.Equal(12100, clock.Year);
        Assert.Equal(1, clock.Month);
    }

    /// <summary>T4: the date is written in English with the full month name, whatever the player's system language.</summary>
    [Theory]
    [InlineData("pt-BR")]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    public void AC5_T4_the_date_is_in_English_whatever_the_current_culture(string culture)
    {
        var clocks = new List<string>();
        WithCulture(culture, () =>
        {
            var clock = new GameClock();
            clocks.Add(clock.DateText);
            clock.Advance(80);
            clocks.Add(clock.DateText);
            clock.Advance(40);
            clocks.Add(clock.DateText);
        });

        Assert.Equal(["January 2100", "September 2100", "January 2101"], clocks);
    }

    // --- AC-6: changing speed keeps the month's progress (T3) ---

    [Fact]
    public void AC6_half_a_month_at_1x_then_2x_keeps_the_half()
    {
        var clock = new GameClock();
        clock.Advance(5);
        clock.SpeedUp();

        Assert.Equal(0, clock.Advance(2));
        Assert.Equal("January 2100", clock.DateText);

        Assert.Equal(1, clock.Advance(1));
        Assert.Equal("February 2100", clock.DateText);
    }

    [Fact]
    public void AC6_half_a_month_at_1x_then_half_speed_keeps_the_half()
    {
        var clock = new GameClock();
        clock.Advance(5);
        clock.SlowDown();

        Assert.Equal(0, clock.Advance(9));
        Assert.Equal("January 2100", clock.DateText);

        Assert.Equal(1, clock.Advance(3));
        Assert.Equal("February 2100", clock.DateText);
    }

    /// <summary>T3's own example: half a month at 1x (5 s) plus 2.5 s at 2x is one month, exactly.</summary>
    [Fact]
    public void AC6_T3_five_seconds_at_1x_plus_two_and_a_half_at_2x_is_one_month()
    {
        var clock = new GameClock();
        clock.Advance(5);
        clock.SpeedUp();

        Assert.Equal(1, clock.Advance(2.5));
        Assert.Equal("February 2100", clock.DateText);
    }

    // --- AC-7: speed steps and limits (T5) ---

    [Fact]
    public void AC7_speeding_up_goes_2_then_4_and_stops_at_4()
    {
        var clock = new GameClock();
        var seen = new List<(double, string)>();

        for (var press = 0; press < 3; press++)
        {
            clock.SpeedUp();
            seen.Add((clock.Speed, clock.SpeedText));
        }

        Assert.Equal([(2.0, "2" + Times), (4.0, "4" + Times), (4.0, "4" + Times)], seen);
        Assert.False(clock.CanSpeedUp);
        Assert.True(clock.CanSlowDown);
    }

    [Fact]
    public void AC7_slowing_down_from_4_goes_2_1_half_and_stops_at_half()
    {
        var clock = ClockAt(4.0);
        var seen = new List<(double, string)>();

        for (var press = 0; press < 4; press++)
        {
            clock.SlowDown();
            seen.Add((clock.Speed, clock.SpeedText));
        }

        Assert.Equal([(2.0, "2" + Times), (1.0, "1" + Times), (0.5, "0.5" + Times), (0.5, "0.5" + Times)], seen);
        Assert.False(clock.CanSlowDown);
        Assert.True(clock.CanSpeedUp);
    }

    /// <summary>U4 (on the clock): both steps are possible at 1x and 2x.</summary>
    [Fact]
    public void AC7_T5_at_1x_and_2x_both_steps_are_possible()
    {
        var clock = new GameClock();
        Assert.True(clock.CanSlowDown && clock.CanSpeedUp, "At 1x both CanSlowDown and CanSpeedUp should be true.");

        clock.SpeedUp();
        Assert.Equal(2.0, clock.Speed);
        Assert.True(clock.CanSlowDown && clock.CanSpeedUp, "At 2x both CanSlowDown and CanSpeedUp should be true.");
    }

    /// <summary>T5: "0.5x" is written with a dot, whatever the player's system language.</summary>
    [Theory]
    [InlineData("pt-BR")]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    public void AC7_T5_the_speed_is_written_with_a_dot_whatever_the_current_culture(string culture)
    {
        var texts = new List<string>();
        WithCulture(culture, () =>
        {
            var clock = new GameClock();
            clock.SlowDown();
            texts.Add(clock.SpeedText);
            clock.SpeedUp();
            texts.Add(clock.SpeedText);
            clock.SpeedUp();
            texts.Add(clock.SpeedText);
            clock.SpeedUp();
            texts.Add(clock.SpeedText);
        });

        Assert.Equal(["0.5" + Times, "1" + Times, "2" + Times, "4" + Times], texts);
    }

    /// <summary>
    /// AC-7, third bullet: with a culture that writes decimals with a comma and names months in another language, a clock
    /// at 0.5x still has SpeedText "0.5×", and a new clock's DateText is still "January 2100".
    /// </summary>
    [Theory]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    public void AC7_with_a_comma_culture_half_speed_is_0_5x_and_a_new_clock_reads_January_2100(string culture)
    {
        string speedText = "", dateText = "";
        WithCulture(culture, () =>
        {
            Assert.Equal(",", CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator);

            var slow = new GameClock();
            slow.SlowDown();
            speedText = slow.SpeedText;

            dateText = new GameClock().DateText;
        });

        Assert.Equal("0.5" + Times, speedText);
        Assert.Equal("January 2100", dateText);
    }

    /// <summary>T5: the sign is the multiplication sign U+00D7, not the letter x.</summary>
    [Fact]
    public void AC7_T5_the_speed_sign_is_U_00D7()
    {
        var clock = new GameClock();

        Assert.Equal(new[] { '1', '×' }, clock.SpeedText.ToCharArray());
    }

    /// <summary>T5: Speed is always one of Speeds.</summary>
    [Fact]
    public void AC7_T5_the_speed_is_always_one_of_Speeds()
    {
        var clock = new GameClock();
        var seen = new List<double> { clock.Speed };

        foreach (var step in new[] { true, true, true, true, false, false, false, false, false, true })
        {
            if (step)
            {
                clock.SpeedUp();
            }
            else
            {
                clock.SlowDown();
            }

            seen.Add(clock.Speed);
        }

        Assert.All(seen, speed => Assert.Contains(speed, GameClock.Speeds));
    }

    // --- AC-8: pause (T6) ---

    [Fact]
    public void AC8_pause_stops_the_date_speed_changes_while_paused_and_resume_continues_the_month()
    {
        var clock = new GameClock();
        clock.Advance(5);

        clock.TogglePause();
        Assert.True(clock.IsPaused);
        Assert.Equal(0, clock.Advance(1000));
        Assert.Equal("January 2100", clock.DateText);

        clock.SpeedUp();
        Assert.Equal(2.0, clock.Speed);
        Assert.True(clock.IsPaused);
        clock.SlowDown();
        Assert.Equal(1.0, clock.Speed);
        Assert.True(clock.IsPaused);

        clock.TogglePause();
        Assert.False(clock.IsPaused);
        Assert.Equal(1.0, clock.Speed);

        Assert.Equal(0, clock.Advance(4));
        Assert.Equal("January 2100", clock.DateText);
        Assert.Equal(1, clock.Advance(2));
        Assert.Equal("February 2100", clock.DateText);
    }

    /// <summary>T6: "the clock stays paused, and resumes at the new speed."</summary>
    [Fact]
    public void AC8_T6_a_speed_changed_while_paused_is_the_speed_it_resumes_at()
    {
        var clock = new GameClock();
        clock.TogglePause();
        clock.SpeedUp();
        clock.SpeedUp();

        Assert.True(clock.IsPaused);
        Assert.Equal(4.0, clock.Speed);
        Assert.Equal("4" + Times, clock.SpeedText);
        Assert.Equal(0, clock.Advance(100));
        Assert.Equal("January 2100", clock.DateText);

        clock.TogglePause();

        Assert.Equal(0, clock.Advance(2));
        Assert.Equal("January 2100", clock.DateText);
        Assert.Equal(1, clock.Advance(0.6));
        Assert.Equal("February 2100", clock.DateText);
    }

    /// <summary>T6: CanSlowDown and CanSpeedUp follow the speed while paused too.</summary>
    [Fact]
    public void AC8_T6_the_limits_hold_while_paused()
    {
        var clock = new GameClock();
        clock.TogglePause();

        clock.SlowDown();
        clock.SlowDown();
        Assert.Equal(0.5, clock.Speed);
        Assert.False(clock.CanSlowDown);
        Assert.True(clock.CanSpeedUp);

        for (var press = 0; press < 5; press++)
        {
            clock.SpeedUp();
        }

        Assert.Equal(4.0, clock.Speed);
        Assert.False(clock.CanSpeedUp);
        Assert.True(clock.CanSlowDown);
        Assert.True(clock.IsPaused);
    }

    /// <summary>T6: "Pause and resume are one toggle", any number of times; each pause keeps the month's progress.</summary>
    [Fact]
    public void AC8_T6_pause_and_resume_many_times_keeps_the_progress_each_time()
    {
        var clock = new GameClock();

        for (var round = 0; round < 3; round++)
        {
            Assert.Equal(0, clock.Advance(3));
            clock.TogglePause();
            Assert.True(clock.IsPaused);
            Assert.Equal(0, clock.Advance(50));
            clock.TogglePause();
            Assert.False(clock.IsPaused);
        }

        Assert.Equal("January 2100", clock.DateText);
        Assert.Equal(1, clock.Advance(1.5));
        Assert.Equal("February 2100", clock.DateText);
    }

    // --- AC-9: bad input (T7) ---

    public static TheoryData<double> BadSeconds => new()
    {
        -1.0,
        double.NaN,
        double.PositiveInfinity,
        double.NegativeInfinity,
    };

    [Theory]
    [MemberData(nameof(BadSeconds))]
    public void AC9_a_bad_number_throws_and_changes_nothing_running_and_paused(double seconds)
    {
        var clock = new GameClock();
        clock.Advance(5);

        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(seconds));
        ShouldBeUnchangedAt1x(clock, paused: false);

        clock.TogglePause();
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(seconds));
        ShouldBeUnchangedAt1x(clock, paused: true);
        clock.TogglePause();

        Assert.Equal(0, clock.Advance(4));
        Assert.Equal("January 2100", clock.DateText);
        Assert.Equal(1, clock.Advance(2));
        Assert.Equal("February 2100", clock.DateText);
    }

    [Fact]
    public void AC9_every_bad_number_in_turn_changes_nothing()
    {
        var clock = new GameClock();
        clock.Advance(5);

        foreach (var paused in new[] { false, true })
        {
            if (paused)
            {
                clock.TogglePause();
            }

            foreach (var seconds in new[] { -1.0, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(seconds));
            }
        }

        clock.TogglePause();

        Assert.Equal(0, clock.Advance(4));
        Assert.Equal("January 2100", clock.DateText);
        Assert.Equal(1, clock.Advance(2));
        Assert.Equal("February 2100", clock.DateText);
    }

    [Fact]
    public void AC9_zero_seconds_returns_0_and_changes_nothing()
    {
        var clock = new GameClock();
        clock.Advance(5);

        Assert.Equal(0, clock.Advance(0));
        ShouldBeUnchangedAt1x(clock, paused: false);

        Assert.Equal(0, clock.Advance(4));
        Assert.Equal("January 2100", clock.DateText);
        Assert.Equal(1, clock.Advance(2));
        Assert.Equal("February 2100", clock.DateText);
    }

    /// <summary>AC-9, T7: "Advance(-0.0) … returns 0 and changes nothing (it does not throw)", running and paused.</summary>
    [Fact]
    public void AC9_negative_zero_counts_as_zero_returns_0_does_not_throw_and_changes_nothing()
    {
        var clock = new GameClock();
        clock.Advance(5);

        var running = Record.Exception(() => Assert.Equal(0, clock.Advance(-0.0)));
        Assert.Null(running);
        ShouldBeUnchangedAt1x(clock, paused: false);

        clock.TogglePause();
        var paused = Record.Exception(() => Assert.Equal(0, clock.Advance(-0.0)));
        Assert.Null(paused);
        ShouldBeUnchangedAt1x(clock, paused: true);
        clock.TogglePause();

        Assert.Equal(0, clock.Advance(4));
        Assert.Equal("January 2100", clock.DateText);
        Assert.Equal(1, clock.Advance(2));
        Assert.Equal("February 2100", clock.DateText);
    }

    /// <summary>T7: a negative number is refused however small.</summary>
    [Fact]
    public void AC9_T7_a_tiny_negative_number_throws()
    {
        var clock = new GameClock();

        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-double.Epsilon));
        Assert.Equal("January 2100", clock.DateText);
        Assert.Equal(1, clock.Advance(10));
        Assert.Equal("February 2100", clock.DateText);
    }

    /// <summary>T7: Advance(0) while paused returns 0 too.</summary>
    [Fact]
    public void AC9_T7_zero_seconds_while_paused_returns_0()
    {
        var clock = new GameClock();
        clock.TogglePause();

        Assert.Equal(0, clock.Advance(0));
        Assert.True(clock.IsPaused);
        Assert.Equal("January 2100", clock.DateText);
    }

    // --- Helpers ---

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

    /// <summary>Calls Advance(seconds) <paramref name="count"/> times, as the bar does once a frame; returns the months that began.</summary>
    private static int Frames(GameClock clock, int count, double seconds)
    {
        var months = 0;
        for (var frame = 0; frame < count; frame++)
        {
            months += clock.Advance(seconds);
        }

        return months;
    }

    private static void ShouldBeUnchangedAt1x(GameClock clock, bool paused)
    {
        Assert.Equal(2100, clock.Year);
        Assert.Equal(1, clock.Month);
        Assert.Equal("January 2100", clock.DateText);
        Assert.Equal(1.0, clock.Speed);
        Assert.Equal(paused, clock.IsPaused);
    }

    private static void WithCulture(string name, Action action)
    {
        var culture = CultureInfo.CurrentCulture;
        var uiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(name);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);
            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = uiCulture;
        }
    }
}
