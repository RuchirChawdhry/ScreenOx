using System.Drawing;
using System.Text;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;

namespace ScreenOx.Automation;

public sealed record UiaNode(
    int Id,
    int? ParentId,
    int Level,
    AutomationElement? Element,
    string ControlType,
    string Name,
    string AutomationId,
    string ClassName,
    Rectangle Bounds,
    int ChildCount)
{
    public string ElementId => $"e{Id}";
    public bool HasBounds => Bounds.Width > 0 && Bounds.Height > 0;
    public string DisplayName => string.IsNullOrEmpty(Name) ? "(unnamed)" : Name;
}

public sealed class UiaSession : IDisposable
{
    private readonly UIA3Automation _automation = new();

    public AutomationElement FromHandle(IntPtr hwnd)
    {
        var element = _automation.FromHandle(hwnd);
        if (element == null)
            throw new InvalidOperationException($"window 0x{hwnd.ToInt64():X} does not expose UI Automation.");
        return element;
    }

    public void Dispose() => _automation.Dispose();
}

public static class UiaTree
{
    private const int MaxNodes = 10000;

    /// <summary>Walks the element and all descendants depth-first, assigning stable ids (e0, e1, ...).</summary>
    public static List<UiaNode> Walk(AutomationElement root, int? maxDepth = null)
    {
        var nodes = new List<UiaNode>();
        var nextId = 0;
        WalkRecursive(root, null, 0, nodes, ref nextId, maxDepth);
        return nodes;
    }

    private static void WalkRecursive(
        AutomationElement element, int? parentId, int level,
        List<UiaNode> nodes, ref int nextId, int? maxDepth)
    {
        if (nodes.Count >= MaxNodes)
            return;

        AutomationElement[] children;
        try { children = element.FindAllChildren(); }
        catch { children = Array.Empty<AutomationElement>(); }

        var id = nextId++;
        nodes.Add(new UiaNode(
            id,
            parentId,
            level,
            element,
            Safe(() => element.ControlType.ToString()) ?? "?",
            Safe(() => element.Name) ?? "",
            Safe(() => element.AutomationId) ?? "",
            Safe(() => element.ClassName) ?? "",
            Safe(() => element.BoundingRectangle),
            children.Length));

        if (maxDepth is not null && level >= maxDepth.Value)
            return;

        foreach (var child in children)
            WalkRecursive(child, id, level + 1, nodes, ref nextId, maxDepth);
    }

    public static string Format(IReadOnlyList<UiaNode> nodes)
    {
        var sb = new StringBuilder();
        foreach (var node in nodes)
        {
            sb.Append(' ', node.Level * 2);
            sb.Append(node.ElementId).Append(" [").Append(node.ControlType).Append("] \"")
              .Append(node.DisplayName).Append('"');
            if (!string.IsNullOrEmpty(node.AutomationId))
                sb.Append(" id=").Append(node.AutomationId);
            if (!string.IsNullOrEmpty(node.ClassName))
                sb.Append(" class=").Append(node.ClassName);
            if (node.HasBounds)
                sb.Append(" rect=(").Append(node.Bounds.X).Append(',').Append(node.Bounds.Y)
                  .Append(' ').Append(node.Bounds.Width).Append('x').Append(node.Bounds.Height).Append(')');
            else
                sb.Append(" rect=(empty)");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    public static UiaNode? FindById(IReadOnlyList<UiaNode> nodes, string idOrName)
    {
        var trimmed = idOrName.TrimStart('e', 'E');
        if (int.TryParse(trimmed, out var id))
            return nodes.FirstOrDefault(n => n.Id == id);
        return null;
    }

    private static T Safe<T>(Func<T> getter, T fallback = default!)
    {
        try { return getter(); }
        catch { return fallback; }
    }
}
