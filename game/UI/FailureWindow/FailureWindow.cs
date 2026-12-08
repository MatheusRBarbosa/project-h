using System;
using Godot;

namespace ProjectH.UI;

/// <summary>
/// Spec 068 D: the "City failed" window. It shows why the city failed (the text comes from Scripting's DeepDebt) and one
/// button, Start a new city. It cannot be closed or hidden; like the other windows it moves by its title bar and comes in
/// front when shown or pressed (<see cref="MacWindow"/>). It is 520 wide and as high as its content, centred on the screen.
/// </summary>
public partial class FailureWindow : MacWindow
{
    private Label _text = null!;

    /// <summary>Raised when Start a new city is pressed.</summary>
    public event Action? NewCityPressed;

    public override void _Ready()
    {
        base._Ready();
        _text = GetNode<Label>("%FailureText");
        GetNode<Button>("%NewCityButton").Pressed += () => NewCityPressed?.Invoke();
        MinimumSizeChanged += FitHeight;
        NeverTakeFocus(this);
    }

    /// <summary>D1: shows the window in front of the others with <paramref name="text"/> as its body.</summary>
    public void ShowFailure(string text)
    {
        _text.Text = text;
        Show();
        FitHeight();
        BringToFront(this);
    }

    /// <summary>As high as its content, keeping its centre where it is (the screen's centre until it is moved).</summary>
    private void FitHeight()
    {
        var height = GetCombinedMinimumSize().Y;
        var centre = (OffsetTop + OffsetBottom) / 2;
        OffsetTop = centre - height / 2;
        OffsetBottom = centre + height / 2;
    }
}
