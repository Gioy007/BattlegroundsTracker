using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BgTracker;

/// <summary>
/// Card pictures for the panels. Each is read off the UI thread and shows when it arrives, so a list opens at once;
/// a picture that can't be had leaves its place empty. Used on the UI thread only.
/// </summary>
static class Art
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    static readonly SemaphoreSlim Downloads = new(8); // a first list wants fifty at once
    static readonly Dictionary<(string CardId, int Width), Task<ImageSource?>> Portraits = [];
    static readonly List<Task> Loading = [];

    /// <summary>A card's or hero's picture filling a box with slanted ends; an empty box when there is no card.</summary>
    public static Cut Slice(string? cardId, double width, double height, double left, double right)
    {
        var slice = new Cut(left, right) { Width = width, Height = height, Background = Look.Raised };
        if (cardId is null) return slice;
        // As wide as the figure on it, and near its top, where faces are.
        const double Side = 170 / 256.0;
        var part = Side * height / width;
        ShowPortrait(cardId, width > 80 && height > 40 ? 256 : 160, new Rect(43 / 256.0, 34 / 256.0 + (Side - part) * 0.3, Side, part), brush => slice.Background = brush);
        // Small ones are shrunk several times over: the default scaling would leave them grainy.
        RenderOptions.SetBitmapScalingMode(slice, BitmapScalingMode.HighQuality);
        return slice;
    }

    /// <summary>The whole card, as the shop shows it.</summary>
    public static Image Whole(Card card, bool golden)
    {
        var image = new Image { Width = 256 };
        // Not kept: a few hundred of these would take more memory than reading one from the cache is worth.
        var reading = Task.Run(() => Read(CardArt.Whole(card, golden), 0));
        When(reading, picture => image.Source = picture);
        return image;
    }

    static void ShowPortrait(string cardId, int width, Rect part, Action<Brush> show)
    {
        if (!Portraits.TryGetValue((cardId, width), out var reading) || reading is { IsCompletedSuccessfully: true, Result: null })
            Portraits[(cardId, width)] = reading = Task.Run(() => Read(CardArt.Portrait(cardId), width));
        When(reading, picture => show(new ImageBrush(picture) { Viewbox = part, Stretch = Stretch.UniformToFill }));
    }

    static void When(Task<ImageSource?> reading, Action<ImageSource> show)
    {
        if (reading.IsCompletedSuccessfully)
        {
            if (reading.Result is { } ready) show(ready);
            return;
        }
        var dispatcher = Dispatcher.CurrentDispatcher;
        Loading.RemoveAll(t => t.IsCompleted);
        Loading.Add(reading.ContinueWith(read => { if (read.Result is { } picture) dispatcher.InvokeAsync(() => show(picture)); }, TaskScheduler.Default));
    }

    /// <summary>Waits for the pictures asked for so far, and queues them on the dispatcher.</summary>
    public static void Wait() => Task.WaitAll([.. Loading]);

    static async Task<ImageSource?> Read(string picture, int width)
    {
        await Downloads.WaitAsync();
        try
        {
            if (CardArt.Load(picture, CardArt.CacheDir, Http) is not { } path) return null;
            var image = new BitmapImage();
            image.BeginInit();
            (image.CacheOption, image.DecodePixelWidth, image.UriSource) = (BitmapCacheOption.OnLoad, width, new Uri(path));
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception e) when (e is NotSupportedException or System.IO.IOException or System.IO.FileFormatException) { return null; } // not a picture after all
        finally { Downloads.Release(); }
    }
}
