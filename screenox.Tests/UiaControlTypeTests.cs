using Interop.UIAutomationClient;
using ScreenOx.Automation;

namespace ScreenOx.Tests;

public class UiaControlTypeTests
{
    [Theory]
    [InlineData(UIA_ControlTypeIds.UIA_ButtonControlTypeId, "Button")]
    [InlineData(UIA_ControlTypeIds.UIA_TextControlTypeId, "Text")]
    [InlineData(UIA_ControlTypeIds.UIA_TabItemControlTypeId, "TabItem")]
    [InlineData(UIA_ControlTypeIds.UIA_TitleBarControlTypeId, "TitleBar")]
    [InlineData(UIA_ControlTypeIds.UIA_PaneControlTypeId, "Pane")]
    [InlineData(UIA_ControlTypeIds.UIA_ListItemControlTypeId, "ListItem")]
    public void ControlTypeNamesMatchPublishedContract(int id, string expected)
    {
        Assert.Equal(expected, UiaTree.ControlTypeName(id));
    }

    [Fact]
    public void UnknownControlTypeDoesNotInventAName()
    {
        Assert.Null(UiaTree.ControlTypeName(-1));
    }
}

