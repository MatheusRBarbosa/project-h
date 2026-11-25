using Godot;

namespace ProjectH.UI;

/// <summary>
/// The description box beside the suggestion list (spec 009 E5): shows the description of the highlighted entry,
/// centred on the list vertically, to the right of the list with a 4 px gap, or to its left when there is no room
/// in the window. When neither side
/// has room, it goes on the side with more, narrowed to fit, and is not shown below 120 px. Hidden when the
/// highlighted entry has none or the list is closed. It never takes the keyboard or the mouse.
/// </summary>
public partial class CompletionDescription : PanelContainer
{
    private const float Gap = 4;
    private const float TextWidth = 280;

    /// <summary>With less room than this beside the list, the box is not shown (E5).</summary>
    private const float MinWidth = 120;

    private CodeInput _codeInput = null!;
    private Label _text = null!;

    /// <summary>What the box shows and where, last time: unchanged, nothing is laid out again.</summary>
    private (string Description, Rect2 List, Vector2 Window) _shownAt;

    public override void _Ready()
    {
        _codeInput = GetNode<CodeInput>("%CodeInput");
        _text = GetNode<Label>("%CompletionDescriptionText");
        Hide();
    }

    public override void _Process(double delta) => Refresh();

    /// <summary>Updates the box at once from %CodeInput's list and highlight.</summary>
    public void Refresh()
    {
        var description = _codeInput.HighlightedDescription;
        if (description is null)
        {
            Hide();
            return;
        }

        var list = _codeInput.GetGlobalTransform() * _codeInput.CompletionListRect();
        var window = GetViewportRect().Size;
        var place = (description, list, window);
        if (Visible && place == _shownAt)
        {
            return;
        }

        _shownAt = place;
        _text.Text = description;
        Fit(TextWidth);

        // Right of the list, or left of it; when neither has room, the side with more room, narrowed to fit.
        var roomRight = window.X - (list.End.X + Gap);
        var roomLeft = list.Position.X - Gap;
        var toRight = Size.X <= roomRight || (Size.X > roomLeft && roomRight >= roomLeft);
        var room = toRight ? roomRight : roomLeft;
        if (Size.X > room)
        {
            if (room < MinWidth)
            {
                Hide();
                return;
            }

            Fit(room - GetThemeStylebox("panel").GetMinimumSize().X);
        }

        // Centred on the list vertically, shifted just enough to stay inside the window.
        var x = toRight ? list.End.X + Gap : list.Position.X - Gap - Size.X;
        var y = Mathf.Max(0, Mathf.Min(list.GetCenter().Y - Size.Y / 2, window.Y - Size.Y));
        GlobalPosition = new Vector2(x, y);
        Show();
    }

    /// <summary>Wraps the text at most <paramref name="width"/> wide and sizes the box to it.</summary>
    private void Fit(float width)
    {
        CodeInput.FitWrapped(_text, width);
        ResetSize();
    }
}
