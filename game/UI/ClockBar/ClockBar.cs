using System;
using System.Globalization;
using Godot;
using ProjectH.Scripting.Simulation;

namespace ProjectH.UI;

/// <summary>
/// The clock bar of the sandbox (spec 012): the game date, slow down, pause/play, speed up, the speed, and under them
/// the month's progress (spec 013). The bar owns one <see cref="GameClock"/>, made at launch, and moves it on by each
/// frame's real time. Every text, every button state and the progress come from that clock; nothing here knows month names or the speeds. Only the clock follows the speed and
/// the pause: Godot's own time scale and pause are never used, so the rest of the game runs the same at every speed.
/// </summary>
public partial class ClockBar : PanelContainer
{
    /// <summary>The icon of the pause button while the clock is paused.</summary>
    [Export]
    public Texture2D? PlayIcon { get; set; }

    private readonly GameClock _clock = new();

    private Label _date = null!;
    private Label _speed = null!;
    private Button _slowDown = null!;
    private Button _pause = null!;
    private Button _speedUp = null!;
    private ProgressBar _monthProgress = null!;
    private Control _debtWarning = null!;
    private Label _debtWarningLabel = null!;
    private Texture2D? _pauseIcon;

    public override void _Ready()
    {
        _date = GetNode<Label>("%DateLabel");
        _speed = GetNode<Label>("%SpeedLabel");
        _slowDown = GetNode<Button>("%SlowDownButton");
        _pause = GetNode<Button>("%PauseButton");
        _speedUp = GetNode<Button>("%SpeedUpButton");
        _monthProgress = GetNode<ProgressBar>("%MonthProgress");
        _pauseIcon = _pause.Icon;
        _debtWarning = GetNode<Control>("%DebtWarning");
        _debtWarningLabel = GetNode<Label>("%DebtWarningLabel");

        GetNode<Button>("%ChartsButton").Pressed += () => ChartsPressed?.Invoke();
        _slowDown.Pressed += SlowDown;
        _pause.Pressed += TogglePause;
        _speedUp.Pressed += SpeedUp;

        Year = _clock.Year;
        Month = _clock.Month;
        KeepWidthSteady();
        ShowDate();
        ShowSpeed();
        ShowMonthProgress();
    }

    public override void _Process(double delta)
    {
        Advance(delta);
        PlaceDebtWarning();
    }

    /// <summary>
    /// Spec 054 B2: the year of the clock's current month, or, while <see cref="MonthBegan"/> is raised, of the month
    /// that began (a step that crosses several months raises each in date order).
    /// </summary>
    public int Year { get; private set; }

    /// <summary>Spec 054 B2: the month (1 to 12) that goes with <see cref="Year"/>.</summary>
    public int Month { get; private set; }

    /// <summary>Spec 054 C2: raised when the Charts button is clicked.</summary>
    public event Action? ChartsPressed;

    /// <summary>Whether the clock is paused (spec 064 B4: construction sites wait while it is).</summary>
    public bool IsPaused => _clock.IsPaused;

    /// <summary>Spec 068 B2: whether the clock was stopped for good (the city failed).</summary>
    public bool IsStopped => _clock.IsStopped;

    /// <summary>
    /// Spec 068 B2: stops the clock for good, during the <see cref="MonthBegan"/> of the month that failed: the bar keeps
    /// showing that month with an empty progress bar, raises no <see cref="Ticked"/> or <see cref="MonthBegan"/> again
    /// (also for the rest of the update that crossed it), and its three clock buttons are disabled. Charts still works.
    /// </summary>
    public void Stop()
    {
        _clock.Stop();
        _date.Text = GameClock.MonthText(Year, Month);
        _monthProgress.Value = 0;
        _slowDown.Disabled = true;
        _pause.Disabled = true;
        _speedUp.Disabled = true;
    }

    /// <summary>
    /// Spec 068 C1, C2: shows <paramref name="text"/> on the small card under the bar, or hides the card for null.
    /// </summary>
    public void ShowDebtWarning(string? text)
    {
        _debtWarningLabel.Text = text ?? "";
        _debtWarning.Visible = text != null;
        PlaceDebtWarning();
    }

    // C2: the warning card, as small as its text, centred under the bar's card with a gap of DebtWarningGap.
    private const float DebtWarningGap = 4;

    private void PlaceDebtWarning()
    {
        if (!_debtWarning.Visible)
        {
            return;
        }

        _debtWarning.ResetSize();
        var bar = GetGlobalRect();
        _debtWarning.GlobalPosition = new Vector2(
            bar.GetCenter().X - _debtWarning.Size.X / 2, bar.End.Y + DebtWarningGap);
    }

    /// <summary>
    /// Moves the clock on by <paramref name="realSeconds"/> of real time and shows the date and the month's progress
    /// (what every frame does). Spec 031 B6: the clock time that passed is raised as <see cref="Ticked"/>, split at
    /// every month's start, with <see cref="MonthBegan"/> between the parts, in time order. A part of no time is not raised.
    /// Once they all are, <see cref="Advanced"/> is raised.
    /// </summary>
    public void Advance(double realSeconds)
    {
        MoveClockOn(realSeconds);
        Advanced?.Invoke();
    }

