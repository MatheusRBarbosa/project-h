using Godot;

namespace ProjectH.UI;

/// <summary>
/// A macOS-style window of a fixed size over the city (spec 054 C1, spec 068 D1): a 28-high title bar (%TitleBar) with
/// three dots that do nothing (%CloseDot, %MinimizeDot, %ZoomDot). It is moved by its title bar under spec 028's rules
/// and keeps its place while the game runs. Every window of the screen joins <see cref="WindowGroup"/>; the one shown
/// or pressed last is drawn in front of the others (<see cref="BringToFront"/>), and what comes after them all in the
/// screen (the clock bar) stays in front. A left press on the window takes the focus away from the editor.
/// </summary>
public partial class MacWindow : PanelContainer
{
    /// <summary>The windows of a screen whose draw order follows the last one shown or pressed.</summary>
    public static readonly StringName WindowGroup = "mac_windows";

    // Spec 028 M2: the title bar's height stays above the screen's bottom, and this much width inside on each side.
    private const float TitleBarHeight = 28;
    private const float Grasp = 80;

    private Control _titleBar = null!;
    private Control[] _dots = null!;

    // The Control that holds the window ("the screen" of spec 028). Positions below are in its coordinates.
    private Control? _screen;

    // Spec 028 M1: the drag in progress, the window's top-left and the mouse at the press, or null when there is none.
    private Vector2? _dragStart;
    private Vector2 _pressAt;

    // M5: the top-left the player left the window at, once a drag has moved it; null while it stays centred.
    private Vector2? _placed;

    public override void _Ready()
    {
        AddToGroup(WindowGroup);
        _titleBar = GetNode<Control>("%TitleBar");
        _dots = [GetNode<Control>("%CloseDot"), GetNode<Control>("%MinimizeDot"), GetNode<Control>("%ZoomDot")];
        _titleBar.GuiInput += OnTitleBarInput;

        // Spec 028 M8: hiding ends a drag in progress.
        VisibilityChanged += () =>
        {
            if (!Visible)
            {
                _dragStart = null;
            }
        };

        _screen = GetParentControl();
        if (_screen != null)
        {
            _screen.Resized += OnScreenResized;
        }
    }

    /// <summary>
    /// Moves <paramref name="window"/> in front of every other window of <see cref="WindowGroup"/> that shares its
    /// parent, leaving everything else (the clock bar after them) where it is.
    /// </summary>
    public static void BringToFront(Control window)
    {
        var parent = window.GetParent();
        if (parent == null || !window.IsInsideTree())
        {
            return;
        }

        var top = window.GetIndex();
        foreach (var node in window.GetTree().GetNodesInGroup(WindowGroup))
        {
            if (node.GetParent() == parent && node.GetIndex() > top)
            {
                top = node.GetIndex();
            }
        }

        if (top != window.GetIndex())
        {
            parent.MoveChild(window, top);
        }
    }

    /// <summary>
    /// A left press on the window brings it in front and takes the focus away. Spec 028 M1: while a drag is in progress,
    /// every motion places the window and the left button's release ends the drag. The events are left unhandled so the
    /// GUI still sees them.
    /// </summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && IsVisibleInTree())
        {
            var hovered = GetViewport().GuiGetHoveredControl();
            if (hovered != null && (hovered == this || IsAncestorOf(hovered)))
            {
                GetViewport().GuiReleaseFocus();
                BringToFront(this);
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
                if (_placed != null || !at.IsEqualApprox(Position))
                {
                    _placed = at;
                    Place(at);
                }

                break;
        }
    }

    /// <summary>Nothing in the window takes the keyboard focus, its scroll bars included.</summary>
    protected static void NeverTakeFocus(Node node)
    {
        if (node is Control control)
        {
            control.FocusMode = FocusModeEnum.None;
        }

        foreach (var child in node.GetChildren(includeInternal: true))
        {
            NeverTakeFocus(child);
        }
    }

    /// <summary>Spec 028 M1, M3: a left press on the title bar, outside the three dots, starts a drag.</summary>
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
        _titleBar.AcceptEvent();
    }

    /// <summary>Spec 028 M5: a moved window keeps its top-left, clamped for the new screen size; one never moved stays centred.</summary>
    private void OnScreenResized()
    {
        if (_placed is { } placed)
        {
            Place(Clamp(placed));
        }
    }

    /// <summary>Puts the window's top-left at <paramref name="at"/>, keeping its size.</summary>
    private void Place(Vector2 at)
    {
        var screenSize = _screen!.Size;
        var size = Size;
        OffsetLeft = at.X - AnchorLeft * screenSize.X;
        OffsetRight = OffsetLeft + size.X - (AnchorRight - AnchorLeft) * screenSize.X;
        OffsetTop = at.Y - AnchorTop * screenSize.Y;
        OffsetBottom = OffsetTop + size.Y - (AnchorBottom - AnchorTop) * screenSize.Y;
    }

    /// <summary>Spec 028 M2: the title bar stays reachable, with at least <see cref="Grasp"/> of the window inside each side.</summary>
    private Vector2 Clamp(Vector2 at)
    {
        var screenSize = _screen!.Size;
        return new Vector2(
            Mathf.Clamp(at.X, Grasp - Size.X, screenSize.X - Grasp),
            Mathf.Clamp(at.Y, 0, screenSize.Y - TitleBarHeight));
    }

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
