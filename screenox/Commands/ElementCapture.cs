using System.Drawing;
using ScreenOx.Automation;
using ScreenOx.Capture;
using ScreenOx.Native;
using ScreenOx.Output;

namespace ScreenOx.Commands;

public sealed record ElementCaptureResult(
    int Total,
    int Captured,
    List<UiaNode> Nodes,
    Dictionary<int, string> Files,
    Manifest Manifest,
    string Mode);

/// <summary>
/// Shared logic for 'capture elements' and 'demo calc': walks the window's whole UIA tree
/// and captures every element with visible bounds. Elements are cropped from a single
/// Windows Graphics Capture frame of the window, so captures are correct even when the
/// window is occluded; elements outside the frame fall back to screen pixels.
/// Writes window.png, elements/, tree.txt and manifest.json.
/// </summary>
public static class ElementCapture
{
    public static ElementCaptureResult CaptureAll(WindowInfo info, string outDir)
    {
        if (NativeMethods.IsIconic(info.Handle))
            throw new InvalidOperationException(
                $"'{info.Title}' is minimized and cannot be captured. Restore it manually and retry.");

        using var frame = ScreenCapture.CaptureWindowFrame(info.Handle);
        var mode = frame is not null ? "wgc" : "screen";
        if (frame is null)
            WarnScreenFallback(info);

        var elementsDir = Directory.CreateDirectory(Path.Combine(outDir, "elements")).FullName;
        var manifest = new Manifest
        {
            TargetKind = "window-elements",
            Mode = mode,
            TargetTitle = info.Title,
            TargetHandle = info.HandleHex,
            TargetProcess = info.ProcessName
        };

        var winBounds = NativeMethods.GetExtendedBounds(info.Handle);
        manifest.TargetRect = RectInfo.From(winBounds);
        SaveWindowImage(info, frame, winBounds, outDir, manifest);

        using var session = new UiaSession();
        var root = session.FromHandle(info.Handle);
        var nodes = UiaTree.Walk(root);
        File.WriteAllText(Path.Combine(outDir, "tree.txt"), UiaTree.Format(nodes));

        var files = new Dictionary<int, string>();
        var captured = 0;
        foreach (var node in nodes)
        {
            if (!node.HasBounds)
                continue;
            var clamped = Rectangle.Intersect(node.Bounds, ScreenCapture.VirtualScreen);
            if (clamped.Width <= 0 || clamped.Height <= 0)
                continue;

            var fileName = $"{node.ElementId}_{Naming.Sanitize(node.ControlType)}_{Naming.Sanitize(node.DisplayName)}.png";
            try
            {
                using var bmp = CaptureElement(frame, node.Bounds, clamped, ref mode);
                if (bmp is null)
                    continue;
                ScreenCapture.SavePng(bmp, Path.Combine(elementsDir, fileName));
                files[node.Id] = fileName;
                manifest.Add($"elements/{fileName}", "element", node.DisplayName, clamped, node);
                captured++;
            }
            catch
            {
                // Element vanished or is not capturable; skip.
            }
        }

        manifest.Mode = mode;
        manifest.Write(Path.Combine(outDir, "manifest.json"));
        return new ElementCaptureResult(nodes.Count, captured, nodes, files, manifest, mode);
    }

    /// <summary>Crops an element from the WGC frame, falling back to screen pixels.</summary>
    internal static Bitmap? CaptureElement(WindowFrame? frame, Rectangle screenRect, Rectangle clamped, ref string mode)
    {
        if (frame is not null)
        {
            var cropped = ScreenCapture.Crop(frame, screenRect);
            if (cropped is not null)
                return cropped;
            mode = "mixed"; // Element extends outside the window frame (popup, flyout).
        }
        try { return ScreenCapture.CaptureRectangle(clamped); }
        catch { return null; }
    }

    internal static void SaveWindowImage(WindowInfo info, WindowFrame? frame, Rectangle winBounds, string outDir, Manifest manifest)
    {
        if (frame is not null)
        {
            ScreenCapture.SavePng(frame.Bitmap, Path.Combine(outDir, "window.png"));
            manifest.Add("window.png", "window", info.Title, winBounds);
            return;
        }
        using var bmp = ScreenCapture.CaptureRectangle(winBounds);
        ScreenCapture.SavePng(bmp, Path.Combine(outDir, "window.png"));
        manifest.Add("window.png", "window", info.Title, winBounds);
    }

    internal static void WarnScreenFallback(WindowInfo info)
    {
        var covered = WindowVisibility.CoveredFraction(info);
        Console.Error.WriteLine(
            $"screenox: warning: WGC capture failed for '{info.Title}'; using screen pixels" +
            (covered > 0.2
                ? $" ({covered:P0} covered by other windows - captures may be incomplete)."
                : "."));
    }
}
