using Godot;
using ProjectH.Scripting.World;

namespace ProjectH.UI;

/// <summary>
/// Spec 038: the small card at the lower left of the City stage that shows the grid cell and the nearest grid corner
/// under the mouse. The stage works out what to show every frame (<see cref="ShowText"/>, <see cref="Hide"/>); the card
/// only shows it. It keeps the size of its widest text, so it does not jump as the numbers change (A6).
/// </summary>
public partial class CellLabel : PanelContainer
{
    private Label _text = null!;

    public override void _Ready()
    {
        _text = GetNode<Label>("%Text");

        // A6: as large as the widest text the label can show, the block of lines centred in it.
        var widest = CityLayout.LabelText(new GridCell(-20, -20), new GridCorner(-20, -20));
        var shown = _text.Text;
        _text.Text = widest;
        var textSize = _text.GetMinimumSize();
        _text.Text = shown;
        _text.CustomMinimumSize = new Vector2(0, textSize.Y);
        CustomMinimumSize = textSize + GetThemeStylebox("panel").GetMinimumSize();
    }

    /// <summary>Shows the card with these lines.</summary>
    public void ShowText(string text)
    {
        _text.Text = text;
        Visible = true;
    }
}
