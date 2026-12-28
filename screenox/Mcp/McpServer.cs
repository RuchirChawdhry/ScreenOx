using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using ScreenOx.Capture;
using ScreenOx.Commands;
using ScreenOx.Native;

namespace ScreenOx.Mcp;

/// <summary>
/// Stdio MCP server built on the official ModelContextProtocol SDK (NuGet ModelContextProtocol
/// 2.5.0). The SDK owns stdio framing, JSON-RPC and the initialize handshake; custom
/// ListTools/CallTool handlers build the same structured request records as before and call
/// the command classes directly with Console.Out redirected, so the protocol channel stays
/// clean and warnings still go to stderr. Tool names, parameter schemas, text + image results
/// and actionable isError behavior match the previous hand-written server. Capture tools
/// return text plus image content blocks (png or jpeg, never bmp) so agents can see the
/// screenshots.
/// </summary>
public static class McpServer
{
    private static readonly string ServerVersion = typeof(McpServer).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(a => a.Key == "ScreenOxVersion").Value!;

    public static int Run()
    {
        Console.Error.WriteLine("screenox mcp: stdio server ready (ModelContextProtocol SDK 2.5.0)");
        RunAsync().GetAwaiter().GetResult();
        return 0;
    }

    private static async Task RunAsync()
    {
        var builder = Host.CreateApplicationBuilder(Array.Empty<string>());
        builder.Logging.ClearProviders(); // keep stdout protocol-only; no host logs
        builder.Services.AddMcpServer(options =>
            {
                options.ServerInfo = new Implementation { Name = "screenox", Version = ServerVersion };
                options.Capabilities = new ServerCapabilities { Tools = new ToolsCapability { ListChanged = false } };
            })
            .WithStdioServerTransport()
            .WithListToolsHandler((_, _) =>
                new ValueTask<ListToolsResult>(new ListToolsResult { Tools = ToolsList() }))
            .WithCallToolHandler((request, _) =>
                new ValueTask<CallToolResult>(CallTool(request.Params)));
        using var host = builder.Build();
        await host.RunAsync();
    }

    // ----- tool dispatch -----

    // Serializes the entire tool dispatch - target resolution, out_dir creation, Console.Out
    // capture and image collection. The SDK may invoke tool calls concurrently; locking the whole
    // dispatch preserves the old sequential semantics and prevents same-query calls from
    // colliding on default (timestamp-based) output directories.
    private static readonly object CaptureLock = new();

    private static CallToolResult CallTool(CallToolRequestParams? parameters)
    {
        lock (CaptureLock)
        {
            try
            {
                var name = parameters?.Name
                    ?? throw new InvalidOperationException("missing tool name");
                var args = parameters?.Arguments;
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
                return new CallToolResult
                {
                    Content = new List<ContentBlock> { new TextContentBlock { Text = ex.Message } },
                    IsError = true,
                };
            }
        }
    }

    private static CallToolResult ToolListWindows(IDictionary<string, JsonElement>? args)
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

    private static CallToolResult ToolListScreens()
    {
        var lines = ScreenCapture.GetMonitors().Select(m =>
            $"monitor {m.Index}: {m.Device} bounds=({m.Bounds.X},{m.Bounds.Y} {m.Bounds.Width}x{m.Bounds.Height})" +
            (m.Primary ? " primary" : ""));
        var vs = ScreenCapture.VirtualScreen;
        return ToolResult(string.Join('\n', lines) + $"\nvirtual screen: ({vs.X},{vs.Y} {vs.Width}x{vs.Height})");
    }

    private static CallToolResult ToolCaptureWindow(IDictionary<string, JsonElement>? args)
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

