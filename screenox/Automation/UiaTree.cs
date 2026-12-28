using System.Drawing;
using System.Text;
using Interop.UIAutomationClient;

namespace ScreenOx.Automation;

public sealed record UiaNode(
    int Id,
    int? ParentId,
    int Level,
    IUIAutomationElement? Element,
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
    private readonly IUIAutomation _automation;
    private readonly IUIAutomationCacheRequest _cacheRequest;
    private readonly IUIAutomationCondition _trueCondition;

    public UiaSession()
    {
        _automation = new CUIAutomation();
        _cacheRequest = _automation.CreateCacheRequest();
        _cacheRequest.TreeScope = TreeScope.TreeScope_Element;
        _cacheRequest.AddProperty(UIA_PropertyIds.UIA_NamePropertyId);
        _cacheRequest.AddProperty(UIA_PropertyIds.UIA_ControlTypePropertyId);
        _cacheRequest.AddProperty(UIA_PropertyIds.UIA_AutomationIdPropertyId);
        _cacheRequest.AddProperty(UIA_PropertyIds.UIA_ClassNamePropertyId);
        _cacheRequest.AddProperty(UIA_PropertyIds.UIA_BoundingRectanglePropertyId);
        _cacheRequest.AddProperty(UIA_PropertyIds.UIA_LocalizedControlTypePropertyId);
        _trueCondition = _automation.CreateTrueCondition();
    }

    public IUIAutomationElement FromHandle(IntPtr hwnd)
    {
        var element = _automation.ElementFromHandleBuildCache(hwnd, _cacheRequest);
        if (element == null)
            throw new InvalidOperationException($"window 0x{hwnd.ToInt64():X} does not expose UI Automation.");
        return element;
    }

    public IUIAutomation Automation => _automation;
    public IUIAutomationCacheRequest CacheRequest => _cacheRequest;
    public IUIAutomationCondition TrueCondition => _trueCondition;

    public void Dispose()
    {
        if (_trueCondition != null)
            System.Runtime.InteropServices.Marshal.ReleaseComObject(_trueCondition);
        if (_cacheRequest != null)
            System.Runtime.InteropServices.Marshal.ReleaseComObject(_cacheRequest);
        if (_automation != null)
            System.Runtime.InteropServices.Marshal.ReleaseComObject(_automation);
    }
}

public static class UiaTree
{
    private const int MaxNodes = 10000;

    /// <summary>Maps UIA control type IDs to their enum names (matching FlaUI's ControlType.ToString()).</summary>
    private static readonly IReadOnlyDictionary<int, string> ControlTypeNames = new Dictionary<int, string>
    {
        [50000] = "Button",
        [50001] = "Calendar",
        [50002] = "CheckBox",
        [50003] = "ComboBox",
        [50004] = "Edit",
        [50005] = "Hyperlink",
        [50006] = "Image",
        [50007] = "ListItem",
        [50008] = "List",
        [50009] = "Menu",
        [50010] = "MenuBar",
        [50011] = "MenuItem",
        [50012] = "ProgressBar",
        [50013] = "RadioButton",
        [50014] = "ScrollBar",
        [50015] = "Slider",
        [50016] = "Spinner",
        [50017] = "StatusBar",
        [50018] = "Tab",
        [50019] = "ToolBar",
        [50020] = "ToolTip",
        [50021] = "Tree",
        [50022] = "TreeItem",
        [50023] = "Custom",
        [50024] = "Group",
        [50025] = "Thumb",
        [50026] = "DataGrid",
        [50027] = "DataItem",
        [50028] = "Document",
        [50029] = "SplitButton",
        [50030] = "Window",
        [50031] = "Pane",
        [50032] = "Header",
        [50033] = "HeaderItem",
        [50034] = "TabItem",
        [50035] = "Separator",
        [50036] = "SemanticZoom",
        [50037] = "Text",
        [50038] = "TitleBar",
        [50039] = "CommandBar",
        [50040] = "BreadCrumbBar",
        [50041] = "Adapter",
        [50042] = "GridItem",
    };

    /// <summary>Walks the element and all descendants depth-first, assigning stable ids (e0, e1, ...).</summary>
    public static List<UiaNode> Walk(IUIAutomationElement root, IUIAutomation automation, IUIAutomationCacheRequest cacheRequest, int? maxDepth = null)
    {
        var trueCondition = automation.CreateTrueCondition();
        var nodes = new List<UiaNode>();
        var nextId = 0;
        WalkRecursive(root, trueCondition, cacheRequest, null, 0, nodes, ref nextId, maxDepth);
        return nodes;
    }

    private static void WalkRecursive(
        IUIAutomationElement element, IUIAutomationCondition trueCondition, IUIAutomationCacheRequest cacheRequest,
        int? parentId, int level,
        List<UiaNode> nodes, ref int nextId, int? maxDepth)
    {
        if (nodes.Count >= MaxNodes)
            return;

        IUIAutomationElementArray? childrenArray = null;
        try
        {
            // Get children with cached properties (ControlView order via TreeScope.Children).
            childrenArray = element.FindAllBuildCache(TreeScope.TreeScope_Children, trueCondition, cacheRequest);
        }
        catch
        {
            childrenArray = null;
        }

        var childCount = 0;
        var children = new List<IUIAutomationElement>();
        if (childrenArray != null)
        {
            childCount = childrenArray.Length;
            for (var i = 0; i < childCount; i++)
            {
                var child = childrenArray.GetElement(i);
                if (child != null)
                    children.Add(child);
            }
        }

        var id = nextId++;
        nodes.Add(new UiaNode(
            id,
            parentId,
            level,
            element,
            ControlTypeName(Safe(() => element.CachedControlType)) ?? "?",
            Safe(() => element.CachedName) ?? "",
            Safe(() => element.CachedAutomationId) ?? "",
            Safe(() => element.CachedClassName) ?? "",
            Safe(() => ToRectangle(element.CachedBoundingRectangle)),
            childCount));

        if (maxDepth is not null && level >= maxDepth.Value)
            return;

        foreach (var child in children)
            WalkRecursive(child, trueCondition, cacheRequest, id, level + 1, nodes, ref nextId, maxDepth);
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

    private static string? ControlTypeName(int controlTypeId) =>
        ControlTypeNames.TryGetValue(controlTypeId, out var name) ? name : null;

    private static Rectangle ToRectangle(tagRECT rect) =>
        Rectangle.FromLTRB(rect.left, rect.top, rect.right, rect.bottom);

    private static T Safe<T>(Func<T> getter, T fallback = default!)
    {
        try { return getter(); }
        catch { return fallback; }
    }
}
