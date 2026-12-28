using System.Text.Json.Nodes;
using ScreenOx.Capture;
using ScreenOx.Commands;
using ScreenOx.Native;

namespace ScreenOx.Mcp;

/// <summary>
/// Minimal stdio MCP server (newline-delimited JSON-RPC 2.0). Tools build structured
/// request records and call command classes directly with Console.Out redirected, so
/// the protocol channel stays clean; warnings still go to stderr. Capture tools return
/// text plus base64 image content blocks (png or jpeg, never bmp) so agents can see
/// the screenshots.
/// </summary>
public static class McpServer
{
    private const string ServerVersion = "0.4.0";
    private static readonly string[] SupportedVersions = { "2024-11-05", "2025-03-26", "2025-06-18" };

    public static int Run()
    {
        Console.Error.WriteLine("screenox mcp: stdio server ready");
        string? line;
        while ((line = Console.In.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line))
                continue;
            JsonNode? message;
            try { message = JsonNode.Parse(line); }
            catch
            {
                Write(ErrorResponse(null, -32700, "Parse error"));
                continue;
            }
            if (message is null)
                continue;
            Handle(message);
        }
        return 0;
    }

    private static void Handle(JsonNode message)
    {
        var id = message["id"]?.DeepClone();
        var method = message["method"]?.GetValue<string>() ?? "";
        try
        {
            switch (method)
            {
                case "initialize":
                    Write(ResultResponse(id, InitializeResult(message)));
                    break;
                case "ping":
                    Write(ResultResponse(id, new JsonObject()));
                    break;
                case "tools/list":
                    Write(ResultResponse(id, ToolsList()));
                    break;
                case "tools/call":
                    Write(ResultResponse(id, CallToolSafely(message["params"])));
                    break;
                default:
                    if (id is null)
                        return; // Notification: no response.
                    Write(ErrorResponse(id, -32601, $"Method not found: {method}"));
                    break;
            }
        }
        catch (Exception ex)
        {
            if (id is not null)
                Write(ErrorResponse(id, -32603, ex.Message));
        }
    }

    // ----- protocol -----

    private static JsonObject InitializeResult(JsonNode message)
    {
        var requested = message["params"]?["protocolVersion"]?.GetValue<string>();
        var version = requested is not null && SupportedVersions.Contains(requested)
            ? requested
            : SupportedVersions[0];
        return new JsonObject
        {
            ["protocolVersion"] = version,
            ["capabilities"] = new JsonObject { ["tools"] = new JsonObject { ["listChanged"] = false } },
            ["serverInfo"] = new JsonObject { ["name"] = "screenox", ["version"] = ServerVersion },
        };
    }

    private static JsonObject ResultResponse(JsonNode? id, JsonObject result) => new()
    {
        ["jsonrpc"] = "2.0",
        ["id"] = id,
        ["result"] = result,
    };

    private static JsonObject ErrorResponse(JsonNode? id, int code, string message) => new()
    {
        ["jsonrpc"] = "2.0",
        ["id"] = id,
        ["error"] = new JsonObject { ["code"] = code, ["message"] = message },
    };

    private static void Write(JsonObject response)
    {
        Console.Out.WriteLine(response.ToJsonString());
        Console.Out.Flush();
    }

    // ----- tools -----

    private static JsonObject CallToolSafely(JsonNode? paramsNode)
    {
        try
        {
            var name = paramsNode?["name"]?.GetValue<string>()
                ?? throw new InvalidOperationException("missing tool name");
            var args = paramsNode?["arguments"] as JsonObject;
            return name switch
            {
                "list_windows" => ToolListWindows(args),
                "list_screens" => ToolListScreens(),
                "capture_window" => ToolCaptureWindow(args),
                "capture_elements" => ToolCaptureElements(args),
                "capture_element" => ToolCaptureElement(args),
                "capture_desktop" => ToolCaptureDesktop(args),
                "capture_taskbar" => ToolCaptureTaskbar(args),
                "get_tree" => ToolGetTree(args),
                _ => throw new InvalidOperationException($"unknown tool '{name}'"),
            };
        }
        catch (Exception ex)
        {
            return new JsonObject
            {
                ["content"] = new JsonArray { TextContent(ex.Message) },
                ["isError"] = true,
            };
        }
    }

    private static JsonObject ToolListWindows(JsonObject? args)
    {
        var query = Optional(args, "query");
        var windows = query is null
            ? WindowFinder.Enumerate()
            : WindowFinder.FindAll(query);
        var lines = windows
            .OrderByDescending(w => (long)w.Bounds.Width * w.Bounds.Height)
            .Select(w => $"{w.HandleHex}  pid={w.ProcessId}  {(w.Minimized ? "min" : "   ")} " +
                         $"{w.Bounds.Width}x{w.Bounds.Height}  {w.ProcessName}  {w.Title}");
        return ToolResult(string.Join('\n', lines) + $"\n-- {windows.Count} window(s)");
    }

    private static JsonObject ToolListScreens()
    {
        var lines = ScreenCapture.GetMonitors().Select(m =>
            $"monitor {m.Index}: {m.Device} bounds=({m.Bounds.X},{m.Bounds.Y} {m.Bounds.Width}x{m.Bounds.Height})" +
            (m.Primary ? " primary" : ""));
        var vs = ScreenCapture.VirtualScreen;
        return ToolResult(string.Join('\n', lines) + $"\nvirtual screen: ({vs.X},{vs.Y} {vs.Width}x{vs.Height})");
    }

    private static JsonObject ToolCaptureWindow(JsonObject? args)
    {
        var targets = ResolveTargets(args);
        var req = new WindowCaptureRequest(
            Targets: targets,
            OutDir: Optional(args, "out_dir"),
            Format: Optional(args, "format"));
        var outDir = CaptureTargets.OutDir("mcp-capture_window", req.OutDir, targets);
        var output = RunCapturingOutput(() => CaptureCommands.Window(req with { OutDir = outDir }));
        return ToolResult(output, CollectImages(outDir, new[] { "window.png", "window.jpg" }, SearchOption.AllDirectories, max: 3));
    }

    private static JsonObject ToolCaptureElements(JsonObject? args)
    {
        var targets = ResolveTargets(args);
        var req = new ElementsCaptureRequest(
            Targets: targets,
            OutDir: Optional(args, "out_dir"),
            Format: Optional(args, "format"));
        var outDir = CaptureTargets.OutDir("mcp-capture_elements", req.OutDir, targets);
        var output = RunCapturingOutput(() => CaptureCommands.Elements(req with { OutDir = outDir }));
        // Many images per call: return the text summary and paths only.
        return ToolResult(output + "\nimages: " + string.Join(", ", Directory.EnumerateFiles(outDir, "*.*", SearchOption.AllDirectories)
            .Where(f => f.EndsWith(".png") || f.EndsWith(".jpg")).Take(50)), new List<JsonObject>());
    }

    private static JsonObject ToolCaptureElement(JsonObject? args)
    {
        var targets = ResolveTargets(args);
        var req = new ElementCaptureRequest(
            Targets: targets,
            ElementIdOrName: Required(args, "element"),
            OutDir: Optional(args, "out_dir"),
            Format: Optional(args, "format"));
        var outDir = CaptureTargets.OutDir("mcp-capture_element", req.OutDir, targets);
        var output = RunCapturingOutput(() => CaptureCommands.Element(req with { OutDir = outDir }));
        return ToolResult(output, CollectImages(outDir, new[] { "*.png", "*.jpg" }, SearchOption.AllDirectories, max: 3));
    }

    private static JsonObject ToolCaptureDesktop(JsonObject? args)
    {
        var req = new DesktopCaptureRequest(
            Monitor: Optional(args, "monitor"),
            OutDir: Optional(args, "out_dir"),
            Format: Optional(args, "format"));
        var outDir = CaptureTargets.OutDir("mcp-capture_desktop", req.OutDir);
        var output = RunCapturingOutput(() => CaptureCommands.Desktop(req with { OutDir = outDir }));
        return ToolResult(output, CollectImages(outDir, new[] { "*.png", "*.jpg" }, SearchOption.TopDirectoryOnly, max: 1));
    }

    private static JsonObject ToolCaptureTaskbar(JsonObject? args)
    {
        var partsStr = Optional(args, "parts");
        var req = new TaskbarCaptureRequest(
            Parts: partsStr is not null && bool.TryParse(partsStr, out var p) && p,
            OutDir: Optional(args, "out_dir"),
            Format: Optional(args, "format"));
        var outDir = CaptureTargets.OutDir("mcp-capture_taskbar", req.OutDir);
        var output = RunCapturingOutput(() => CaptureCommands.Taskbar(req with { OutDir = outDir }));
        return ToolResult(output, CollectImages(outDir, new[] { "taskbar.png", "taskbar.jpg" }, SearchOption.TopDirectoryOnly, max: 1));
    }

    private static JsonObject ToolGetTree(JsonObject? args)
    {
        var targets = ResolveTargets(args);
        var depthStr = Optional(args, "max_depth");
        var req = new TreeRequest(
            Targets: targets,
            MaxDepth: depthStr is not null && int.TryParse(depthStr, out var d) ? d : null,
            OutDir: Optional(args, "out_dir"));
        var output = RunCapturingOutput(() => TreeCommand.Run(req));
        const int maxChars = 20000;
        if (output.Length > maxChars)
            output = output[..maxChars] + "\n... (truncated)";
        return ToolResult(output);
    }

    // ----- helpers -----

    private static IReadOnlyList<WindowInfo> ResolveTargets(JsonObject? args)
    {
        var query = Required(args, "query");
        return WindowFinder.FindAll(query);
    }

    private static string Required(JsonObject? args, string name)
    {
        return Optional(args, name)
            ?? throw new InvalidOperationException($"missing required argument '{name}'");
    }

    private static string? Optional(JsonObject? args, string name)
    {
        var value = args?[name]?.GetValue<string>();
        return string.IsNullOrEmpty(value) ? null : value;
    }

    /// <summary>Runs a command class with Console.Out redirected so stdout stays protocol-clean.</summary>
    private static string RunCapturingOutput(Func<int> action)
    {
        var writer = new StringWriter();
        var previous = Console.Out;
        Console.SetOut(writer);
        try
        {
            var code = action();
            if (code != 0)
                throw new InvalidOperationException($"command exited with code {code}");
        }
        finally
        {
            Console.SetOut(previous);
        }
        return writer.ToString().Trim();
    }

    private static List<JsonObject> CollectImages(string outDir, string[] patterns, SearchOption option, int max)
    {
        var images = new List<JsonObject>();
        if (!Directory.Exists(outDir))
            return images;
        foreach (var pattern in patterns)
        {
            foreach (var file in Directory.EnumerateFiles(outDir, pattern, option))
            {
                if (images.Count >= max)
                    return images;
                images.Add(new JsonObject
                {
                    ["type"] = "image",
                    ["data"] = Convert.ToBase64String(File.ReadAllBytes(file)),
                    ["mimeType"] = file.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ? "image/jpeg" : "image/png",
                });
            }
        }
        return images;
    }

    private static JsonObject TextContent(string text) => new() { ["type"] = "text", ["text"] = text };

    private static JsonObject ToolResult(string text, List<JsonObject>? images = null)
    {
        var content = new JsonArray { TextContent(text) };
        if (images is not null)
            foreach (var image in images)
                content.Add(image);
        return new JsonObject { ["content"] = content, ["isError"] = false };
    }

    private static JsonObject ToolsList()
    {
        var tools = new JsonArray
        {
            Tool("list_windows",
                "List top-level windows (handle, pid, title, bounds). Optional fuzzy query: handle 0x1A2B, pid, or words matching title/process.",
                Props(("query", "string", "Fuzzy filter: handle, pid, or words matching title/process"))),
            Tool("list_screens",
                "List monitors and the virtual screen.", Props()),
            Tool("capture_window",
                "Capture one or ALL fuzzy-matching windows (each match into its own subfolder) via Windows Graphics Capture; works on occluded windows. Returns text plus up to 3 images.",
                Props(("query", "string", "Fuzzy window query (required)"),
                      ("out_dir", "string", "Output directory (default .artifacts/mcp-capture_window-<app>-<ts>)"),
                      ("format", "string", "png (default) or jpeg - never bmp")),
                required: new[] { "query" }),
            Tool("capture_elements",
                "Capture every UIA element of all fuzzy-matching windows (cropped from one WGC frame per window). Returns a text summary with image paths.",
                Props(("query", "string", "Fuzzy window query (required)"),
                      ("out_dir", "string", "Output directory"),
                      ("format", "string", "png (default) or jpeg")),
                required: new[] { "query" }),
            Tool("capture_element",
                "Capture one UIA element (id like e12 from get_tree, or name substring) in all fuzzy-matching windows. Returns text plus up to 3 images.",
                Props(("query", "string", "Fuzzy window query (required)"),
                      ("element", "string", "Element id (e12) or name substring (required)"),
                      ("out_dir", "string", "Output directory"),
                      ("format", "string", "png (default) or jpeg")),
                required: new[] { "query", "element" }),
            Tool("capture_desktop",
                "Capture the virtual screen or one monitor from screen pixels. Returns text plus the image.",
                Props(("monitor", "string", "Monitor index or 'all' (default all)"),
                      ("out_dir", "string", "Output directory"),
                      ("format", "string", "png (default) or jpeg"))),
            Tool("capture_taskbar",
                "Capture the taskbar via Windows Graphics Capture, optionally each UIA part cropped from the same frame. Returns text plus the taskbar image.",
                Props(("parts", "string", "'true' to also capture each taskbar part"),
                      ("out_dir", "string", "Output directory"),
                      ("format", "string", "png (default) or jpeg"))),
            Tool("get_tree",
                "Dump the UI Automation tree of all fuzzy-matching windows with stable element ids (e0, e1, ...) for use with capture_element.",
                Props(("query", "string", "Fuzzy window query (required)"),
                      ("max_depth", "string", "Maximum tree depth"),
                      ("out_dir", "string", "Also write tree files to this directory")),
                required: new[] { "query" }),
        };
        return new JsonObject { ["tools"] = tools };
    }

    private static JsonObject Props(params (string Name, string Type, string Description)[] properties)
    {
        var props = new JsonObject();
        foreach (var (name, type, description) in properties)
            props[name] = new JsonObject { ["type"] = type, ["description"] = description };
        return props;
    }

    private static JsonObject Tool(string name, string description, JsonObject properties, string[]? required = null)
    {
        var schema = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
            ["additionalProperties"] = false,
        };
        if (required is { Length: > 0 })
            schema["required"] = new JsonArray(required.Select(r => (JsonNode)r).ToArray());
        return new JsonObject
        {
            ["name"] = name,
            ["description"] = description,
            ["inputSchema"] = schema,
        };
    }
}
