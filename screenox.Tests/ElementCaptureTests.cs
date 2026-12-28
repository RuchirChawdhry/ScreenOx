using System.Drawing;
using ScreenOx.Automation;
using ScreenOx.Capture;
using ScreenOx.Commands;

namespace ScreenOx.Tests;

public class ElementCaptureTests
{
    private static WindowFrame Frame(int width, int height, int originX, int originY)
    {
        var bmp = new Bitmap(width, height);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        return new WindowFrame { Bitmap = bmp, Origin = new Point(originX, originY) };
    }

    private static UiaNode Node(int id, int? parentId, string controlType, Rectangle bounds) =>
        new(id, parentId, parentId is null ? 0 : 1, null, controlType, "name", "", "", bounds, 0);

    [Fact]
    public void TryCropElement_InsideFrame_CropsWithoutNote()
    {
        using var frame = Frame(126, 21, 195, 176);
        var node = Node(13, null, "ComboBox", new Rectangle(195, 176, 126, 21));
        var result = ElementCapture.TryCropElement(frame, node, new List<UiaNode> { node });
        Assert.NotNull(result);
        Assert.Equal(new Rectangle(195, 176, 126, 21), result.Crop.ScreenRect);
        Assert.Null(result.Note);
    }

    [Fact]
    public void TryCropElement_ParentRelativeBounds_CropsCorrectedRectWithNote()
    {
        // Frame covers the parent ComboBox; the inner text child reports (3,3) - the
        // Win32 parent-relative proxy bug - and must be cropped at the corrected rect.
        using var frame = Frame(126, 21, 195, 176);
        var parent = Node(13, null, "ComboBox", new Rectangle(195, 176, 126, 21));
        var child = Node(14, 13, "Text", new Rectangle(3, 3, 103, 15));
        var nodes = new List<UiaNode> { parent, child };

        var result = ElementCapture.TryCropElement(frame, child, nodes);

        Assert.NotNull(result);
        Assert.Equal(new Rectangle(198, 179, 103, 15), result.Crop.ScreenRect);
        Assert.Contains("parent-relative", result.Note);
    }

    [Fact]
    public void TryCropElement_GenuinelyOutsideFrame_ReturnsNull()
    {
        using var frame = Frame(126, 21, 195, 176);
        var parent = Node(13, null, "ComboBox", new Rectangle(195, 176, 126, 21));
        var child = Node(14, 13, "Text", new Rectangle(195, 900, 103, 15));
        var nodes = new List<UiaNode> { parent, child };

        Assert.Null(ElementCapture.TryCropElement(frame, child, nodes));
    }

    [Fact]
    public void TryCropElement_NoParent_ReturnsNull()
    {
        using var frame = Frame(126, 21, 195, 176);
        var orphan = Node(14, null, "Text", new Rectangle(3, 3, 103, 15));

        Assert.Null(ElementCapture.TryCropElement(frame, orphan, new List<UiaNode> { orphan }));
    }
}
