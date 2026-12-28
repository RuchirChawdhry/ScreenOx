using System.Text.Json;
using System.Text.Json.Serialization;
using ScreenOx.Automation;

namespace ScreenOx.Output;

public sealed record RectInfo(int X, int Y, int Width, int Height)
{
    public static RectInfo From(System.Drawing.Rectangle r) => new(r.X, r.Y, r.Width, r.Height);
}

public sealed record ImageEntry(
    string File,
    string Kind,
    string Label,
    RectInfo Rect,
    string? ElementId,
    string? ControlType,
    string? AutomationId,
    string? Name,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Note = null);

public sealed record SkippedElement(
    string ElementId,
    string ControlType,
    string Name,
    string Reason);

/// <summary>JSON manifest written next to every capture: what was captured, where, and the pixels' screen rect.</summary>
public sealed class Manifest
{
    public string Tool => "screenox";
    public string Version => "0.1.0";
    public DateTime CapturedAt => DateTime.Now;
    public string TargetKind { get; set; } = "";
    public string? Mode { get; set; }
    public string? Format { get; set; }
    public string? TargetTitle { get; set; }
    public string? TargetHandle { get; set; }
    public string? TargetProcess { get; set; }
    public RectInfo? TargetRect { get; set; }
    public List<ImageEntry> Images { get; } = new();
    public List<SkippedElement> Skipped { get; } = new();

    public void AddSkipped(UiaNode node, string reason)
    {
        Skipped.Add(new SkippedElement(
            node.ElementId,
            node.ControlType,
            node.DisplayName,
            reason));
    }

    public void Add(string file, string kind, string label, System.Drawing.Rectangle rect, UiaNode? node = null, string? note = null)
    {
        Images.Add(new ImageEntry(
            file,
            kind,
            label,
            RectInfo.From(rect),
            node?.ElementId,
            node?.ControlType,
            string.IsNullOrEmpty(node?.AutomationId) ? null : node!.AutomationId,
            string.IsNullOrEmpty(node?.Name) ? null : node!.Name,
            note));
    }

    public void Write(string path)
    {
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
    }
}

public static class Naming
{
    public static string Sanitize(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim();
        if (cleaned.Length == 0)
            return "unnamed";
        return cleaned.Length > 60 ? cleaned[..60] : cleaned;
    }
}
