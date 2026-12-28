using System.Text.Json;
using ScreenOx.Native;
using ScreenOx.Output;

namespace ScreenOx.Commands;

// ----- request records: structured inputs shared by CLI and MCP entry points -----

public sealed record DesktopCaptureRequest(string? Monitor, string? OutDir, string? Format);

public sealed record WindowCaptureRequest(IReadOnlyList<WindowInfo> Targets, string? OutDir, string? Format);

public sealed record TaskbarCaptureRequest(bool Parts, string? OutDir, string? Format);

public sealed record ElementsCaptureRequest(IReadOnlyList<WindowInfo> Targets, string? OutDir, string? Format);

public sealed record ElementCaptureRequest(IReadOnlyList<WindowInfo> Targets, string ElementIdOrName, string? OutDir, string? Format);

public sealed record TreeRequest(IReadOnlyList<WindowInfo> Targets, int? MaxDepth, string? OutDir);

public sealed record DemoCalcRequest(bool OpenPane, string? OutDir, string? Format);

// ----- shared target resolution and output directory naming -----

public static class CaptureTargets
{
    /// <summary>
    /// Maps resolved window matches to their capture directories. A single match captures
    /// flat into <paramref name="baseDir"/>; multiple matches each get their own subfolder.
    /// </summary>
    public static List<(WindowInfo Info, string Dir)> Resolve(IReadOnlyList<WindowInfo> matches, string baseDir)
    {
        if (matches.Count == 1)
            return new List<(WindowInfo, string)> { (matches[0], baseDir) };
        return matches
            .Select((m, i) => (m, Path.Combine(baseDir, $"{i + 1}-{Naming.Sanitize(m.Title)}-{m.HandleHex}")))
            .ToList();
    }

    /// <summary>Environment variable that overrides the default captures base directory.</summary>
    public const string OutputDirectoryEnvVar = "SCREENOX_OUTPUT_DIR";

    /// <summary>Per-user config file: %LOCALAPPDATA%\ScreenOx\config.json.</summary>
    public static string ConfigFilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScreenOx", "config.json");

    /// <summary>Default captures base directory: %LOCALAPPDATA%\ScreenOx\Captures.</summary>
    public static string DefaultCapturesDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ScreenOx", "Captures");

    /// <summary>
    /// Resolves the output directory shared by CLI and MCP captures. Precedence:
    /// explicit dir (used exactly; relative paths resolve against the current directory
    /// via Path.GetFullPath) > SCREENOX_OUTPUT_DIR > config.json "output_directory" >
    /// %LOCALAPPDATA%\ScreenOx\Captures. Non-explicit levels are base folders and must be
    /// absolute: a unique &lt;prefix&gt;[-&lt;app&gt;]-&lt;timestamp&gt;-&lt;guid&gt;
    /// subfolder is created inside, so default captures never write to the current
    /// directory and same-millisecond or simultaneous captures cannot collide.
    /// Invalid paths and invalid config fail with actionable errors.
    /// </summary>
    public static string OutDir(string prefix, string? explicitDir, IReadOnlyList<WindowInfo>? targets = null)
        => OutDir(prefix, explicitDir, targets,
            Environment.GetEnvironmentVariable(OutputDirectoryEnvVar),
            ConfigFilePath,
            DefaultCapturesDirectory);

    internal static string OutDir(string prefix, string? explicitDir, IReadOnlyList<WindowInfo>? targets,
        string? envOutputDir, string? configPath, string? defaultBaseDir)
    {
        var name = Name(prefix, targets);
        if (explicitDir is not null)
            return Explicit(explicitDir);
        if (!string.IsNullOrWhiteSpace(envOutputDir))
            return Unique(RequireAbsolute(envOutputDir, $"{OutputDirectoryEnvVar} environment variable"), name);
        var configured = ReadConfigOutputDirectory(configPath);
        if (configured is not null)
            return Unique(RequireAbsolute(configured, $"output_directory in config file '{configPath}'"), name);
        return Unique(RequireAbsolute(defaultBaseDir, "default captures directory"), name);
    }

    private static string Name(string prefix, IReadOnlyList<WindowInfo>? targets)
    {
        var name = prefix;
        if (targets is { Count: > 0 })
            name += $"-{Naming.Sanitize(targets[0].Title)}";
        return name;
    }

    private static string Explicit(string dir)
    {
        if (string.IsNullOrWhiteSpace(dir))
            throw new ArgumentException("output directory must not be empty; pass an absolute path or a folder name.");
        string full;
        try { full = Path.GetFullPath(dir); }
        catch (Exception ex)
        {
            throw new ArgumentException($"invalid output directory '{dir}': {ex.Message}", ex);
        }
        CreateDirectory(full);
        return full;
    }

    private static string Unique(string baseDir, string name)
    {
        var guid = Guid.NewGuid().ToString("N")[..8];
        var dir = Path.Combine(baseDir, $"{name}-{DateTime.Now:yyyyMMdd-HHmmss-fff}-{guid}");
        CreateDirectory(dir);
        return dir;
    }

    private static string RequireAbsolute(string? dir, string source)
    {
        if (string.IsNullOrWhiteSpace(dir) || !Path.IsPathFullyQualified(dir))
            throw new InvalidOperationException($"{source} must be an absolute path, got '{dir}'.");
        return dir;
    }

    private static string? ReadConfigOutputDirectory(string? configPath)
    {
        if (configPath is null || !File.Exists(configPath))
            return null;
        string json;
        try { json = File.ReadAllText(configPath); }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"cannot read ScreenOx config file '{configPath}': {ex.Message}", ex);
        }
        JsonDocument doc;
        try { doc = JsonDocument.Parse(json); }
        catch (JsonException ex)
        {
            throw new InvalidOperationException(
                $"ScreenOx config file '{configPath}' is not valid JSON ({ex.Message}). Fix it or delete the file.", ex);
        }
        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                throw new InvalidOperationException($"ScreenOx config file '{configPath}' must contain a JSON object.");
            if (!doc.RootElement.TryGetProperty("output_directory", out var prop)
                || prop.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                return null;
            if (prop.ValueKind != JsonValueKind.String)
                throw new InvalidOperationException(
                    $"ScreenOx config file '{configPath}': 'output_directory' must be a string containing an absolute path.");
            var value = prop.GetString();
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }
    }

    private static void CreateDirectory(string dir)
    {
        try { Directory.CreateDirectory(dir); }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"cannot create output directory '{dir}': {ex.Message}", ex);
        }
    }
}
