using System.Drawing;
using System.Drawing.Imaging;
using WgcSharp;

namespace ScreenOx.Capture;

public sealed record MonitorInfo(int Index, string Device, Rectangle Bounds, Rectangle WorkArea, bool Primary);

/// <summary>
/// A window's composited surface captured via Windows Graphics Capture: the bitmap plus
/// the screen position of its top-left pixel, so screen-space rectangles (UIA element
/// bounds) can be cropped out of it.
/// </summary>
public sealed class WindowFrame : IDisposable
{
    public required Bitmap Bitmap { get; init; }
    public required Point Origin { get; init; }
    public void Dispose() => Bitmap.Dispose();
}

public static class ScreenCapture
{
    public static List<MonitorInfo> GetMonitors()
    {
        var monitors = new List<MonitorInfo>();
        Native.NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero,
            (IntPtr hMonitor, IntPtr hdc, ref Native.NativeMethods.RECT rect, IntPtr dwData) =>
            {
                var info = Native.NativeMethods.MONITORINFOEX.Create();
                Native.NativeMethods.GetMonitorInfo(hMonitor, ref info);
                monitors.Add(new MonitorInfo(
                    monitors.Count,
                    info.szDevice,
                    info.rcMonitor.ToRectangle(),
                    info.rcWork.ToRectangle(),
                    (info.dwFlags & Native.NativeMethods.MONITORINFOF_PRIMARY) != 0));
                return true;
            }, IntPtr.Zero);
        return monitors;
    }

    public static Rectangle VirtualScreen => new(
        Native.NativeMethods.GetSystemMetrics(Native.NativeMethods.SM_XVIRTUALSCREEN),
        Native.NativeMethods.GetSystemMetrics(Native.NativeMethods.SM_YVIRTUALSCREEN),
        Native.NativeMethods.GetSystemMetrics(Native.NativeMethods.SM_CXVIRTUALSCREEN),
        Native.NativeMethods.GetSystemMetrics(Native.NativeMethods.SM_CYVIRTUALSCREEN));

    /// <summary>Captures whatever pixels are currently on screen inside <paramref name="rect"/>.</summary>
    public static Bitmap CaptureRectangle(Rectangle rect)
    {
        if (rect.Width <= 0 || rect.Height <= 0)
            throw new ArgumentException($"empty capture rectangle: {rect}");
        var bmp = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.CopyFromScreen(rect.Left, rect.Top, 0, 0, rect.Size, CopyPixelOperation.SourceCopy);
        return bmp;
    }

    /// <summary>
    /// Captures a window's composited surface via Windows Graphics Capture (WgcSharp,
    /// WGC primary with DXGI fallback). Works even when the window is occluded - no
    /// focus steal, no window-state changes. Returns null when capture fails or the
    /// frame size does not match the window bounds (e.g. minimized windows), in which
    /// case there is no reliable screen mapping for cropping.
    /// </summary>
    public static WindowFrame? CaptureWindowFrame(IntPtr hwnd, int timeoutMs = 3000)
    {
        Bitmap? bmp;
        try { bmp = WindowCapture.CaptureWindow(hwnd, CaptureStrategy.Auto, timeoutMs); }
        catch { bmp = null; }
        if (bmp is null)
            return null;

        // WGC frames match the DWM extended frame bounds for framed windows and the
        // plain window rect for unframed ones; GetExtendedBounds covers both.
        var bounds = Native.NativeMethods.GetExtendedBounds(hwnd);
        if (bounds.Size != bmp.Size)
        {
            bmp.Dispose();
            return null;
        }
        return new WindowFrame { Bitmap = bmp, Origin = bounds.Location };
    }

    /// <summary>
    /// Crops a screen-space rectangle out of a WGC window frame.
    /// Returns null when the rectangle lies (partly) outside the frame.
    /// </summary>
    public static Bitmap? Crop(WindowFrame frame, Rectangle screenRect)
    {
        var local = new Rectangle(
            screenRect.X - frame.Origin.X,
            screenRect.Y - frame.Origin.Y,
            screenRect.Width,
            screenRect.Height);
        var clamped = Rectangle.Intersect(local, new Rectangle(Point.Empty, frame.Bitmap.Size));
        if (clamped.Width <= 0 || clamped.Height <= 0)
            return null;
        return frame.Bitmap.Clone(clamped, frame.Bitmap.PixelFormat);
    }

    public static string SavePng(Bitmap bmp, string path)
    {
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        bmp.Save(full, ImageFormat.Png);
        return full;
    }
}
