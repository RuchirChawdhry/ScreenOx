using ScreenOx.Commands;
using ScreenOx.Native;

namespace ScreenOx;

public static class Program
{
    public static int Main(string[] args)
    {
        try
        {
            return Dispatch(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"screenox: {ex.Message}");
            return 1;
        }
    }

    private static int Dispatch(string[] args)
    {
        if (args.Length == 0)
        {
            Usage.Print();
            return 0;
        }

        var rest = args.Skip(1).ToArray();
        switch (args[0].ToLowerInvariant())
        {
            case "help":
            case "--help":
            case "-h":
                Usage.Print();
                return 0;

            case "list":
                if (rest.Length == 0) { Usage.Print(); return 0; }
                return rest[0].ToLowerInvariant() switch
                {
                    "windows" => ListCommands.Windows(Options.Parse(rest.Skip(1).ToArray()).Has("all")),
                    "screens" => ListCommands.Screens(),
                    _ => Unknown($"list {rest[0]}")
                };

            case "capture":
                if (rest.Length == 0) { Usage.Print(); return 0; }
                return DispatchCapture(rest);

            case "tree":
                return DispatchTree(rest);

            case "mcp":
                return Mcp.McpServer.Run();

            case "demo":
                return DispatchDemo(rest);

            default:
                return Unknown(args[0]);
        }
    }

    private static int DispatchCapture(string[] args)
    {
        var sub = args[0].ToLowerInvariant();
        var opts = Options.Parse(args.Skip(1).ToArray());

        switch (sub)
        {
            case "desktop":
                return CaptureCommands.Desktop(new DesktopCaptureRequest(
                    Monitor: opts.Get("monitor"),
                    OutDir: opts.Get("out"),
                    Format: opts.Get("format")));

            case "window":
                return CaptureCommands.Window(new WindowCaptureRequest(
                    Targets: ResolveQuery(opts),
                    OutDir: opts.Get("out"),
                    Format: opts.Get("format")));

            case "taskbar":
                return CaptureCommands.Taskbar(new TaskbarCaptureRequest(
                    Parts: opts.Has("parts"),
                    OutDir: opts.Get("out"),
                    Format: opts.Get("format")));

            case "elements":
                return CaptureCommands.Elements(new ElementsCaptureRequest(
                    Targets: ResolveQuery(opts),
                    OutDir: opts.Get("out"),
                    Format: opts.Get("format")));

            case "element":
                return CaptureCommands.Element(new ElementCaptureRequest(
                    Targets: ResolveQuery(opts),
                    ElementIdOrName: opts.RequiredPositional(1, "element id (e12) or name substring"),
                    OutDir: opts.Get("out"),
                    Format: opts.Get("format")));

            default:
                return Unknown($"capture {sub}");
        }
    }

    private static int DispatchTree(string[] args)
    {
        var opts = Options.Parse(args);
        return TreeCommand.Run(new TreeRequest(
            Targets: ResolveQuery(opts),
            MaxDepth: opts.GetInt("max-depth"),
            OutDir: opts.Get("out")));
    }

    private static int DispatchDemo(string[] args)
    {
        var opts = Options.Parse(args);
        var target = opts.Positional.Count > 0 ? opts.Positional[0] : "calc";
        if (!target.Equals("calc", StringComparison.OrdinalIgnoreCase)
            && !target.Equals("calculator", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"demo target '{target}' is not supported yet (try: calc)");

        return DemoCalcCommand.Run(new DemoCalcRequest(
            OpenPane: opts.Has("open-pane"),
            OutDir: opts.Get("out"),
            Format: opts.Get("format")));
    }

    private static IReadOnlyList<WindowInfo> ResolveQuery(Options opts)
    {
        var query = opts.RequiredPositional(0, "window query (handle, pid, or fuzzy title/process match)");
        return WindowFinder.FindAll(query);
    }

    private static int Unknown(string command)
    {
        Console.Error.WriteLine($"screenox: unknown command '{command}'");
        Usage.Print();
        return 1;
    }
}
