using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace BgTracker;

/// <summary>
/// A transparent window over Hearthstone's client area that lets clicks through, except on its own controls, and never takes focus.
/// It waits for the game window, follows it as it moves or resizes, and turns invisible while the game is minimized or not in front.
/// </summary>
sealed class OverlayWindow : Window
{
    // Content is laid out for a game 1080 pixels high and scaled to the real height, whatever the display scaling.
    internal const double BaselineHeight = 1080;

    readonly Grid root = new();
    readonly WinEventProc onWinEvent; // kept in a field: native hooks call it for as long as the app runs
    nint game, gameHook;

    public TurnPanel Turn { get; } = new();
    public CountersPanel Counters { get; } = new();
    public TierBar TierBar { get; } = new();
    public CombatOddsPanel CombatOdds { get; } = new();
    public PinnedPanel Pinned { get; }
    public LastSeenBoardPanel LastSeenBoards { get; } = new();
    public SessionPanel Session { get; } = new();

    /// <summary>The panels by the names you hide them by, in the order they are drawn.</summary>
    public IReadOnlyList<(string Name, FrameworkElement Panel)> Panels { get; }

    /// <param name="findGame">False for an overlay that is only rendered offscreen: it never looks for the game window.</param>
    public OverlayWindow(bool findGame = true)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Opacity = 0;

        FontFamily = Look.Font;
        Pinned = new(TierBar);
        Panels = [("Turn, APM and Rating", Turn), ("Counters", Counters), ("Combat odds", CombatOdds), ("Pinned cards", Pinned),
            ("Tier list", TierBar), ("Last-seen boards", LastSeenBoards), ("Session", Session)];
        root.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) });
        foreach (var (name, _) in Panels) Show(name, true);
        Content = root;
        // As wide as the game's aspect ratio makes it at the baseline height, then scaled as a whole.
        SizeChanged += (_, _) =>
        {
            var scale = ActualHeight / BaselineHeight;
            if (scale == 0) return;
            (root.Width, root.Height, root.LayoutTransform) = (ActualWidth / scale, BaselineHeight, new ScaleTransform(scale, scale));
        };
        // Crossing onto a monitor with another DPI makes WPF resize the window: put it back over the game.
        DpiChanged += (_, _) => Dispatcher.InvokeAsync(Follow);

        onWinEvent = (_, eventType, hwnd, idObject, _, _, _) => { if (eventType == EventSystemForeground || hwnd == game && idObject == ObjIdWindow) Follow(); };
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            SetWindowLong(hwnd, GwlExStyle, GetWindowLong(hwnd, GwlExStyle) | WsExTransparent | WsExToolWindow | WsExNoActivate);
            // Foreground changes, to any window, and minimize/restore: the game can rise above the overlay when it takes focus.
            SetWinEventHook(EventSystemForeground, EventSystemMinimizeEnd, 0, onWinEvent, 0, 0, WinEventOutOfContext);
            // Clicks go through to the game except over the overlay's own controls: whatever on the canvas is hit-testable.
            new DispatcherTimer(TimeSpan.FromMilliseconds(50), DispatcherPriority.Input, (_, _) =>
            {
                var cursor = System.Windows.Forms.Cursor.Position;
                var overControl = Opacity > 0 && root.InputHitTest(root.PointFromScreen(new(cursor.X, cursor.Y))) is not null;
                var style = GetWindowLong(hwnd, GwlExStyle);
                var wanted = overControl ? style & ~WsExTransparent : style | WsExTransparent;
                if (wanted != style) SetWindowLong(hwnd, GwlExStyle, wanted);
            }, Dispatcher).Start();
        };
        if (findGame) new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Normal, (_, _) => FindGame(), Dispatcher).Start();
    }

    /// <summary>Puts a panel on the overlay or takes it off; what it shows stays up to the panel.</summary>
    public void Show(string name, bool shown)
    {
        var panel = Panels.First(p => p.Name == name).Panel;
        // The ones at the top centre stack, so that neither covers the other.
        var place = panel == CombatOdds || panel == Pinned ? ((StackPanel)root.Children[0]).Children : root.Children;
        place.Remove(panel);
        if (shown) place.Insert(panel == CombatOdds ? 0 : place.Count, panel);
    }

    // Waits for the game window, and for the new one when the game restarts.
    void FindGame()
    {
        if (IsWindow(game)) return;
        UnhookWinEvent(gameHook);
        game = FindWindow("UnityWndClass", "Hearthstone");
        if (game == 0) { Opacity = 0; return; }
        GetWindowThreadProcessId(game, out var processId);
        // Only the game's process: a global location hook would also get every cursor move.
        gameHook = SetWinEventHook(EventObjectLocationChange, EventObjectLocationChange, 0, onWinEvent, processId, 0, WinEventOutOfContext);
        Follow();
    }

    // Covers the game's client area. Both windows are measured in physical pixels, since the app is per-monitor DPI aware.
    void Follow()
    {
        var overlay = new WindowInteropHelper(this).Handle;
        if (!OverlayVisibility.Shown(GetForegroundWindow(), game, overlay, IsIconic(game))
            || !GetClientRect(game, out var rect) || rect.Right == 0 || rect.Bottom == 0) { Opacity = 0; return; }
        MapWindowPoints(game, 0, ref rect, 2);
        SetWindowPos(overlay, HwndTopmost, rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top, SwpNoActivate);
        Opacity = 1;
    }

    const int GwlExStyle = -20, WsExTransparent = 0x20, WsExToolWindow = 0x80, WsExNoActivate = 0x08000000, ObjIdWindow = 0;
    const uint EventSystemForeground = 0x0003, EventSystemMinimizeEnd = 0x0017, EventObjectLocationChange = 0x800B;
    const uint WinEventOutOfContext = 0, SwpNoActivate = 0x0010;
    const nint HwndTopmost = -1;

    struct Rect { public int Left, Top, Right, Bottom; }

    delegate void WinEventProc(nint hook, uint eventType, nint hwnd, int idObject, int idChild, uint thread, uint time);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern nint FindWindow(string className, string windowName);
    [DllImport("user32.dll")] static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetClientRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll")] static extern int MapWindowPoints(nint from, nint to, ref Rect points, uint count);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint hwnd, nint insertAfter, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] static extern int GetWindowLong(nint hwnd, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(nint hwnd, int index, int value);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hwnd, out uint processId);
    [DllImport("user32.dll")] static extern nint SetWinEventHook(uint eventMin, uint eventMax, nint module, WinEventProc callback, uint processId, uint threadId, uint flags);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(nint hook);
}
