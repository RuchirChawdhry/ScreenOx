using ScreenOx.Commands;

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
                    "windows" => ListCommands.Windows(rest.Skip(1).ToArray()),
                    "screens" => ListCommands.Screens(rest.Skip(1).ToArray()),
                    _ => Unknown($"list {rest[0]}")
                };

            case "capture":
                if (rest.Length == 0) { Usage.Print(); return 0; }
                return rest[0].ToLowerInvariant() switch
                {
                    "desktop" => CaptureCommands.Desktop(rest.Skip(1).ToArray()),
                    "window" => CaptureCommands.Window(rest.Skip(1).ToArray()),
                    "taskbar" => CaptureCommands.Taskbar(rest.Skip(1).ToArray()),
                    "elements" => CaptureCommands.Elements(rest.Skip(1).ToArray()),
                    "element" => CaptureCommands.Element(rest.Skip(1).ToArray()),
                    _ => Unknown($"capture {rest[0]}")
                };

            case "tree":
                return TreeCommand.Run(rest);

            case "mcp":
                return Mcp.McpServer.Run();

            case "demo":
                return DemoCalcCommand.Run(rest);

            default:
                return Unknown(args[0]);
        }
    }

    private static int Unknown(string command)
    {
        Console.Error.WriteLine($"screenox: unknown command '{command}'");
        Usage.Print();
        return 1;
    }
}
