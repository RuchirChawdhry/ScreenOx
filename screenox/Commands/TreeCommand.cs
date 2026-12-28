using ScreenOx.Automation;
using ScreenOx.Native;
using ScreenOx.Output;

namespace ScreenOx.Commands;

public static class TreeCommand
{
    public static int Run(string[] args)
    {
        var opts = Options.Parse(args);
        var query = opts.RequiredPositional(0, "window query (handle, pid, or fuzzy title/process match)");
        var matches = WindowFinder.FindAll(query);

        for (var i = 0; i < matches.Count; i++)
        {
            var info = matches[i];
            using var session = new UiaSession();
            var root = session.FromHandle(info.Handle);
            var nodes = UiaTree.Walk(root, opts.GetInt("max-depth"));

            if (matches.Count > 1)
                Console.WriteLine($"== {info.Title} ({info.HandleHex}, pid {info.ProcessId}) ==");
            var text = UiaTree.Format(nodes);
            Console.Write(text);
            Console.WriteLine($"-- {nodes.Count} elements in '{info.Title}' ({info.HandleHex})");

            if (opts.Get("out") is { } outDir)
            {
                Directory.CreateDirectory(outDir);
                var name = matches.Count == 1 ? "tree.txt" : $"tree-{i + 1}-{Naming.Sanitize(info.Title)}.txt";
                var path = Path.Combine(outDir, name);
                File.WriteAllText(path, text);
                Console.WriteLine($"tree written to {Path.GetFullPath(path)}");
            }
        }
        return 0;
    }
}
