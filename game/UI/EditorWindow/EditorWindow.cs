using Godot;

namespace ProjectH.UI;

/// <summary>
/// The code editor as a macOS-style window (spec 011 W1): a title bar with three dots that do nothing, over the code
/// editor. The frame, the bar and the dots are drawn by their theme styles; this script hides and shows the window and
/// moves it when its title bar is dragged (spec 028). Hiding keeps the editor's state, so showing it again brings back
/// the same files, text and caret.
/// </summary>
public partial class EditorWindow : PanelContainer
{
    // Spec 028 M2: the title bar's height stays above the screen's bottom, and this much width inside on each side.
    private const float TitleBarHeight = 28;
    private const float Grasp = 80;

    private Control _titleBar = null!;
    private Control[] _dots = null!;

    // The Control that holds the window ("the screen" of spec 028). Positions below are in its coordinates.
    private Control? _screen;

    // The drag in progress (M1): the window's top-left and the mouse at the press, or null when there is none.
    private Vector2? _dragStart;
    private Vector2 _pressAt;

    // M5, M8: the top-left the player left the window at, once a drag has moved it; null while it stays centred.
    private Vector2? _placed;

    /// <summary>The code editor inside the window.</summary>
    public CodeEditor Editor { get; private set; } = null!;

    public override void _Ready()
    {
        Editor = GetNode<CodeEditor>("%CodeEditor");
        _titleBar = GetNode<Control>("%TitleBar");
        _dots = [GetNode<Control>("%CloseDot"), GetNode<Control>("%MinimizeDot"), GetNode<Control>("%ZoomDot")];
        _titleBar.GuiInput += OnTitleBarInput;

        // Spec 054 C3, spec 068 D2: the editor shown (Ctrl+Tab) or pressed comes in front of the other windows.
        AddToGroup(MacWindow.WindowGroup);
        VisibilityChanged += () =>
        {
            if (Visible)
            {
                MacWindow.BringToFront(this);
            }
        };

        _screen = GetParentControl();
        if (_screen != null)
        {
            _screen.Resized += OnScreenResized;
        }
    }

    /// <summary>Hides the window if it is shown, shows it if it is hidden (K2).</summary>
    public void Toggle()
    {
        if (Visible)
        {
            // The suggestion list and its description close with the window and do not come back (K4).
            Editor.CloseSuggestions();
            // Spec 028 M8: hiding ends a drag in progress.
            _dragStart = null;
            Hide();
        }
        else
        {
            Show();
            Editor.FocusCode();
        }
    }

    /// <summary>M1, M3: a left press on the title bar, outside the three dots, starts a drag.</summary>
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
        // M8: a drag closes the suggestion list and its description; the focus stays where it is (M4).
        Editor.CloseSuggestions();
        _titleBar.AcceptEvent();
    }

    /// <summary>
    /// M1: while a drag is in progress, every motion places the window and the left button's release ends the drag.
    /// Read here rather than on the title bar so the drag follows the mouse anywhere, even outside the game window. A
    /// left press on the window first brings it in front of the other windows (spec 054 C3).
    /// The events are left unhandled so the GUI still sees the release.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && IsVisibleInTree())
        {
            var hovered = GetViewport().GuiGetHoveredControl();
            if (hovered != null && (hovered == this || IsAncestorOf(hovered)))
            {
                MacWindow.BringToFront(this);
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
                // M8: the window counts as moved from the first motion that changes its position, and stays so.
                if (_placed != null || !at.IsEqualApprox(Position))
                {
                    _placed = at;
                    Place(at);
                }

                break;
        }
    }

    /// <summary>M5: a moved window keeps its top-left, clamped for the new screen size; one never moved stays centred.</summary>
    private void OnScreenResized()
    {
        if (_placed is { } placed)
        {
            Place(Clamp(placed));
        }
    }

    /// <summary>
    /// Puts the window's top-left at <paramref name="at"/>. The anchors stay as the stage set them, so the window keeps
    /// its share of the screen's size; equal left and right offsets (and top and bottom) only shift it.
    /// </summary>
    private void Place(Vector2 at)
    {
        var screenSize = _screen!.Size;
        OffsetLeft = OffsetRight = at.X - AnchorLeft * screenSize.X;
        OffsetTop = OffsetBottom = at.Y - AnchorTop * screenSize.Y;
    }

    /// <summary>M2: the title bar stays reachable, with at least <see cref="Grasp"/> px of the window inside each side.</summary>
    private Vector2 Clamp(Vector2 at)
    {
        var screenSize = _screen!.Size;
        var width = (AnchorRight - AnchorLeft) * screenSize.X;
        return new Vector2(
            Mathf.Clamp(at.X, Grasp - width, screenSize.X - Grasp),
            Mathf.Clamp(at.Y, 0, screenSize.Y - TitleBarHeight));
    }

    /// <summary>M8: "the dots" are their own rectangles; the gaps and padding around them belong to the title bar.</summary>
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
