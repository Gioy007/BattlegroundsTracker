using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BgTracker;

/// <summary>
/// A box with its left and right ends cut on a slant, so many pixels from top to bottom: leaning like a / when positive,
/// like a \ when negative, straight at 0. Boxes in a row overlap by a little less than their cuts, which leaves a slanted gap.
/// </summary>
sealed class Cut(double left, double right) : Border
{
    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        var (width, height) = (ActualWidth, ActualHeight);
        var shape = new StreamGeometry();
        using (var draw = shape.Open())
        {
            draw.BeginFigure(new(Math.Max(left, 0), 0), isFilled: true, isClosed: true);
            draw.PolyLineTo([new(width + Math.Min(right, 0), 0), new(width - Math.Max(right, 0), height), new(Math.Max(-left, 0), height)], isStroked: false, isSmoothJoin: false);
        }
        shape.Freeze();
        Clip = shape; // clicks outside it go through too
    }
}
