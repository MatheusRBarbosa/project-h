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
            if (row.Value.Text != text)
            {
                row.Value.Text = text;
                Fit(row);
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

    /// <summary>A folded section: variable rows (name left, value right or below it), a hairline, then one label per method.</summary>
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
            var row = CreateRow(module.Name, variable);
            rows.AddChild(row.Box);
            _values.Add(row);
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

    /// <summary>
    /// A variable row (spec 067): a box holding the name's line and, when the value does not fit beside the name, the value
    /// on a line of its own. On the name's line the name (left) and the value (right-aligned) overlap in one container, so
    /// the value never adds to the card's minimum width; the name stays before the value in tree order.
    /// </summary>
    private ValueRow CreateRow(string module, string variable)
    {
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 0);
        var line = new MarginContainer();
        box.AddChild(line);
        var name = new Label { Text = variable, ThemeTypeVariation = "ModuleMember", SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        line.AddChild(name);
        var value = new Label
        {
            ThemeTypeVariation = "ModuleValue",
            HorizontalAlignment = HorizontalAlignment.Right,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        line.AddChild(value);

        var row = new ValueRow(box, line, name, value, module, variable);
        line.Resized += () => Callable.From(() => Fit(row)).CallDeferred();
        return row;
    }

    /// <summary>
    /// Puts the value on the name's line when its whole text fits beside the name with the usual row spacing, and on its
    /// own line under the name otherwise (spec 067 L1, L2). Rows not laid out yet are fitted when they first get a size.
    /// </summary>
    private static void Fit(ValueRow row)
    {
        // Deferred after a resize, so the row may have been freed meanwhile.
        if (!IsInstanceValid(row.Line) || !IsInstanceValid(row.Value))
        {
            return;
        }

        var width = row.Line.Size.X;
        if (width <= 0)
        {
            return;
        }

        var value = row.Value;
        var style = value.GetThemeStylebox("normal");
        var margins = style is null ? 0 : style.GetMargin(Side.Left) + style.GetMargin(Side.Right);
        var font = value.GetThemeFont("font");
        var textWidth = font.GetStringSize(value.Text, HorizontalAlignment.Left, -1, value.GetThemeFontSize("font_size")).X;
        var spacing = row.Name.GetThemeConstant("separation", "HBoxContainer");
        var room = width - row.Name.GetCombinedMinimumSize().X - spacing;
        var parent = textWidth + margins <= room ? (Control)row.Line : row.Box;
        if (value.GetParent() != parent)
        {
            value.GetParent().RemoveChild(value);
            parent.AddChild(value);
        }
    }

    private sealed record ValueRow(VBoxContainer Box, MarginContainer Line, Label Name, Label Value, string Module, string Variable);
}
