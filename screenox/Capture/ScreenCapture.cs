using System.Drawing;
using System.Drawing.Imaging;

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

/// <summary>PNG and JPEG only - BMP is never produced.</summary>
public static class ImageOutput
{
    public static string NormalizeFormat(string? format) => (format ?? "png").Trim().ToLowerInvariant() switch
    {
        "png" => "png",
        "jpeg" or "jpg" => "jpeg",
        var other => throw new ArgumentException(
            $"unsupported image format '{other}'; use png or jpeg (bmp is not supported)"),
    };

    public static string ResolvePath(string path, string format) =>
        Path.ChangeExtension(path, format == "jpeg" ? ".jpg" : ".png");

    public static void Save(Bitmap bmp, string path, string format)
    {
        var full = ResolvePath(Path.GetFullPath(path), format);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        if (format == "jpeg")
        {
            using var parameters = new EncoderParameters(1);
            parameters.Param[0] = new EncoderParameter(Encoder.Quality, 90L);
            bmp.Save(full, JpegEncoder, parameters);
        }
        else
        {
            bmp.Save(full, ImageFormat.Png);
        }
    }

    private static ImageCodecInfo JpegEncoder =>
        ImageCodecInfo.GetImageEncoders().First(c => c.MimeType == "image/jpeg");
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
    /// Captures a window's composited surface via Windows Graphics Capture (vendored
    /// WGC backend, see WgcWindowCapture.cs). Works even when the window is occluded -
    /// no focus steal, no window-state changes. The backend accepts the first frame
    /// that contains any opaque pixel, bounded by a deadline and a maximum frame count,
    /// and rejects fully transparent frames. Returns null when no valid frame arrives
    /// within the deadline, when the frame size does not match the window bounds
    /// (e.g. minimized windows), or when the surface is uniform - in all cases there
    /// is no reliable image to crop from. No DXGI/screen-pixel substitution happens
    /// here; visible-region fallback is explicit at the call sites.
    /// </summary>
    public static WindowFrame? CaptureWindowFrame(IntPtr hwnd, int timeoutMs = 2000)
    {
        Bitmap? bmp;
        try { bmp = WgcWindowCapture.Capture(hwnd, timeoutMs); }
        catch { bmp = null; }
        if (bmp is null)
            return null;

        // WGC frames match the DWM extended frame bounds for framed windows and the
        // plain window rect for unframed ones; GetExtendedBounds covers both.
        var bounds = Native.NativeMethods.GetExtendedBounds(hwnd);
        if (bounds.Size != bmp.Size || IsBlank(bmp))
        {
            bmp.Dispose();
            return null;
        }
        return new WindowFrame { Bitmap = bmp, Origin = bounds.Location };
    }

    /// <summary>
    /// A real window surface has varied pixels; an empty composition surface is uniform.
    /// Samples a grid and early-exits as soon as enough distinct colors are seen.
    /// </summary>
    internal static bool IsBlank(Bitmap bmp)
    {
        var seen = new HashSet<int>();
        var sampled = 0;
        for (var y = 0; y < bmp.Height && sampled < 2000; y += 16)
        {
            for (var x = 0; x < bmp.Width && sampled < 2000; x += 16)
            {
                seen.Add(bmp.GetPixel(x, y).ToArgb());
                sampled++;
                if (seen.Count > 4)
                    return false;
            }
        }
        return seen.Count <= 1;
    }

    /// <summary>
    /// Crops a screen-space rectangle out of a validated WGC window frame, clipping it to the
    /// frame bounds. Returns null when the rectangle lies fully outside the frame - callers
    /// skip the element with a reason; screen pixels are never substituted.
    /// </summary>
    public static FrameCrop? CropFrame(WindowFrame frame, Rectangle screenRect)
    {
        var local = new Rectangle(
            screenRect.X - frame.Origin.X,
            screenRect.Y - frame.Origin.Y,
            screenRect.Width,
            screenRect.Height);
        var clamped = Rectangle.Intersect(local, new Rectangle(Point.Empty, frame.Bitmap.Size));
        if (clamped.Width <= 0 || clamped.Height <= 0)
            return null;
        var bmp = frame.Bitmap.Clone(clamped, frame.Bitmap.PixelFormat);
        var clippedScreen = new Rectangle(
            clamped.X + frame.Origin.X,
            clamped.Y + frame.Origin.Y,
            clamped.Width,
            clamped.Height);
        return new FrameCrop(bmp, clippedScreen);
    }

    /// <summary>
    /// Some Win32 UIA proxies - notably the inner text child of a ComboBox - report
    /// BoundingRectangle in parent-relative coordinates instead of screen coordinates.
    /// When a child rect does not intersect its parent but the same rect offset by the
    /// parent's origin lands fully inside the parent, the rect is parent-relative and the
    /// corrected screen-space rect is returned; otherwise null (the rect is genuine and the
    /// element is really outside its parent). The check is deliberately conservative: a
    /// genuine rect that merely looks translatable is left alone rather than misattributed.
    /// </summary>
    public static Rectangle? CorrectParentRelativeRect(Rectangle childRect, Rectangle parentRect)
    {
        if (childRect.Width <= 0 || childRect.Height <= 0)
            return null;
        if (childRect.IntersectsWith(parentRect))
            return null;
        var translated = new Rectangle(
            parentRect.X + childRect.X,
            parentRect.Y + childRect.Y,
            childRect.Width,
            childRect.Height);
        var contained = translated.X >= parentRect.X && translated.Y >= parentRect.Y
            && translated.Right <= parentRect.Right && translated.Bottom <= parentRect.Bottom;
        return contained ? translated : null;
    }
}

/// <summary>A cropped element bitmap plus the screen-space rect its pixels actually cover
/// (the element rect clipped to the validated frame).</summary>
public sealed record FrameCrop(Bitmap Bitmap, Rectangle ScreenRect);
