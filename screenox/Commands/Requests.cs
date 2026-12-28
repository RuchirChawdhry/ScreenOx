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

    /// <summary>
    /// Resolves the output directory. Uses the explicit directory when provided; otherwise
    /// builds .artifacts/&lt;prefix&gt;[-&lt;appName&gt;]-&lt;timestamp&gt; with millisecond resolution.
    /// When targets are supplied, the first match's title is sanitized into the directory name.
    /// </summary>
    public static string OutDir(string prefix, string? explicitDir, IReadOnlyList<WindowInfo>? targets = null)
    {
        if (explicitDir is not null)
        {
            Directory.CreateDirectory(explicitDir);
            return explicitDir;
        }

        var name = prefix;
        if (targets is { Count: > 0 })
            name += $"-{Naming.Sanitize(targets[0].Title)}";

        var dir = Path.Combine(".artifacts", $"{name}-{DateTime.Now:yyyyMMdd-HHmmss-fff}");
        Directory.CreateDirectory(dir);
        return dir;
    }
}
