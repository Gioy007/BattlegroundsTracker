using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace BgTracker;

/// <summary>The overlay's look, shared by its panels: a televised match's graphics, with slanted cuts, big narrow figures and the cards' own pictures.</summary>
static class Look
{
    public static readonly Brush Night = Of(0xFF1D1759), Deep = Of(0xFF120D3D), Raised = Of(0xFF453C93);
    // Gold is what is picked, pinned or Golden, and each panel's heading.
    public static readonly Brush Ink = Of(0xFFFFFFFF), Muted = Of(0xFFC3BFE8), Gold = Of(0xFFFFD23F), OnBright = Deep;
    // Blue against orange, not green against red: they stay apart for colour-blind eyes.
    public static readonly Brush Good = Of(0xFF55CCFF), GoodStrong = Of(0xFFD8F3FF), Even = Of(0xFF8A82C9), Bad = Of(0xFFFF7A5E), BadStrong = Of(0xFFFFDCD2);

    /// <summary>Windows' own DIN, which the overlay sets in its narrow width.</summary>
    public static readonly FontFamily Font = new("Bahnschrift, Segoe UI");

    // Windows' own symbols: its icon font, which Windows 10 has under the second name, and an older font for what that one lacks.
    static readonly FontFamily Icons = new("Segoe Fluent Icons, Segoe MDL2 Assets"), Emblems = new("Segoe UI Symbol");

    public const string Bolt = "\uE945", Star = "\uE735", Pin = "\uE841", PinOff = "\uE718", Eye = "\uE890", Past = "\uE81C", Warning = "\uE7BA", Outside = "\uE8A7",
        Up = "\uE70E", Down = "\uE70D", Trophy = "\U0001F3C6", Skull = "\U0001F480";

    public static SolidColorBrush Of(uint argb)
    {
        var brush = new SolidColorBrush(Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb));
        brush.Freeze();
        return brush;
    }

    public static TextBlock Text(string text, double size = 18, Brush? color = null, FontWeight? weight = null) => new()
    {
        Text = text, FontSize = size, Foreground = color ?? Ink, FontWeight = weight ?? FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis,
        VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>A Hero tip, over as many lines as it takes, with the names of cards in gold.</summary>
    public static TextBlock Tip(HeroTip tip, double size)
    {
        var text = Text("", size);
        (text.TextWrapping, text.TextTrimming) = (TextWrapping.Wrap, TextTrimming.None);
        foreach (var (piece, isCard) in tip.Text) text.Inlines.Add(new System.Windows.Documents.Run(piece) { Foreground = isCard ? Gold : Ink });
        return text;
    }

    /// <summary>A figure or a heading, in bold.</summary>
    public static TextBlock Figure(string text, double size, Brush? color = null) => Text(text, size, color, FontWeights.Bold);

    public static T Centered<T>(this T element) where T : FrameworkElement
    {
        (element.HorizontalAlignment, element.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        return element;
    }

    /// <summary>One of the symbols above.</summary>
    public static TextBlock Symbol(string symbol, double size, Brush color) =>
        new() { Text = symbol, FontFamily = symbol is Trophy or Skull ? Emblems : Icons, FontSize = size, Foreground = color, VerticalAlignment = VerticalAlignment.Center };

    /// <summary>The symbol of a Mode: one player or two.</summary>
    public static TextBlock Symbol(Mode mode, double size, Brush color) => Symbol(mode == Mode.Duos ? "\uE716" : "\uE77B", size, color);

    /// <summary>A coin, after what a card costs: at this size a card's picture of one is a blot.</summary>
    public static Ellipse Coin() => new() { Width = 8, Height = 8, Fill = Gold, Stroke = Of(0xFFB37A1E), StrokeThickness = 1.2 };

    /// <summary>Elements side by side with a gap between them, such as an icon and its name; null for one that isn't there.</summary>
    public static StackPanel SideBySide(double gap, params FrameworkElement?[] parts)
    {
        var line = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var part in parts.OfType<FrameworkElement>())
        {
            part.VerticalAlignment = VerticalAlignment.Center;
            if (line.Children.Count > 0) part.Margin = new Thickness(gap, 0, 0, 0);
            line.Children.Add(part);
        }
        return line;
    }

    /// <summary>Two elements at the ends of one line.</summary>
    public static DockPanel Ends(UIElement left, UIElement right)
    {
        DockPanel.SetDock(right, Dock.Right);
        return new() { Children = { right, left } };
    }

    /// <summary>A Placement on its colour: gold for a win, blue for the top half of the Mode's places.</summary>
    public static Cut Placement(GameRecord game, double left, double right, double size)
    {
        var (back, front) = game.Placement == 1 ? (Gold, OnBright) : game.Placement <= (game.Mode == Mode.Duos ? 2 : 4) ? (Good, OnBright) : (Raised, Ink);
        return new(left, right) { Background = back, Child = Figure($"{game.Placement}", size, front).Centered() };
    }

    /// <summary>A Rating change, blue up and orange down; empty when unknown.</summary>
    public static TextBlock Change(int? change, double size) =>
        Text(change?.ToString("+0;-0;0") ?? "", size, change < 0 ? Bad : change > 0 ? Good : Muted, FontWeights.Bold);
}
