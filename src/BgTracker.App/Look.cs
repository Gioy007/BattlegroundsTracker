using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BgTracker;

/// <summary>The overlay's look, shared by its panels: a night blue the game's wood never has, gold for what is picked or Golden.</summary>
static class Look
{
    public static readonly Brush Night = Of(0xF2181A30), Raised = Of(0xFF2A2E50), Row = Of(0x732A2E50), Deep = Of(0xD2101122), Line = Of(0xFF3B3F63);
    public static readonly Brush Ink = Of(0xFFF2F0FA), Muted = Of(0xFFB3B7D6), Gold = Of(0xFFFFCB47), OnBright = Of(0xFF181A30);
    // Blue against orange, not green against red: they stay apart for colour-blind eyes.
    public static readonly Brush Good = Of(0xFF63C7FF), GoodStrong = Of(0xFFB9E6FF), Even = Of(0xFF7D82A8), Bad = Of(0xFFFF9A62), BadStrong = Of(0xFFFFD9C2), Health = Of(0xFFFF8D8D);

    /// <summary>Windows' own DIN: narrow figures that stay legible at small sizes.</summary>
    public static readonly FontFamily Font = new("Bahnschrift, Segoe UI");

    static SolidColorBrush Of(uint argb)
    {
        var brush = new SolidColorBrush(Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb));
        brush.Freeze();
        return brush;
    }

    public static TextBlock Text(string text, double size = 14, Brush? color = null, FontWeight? weight = null) =>
        new() { Text = text, FontSize = size, Foreground = color ?? Ink, FontWeight = weight ?? FontWeights.Normal, TextTrimming = TextTrimming.CharacterEllipsis };

    /// <summary>Two elements at the ends of one line.</summary>
    public static DockPanel Ends(UIElement left, UIElement right)
    {
        DockPanel.SetDock(right, Dock.Right);
        return new() { Children = { right, left } };
    }

    /// <summary>A Placement on its colour: gold for a win, blue for the top half of the Mode's places.</summary>
    public static Border Placement(GameRecord game)
    {
        var (back, front) = game.Placement == 1 ? (Gold, OnBright) : game.Placement <= (game.Mode == Mode.Duos ? 2 : 4) ? (Good, OnBright) : (Line, Ink);
        var number = Text($"{game.Placement}", 15, front, FontWeights.Bold);
        (number.HorizontalAlignment, number.VerticalAlignment) = (HorizontalAlignment.Center, VerticalAlignment.Center);
        return new() { Width = 24, Height = 24, CornerRadius = new CornerRadius(4), Background = back, Child = number };
    }

    /// <summary>A Rating change, blue up and orange down; empty when unknown.</summary>
    public static TextBlock Change(int? change, double size) =>
        Text(change?.ToString("+0;-0;0") ?? "", size, change < 0 ? Bad : change > 0 ? Good : Muted, FontWeights.Bold);
}
