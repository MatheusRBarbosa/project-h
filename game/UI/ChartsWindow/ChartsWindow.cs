using System.Collections.Generic;
using Godot;
using ProjectH.Scripting.API;

namespace ProjectH.UI;

/// <summary>
/// Spec 054 C: the Charts window, a second macOS-style window like the code editor's. It shows one city's history
/// (<see cref="CityHistory"/>): the list of indicators on the left, and for the selected one its latest value, a line
/// chart and a month-by-month table. Every group, label, key, month text, value text and the scale come from Scripting
/// (C11). The window is moved by its title bar under spec 028's rules, keeps its place while the game runs, and is
/// drawn in front of the editor window when it was opened or clicked last (C3). Nothing in it takes the keyboard focus,
/// and a click on it takes the focus away from the editor (C8).
/// </summary>
public partial class ChartsWindow : PanelContainer
{
    // Spec 028 M2: the title bar's height stays above the screen's bottom, and this much width inside on each side.
    private const float TitleBarHeight = 28;
    private const float Grasp = 80;

    // C6: the month column's width, as the table's header.
    private const float MonthColumnWidth = 220;

    private Control _titleBar = null!;
    private Control[] _dots = null!;
    private VBoxContainer _list = null!;
    private Label _selectedLabel = null!;
    private Label _latestValue = null!;
    private Label _valueHeader = null!;
    private LineChart _chart = null!;
    private Label _scaleMin = null!;
    private Label _scaleMax = null!;
    private Label _firstMonth = null!;
    private Label _lastMonth = null!;
    private GridContainer _rows = null!;
    private readonly List<Button> _items = [];

    // The Control that holds the window ("the screen" of spec 028). Positions below are in its coordinates.
    private Control? _screen;

    // The other window of the screen (the code editor's), whose place in the draw order this one swaps with (C3).
    private Control? _partner;

    private CityHistory? _history;
    private int _selected;

    // What the window shows now, so it refreshes only when the history or the selection changed (C7).
    private int _shownCount = -1;
    private HistoryRecord? _shownLast;
    private int _shownSelected = -1;

    // Spec 028 M1: the drag in progress, the window's top-left and the mouse at the press, or null when there is none.
    private Vector2? _dragStart;
    private Vector2 _pressAt;

    // M5: the top-left the player left the window at, once a drag has moved it; null while it stays centred.
    private Vector2? _placed;

    public override void _Ready()
    {
        _titleBar = GetNode<Control>("%TitleBar");
        _dots = [GetNode<Control>("%CloseDot"), GetNode<Control>("%MinimizeDot"), GetNode<Control>("%ZoomDot")];
        _list = GetNode<VBoxContainer>("%IndicatorList");
        _selectedLabel = GetNode<Label>("%SelectedIndicator");
        _latestValue = GetNode<Label>("%LatestValue");
        _valueHeader = GetNode<Label>("%ValueHeader");
        _chart = GetNode<LineChart>("%Chart");
        _scaleMin = GetNode<Label>("%ScaleMin");
        _scaleMax = GetNode<Label>("%ScaleMax");
        _firstMonth = GetNode<Label>("%FirstMonth");
        _lastMonth = GetNode<Label>("%LastMonth");
        _rows = GetNode<GridContainer>("%TableRows");
        _titleBar.GuiInput += OnTitleBarInput;

        BuildList();
        NeverTakeFocus(this);

        _screen = GetParentControl();
        if (_screen != null)
        {
            _screen.Resized += OnScreenResized;
        }
    }

    /// <summary>
    /// C10: the history this window shows, and the editor window it shares the screen with (C3: whichever was opened
    /// or clicked last is drawn in front). Both windows must have the same parent.
    /// </summary>
    public void Use(CityHistory history, Control editorWindow)
    {
        _history = history;
        _partner = editorWindow;
        // C3: the editor shown again (Ctrl+Tab) comes in front.
        _partner.VisibilityChanged += () =>
        {
            if (_partner.Visible)
            {
                PutBehind(_partner);
            }
        };
        Refresh();
    }

