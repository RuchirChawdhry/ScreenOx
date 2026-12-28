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
/// lying fully outside the frame are skipped and recorded with a reason in the manifest,
/// unless their UIA bounds turn out to be parent-relative (a known Win32 proxy bug, e.g.
/// a ComboBox's inner text child) - those are cropped at the corrected rect and the
/// correction is recorded as a note in the manifest.
/// Writes window image, elements/, tree.txt and manifest.json via the CaptureSink
/// (png or jpeg, never bmp).
/// </summary>
public static class ElementCapture
{
    /// <summary>A cropped element plus an optional manifest note (e.g. a bounds correction).</summary>
    internal sealed record ElementCrop(FrameCrop Crop, string? Note);

    /// <summary>
    /// Crops an element from the validated frame. When the element's UIA bounds lie fully
    /// outside the frame, retries once with parent-relative-corrected bounds (see
    /// ScreenCapture.CorrectParentRelativeRect) before giving up. Returns null when no
    /// crop is possible; screen pixels are never substituted.
    /// </summary>
    internal static ElementCrop? TryCropElement(WindowFrame frame, UiaNode node, IReadOnlyList<UiaNode> nodes)
    {
        var crop = ScreenCapture.CropFrame(frame, node.Bounds);
        if (crop is not null)
            return new ElementCrop(crop, null);

        var parent = node.ParentId is int pid ? nodes.FirstOrDefault(n => n.Id == pid) : null;
        if (parent is not { HasBounds: true })
            return null;
        var corrected = ScreenCapture.CorrectParentRelativeRect(node.Bounds, parent.Bounds);
        if (corrected is null)
            return null;
        crop = ScreenCapture.CropFrame(frame, corrected.Value);
        if (crop is null)
            return null;
        var note = $"bounds corrected: UIA reported parent-relative rect " +
            $"({node.Bounds.X},{node.Bounds.Y} {node.Bounds.Width}x{node.Bounds.Height})";
        return new ElementCrop(crop, note);
    }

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
        var nodes = UiaTree.Walk(root, session.Automation, session.CacheRequest);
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
            var elementCrop = TryCropElement(frame, node, nodes);
            if (elementCrop is null)
            {
                manifest.AddSkipped(node, "element lies outside the captured window frame");
                continue;
            }
            var crop = elementCrop.Crop;

            var fileName = $"{node.ElementId}_{Naming.Sanitize(node.ControlType)}_{Naming.Sanitize(node.DisplayName)}.png";
            try
            {
                using (crop.Bitmap)
                {
                    var rel = sink.Save(crop.Bitmap, $"elements/{fileName}");
                    files[node.Id] = Path.GetFileName(rel);
                    manifest.Add(rel, "element", node.DisplayName, crop.ScreenRect, node, elementCrop.Note);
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
