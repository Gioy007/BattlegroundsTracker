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

    readonly TextBlock status = new() { Foreground = Brushes.White, FontSize = 24 };
    readonly Border statusBox;
    readonly WinEventProc onWinEvent; // kept in a field: native hooks call it for as long as the app runs
    nint game, gameHook;

    public TierBar TierBar { get; } = new();
    public SessionPanel Session { get; } = new();
    public CombatOddsPanel CombatOdds { get; }

    public LastSeenBoardPanel LastSeenBoards { get; } = new();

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

        statusBox = new Border
        {
            Child = status, Background = new SolidColorBrush(Color.FromArgb(0xB0, 0, 0, 0)),
            Padding = new Thickness(10, 4, 10, 4), Visibility = Visibility.Collapsed, IsHitTestVisible = false,
        };
        Canvas.SetLeft(statusBox, 16);
        Canvas.SetTop(statusBox, 16);
        CombatOdds = new(TierBar);
        var root = new Canvas { Children = { statusBox, TierBar, CombatOdds, LastSeenBoards, Session } };
        Content = root;
        SizeChanged += (_, _) => root.RenderTransform = new ScaleTransform(ActualHeight / BaselineHeight, ActualHeight / BaselineHeight);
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

    /// <summary>Shows a line of text in the top-left corner; an empty text hides it.</summary>
    public void ShowStatus(string text)
    {
        status.Text = text;
        statusBox.Visibility = text == "" ? Visibility.Collapsed : Visibility.Visible;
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