    /// <summary>Spec 031 B6: raised every time the clock moves on, with the clock seconds that passed (real seconds × speed), never 0.</summary>
    [Signal]
    public delegate void TickedEventHandler(double clockSeconds);

    /// <summary>Raised once for every month that begins, oldest first, with that month's date text (spec 015).</summary>
    [Signal]
    public delegate void MonthBeganEventHandler(string dateText);

    /// <summary>
    /// Raised at the end of every <see cref="Advance"/>, after its <see cref="Ticked"/> and <see cref="MonthBegan"/>:
    /// what follows the clock and is costly to show (the console) is shown once, however many months one step crossed.
    /// </summary>
    public event Action? Advanced;

    private void MoveClockOn(double realSeconds)
    {
        if (_clock.IsStopped)
        {
            // Spec 068 B2: a stopped clock shows what it showed and raises nothing.
            return;
        }

        var wasPaused = _clock.IsPaused;
        var clockSeconds = realSeconds * _clock.Speed;
        var intoMonthBefore = _clock.MonthProgress * GameClock.SecondsPerMonth;

        var (yearBefore, monthBefore) = (_clock.Year, _clock.Month);
        var months = _clock.Advance(realSeconds);
        if (months > 0)
        {
            ShowDate();
        }

        ShowMonthProgress();

        if (wasPaused || clockSeconds <= 0)
        {
            return;
        }

        if (months == 0)
        {
            EmitTicked(clockSeconds);
            return;
        }

        // The rest of the month the clock was in, then each month that began (spec 015 A2: oldest first) followed by
        // the time spent in it: a whole month for every one but the last, which is the current month.
        EmitTicked(GameClock.SecondsPerMonth - intoMonthBefore);
        for (var monthsAgo = months - 1; monthsAgo >= 0; monthsAgo--)
        {
            // Spec 054 B2: the month that begins, counted on from the month the clock was in.
            var monthIndex = monthBefore - 1 + (months - monthsAgo);
            Year = yearBefore + monthIndex / 12;
            Month = monthIndex % 12 + 1;
            EmitSignal(SignalName.MonthBegan, _clock.DateTextMonthsAgo(monthsAgo));
            if (_clock.IsStopped)
            {
                // Spec 068 B2: that month's step stopped the clock; the months after it are never raised.
                return;
            }

            EmitTicked(monthsAgo > 0 ? GameClock.SecondsPerMonth : _clock.MonthProgress * GameClock.SecondsPerMonth);
        }
    }

    private void EmitTicked(double clockSeconds)
    {
        if (clockSeconds > 0)
        {
            EmitSignal(SignalName.Ticked, clockSeconds);
        }
    }

    private void SlowDown()
    {
        _clock.SlowDown();
        ShowSpeed();
    }

    private void SpeedUp()
    {
        _clock.SpeedUp();
        ShowSpeed();
    }

    private void TogglePause()
    {
        _clock.TogglePause();
        _pause.Icon = _clock.IsPaused ? PlayIcon : _pauseIcon;
    }

    private void ShowDate() => _date.Text = _clock.DateText;

    private void ShowMonthProgress() => _monthProgress.Value = _clock.MonthProgress;

    private void ShowSpeed()
    {
        _speed.Text = _clock.SpeedText;
        _slowDown.Disabled = !_clock.CanSlowDown;
        _speedUp.Disabled = !_clock.CanSpeedUp;
    }

    /// <summary>
    /// U5: the labels are as wide as their widest text, so the bar keeps its width as the date and speed change. The
    /// date label fits every month of any four-digit year (its widest digit four times); the speed label every speed.
    /// The texts come from a scratch clock.
    /// </summary>
    private void KeepWidthSteady()
    {
        var dates = new GameClock();
        var widestYear = 4 * WidestDigit(_date);
        var dateWidth = 0f;
        for (var month = 0; month < 12; month++)
        {
            var text = dates.DateText;
            var year = dates.Year.ToString(CultureInfo.InvariantCulture);
            dateWidth = Mathf.Max(dateWidth, TextWidth(_date, text[..^year.Length]) + widestYear);
            dates.Advance(GameClock.SecondsPerMonth);
        }

        var speeds = new GameClock();
        while (speeds.CanSlowDown)
        {
            speeds.SlowDown();
        }

        var speedWidth = TextWidth(_speed, speeds.SpeedText);
        while (speeds.CanSpeedUp)
        {
            speeds.SpeedUp();
            speedWidth = Mathf.Max(speedWidth, TextWidth(_speed, speeds.SpeedText));
        }

        _date.CustomMinimumSize = new Vector2(Mathf.Ceil(dateWidth), 0);
        _speed.CustomMinimumSize = new Vector2(Mathf.Ceil(speedWidth), 0);
    }

    private static float WidestDigit(Label label)
    {
        var widest = 0f;
        for (var digit = '0'; digit <= '9'; digit++)
        {
            widest = Mathf.Max(widest, TextWidth(label, digit.ToString()));
        }

        return widest;
    }

    private static float TextWidth(Label label, string text)
        => label.GetThemeFont("font").GetStringSize(text, HorizontalAlignment.Left, -1, label.GetThemeFontSize("font_size")).X;
}
