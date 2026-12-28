using System.Drawing;
using ScreenOx.Automation;
using ScreenOx.Capture;
using ScreenOx.Native;
using ScreenOx.Output;

namespace ScreenOx.Commands;

public static class CaptureCommands
{
    public static int Desktop(DesktopCaptureRequest req)
    {
        var outDir = CaptureTargets.OutDir("desktop", req.OutDir);
        var sink = new CaptureSink(outDir, req.Format);
        var manifest = new Manifest { TargetKind = "desktop", Format = sink.Format };

        if (req.Monitor is null || req.Monitor.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var rect = ScreenCapture.VirtualScreen;
            CaptureRegion(rect, "desktop.png", sink, manifest, "desktop", "all monitors (virtual screen)");
            manifest.TargetRect = RectInfo.From(rect);
        }
        else
        {
            var monitors = ScreenCapture.GetMonitors();
            if (!int.TryParse(req.Monitor, out var index) || index < 0 || index >= monitors.Count)
                throw new ArgumentException($"--monitor must be 0..{monitors.Count - 1} or 'all'");
            var m = monitors[index];
            CaptureRegion(m.Bounds, $"monitor-{index}.png", sink, manifest, $"monitor {index}", m.Device);
            manifest.TargetRect = RectInfo.From(m.Bounds);
        }

        manifest.Write(Path.Combine(outDir, "manifest.json"));
        Console.WriteLine($"saved {manifest.Images.Count} image(s) to {Path.GetFullPath(outDir)}");
        return 0;
    }

    public static int Window(WindowCaptureRequest req)
    {
        var outDir = CaptureTargets.OutDir("window", req.OutDir, req.Targets);
        var targets = CaptureTargets.Resolve(req.Targets, outDir);

        var failures = 0;
        var errors = new List<string>();
        foreach (var (info, dir) in targets)
        {
            try { CaptureOneWindow(info, dir, req.Format); }
            catch (Exception ex)
            {
                failures++;
                errors.Add($"{info.Title}: {ex.Message}");
                Console.Error.WriteLine($"screenox: {ex.Message}");
            }
        }
        if (failures == targets.Count)
            throw new InvalidOperationException("no matching window could be captured: " + string.Join(" | ", errors));

        Console.WriteLine($"captured {targets.Count - failures} of {targets.Count} matching window(s) -> {Path.GetFullPath(outDir)}");
        return 0;
    }

    private static void CaptureOneWindow(WindowInfo info, string outDir, string? format)
    {
        if (NativeMethods.IsIconic(info.Handle))
            throw new InvalidOperationException(
                $"'{info.Title}' is minimized and cannot be captured. Restore it manually and retry.");

        using var frame = ScreenCapture.CaptureWindowFrame(info.Handle);
        if (frame is null)
            throw ElementCapture.NoWgcFrame(info);

        var sink = new CaptureSink(outDir, format);
        var manifest = new Manifest
        {
            TargetKind = "window",
            Mode = "wgc",
            Format = sink.Format,
            TargetTitle = info.Title,
            TargetHandle = info.HandleHex,
            TargetProcess = info.ProcessName
        };

        var bounds = NativeMethods.GetExtendedBounds(info.Handle);
        ElementCapture.SaveWindowImage(info, frame, bounds, sink, manifest);
        manifest.TargetRect = RectInfo.From(bounds);
        manifest.Write(Path.Combine(outDir, "manifest.json"));

        Console.WriteLine($"captured '{info.Title}' ({info.HandleHex}, pid {info.ProcessId}) [wgc] -> {Path.GetFullPath(outDir)}");
    }

