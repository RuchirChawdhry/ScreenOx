using System.Drawing;

namespace ScreenOx.Native;

/// <summary>Estimates how much of a window is hidden behind other windows (Z-order occlusion).</summary>
public static class WindowVisibility
{
    private const int SampleGrid = 24;

    /// <summary>
    /// Fraction (0..1) of the window's bounds covered by visible top-level windows
    /// above it in Z-order. EnumWindows reports windows topmost-first.
    /// </summary>
    public static double CoveredFraction(WindowInfo target)
    {
        var targetRect = target.Bounds;
        if (targetRect.Width <= 0 || targetRect.Height <= 0)
            return 1.0;

        var coverings = new List<Rectangle>();
        foreach (var w in WindowFinder.Enumerate(includeTitleless: true))
        {
            if (w.Handle == target.Handle)
                break; // Everything after this is below the target in Z-order.
            if (w.Minimized)
                continue;
            var inter = Rectangle.Intersect(w.Bounds, targetRect);
            if (inter.Width > 0 && inter.Height > 0)
                coverings.Add(inter);
        }

        if (coverings.Count == 0)
            return 0.0;

        var covered = 0;
        var total = 0;
        for (var gy = 0; gy < SampleGrid; gy++)
        {
            for (var gx = 0; gx < SampleGrid; gx++)
            {
                var px = targetRect.X + (int)((gx + 0.5) * targetRect.Width / SampleGrid);
                var py = targetRect.Y + (int)((gy + 0.5) * targetRect.Height / SampleGrid);
                total++;
                if (coverings.Any(r => px >= r.X && px < r.Right && py >= r.Y && py < r.Bottom))
                    covered++;
            }
        }
        return total == 0 ? 0.0 : (double)covered / total;
    }
}
