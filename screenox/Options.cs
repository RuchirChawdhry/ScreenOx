namespace ScreenOx;

/// <summary>Minimal hand-rolled option parser: --flag, --key value, --key=value, plus positional args.</summary>
public sealed class Options
{
    private static readonly HashSet<string> ValueOptions = new(StringComparer.OrdinalIgnoreCase)
    {
        "out", "monitor", "max-depth", "format"
    };

    private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _flags = new(StringComparer.OrdinalIgnoreCase);

    private Options(List<string> positional)
    {
        Positional = positional;
    }

    public IReadOnlyList<string> Positional { get; }

    public static Options Parse(string[] args)
    {
        var positional = new List<string>();
        var opts = new Options(positional);
        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                positional.Add(arg);
                continue;
            }

            var key = arg[2..];
            var eq = key.IndexOf('=');
            if (eq >= 0)
            {
                opts._values[key[..eq]] = key[(eq + 1)..];
            }
            else if (ValueOptions.Contains(key) && i + 1 < args.Length)
            {
                opts._values[key] = args[++i];
            }
            else
            {
                opts._flags.Add(key);
            }
        }
        return opts;
    }

    public string? Get(string key) => _values.TryGetValue(key, out var v) ? v : null;

    public bool Has(string key) => _flags.Contains(key) || _values.ContainsKey(key);

    public int? GetInt(string key) => int.TryParse(Get(key), out var v) ? v : null;

    public string RequiredPositional(int index, string description)
    {
        if (index >= Positional.Count)
            throw new ArgumentException($"missing {description}");
        return Positional[index];
    }
}

public static class Usage
{
    public static void Print()
    {
        Console.WriteLine("""
            screenox - screenshot capture of desktops, windows, taskbar and UIA elements

            Usage:
              screenox list windows [--all]                 List top-level windows (handle, pid, title, bounds)
              screenox list screens                         List monitors

              screenox capture desktop [--monitor N|all]    Capture the virtual screen or one monitor
              screenox capture window <query>               Capture a whole window
              screenox capture taskbar [--parts]            Capture the taskbar, optionally each UIA part
              screenox capture elements <query>             Capture every UIA element in a window
              screenox capture element <query> <id|name>    Capture one UIA element (id from 'tree')

              screenox tree <query> [--max-depth N]         Dump the UIA tree of a window
              screenox demo calc [--open-pane]              Benchmark: capture Calculator completely
              screenox mcp                                  Run as a stdio MCP server (JSON-RPC)

            Window, element, and taskbar captures use Windows Graphics Capture (vendored
            WGC backend): they read the window's composited surface, so they are correct
            even when the window is occluded - no focus steal, no window-state changes.
            The backend accepts the first frame with any opaque pixel and rejects fully
            transparent frames. These captures are WGC-only: when no valid frame is
            available they fail with an actionable error and never substitute screen
            pixels. Elements are cropped (clipped) from the same validated frame;
            elements outside it are skipped with a reason in manifest.json. Minimized
            windows cannot be captured; restore them manually first. Desktop captures
            read screen pixels (a monitor has no window handle; window capture is WGC-only).
            --open-pane (demo only) toggles Calculator's sidebar via UIA invoke, which may
            activate the app.

            <query> is a window handle (0x1A2B), process id, or fuzzy title/process match
            (every word must match). When several windows match, ALL of them are captured,
            each into its own subfolder.
            Images are saved as png (default) or jpeg via --format png|jpeg - never bmp.
            Output directory precedence: --out <dir> (exact folder; relative paths
            resolve against the current directory), then SCREENOX_OUTPUT_DIR, then
            %LOCALAPPDATA%\ScreenOx\config.json output_directory, then
            %LOCALAPPDATA%\ScreenOx\Captures. Env/config base folders must be absolute.
            Non-explicit levels get a unique <name>-<timestamp>-<guid> subfolder;
            default captures never write to the current directory. Each capture includes
            a manifest.json. 'tree' writes files only when --out is explicitly given.
            """);
    }
}
