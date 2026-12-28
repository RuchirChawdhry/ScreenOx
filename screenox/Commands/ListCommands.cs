using ScreenOx.Capture;
using ScreenOx.Native;

namespace ScreenOx.Commands;

public static class ListCommands
{
    public static int Windows(string[] args)
    {
        var opts = Options.Parse(args);
        var windows = WindowFinder.Enumerate(includeHidden: opts.Has("all"));
        foreach (var w in windows.OrderByDescending(w => (long)w.Bounds.Width * w.Bounds.Height))
        {
            Console.WriteLine(
                $"{w.HandleHex,-12} pid={w.ProcessId,-6} {(w.Minimized ? "min" : "   ")} " +
                $"{w.Bounds.Width,5}x{w.Bounds.Height,-5} {w.ProcessName,-22} {w.ClassName,-30} {w.Title}");
        }
        Console.WriteLine($"-- {windows.Count} windows (query by handle, pid, or title substring)");
        return 0;
    }

    public static int Screens(string[] args)
    {
        var monitors = ScreenCapture.GetMonitors();
        foreach (var m in monitors)
        {
            Console.WriteLine(
                $"monitor {m.Index}: {m.Device} bounds=({m.Bounds.X},{m.Bounds.Y} {m.Bounds.Width}x{m.Bounds.Height}) " +
                $"work=({m.WorkArea.X},{m.WorkArea.Y} {m.WorkArea.Width}x{m.WorkArea.Height}){(m.Primary ? " primary" : "")}");
        }
        var vs = ScreenCapture.VirtualScreen;
        Console.WriteLine($"virtual screen: ({vs.X},{vs.Y} {vs.Width}x{vs.Height})");
        return 0;
    }
}
