using Godot;
using ProjectH.Entities;
using ProjectH.Scripting.Simulation;
using ProjectH.UI;

namespace ProjectH.Stages;

/// <summary>
/// The sandbox stage (spec 011): the city, its module boxes, the code editor window over them, and the clock bar
/// (spec 012) over the window, in the top band. The bar runs on its own. This script only
/// connects them: the editor and the boxes share the one city of %City, the clock's time goes to the editor's program
/// runner (spec 031), each month the clock begins runs the month step on it (spec 016) and then lets a program waiting
/// at wait_month() go on, the boxes refresh after every month, and
/// Ctrl+Tab (the <c>toggle_code_editor</c> action) hides and shows the editor window.
/// While it is in the tree its window cannot be made smaller than the sandbox's own minimum size, 1152 x 648 (spec 014
/// R3); if the window is forced smaller anyway, the sandbox keeps that size from the top-left and is cut off (R4).
/// </summary>
public partial class Sandbox : Control
{
    private static readonly StringName ToggleAction = "toggle_code_editor";
    private static readonly StringName ChartsAction = "toggle_charts";

    private EditorWindow _window = null!;
    private ChartsWindow _charts = null!;

    // Spec 016: the one simulation of the sandbox, seeded at launch.
    private readonly CitySimulation _simulation = new CitySimulation(new SeededRandom(unchecked((int)GD.Randi())));
    private Vector2I _windowMinSizeBefore;

    public override void _EnterTree()
    {
        var window = GetWindow();
        _windowMinSizeBefore = window.MinSize;
        window.MinSize = (Vector2I)CustomMinimumSize;
    }

    public override void _ExitTree() => GetWindow().MinSize = _windowMinSizeBefore;

    public override void _Ready()
    {
        var city = GetNode<CityNode>("%City");
        var boxes = GetNode<ModuleBoxes>("%ModuleBoxes");
        _window = GetNode<EditorWindow>("%CodeEditorWindow");

        boxes.ShowCity(city.State);
        _window.Editor.UseCity(city.State);
        // Spec 031 B6: the clock's time goes to the editor's runner, and every month that begins runs the month step
        // (spec 016), then tells the runner. The boxes show the month step at once and a running program's changes at
        // their next timed refresh (B8).
        var clockBar = GetNode<ClockBar>("%ClockBar");
        clockBar.Ticked += clockSeconds =>
        {
            // Spec 042 F1: incidents live on the clock, before any MonthBegan the bar raises after this time.
            _simulation.Advance(city.State, clockSeconds);
            _window.Editor.Advance(clockSeconds);
        };
        clockBar.MonthBegan += _ =>
        {
            _simulation.Step(city.State);
            // Spec 054 B2: the month that began is recorded right after its step, before the runner is told.
            city.State.History.Record(city.State, clockBar.Year, clockBar.Month);
            _window.Editor.MonthBegan();
            boxes.Refresh();
        };
        // The console shows what the program printed once per clock step, however many months it crossed.
        clockBar.Advanced += _window.Editor.ShowConsole;

        // Spec 054 B2, C2, C10: the starting city is recorded for the clock's first month; the Charts window shows it.
        _charts = GetNode<ChartsWindow>("%ChartsWindow");
        city.State.History.Record(city.State, clockBar.Year, clockBar.Month);
        _charts.Use(city.State.History, _window);
        clockBar.ChartsPressed += _charts.Toggle;
    }

    /// <summary>
    /// Ctrl+Tab, matched exactly and never as a held key's repeat, wherever the focus is (K2). Handled here, before
    /// any control sees the key, so it never reaches the code area. While a dialog or a menu is open it does nothing (K3).
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed(ToggleAction, allowEcho: false, exactMatch: true))
        {
            GetViewport().SetInputAsHandled();
            if (!MenuOrDialogOpen())
            {
                _window.Toggle();
            }
        }
        else if (@event.IsActionPressed(ChartsAction, allowEcho: false, exactMatch: true))
        {
            // Spec 054 C2: Ctrl+G shows and hides the Charts window, under the same rules as Ctrl+Tab.
            GetViewport().SetInputAsHandled();
            if (!MenuOrDialogOpen())
            {
                _charts.Toggle();
            }
        }
    }

    private bool MenuOrDialogOpen()
    {
        foreach (var window in GetViewport().GetEmbeddedSubwindows())
        {
            if (window.Visible && window is PopupMenu or AcceptDialog)
            {
                return true;
            }
        }

        return false;
    }
}
