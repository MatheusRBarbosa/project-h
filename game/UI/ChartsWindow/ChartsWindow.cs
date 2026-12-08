using System.Collections.Generic;
using Godot;
using ProjectH.Scripting.API;

namespace ProjectH.UI;

/// <summary>
/// Spec 054 C: the Charts window, a second macOS-style window like the code editor's. It shows one city's history
/// (<see cref="CityHistory"/>): the list of indicators on the left, and for the selected one its latest value, a line
/// chart and a month-by-month table. Every group, label, key, month text, value text and the scale come from Scripting
/// (C11). Moving, the draw order (C3: the window opened or clicked
/// last is in front) and taking the focus away (C8) are <see cref="MacWindow"/>'s; nothing in it takes the keyboard focus.
/// </summary>
public partial class ChartsWindow : MacWindow
{
    // C6: the month column's width, as the table's header.
    private const float MonthColumnWidth = 220;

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

    private CityHistory? _history;
    private int _selected;

    // What the window shows now, so it refreshes only when the history or the selection changed (C7).
    private int _shownCount = -1;
    private HistoryRecord? _shownLast;
    private int _shownSelected = -1;

    public override void _Ready()
    {
        base._Ready();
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

        BuildList();
        NeverTakeFocus(this);
    }

    /// <summary>C10: the history this window shows.</summary>
    public void Use(CityHistory history)
    {
        _history = history;
        Refresh();
    }

    /// <summary>C2: hides the window if it is shown, shows it in front of the editor window if it is hidden.</summary>
    public void Toggle()
    {
        if (Visible)
        {
            Hide();
            return;
        }

        Show();
        BringToFront(this);
        Refresh();
    }

    public override void _Process(double delta)
    {
        if (Visible)
        {
            Refresh();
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
}