    /// <summary>C2: hides the window if it is shown, shows it in front of the editor window if it is hidden.</summary>
    public void Toggle()
    {
        if (Visible)
        {
            // Spec 028 M8: hiding ends a drag in progress.
            _dragStart = null;
            Hide();
            return;
        }

        Show();
        if (_partner != null)
        {
            PutBehind(_partner, inFront: true);
        }

        Refresh();
    }

    public override void _Process(double delta)
    {
        if (Visible)
        {
            Refresh();
        }
    }

    /// <summary>
    /// C3, C8: a left press on the window brings it in front and takes the focus away (nothing in it keeps it); a press
    /// on the editor window puts this one behind it. Spec 028 M1: while a drag is in progress, every motion places the
    /// window and the left button's release ends the drag. The events are left unhandled so the GUI still sees them.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && Visible)
        {
            var hovered = GetViewport().GuiGetHoveredControl();
            if (hovered != null && (hovered == this || IsAncestorOf(hovered)))
            {
                GetViewport().GuiReleaseFocus();
                if (_partner != null)
                {
                    PutBehind(_partner, inFront: true);
                }
            }
            else if (hovered != null && _partner != null && (hovered == _partner || _partner.IsAncestorOf(hovered)))
            {
                PutBehind(_partner);
            }
        }

        if (_dragStart is not { } start)
        {
            return;
        }

        switch (@event)
        {
            case InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left }:
                _dragStart = null;
                break;
            case InputEventMouseMotion motion:
                var at = Clamp(start + ToScreen(motion.Position) - _pressAt);
                if (_placed != null || !at.IsEqualApprox(Position))
                {
                    _placed = at;
                    Place(at);
                }

