using System.Collections.Generic;
using Godot;
using ProjectH.Scripting.API;

namespace ProjectH.UI;

/// <summary>
/// The module boxes of the sandbox (spec 011): one card per built-in module, in a grid, each listing the module's
/// variables with their current values. Modules, variable names and value texts all come from
/// <see cref="CityModules"/>; nothing here knows them by name. The boxes only read the city, never change it.
///
/// Values refresh when <see cref="Refresh"/> is called (the sandbox calls it after every month step) and on their own every
/// <see cref="RefreshInterval"/> seconds. A refresh changes value texts only, so each box keeps its scroll position. The boxes are the only children of this
/// container, so it lays them out. Everything runs on the main thread (spec 007 N6).
/// </summary>
public partial class ModuleBoxes : GridContainer
{
    /// <summary>Seconds between automatic refreshes while the game runs.</summary>
    public double RefreshInterval { get; } = 0.5;

    /// <summary>Spec 041 G4: the room, in units, between the values and a box's vertical scroll bar while it shows.</summary>
    private const int ScrollBarClearance = 4;

    private readonly List<ValueRow> _values = [];
    private CityState? _city;
    private double _sinceRefresh;

    public override void _Ready()
    {
        foreach (var module in CityModules.All)
        {
            AddChild(CreateBox(module));
        }
    }

    /// <summary>Shows this city from now on, starting now.</summary>
    public void ShowCity(CityState city)
    {
        _city = city;
        Refresh();
    }

    /// <summary>Updates every value text to the city's current values.</summary>
    public void Refresh()
    {
        _sinceRefresh = 0;
        if (_city is null)
        {
            return;
        }

        foreach (var row in _values)
        {
            var text = CityModules.ReadText(_city, row.Module, row.Variable);
            if (row.Label.Text != text)
            {
                row.Label.Text = text;
            }
        }
    }

    public override void _Process(double delta)
    {
        _sinceRefresh += delta;
        if (_sinceRefresh >= RefreshInterval)
        {
            Refresh();
        }
    }

    /// <summary>
    /// A card (spec 039 G3, D-167; spec 049 D2): the module name over a hairline, fixed at the top, then one row per variable (name
    /// left, value right) in a vertical scroll area that fills the rest of the box. The box's size never depends on its
    /// rows: the grid shares the space equally and the scroll area takes what is left.
    /// </summary>
    private PanelContainer CreateBox(ModuleInfo module)
    {
        // Spec 049 D2 (D-174): the box's padding is ModuleBox's, and its BoxStack keeps the title, the hairline and the
        // rows 2 apart.
        var box = new PanelContainer
        {
            ThemeTypeVariation = "ModuleBox",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };

        var content = new VBoxContainer { Name = "BoxStack", ThemeTypeVariation = "BoxStack" };
        box.AddChild(content);
        content.AddChild(new Label { Text = module.Name, ThemeTypeVariation = "BoxTitle" });
        content.AddChild(new HSeparator());

        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };
        content.AddChild(scroll);

        // G3d, D-181: rows 2 units apart, so the eight rows of InternalEvents fit; the Modules panel keeps its own spacing.
        var rows = new VBoxContainer { ThemeTypeVariation = "BoxRows", SizeFlagsHorizontal = SizeFlags.ExpandFill };

        // Spec 041 G4: while the vertical scroll bar shows, the rows leave room for it, so no value ends under or against
        // it; without the bar the values reach the box's edge.
        var clearOfBar = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        clearOfBar.AddChild(rows);
        scroll.AddChild(clearOfBar);
        var bar = scroll.GetVScrollBar();
        void LeaveRoom() => clearOfBar.AddThemeConstantOverride("margin_right", bar.Visible ? ScrollBarClearance : 0);
        LeaveRoom();
        bar.VisibilityChanged += LeaveRoom;

        foreach (var variable in module.Variables)
        {
            var row = new HBoxContainer();
            row.AddChild(new Label { Text = variable, ThemeTypeVariation = "ModuleMember" });

            var value = new Label
            {
                ThemeTypeVariation = "ModuleValue",
                HorizontalAlignment = HorizontalAlignment.Right,
                SizeFlagsHorizontal = SizeFlags.ExpandFill,
                TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
            };
            row.AddChild(value);
            rows.AddChild(row);
            _values.Add(new ValueRow(value, module.Name, variable));
        }

        return box;
    }

    private sealed record ValueRow(Label Label, string Module, string Variable);
}
