using Godot;

namespace ProjectH.Stages;

/// <summary>
/// Spec 029 R4: the window's size at launch, set here and nowhere else. A normal window at the design size, centred on
/// the screen's usable area (the screen minus the taskbar), or maximised when that size does not fit in it. Nothing is
/// remembered between launches. The minimum size is not set here: the stages set it (spec 014 R3).
/// </summary>
public static class LaunchWindow
{
    /// <summary>R1: the design size, which is also the window's size at launch.</summary>
    public static readonly Vector2I OpeningSize = new(1920, 1080);

    /// <summary>Opens <paramref name="window"/> on the usable area of the screen it is on.</summary>
    public static void Open(Window window)
    {
        // The editor's embedded Game tab decides the size of the game it shows (R6, AC-9).
        if (Engine.IsEmbeddedInEditor())
        {
            return;
        }

        Open(window, DisplayServer.ScreenGetUsableRect(window.CurrentScreen));
    }

    /// <summary>Opens <paramref name="window"/> on <paramref name="usableArea"/>, in screen coordinates.</summary>
    public static void Open(Window window, Rect2I usableArea)
    {
        // No real screen (a headless run): nothing to fit.
        if (!usableArea.HasArea())
        {
            return;
        }

        var decorations = window.GetSizeWithDecorations() - window.Size;
        var outer = OpeningSize + decorations;
        if (outer.X > usableArea.Size.X || outer.Y > usableArea.Size.Y)
        {
            window.Mode = Window.ModeEnum.Maximized;
            return;
        }

        window.Mode = Window.ModeEnum.Windowed;
        window.Size = OpeningSize;
        var frameOffset = window.Position - window.GetPositionWithDecorations();
        window.Position = usableArea.Position + (usableArea.Size - outer) / 2 + frameOffset;
    }
}
