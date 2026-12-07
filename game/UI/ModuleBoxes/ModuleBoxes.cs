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
/// <see cref="RefreshInterval"/> seconds. A refresh changes value texts only. The boxes are the only children of this
/// container, so it lays them out. Everything runs on the main thread (spec 007 N6).
/// </summary>
public partial class ModuleBoxes : GridContainer
{
    /// <summary>Seconds between automatic refreshes while the game runs.</summary>
    public double RefreshInterval { get; } = 0.5;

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

    /// <summary>A card: the module name over a hairline, then one row per variable (name left, value right).</summary>
    private PanelContainer CreateBox(ModuleInfo module)
    {
        var box = new PanelContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill,
        };

        // Spec 035 F3: rows 2 px apart, so the 14 rows of Utilities fit a third of the sandbox at 1152 x 648.
        var rows = new VBoxContainer { ThemeTypeVariation = "BoxRows" };
        box.AddChild(rows);
        rows.AddChild(new Label { Text = module.Name, ThemeTypeVariation = "BoxTitle" });
        rows.AddChild(new HSeparator());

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
