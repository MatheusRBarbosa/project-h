using System.Collections.Generic;
using Godot;
using ProjectH.Scripting.API;

namespace ProjectH.UI;

/// <summary>
/// The Modules card (spec 007): one foldable section per built-in module, listing its variables with their
/// current values and then its methods. Modules, members and value texts all come from <see cref="CityModules"/>;
/// nothing here knows them by name. The panel only reads the city, never changes it.
///
/// Values refresh when <see cref="Refresh"/> is called (the editor calls it after every month step) and on their own every
/// <see cref="RefreshInterval"/> seconds. A refresh changes value texts only, so folding and scrolling stay as they
/// are. Everything runs on the main thread (spec 007 N6).
/// </summary>
public partial class ModulesPanel : PanelContainer
{
    /// <summary>Seconds between automatic refreshes while the game runs.</summary>
    public double RefreshInterval { get; } = 0.5;

    private readonly List<ValueRow> _values = [];
    private CityState? _city;
    private double _sinceRefresh;

    public override void _Ready()
    {
        var sections = GetNode<Container>("%Sections");
        foreach (var module in CityModules.All)
        {
            sections.AddChild(CreateSection(module));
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

    /// <summary>A folded section: variable rows (name left, value right), a hairline, then one label per method.</summary>
    private FoldableContainer CreateSection(ModuleInfo module)
    {
        var section = new FoldableContainer
        {
            Title = module.Name,
            Folded = true,
            FocusMode = FocusModeEnum.None,
            ThemeTypeVariation = "ModuleSection",
        };

        var rows = new VBoxContainer { ThemeTypeVariation = "TightList" };
        section.AddChild(rows);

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

        if (module.Variables.Count > 0 && module.Methods.Count > 0)
        {
            rows.AddChild(new HSeparator());
        }

        foreach (var method in module.Methods)
        {
            rows.AddChild(new Label
            {
                Text = $"{method.Name}({string.Join(", ", method.Parameters)})",
                ThemeTypeVariation = "ModuleMember",
            });
        }

        return section;
    }

    private sealed record ValueRow(Label Label, string Module, string Variable);
}