    private static CallToolResult ToolCaptureElements(IDictionary<string, JsonElement>? args)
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
            .Where(f => f.EndsWith(".png") || f.EndsWith(".jpg")).Take(50)), new List<ContentBlock>());
    }

    private static CallToolResult ToolCaptureElement(IDictionary<string, JsonElement>? args)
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

    private static CallToolResult ToolCaptureDesktop(IDictionary<string, JsonElement>? args)
    {
        var req = new DesktopCaptureRequest(
            Monitor: Optional(args, "monitor"),
            OutDir: Optional(args, "out_dir"),
            Format: Optional(args, "format"));
        var outDir = CaptureTargets.OutDir("mcp-capture_desktop", req.OutDir);
        var output = RunCapturingOutput(() => CaptureCommands.Desktop(req with { OutDir = outDir }));
        return ToolResult(output, CollectImages(outDir, new[] { "*.png", "*.jpg" }, SearchOption.TopDirectoryOnly, max: 1));
    }

    private static CallToolResult ToolCaptureTaskbar(IDictionary<string, JsonElement>? args)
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

    private static CallToolResult ToolGetTree(IDictionary<string, JsonElement>? args)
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

    private static IReadOnlyList<WindowInfo> ResolveTargets(IDictionary<string, JsonElement>? args)
    {
        var query = Required(args, "query");
        return WindowFinder.FindAll(query);
    }

    private static string Required(IDictionary<string, JsonElement>? args, string name)
    {
        return Optional(args, name)
            ?? throw new InvalidOperationException($"missing required argument '{name}'");
    }

    private static string? Optional(IDictionary<string, JsonElement>? args, string name)
    {
        if (args is null || !args.TryGetValue(name, out var value))
            return null;
        var text = value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <summary>Runs a command class with Console.Out redirected so stdout stays protocol-clean.
    /// Callers hold CaptureLock for the whole dispatch, so no other tool call can interleave.</summary>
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

    private static List<ContentBlock> CollectImages(string outDir, string[] patterns, SearchOption option, int max)
    {
        var images = new List<ContentBlock>();
        if (!Directory.Exists(outDir))
            return images;
        foreach (var pattern in patterns)
        {
            foreach (var file in Directory.EnumerateFiles(outDir, pattern, option))
            {
                if (images.Count >= max)
                    return images;
                var mimeType = file.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ? "image/jpeg" : "image/png";
                images.Add(ImageContentBlock.FromBytes(File.ReadAllBytes(file), mimeType));
            }
        }
        return images;
    }

    private static CallToolResult ToolResult(string text, List<ContentBlock>? images = null)
    {
        var content = new List<ContentBlock> { new TextContentBlock { Text = text } };
        if (images is not null)
            content.AddRange(images);
        return new CallToolResult { Content = content, IsError = false };
    }

    private static List<Tool> ToolsList()
    {
        return new List<Tool>
        {
            Tool("list_windows",
                "List top-level windows (handle, pid, title, bounds). Optional fuzzy query: handle 0x1A2B, pid, or words matching title/process.",
                Props(("query", "string", "Fuzzy filter: handle, pid, or words matching title/process"))),
            Tool("list_screens",
                "List monitors and the virtual screen.", Props()),
            Tool("capture_window",
                "Capture one or ALL fuzzy-matching windows (each match into its own subfolder) via Windows Graphics Capture; works on occluded windows. Returns text plus up to 3 images.",
                Props(("query", "string", "Fuzzy window query (required)"),
                      ("out_dir", "string", "Output directory (exact folder; relative paths resolve against the server working directory; default %LOCALAPPDATA%\\ScreenOx\\Captures)"),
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
    }

    private static JsonObject Props(params (string Name, string Type, string Description)[] properties)
    {
        var props = new JsonObject();
        foreach (var (name, type, description) in properties)
            props[name] = new JsonObject { ["type"] = type, ["description"] = description };
        return props;
    }

    private static Tool Tool(string name, string description, JsonObject properties, string[]? required = null)
    {
        var schema = new JsonObject
        {
            ["type"] = "object",
            ["properties"] = properties,
            ["additionalProperties"] = false,
        };
        if (required is { Length: > 0 })
            schema["required"] = new JsonArray(required.Select(r => (JsonNode)r).ToArray());
        return new Tool
        {
            Name = name,
            Description = description,
            InputSchema = JsonSerializer.SerializeToElement(schema),
        };
    }

}
