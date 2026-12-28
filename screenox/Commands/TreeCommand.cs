using ScreenOx.Automation;
using ScreenOx.Native;

namespace ScreenOx.Commands;

public static class TreeCommand
{
    public static int Run(string[] args)
    {
        var opts = Options.Parse(args);
        var query = opts.RequiredPositional(0, "window query (handle, pid, or title substring)");
        var info = WindowFinder.Find(query);

        using var session = new UiaSession();
        var root = session.FromHandle(info.Handle);
        var nodes = UiaTree.Walk(root, opts.GetInt("max-depth"));

        var text = UiaTree.Format(nodes);
        Console.Write(text);
        Console.WriteLine($"-- {nodes.Count} elements in '{info.Title}' ({info.HandleHex})");

        if (opts.Get("out") is { } outDir)
        {
            Directory.CreateDirectory(outDir);
            var path = Path.Combine(outDir, "tree.txt");
            File.WriteAllText(path, text);
            Console.WriteLine($"tree written to {Path.GetFullPath(path)}");
        }
        return 0;
    }
}