                break;
        }
    }

    /// <summary>C4: the group names as headers and the indicators' labels under them, in the order of table A.</summary>
    private void BuildList()
    {
        string? group = null;
        var indicators = CityHistory.Indicators;
        for (var i = 0; i < indicators.Count; i++)
        {
            if (indicators[i].Group != group)
            {
                group = indicators[i].Group;
                _list.AddChild(new Label { Text = group, ThemeTypeVariation = "ChartsHeader", MouseFilter = MouseFilterEnum.Ignore });
            }

            var index = i;
            var item = new Button { Text = indicators[i].Label, Alignment = HorizontalAlignment.Left, FocusMode = FocusModeEnum.None };
            item.Pressed += () => Select(index);
            _list.AddChild(item);
            _items.Add(item);
        }

        Select(0);
    }

    private void Select(int index)
    {
        _selected = index;
        for (var i = 0; i < _items.Count; i++)
        {
            _items[i].ThemeTypeVariation = i == index ? "ChartsItemSelected" : "ChartsItem";
        }

        Refresh();
    }

    /// <summary>C5, C6, C7: shows the selected indicator's history, when it or the selection changed.</summary>
    private void Refresh()
    {
        var records = _history?.Records ?? [];
        var last = records.Count > 0 ? records[^1] : null;
        if (records.Count == _shownCount && last == _shownLast && _selected == _shownSelected)
        {
            return;
        }

        _shownCount = records.Count;
        _shownLast = last;
        _shownSelected = _selected;

        var indicator = CityHistory.Indicators[_selected];
        _selectedLabel.Text = indicator.Label;
        _valueHeader.Text = indicator.Label;
        var values = _history?.Series(indicator.Key) ?? [];
        _latestValue.Text = last != null ? CityHistory.ValueText(values[^1]) : "";
        _firstMonth.Text = records.Count > 0 ? records[0].MonthText : "";
        _lastMonth.Text = records.Count > 1 ? last!.MonthText : "";

        var (min, max) = ChartScale.Range(values);
        _scaleMin.Text = CityHistory.ValueText(min);
        _scaleMax.Text = CityHistory.ValueText(max);
        _chart.ShowValues(values, min, max);

        ShowTable(records, values);
    }

    /// <summary>C6: one row per record, the latest first; the labels are kept and reused, the ones not needed hidden.</summary>
    private void ShowTable(IReadOnlyList<HistoryRecord> records, IReadOnlyList<double> values)
    {
        while (_rows.GetChildCount() < 2 * records.Count)
        {
            var label = new Label { ThemeTypeVariation = "ChartsTable", MouseFilter = MouseFilterEnum.Ignore };
            if (_rows.GetChildCount() % 2 == 0)
            {
                label.CustomMinimumSize = new Vector2(MonthColumnWidth, 0);
            }

            _rows.AddChild(label);
        }

        for (var i = 0; i < _rows.GetChildCount(); i++)
        {
            var label = _rows.GetChild<Label>(i);
            var row = i / 2;
            label.Visible = row < records.Count;
            if (!label.Visible)
            {
                continue;
            }

            var record = records.Count - 1 - row;
            label.Text = i % 2 == 0 ? records[record].MonthText : CityHistory.ValueText(values[record]);
        }
    }

    /// <summary>
    /// C3: moves this window just behind <paramref name="other"/> in the draw order, or just in front of it, leaving
    /// everything else (the clock bar after them both) where it is.
    /// </summary>
    private void PutBehind(Control other, bool inFront = false)
    {
        var parent = GetParent();
        if (other.GetParent() != parent)
        {
            return;
        }

        var mine = GetIndex();
        var theirs = other.GetIndex();
        if (inFront ? mine < theirs : mine > theirs)
        {
            parent.MoveChild(this, theirs);
        }
    }

    /// <summary>C8: nothing in the window takes the keyboard focus, its scroll bars included.</summary>
    private static void NeverTakeFocus(Node node)
    {
        if (node is Control control)
        {
            control.FocusMode = FocusModeEnum.None;
        }

        foreach (var child in node.GetChildren(includeInternal: true))
        {
            NeverTakeFocus(child);
        }
    }

    /// <summary>Spec 028 M1, M3: a left press on the title bar, outside the three dots, starts a drag.</summary>
    private void OnTitleBarInput(InputEvent @event)
    {
        if (_screen == null
            || @event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press
            || OnADot(_titleBar.GetGlobalTransform() * press.Position))
        {
            return;
        }

        _dragStart = Position;
        _pressAt = ToScreen(_titleBar.GetGlobalTransformWithCanvas() * press.Position);
        _titleBar.AcceptEvent();
    }

    /// <summary>Spec 028 M5: a moved window keeps its top-left, clamped for the new screen size; one never moved stays centred.</summary>
    private void OnScreenResized()
    {
        if (_placed is { } placed)
        {
            Place(Clamp(placed));
        }
    }

    /// <summary>Puts the window's top-left at <paramref name="at"/>, keeping its size (C1).</summary>
    private void Place(Vector2 at)
    {
        var screenSize = _screen!.Size;
        var size = Size;
        OffsetLeft = at.X - AnchorLeft * screenSize.X;
        OffsetRight = OffsetLeft + size.X - (AnchorRight - AnchorLeft) * screenSize.X;
        OffsetTop = at.Y - AnchorTop * screenSize.Y;
        OffsetBottom = OffsetTop + size.Y - (AnchorBottom - AnchorTop) * screenSize.Y;
    }

    /// <summary>Spec 028 M2: the title bar stays reachable, with at least <see cref="Grasp"/> of the window inside each side.</summary>
    private Vector2 Clamp(Vector2 at)
    {
        var screenSize = _screen!.Size;
        return new Vector2(
            Mathf.Clamp(at.X, Grasp - Size.X, screenSize.X - Grasp),
            Mathf.Clamp(at.Y, 0, screenSize.Y - TitleBarHeight));
    }

    private bool OnADot(Vector2 globalPoint)
    {
        foreach (var dot in _dots)
        {
            if (dot.GetGlobalRect().HasPoint(globalPoint))
            {
                return true;
            }
        }

        return false;
    }

    private Vector2 ToScreen(Vector2 viewportPoint) => _screen!.GetGlobalTransformWithCanvas().AffineInverse() * viewportPoint;
}