    public static int Taskbar(TaskbarCaptureRequest req)
    {
        var outDir = CaptureTargets.OutDir("taskbar", req.OutDir);
        var sink = new CaptureSink(outDir, req.Format);
        var manifest = new Manifest { TargetKind = "taskbar", Mode = "wgc", Format = sink.Format };

        var trays = FindTaskbarWindows();
        if (trays.Count == 0)
            throw new InvalidOperationException("no taskbar window found (Shell_TrayWnd).");

        // The taskbar is a window (Shell_TrayWnd / Shell_SecondaryTrayWnd), so it is
        // captured via Windows Graphics Capture (WgcSharp) like any other window, and
        // parts are cropped (clipped) from that same frame - correct even when the
        // taskbar is occluded. WGC-only: no screen pixel fallback.
        using var session = req.Parts ? new UiaSession() : null;

        for (var i = 0; i < trays.Count; i++)
        {
            var tray = trays[i];
            using var frame = ScreenCapture.CaptureWindowFrame(tray.Handle);
            if (frame is null)
                throw new InvalidOperationException(
                    $"taskbar window '{tray.Title}' ({tray.HandleHex}) has no usable WGC frame. " +
                    "Taskbar capture is WGC-only and never substitutes screen pixels. " +
                    "Retry when the taskbar is rendered.");

            var fileName = trays.Count == 1 ? "taskbar.png" : $"taskbar-{i}.png";
            var label = $"taskbar {(trays.Count == 1 ? "" : i.ToString())}".Trim();
            var rel = sink.Save(frame.Bitmap, fileName);
            manifest.Add(rel, "taskbar", label, tray.Bounds);
            if (i == 0)
                manifest.TargetRect = RectInfo.From(tray.Bounds);

            if (req.Parts)
            {
                var root = session!.FromHandle(tray.Handle);
                var nodes = UiaTree.Walk(root, session.Automation, session.CacheRequest);
                File.WriteAllText(Path.Combine(outDir, trays.Count == 1 ? "tree.txt" : $"tree-{i}.txt"), UiaTree.Format(nodes));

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
                        manifest.AddSkipped(node, "element lies outside the captured taskbar frame");
                        continue;
                    }
                    var partFileName = $"{node.ElementId}_{Naming.Sanitize(node.ControlType)}_{Naming.Sanitize(node.DisplayName)}.png";
                    try
                    {
                        using (crop.Bitmap)
                        {
                            var partRel = sink.Save(crop.Bitmap, $"parts/{partFileName}");
                            manifest.Add(partRel, "taskbar-part", ClassifyTaskbarPart(node), crop.ScreenRect, node);
                        }
                    }
                    catch (Exception ex)
                    {
                        manifest.AddSkipped(node, $"capture failed: {ex.Message}");
                    }
                }
            }
        }

        manifest.Write(Path.Combine(outDir, "manifest.json"));
        Console.WriteLine($"saved {manifest.Images.Count} image(s) to {Path.GetFullPath(outDir)}");
        return 0;
    }

    public static int Elements(ElementsCaptureRequest req)
    {
        var outDir = CaptureTargets.OutDir("elements", req.OutDir, req.Targets);
        var targets = CaptureTargets.Resolve(req.Targets, outDir);

        var failures = 0;
        var errors = new List<string>();
        foreach (var (info, dir) in targets)
        {
            try
            {
                var result = ElementCapture.CaptureAll(info, dir, req.Format);
                Console.WriteLine($"'{info.Title}': captured {result.Captured} of {result.Total} elements [{result.Mode}] -> {Path.GetFullPath(dir)}");
            }
            catch (Exception ex)
            {
                failures++;
                errors.Add($"{info.Title}: {ex.Message}");
                Console.Error.WriteLine($"screenox: {ex.Message}");
            }
        }
        if (failures == targets.Count)
            throw new InvalidOperationException("no matching window could be captured: " + string.Join(" | ", errors));

        Console.WriteLine($"captured {targets.Count - failures} of {targets.Count} matching window(s) -> {Path.GetFullPath(outDir)}");
        return 0;
    }

    public static int Element(ElementCaptureRequest req)
    {
        var outDir = CaptureTargets.OutDir("element", req.OutDir, req.Targets);
        var targets = CaptureTargets.Resolve(req.Targets, outDir);

        var captured = 0;
        var errors = new List<string>();
        foreach (var (info, dir) in targets)
        {
            try
            {
                if (CaptureOneElement(info, req.ElementIdOrName, dir, req.Format))
                    captured++;
                else
                    Console.Error.WriteLine($"screenox: no element matching '{req.ElementIdOrName}' in '{info.Title}'; skipping");
            }
            catch (Exception ex)
            {
                errors.Add($"{info.Title}: {ex.Message}");
                Console.Error.WriteLine($"screenox: {ex.Message}");
            }
        }
        if (captured == 0)
            throw new InvalidOperationException(
                $"no element matching '{req.ElementIdOrName}' found in any matching window" +
                (errors.Count > 0 ? ": " + string.Join(" | ", errors) : ""));

        Console.WriteLine($"captured element in {captured} of {targets.Count} matching window(s) -> {Path.GetFullPath(outDir)}");
        return 0;
    }

    /// <summary>Captures one element in one window. Returns false when the element is not found.</summary>
    private static bool CaptureOneElement(WindowInfo info, string idOrName, string outDir, string? format)
    {
        if (NativeMethods.IsIconic(info.Handle))
            throw new InvalidOperationException(
                $"'{info.Title}' is minimized and cannot be captured. Restore it manually and retry.");

        using var session = new UiaSession();
        var root = session.FromHandle(info.Handle);
        var nodes = UiaTree.Walk(root, session.Automation, session.CacheRequest);

        var node = UiaTree.FindById(nodes, idOrName);
        if (node is null)
        {
            var matches = nodes
                .Where(n => n.HasBounds && n.Name.Contains(idOrName, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (matches.Length == 0)
                return false;
            if (matches.Length > 1)
                throw new InvalidOperationException(
                    $"multiple elements match '{idOrName}' in '{info.Title}': " +
                    string.Join("; ", matches.Select(m => $"{m.ElementId} [{m.ControlType}] '{m.DisplayName}'")));
            node = matches[0];
        }

        if (!node.HasBounds)
            throw new InvalidOperationException($"element {node.ElementId} has no visible bounds.");

        using var frame = ScreenCapture.CaptureWindowFrame(info.Handle);
        if (frame is null)
            throw ElementCapture.NoWgcFrame(info);

        var elementCrop = ElementCapture.TryCropElement(frame, node, nodes);
        if (elementCrop is null)
            throw new InvalidOperationException(
                $"element {node.ElementId} '{node.DisplayName}' lies outside the captured window frame; " +
                "it cannot be captured without substituting screen pixels.");
        var crop = elementCrop.Crop;

        var sink = new CaptureSink(outDir, format);
        var manifest = new Manifest
        {
            TargetKind = "element",
            Mode = "wgc",
            Format = sink.Format,
            TargetTitle = info.Title,
            TargetHandle = info.HandleHex,
            TargetProcess = info.ProcessName,
            TargetRect = RectInfo.From(crop.ScreenRect)
        };
        var fileName = $"{node.ElementId}_{Naming.Sanitize(node.ControlType)}_{Naming.Sanitize(node.DisplayName)}.png";
        using (crop.Bitmap)
        {
            var rel = sink.Save(crop.Bitmap, fileName);
            manifest.Add(rel, "element", node.DisplayName, crop.ScreenRect, node, elementCrop.Note);
        }
        manifest.Write(Path.Combine(outDir, "manifest.json"));

        Console.WriteLine($"captured {node.ElementId} [{node.ControlType}] '{node.DisplayName}' in '{info.Title}' -> {Path.GetFullPath(outDir)}");
        return true;
    }

    private static void CaptureRegion(Rectangle rect, string relPath, CaptureSink sink, Manifest manifest, string kind, string label)
    {
        using var bmp = ScreenCapture.CaptureRectangle(rect);
        var rel = sink.Save(bmp, relPath);
        manifest.Add(rel, kind, label, rect);
    }

    private static List<WindowInfo> FindTaskbarWindows()
    {
        var trays = new List<WindowInfo>();
        var primary = NativeMethods.FindWindow("Shell_TrayWnd", null);
        if (primary != IntPtr.Zero)
            trays.Add(WindowInfoFromHandle(primary));

        // Secondary monitors each get their own tray window.
        foreach (var w in WindowFinder.Enumerate(includeHidden: true))
        {
            if (w.ClassName == "Shell_SecondaryTrayWnd" && !trays.Any(t => t.Handle == w.Handle))
                trays.Add(w);
        }
        return trays;

        static WindowInfo WindowInfoFromHandle(IntPtr hwnd)
        {
            NativeMethods.GetWindowThreadProcessId(hwnd, out var pid);
            string processName;
            try { processName = System.Diagnostics.Process.GetProcessById((int)pid).ProcessName; }
            catch { processName = ""; }
            return new WindowInfo(hwnd, "Taskbar", "Shell_TrayWnd", pid, processName,
                NativeMethods.GetExtendedBounds(hwnd), NativeMethods.IsIconic(hwnd));
        }
    }

    private static string ClassifyTaskbarPart(UiaNode node)
    {
        var name = node.Name;
        var id = node.AutomationId;
        if (id.Contains("Start", StringComparison.OrdinalIgnoreCase)
            || name.Equals("Start", StringComparison.OrdinalIgnoreCase))
            return "start-button";
        if (name.Contains("Search", StringComparison.OrdinalIgnoreCase)
            || id.Contains("Search", StringComparison.OrdinalIgnoreCase))
            return "search";
        if (id.Contains("TaskView", StringComparison.OrdinalIgnoreCase)
            || name.Contains("Task view", StringComparison.OrdinalIgnoreCase))
            return "task-view";
        if (name.Contains("Notification", StringComparison.OrdinalIgnoreCase)
            || id.Contains("Tray", StringComparison.OrdinalIgnoreCase))
            return "tray";
        if (node.ControlType.Equals("Button", StringComparison.OrdinalIgnoreCase))
            return "app-button";
        if (node.ControlType.Equals("Clock", StringComparison.OrdinalIgnoreCase)
            || name.Contains(":", StringComparison.Ordinal))
            return "clock";
        return node.ControlType.ToLowerInvariant();
    }
}
