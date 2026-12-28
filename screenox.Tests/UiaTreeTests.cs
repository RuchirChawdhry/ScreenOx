using System.Drawing;
using ScreenOx.Automation;
using ScreenOx.Commands;

namespace ScreenOx.Tests;

public class UiaTreeTests
{
    private static UiaNode Node(int id, int? parentId, int level, string controlType,
        string name = "", string automationId = "", Rectangle bounds = default) =>
        new(id, parentId, level, null, controlType, name, automationId, "", bounds, 0);

    private static List<UiaNode> SampleTree() => new()
    {
        Node(0, null, 0, "Window", "Calculator", bounds: new Rectangle(10, 10, 400, 600)),
        Node(1, 0, 1, "Window", "Calculator", "TitleBar", new Rectangle(10, 10, 400, 32)),
        Node(2, 1, 2, "Button", "Close Calculator", "Close", new Rectangle(360, 10, 46, 32)),
        Node(3, 0, 1, "Custom", "", "NavView", new Rectangle(10, 42, 400, 568)),
        Node(4, 3, 2, "Button", "Open Navigation", "TogglePaneButton", new Rectangle(14, 48, 40, 36)),
        Node(5, 3, 2, "Pane", "", "PaneRoot", new Rectangle(10, 42, 256, 568)),
        Node(6, 5, 3, "List", "", "MenuItems", new Rectangle(10, 80, 256, 400)),
        Node(7, 6, 4, "ListItem", "Standard", "Standard", new Rectangle(14, 90, 248, 36)),
        Node(8, 6, 4, "ListItem", "Scientific", "Scientific", new Rectangle(14, 126, 248, 36)),
        Node(9, 5, 3, "Pane", "", "FooterItems", new Rectangle(10, 570, 256, 40)),
        Node(10, 9, 4, "ListItem", "Settings", "SettingsItem", new Rectangle(14, 574, 248, 36)),
        Node(11, 3, 2, "ListItem", "ScrolledOut", "Speed", Rectangle.Empty),
    };

    [Fact]
    public void Format_IndentsByLevel_AndIncludesFields()
    {
        var text = UiaTree.Format(SampleTree());
        var lines = text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.StartsWith("e0 [Window] \"Calculator\"", lines[0]);
        Assert.StartsWith("  e1 [Window]", lines[1]);
        Assert.StartsWith("    e2 [Button] \"Close Calculator\" id=Close", lines[2]);
        Assert.Contains("rect=(360,10 46x32)", lines[2]);
    }

    [Fact]
    public void Format_EmptyBounds_ShowsEmptyRect()
    {
        var text = UiaTree.Format(SampleTree());
        Assert.Contains("e11 [ListItem] \"ScrolledOut\" id=Speed rect=(empty)", text);
    }

    [Fact]
    public void FindById_AcceptsPrefixedAndPlainIds()
    {
        var nodes = SampleTree();
        Assert.Equal(2, UiaTree.FindById(nodes, "e2")?.Id);
        Assert.Equal(2, UiaTree.FindById(nodes, "2")?.Id);
        Assert.Null(UiaTree.FindById(nodes, "99"));
        Assert.Null(UiaTree.FindById(nodes, "Close"));
    }

    [Fact]
    public void FindNavItems_ReturnsOnlyBoundedListAndMenuItems()
    {
        var items = DemoCalcCommand.FindNavItems(SampleTree());
        Assert.Equal(new[] { 7, 8, 10 }, items.Select(n => n.Id).ToArray());
    }

    [Fact]
    public void LowestCommonAncestor_DeepestCommonParent()
    {
        var nodes = SampleTree();
        var byId = nodes.ToDictionary(n => n.Id);

        // Items 7 and 8 share the List (6); adding 10 (under FooterItems 9) moves the
        // common ancestor up to PaneRoot (5).
        Assert.Equal(6, DemoCalcCommand.LowestCommonAncestor(nodes, new[] { byId[7], byId[8] })?.Id);
        Assert.Equal(5, DemoCalcCommand.LowestCommonAncestor(nodes, new[] { byId[7], byId[8], byId[10] })?.Id);
        Assert.Equal(6, DemoCalcCommand.LowestCommonAncestor(nodes, new[] { byId[7] })?.Id);
    }

    [Fact]
    public void LowestCommonAncestor_NoItems_ReturnsNull()
    {
        Assert.Null(DemoCalcCommand.LowestCommonAncestor(SampleTree(), Array.Empty<UiaNode>()));
    }

    [Fact]
    public void SidebarSections_ListAndPaneAncestors_ExcludingLca()
    {
        var nodes = SampleTree();
        var byId = nodes.ToDictionary(n => n.Id);
        var navItems = new[] { byId[7], byId[8], byId[10] };
        var lca = DemoCalcCommand.LowestCommonAncestor(nodes, navItems);

        var sections = DemoCalcCommand.SidebarSections(nodes, navItems, lca).Select(n => n.Id).ToArray();
        Assert.Equal(new[] { 6, 9 }, sections);
    }
}
