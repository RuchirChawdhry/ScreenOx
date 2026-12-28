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
/// and captures every element with visible bounds. All images are cropped (clipped to the
/// frame) from a single validated Windows Graphics Capture frame of the window, so captures
/// are correct even when the window is occluded. When no valid WGC frame is available the
/// capture fails with an actionable error - screen pixels are never substituted. Elements
/// lying fully outside the frame are skipped and recorded with a reason in the manifest.
/// Writes window image, elements/, tree.txt and manifest.json via the CaptureSink
/// (png or jpeg, never bmp).
/// </summary>
public static class ElementCapture
{
    public static ElementCaptureResult CaptureAll(WindowInfo info, string outDir, string? format = null)
    {
        if (NativeMethods.IsIconic(info.Handle))
            throw new InvalidOperationException(
                $"'{info.Title}' is minimized and cannot be captured. Restore it manually and retry.");

        var sink = new CaptureSink(outDir, format);
        using var frame = ScreenCapture.CaptureWindowFrame(info.Handle);
        if (frame is null)
            throw NoWgcFrame(info);

        var manifest = new Manifest
        {
            TargetKind = "window-elements",
            Mode = "wgc",
            Format = sink.Format,
            TargetTitle = info.Title,
            TargetHandle = info.HandleHex,
            TargetProcess = info.ProcessName
        };

        var winBounds = NativeMethods.GetExtendedBounds(info.Handle);
        manifest.TargetRect = RectInfo.From(winBounds);
        SaveWindowImage(info, frame, winBounds, sink, manifest);

        using var session = new UiaSession();
        var root = session.FromHandle(info.Handle);
        var nodes = UiaTree.Walk(root);
        File.WriteAllText(Path.Combine(sink.OutDir, "tree.txt"), UiaTree.Format(nodes));

        var files = new Dictionary<int, string>();
        var captured = 0;
        foreach (var node in nodes)
        {
            if (!node.HasBounds)
            {
                manifest.AddSkipped(node, "no visible bounds (nonvisual, offscreen, or empty)");
                continue;
            }
            var crop = ScreenCapture.CropFrame(frame, node.Bounds);
            if (crop is null)
            {
                manifest.AddSkipped(node, "element lies outside the captured window frame");
                continue;
            }

            var fileName = $"{node.ElementId}_{Naming.Sanitize(node.ControlType)}_{Naming.Sanitize(node.DisplayName)}.png";
            try
            {
                using (crop.Bitmap)
                {
                    var rel = sink.Save(crop.Bitmap, $"elements/{fileName}");
                    files[node.Id] = Path.GetFileName(rel);
                    manifest.Add(rel, "element", node.DisplayName, crop.ScreenRect, node);
                    captured++;
                }
            }
            catch (Exception ex)
            {
                manifest.AddSkipped(node, $"capture failed: {ex.Message}");
            }
        }

        manifest.Write(Path.Combine(sink.OutDir, "manifest.json"));
        return new ElementCaptureResult(nodes.Count, captured, nodes, files, manifest, "wgc");
    }

    internal static void SaveWindowImage(WindowInfo info, WindowFrame frame, Rectangle winBounds, CaptureSink sink, Manifest manifest)
    {
        var rel = sink.Save(frame.Bitmap, "window.png");
        manifest.Add(rel, "window", info.Title, winBounds);
    }

    /// <summary>Actionable error shared by all WGC-only capture commands.</summary>
    internal static InvalidOperationException NoWgcFrame(WindowInfo info) => new(
        $"'{info.Title}' ({info.HandleHex}) has no usable WGC frame (blank, unrendered, cloaked, or capture-protected surface). " +
        "Window, element, and taskbar captures are WGC-only and never substitute screen pixels. " +
        "Ensure the window is rendered and not capture-protected, then retry.");
}
