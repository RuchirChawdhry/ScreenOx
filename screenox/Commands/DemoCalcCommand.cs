using System.Diagnostics;
using System.Drawing;
using FlaUI.Core.AutomationElements;
using ScreenOx.Automation;
using ScreenOx.Capture;
using ScreenOx.Native;
using ScreenOx.Output;

namespace ScreenOx.Commands;

/// <summary>
/// Benchmark target: captures Calculator completely - whole window, titlebar, icon, every
/// button, and the navigation sidebar both whole and per item. Regions are cropped from
/// Windows Graphics Capture frames of the window, so captures are correct even when the
/// window is occluded. Capture is passive: no focus steal, no window-state changes, and no
/// UIA invokes unless --open-pane is passed (the sidebar pane only exists in the UIA tree
/// while open; --open-pane toggles it via UIA invoke, which may activate the app, and
/// restores it afterwards).
/// </summary>
public static class DemoCalcCommand
{
    private const string CalcAumid = "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App";

    public static int Run(string[] args)
    {
        var opts = Options.Parse(args);
        var target = opts.Positional.Count > 0 ? opts.Positional[0] : "calc";
        if (!target.Equals("calc", StringComparison.OrdinalIgnoreCase)
            && !target.Equals("calculator", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"demo target '{target}' is not supported yet (try: calc)");

        var info = FindOrLaunchCalc();
        var outDir = opts.OutDir("calc-demo");
        Console.WriteLine($"target: '{info.Title}' ({info.HandleHex}, pid {info.ProcessId})");

        // 1. Whole window + every UIA element + tree (navigation pane in its current state).
        var result = ElementCapture.CaptureAll(info, outDir);
        var manifest = result.Manifest;
        manifest.TargetKind = "demo-calc";
        var mode = result.Mode;
        Console.WriteLine($"captured whole window and {result.Captured}/{result.Total} elements (mode: {mode})");

        var nodes = result.Nodes;
        var winBounds = NativeMethods.GetExtendedBounds(info.Handle);

        // One WGC frame for all region captures in the pane's current state.
        using var frame = ScreenCapture.CaptureWindowFrame(info.Handle);

        // 2. Buttons.
        var buttons = nodes.Where(n => n.ControlType.Equals("Button", StringComparison.OrdinalIgnoreCase)).ToArray();
        CaptureNodes(nodes, frame, outDir, "buttons", manifest, "button",
            n => n.ControlType.Equals("Button", StringComparison.OrdinalIgnoreCase), ref mode);

        // 3. Titlebar. Calculator exposes the frame titlebar as a Window element with
        // AutomationId "TitleBar"; its bottom edge gives the exact strip height.
        var titleBarNode = nodes.FirstOrDefault(n => n.AutomationId.Equals("TitleBar", StringComparison.OrdinalIgnoreCase))
            ?? nodes.FirstOrDefault(n => n.ControlType.Equals("TitleBar", StringComparison.OrdinalIgnoreCase));
        var stripHeight = titleBarNode is { HasBounds: true }
            ? Math.Max(1, titleBarNode.Bounds.Bottom - winBounds.Y)
            : TitleStripHeight(info.Handle);
        var strip = new Rectangle(winBounds.X, winBounds.Y, winBounds.Width, Math.Min(stripHeight, winBounds.Height));
        SaveRegion(frame, strip, outDir, "titlebar/titlebar.png", manifest, "titlebar", "window titlebar strip", ref mode);
        CaptureNodes(nodes, frame, outDir, "titlebar/parts", manifest, "titlebar-part",
            n => n.Id != 0 && n.HasBounds && Contains(strip, n.Bounds), ref mode);

        // 4. Icon: Calculator draws its app icon inside the titlebar strip, left of the
        // app-name text. It is not exposed via UIA, so capture the region between the app
        // area's left edge and the title text - the icon sits somewhere in there.
        var coreX = nodes.FirstOrDefault(n => n.ClassName.Contains("CoreWindow", StringComparison.OrdinalIgnoreCase))?.Bounds.X
            ?? winBounds.X;
        var appName = nodes.FirstOrDefault(n => n.AutomationId.Equals("AppName", StringComparison.OrdinalIgnoreCase));
        var iconRight = appName is { HasBounds: true } ? appName.Bounds.X : coreX + stripHeight;
        var iconRect = new Rectangle(coreX, winBounds.Y,
            Math.Max(1, Math.Min(iconRight - coreX, winBounds.Right - coreX)),
            Math.Min(stripHeight, winBounds.Height));
        SaveRegion(frame, iconRect, outDir, "icon.png", manifest, "icon", "app icon area (titlebar, left of title text)", ref mode);

        // 5. Sidebar: navigation items individually plus the pane/list that wraps them.
        // The pane only exists in the UIA tree while open; opening it is opt-in.
        var navItems = FindNavItems(nodes);
        if (navItems.Length == 0)
        {
            var toggle = nodes.FirstOrDefault(n =>
                n.AutomationId.Contains("TogglePane", StringComparison.OrdinalIgnoreCase)
                || n.Name.Contains("Open Navigation", StringComparison.OrdinalIgnoreCase));
            if (toggle is null)
            {
                Console.WriteLine("sidebar: no navigation toggle found; skipping sidebar captures");
            }
            else if (!opts.Has("open-pane"))
            {
                Console.WriteLine("sidebar: pane is collapsed; skipping sidebar captures.");
                Console.WriteLine("sidebar: open the pane manually and re-run, or pass --open-pane");
                Console.WriteLine("sidebar: to toggle it via UIA invoke (this may activate the app).");
            }
            else
            {
                Console.WriteLine("sidebar: pane is collapsed; opening it via the navigation toggle (--open-pane)...");
                TryInvoke(toggle.Element);
                Thread.Sleep(800);

                using var session = new UiaSession();
                var openNodes = UiaTree.Walk(session.FromHandle(info.Handle));
                File.WriteAllText(Path.Combine(outDir, "tree-pane-open.txt"), UiaTree.Format(openNodes));

                // Fresh frame: the pane is open now.
                using var openFrame = ScreenCapture.CaptureWindowFrame(info.Handle);
                if (openFrame is not null)
                {
                    ScreenCapture.SavePng(openFrame.Bitmap, Path.Combine(outDir, "window-pane-open.png"));
                    manifest.Add("window-pane-open.png", "window", info.Title + " (navigation pane open)", winBounds);
                }
                else
                {
                    SaveRegion(null, winBounds, outDir, "window-pane-open.png", manifest, "window",
                        info.Title + " (navigation pane open)", ref mode);
                }

                CaptureSidebar(openNodes, openFrame, outDir, manifest, ref mode);

                var closeToggle = openNodes.FirstOrDefault(n =>
                    n.AutomationId.Contains("TogglePane", StringComparison.OrdinalIgnoreCase));
                if (closeToggle is not null)
                {
                    TryInvoke(closeToggle.Element);
                    Thread.Sleep(500);
                }
                navItems = FindNavItems(openNodes);
            }
        }
        else
        {
            CaptureSidebar(nodes, frame, outDir, manifest, ref mode);
        }

        manifest.Mode = mode;
        manifest.Write(Path.Combine(outDir, "manifest.json"));

        Console.WriteLine();
        Console.WriteLine($"buttons:       {buttons.Length}");
        Console.WriteLine($"sidebar items: {navItems.Length}");
        Console.WriteLine($"done -> {Path.GetFullPath(outDir)}");
        return 0;
    }

    private static void CaptureSidebar(IReadOnlyList<UiaNode> nodes, WindowFrame? frame, string outDir, Manifest manifest, ref string mode)
    {
        var navItems = FindNavItems(nodes);
        CaptureNodes(nodes, frame, outDir, "sidebar/items", manifest, "sidebar-item",
            n => n.ControlType.Equals("ListItem", StringComparison.OrdinalIgnoreCase)
                || n.ControlType.Equals("MenuItem", StringComparison.OrdinalIgnoreCase), ref mode);

        // Sidebar in whole: the lowest common ancestor of all nav items (Calculator's
        // SplitView PaneRoot). Sections: the List/Pane scrollers inside it.
        var lca = LowestCommonAncestor(nodes, navItems);
        if (lca is not null)
            CaptureNodes(nodes, frame, outDir, "sidebar", manifest, "sidebar-whole", n => n.Id == lca.Id, ref mode);
        foreach (var section in SidebarSections(nodes, navItems, lca))
            CaptureNodes(nodes, frame, outDir, "sidebar/sections", manifest, "sidebar-section", n => n.Id == section.Id, ref mode);
    }

    /// <summary>Saves one screen-space region, cropped from the WGC frame when possible.</summary>
    private static void SaveRegion(WindowFrame? frame, Rectangle screenRect, string outDir, string relPath,
        Manifest manifest, string kind, string label, ref string mode)
    {
        var clamped = Rectangle.Intersect(screenRect, ScreenCapture.VirtualScreen);
        if (clamped.Width <= 0 || clamped.Height <= 0)
            return;
        using var bmp = ElementCapture.CaptureElement(frame, screenRect, clamped, ref mode);
        if (bmp is null)
            return;
        ScreenCapture.SavePng(bmp, Path.Combine(outDir, relPath));
        manifest.Add(relPath, kind, label, clamped);
    }

    /// <summary>Captures every node matching the filter, cropped from the WGC frame when possible.</summary>
    private static void CaptureNodes(
        IReadOnlyList<UiaNode> nodes, WindowFrame? frame, string outDir, string groupDir, Manifest manifest, string kind,
        Func<UiaNode, bool> filter, ref string mode)
    {
        var dir = Directory.CreateDirectory(Path.Combine(outDir, groupDir)).FullName;
        foreach (var node in nodes.Where(filter))
        {
            if (!node.HasBounds)
                continue;
            var clamped = Rectangle.Intersect(node.Bounds, ScreenCapture.VirtualScreen);
            if (clamped.Width <= 0 || clamped.Height <= 0)
                continue;
            var fileName = $"{node.ElementId}_{Naming.Sanitize(node.ControlType)}_{Naming.Sanitize(node.DisplayName)}.png";
            try
            {
                using var bmp = ElementCapture.CaptureElement(frame, node.Bounds, clamped, ref mode);
                if (bmp is null)
                    continue;
                ScreenCapture.SavePng(bmp, Path.Combine(dir, fileName));
                manifest.Add($"{groupDir}/{fileName}", kind, node.DisplayName, clamped, node);
            }
            catch
            {
                // Element vanished between tree walk and capture; skip.
            }
        }
    }

    internal static UiaNode[] FindNavItems(IReadOnlyList<UiaNode> nodes) =>
        nodes.Where(n => n.HasBounds
            && (n.ControlType.Equals("ListItem", StringComparison.OrdinalIgnoreCase)
                || n.ControlType.Equals("MenuItem", StringComparison.OrdinalIgnoreCase)))
            .ToArray();

    internal static UiaNode? LowestCommonAncestor(IReadOnlyList<UiaNode> nodes, IReadOnlyList<UiaNode> items)
    {
        if (items.Count == 0)
            return null;
        var byId = nodes.ToDictionary(n => n.Id);

        // Ancestry of the first item, ordered direct-parent first up to the root.
        var common = new List<UiaNode>();
        var cur = items[0].ParentId;
        while (cur is not null && byId.TryGetValue(cur.Value, out var p))
        {
            common.Add(p);
            cur = p.ParentId;
        }

        foreach (var item in items.Skip(1))
        {
            var ancestors = new HashSet<int>();
            var c = item.ParentId;
            while (c is not null && byId.TryGetValue(c.Value, out var p))
            {
                ancestors.Add(p.Id);
                c = p.ParentId;
            }
            common.RemoveAll(a => !ancestors.Contains(a.Id));
        }

        // Deepest common ancestor is first in the child-to-root ordering.
        return common.Count > 0 ? common[0] : null;
    }

    internal static IEnumerable<UiaNode> SidebarSections(
        IReadOnlyList<UiaNode> nodes, IReadOnlyList<UiaNode> navItems, UiaNode? lca)
    {
        var byId = nodes.ToDictionary(n => n.Id);
        var seen = new HashSet<int>();
        if (lca is not null)
            seen.Add(lca.Id);
        foreach (var item in navItems)
        {
            var cur = item.ParentId;
            while (cur is not null && byId.TryGetValue(cur.Value, out var parent))
            {
                if (seen.Add(parent.Id)
                    && (parent.ControlType.Equals("List", StringComparison.OrdinalIgnoreCase)
                        || parent.ControlType.Equals("Pane", StringComparison.OrdinalIgnoreCase)))
                    yield return parent;
                cur = parent.ParentId;
            }
        }
    }

    private static bool Contains(Rectangle outer, Rectangle inner) =>
        inner.X >= outer.X && inner.Y >= outer.Y
        && inner.Right <= outer.Right && inner.Bottom <= outer.Bottom;

    private static void TryInvoke(AutomationElement? element)
    {
        if (element is null)
            throw new InvalidOperationException("element has no automation backing");
        try { element.AsButton().Invoke(); return; }
        catch { }
        try { element.AsToggleButton().Toggle(); return; }
        catch { }
        throw new InvalidOperationException("could not invoke the navigation toggle button");
    }

    private static int TitleStripHeight(IntPtr hwnd)
    {
        var dpi = NativeMethods.GetDpiForWindow(hwnd);
        if (dpi == 0) dpi = 96;
        return (int)Math.Round(32 * dpi / 96.0);
    }

    private static WindowInfo FindOrLaunchCalc()
    {
        var existing = WindowFinder.FindByProcessOrTitle(w =>
            w.ProcessName.Equals("Calculator", StringComparison.OrdinalIgnoreCase)
            || w.ProcessName.Equals("CalculatorApp", StringComparison.OrdinalIgnoreCase)
            || w.Title.Contains("Calculator", StringComparison.OrdinalIgnoreCase));
        if (existing is not null)
            return existing;

        Console.WriteLine("Calculator is not running; launching it...");
        Process.Start(new ProcessStartInfo("explorer.exe", $"shell:AppsFolder\\{CalcAumid}") { UseShellExecute = true });

        for (var i = 0; i < 40; i++)
        {
            Thread.Sleep(500);
            var found = WindowFinder.FindByProcessOrTitle(w =>
                w.ProcessName.Equals("Calculator", StringComparison.OrdinalIgnoreCase)
                || w.Title.Contains("Calculator", StringComparison.OrdinalIgnoreCase));
            if (found is not null)
            {
                Thread.Sleep(1000); // Let the UI finish rendering.
                return found;
            }
        }
        throw new InvalidOperationException("Calculator window did not appear within 20 seconds.");
    }
}
