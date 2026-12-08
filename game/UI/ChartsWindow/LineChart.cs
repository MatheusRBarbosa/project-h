using System;
using System.Collections.Generic;
using Godot;

namespace ProjectH.UI;

/// <summary>
/// Spec 054 C5: the Charts window's line chart. One point per value, oldest at the left and latest at the right, evenly
/// spaced, joined by straight lines; the vertical scale is given (ChartScale.Range). A value that is not a finite
/// number gets no point and the line joins the points either side (B7).
/// </summary>
public partial class LineChart : Control
{
    // C9: the line 2 px in #0A84FF, with small dots at the points.
    private static readonly Color LineColour = new("#0A84FF");
    private const float LineWidth = 2;
    private const float DotRadius = 3;

    // Room kept free around the points so the dots are drawn whole.
    private const float Inset = 6;

    private IReadOnlyList<double> _values = Array.Empty<double>();
    private double _min;
    private double _max = 1;

    /// <summary>The drawn points, one per finite value, oldest first, in this control's own coordinates.</summary>
    public Vector2[] Points { get; private set; } = [];

    public override void _Ready() => Resized += Layout;

    /// <summary>Shows these values on a scale from <paramref name="min"/> to <paramref name="max"/>.</summary>
    public void ShowValues(IReadOnlyList<double> values, double min, double max)
    {
        _values = values;
        _min = min;
        _max = max;
        Layout();
    }

    private void Layout()
    {
        var points = new List<Vector2>();
        var count = _values.Count;
        var width = Size.X - 2 * Inset;
        var height = Size.Y - 2 * Inset;
        var span = _max - _min;
        for (var i = 0; i < count; i++)
        {
            var value = _values[i];
            if (!double.IsFinite(value))
            {
                continue;
            }

            var x = count == 1 ? Size.X / 2 : Inset + width * i / (count - 1);
            var y = Inset + (float)((_max - value) / span) * height;
            points.Add(new Vector2(x, y));
        }

        Points = points.ToArray();
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (Points.Length > 1)
        {
            DrawPolyline(Points, LineColour, LineWidth, antialiased: true);
        }

        foreach (var point in Points)
        {
            DrawCircle(point, DotRadius, LineColour, antialiased: true);
        }
    }
}
