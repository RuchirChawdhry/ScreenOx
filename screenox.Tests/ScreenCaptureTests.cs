using System.Drawing;
using ScreenOx.Capture;

namespace ScreenOx.Tests;

public class ScreenCaptureTests
{
    private static WindowFrame Frame(int width, int height, int originX, int originY)
    {
        var bmp = new Bitmap(width, height);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.White);
        return new WindowFrame { Bitmap = bmp, Origin = new Point(originX, originY) };
    }

    [Fact]
    public void CropFrame_InsideFrame_ReturnsExactCrop()
    {
        using var frame = Frame(100, 100, 10, 20);
        var crop = ScreenCapture.CropFrame(frame, new Rectangle(20, 30, 40, 50));
        Assert.NotNull(crop);
        Assert.Equal(40, crop.Bitmap.Width);
        Assert.Equal(50, crop.Bitmap.Height);
        Assert.Equal(new Rectangle(20, 30, 40, 50), crop.ScreenRect);
    }

    [Fact]
    public void CropFrame_PartiallyOutside_ClipsToFrame()
    {
        // Frame covers screen (10,20)-(110,120); element (0,0,40,40) overlaps only partially.
        using var frame = Frame(100, 100, 10, 20);
        var crop = ScreenCapture.CropFrame(frame, new Rectangle(0, 0, 40, 40));
        Assert.NotNull(crop);
        Assert.Equal(30, crop.Bitmap.Width);
        Assert.Equal(20, crop.Bitmap.Height);
        Assert.Equal(new Rectangle(10, 20, 30, 20), crop.ScreenRect);
    }

    [Fact]
    public void CropFrame_FullyOutside_ReturnsNull()
    {
        using var frame = Frame(100, 100, 10, 20);
        Assert.Null(ScreenCapture.CropFrame(frame, new Rectangle(500, 500, 10, 10)));
        Assert.Null(ScreenCapture.CropFrame(frame, new Rectangle(0, 0, 5, 5)));
    }

    [Fact]
    public void CropFrame_TouchingEdgeOnly_ReturnsNull()
    {
        // Element ends exactly where the frame begins - no overlapping pixel.
        using var frame = Frame(100, 100, 10, 20);
        Assert.Null(ScreenCapture.CropFrame(frame, new Rectangle(0, 0, 10, 10)));
    }

    [Fact]
    public void CorrectParentRelativeRect_ComboBoxInnerText_CorrectsToScreenRect()
    {
        // Win32 ComboBox inner text child: UIA reports (3,3) instead of screen coords.
        var corrected = ScreenCapture.CorrectParentRelativeRect(
            new Rectangle(3, 3, 103, 15), new Rectangle(195, 176, 126, 21));
        Assert.Equal(new Rectangle(198, 179, 103, 15), corrected);
    }

    [Fact]
    public void CorrectParentRelativeRect_IntersectingParent_ReturnsNull()
    {
        // A genuine rect that overlaps its parent is never "corrected".
        Assert.Null(ScreenCapture.CorrectParentRelativeRect(
            new Rectangle(200, 180, 50, 10), new Rectangle(195, 176, 126, 21)));
    }

    [Fact]
    public void CorrectParentRelativeRect_GenuinelyOffscreenChild_ReturnsNull()
    {
        // Child really is far below its parent; translating must not rescue it.
        Assert.Null(ScreenCapture.CorrectParentRelativeRect(
            new Rectangle(195, 900, 103, 15), new Rectangle(195, 176, 126, 21)));
    }

    [Fact]
    public void CorrectParentRelativeRect_TranslatedRectNotContained_ReturnsNull()
    {
        // Offsetting by the parent origin overshoots the parent - not parent-relative.
        Assert.Null(ScreenCapture.CorrectParentRelativeRect(
            new Rectangle(150, 150, 103, 15), new Rectangle(195, 176, 126, 21)));
    }

    [Fact]
    public void CorrectParentRelativeRect_EmptyChildRect_ReturnsNull()
    {
        Assert.Null(ScreenCapture.CorrectParentRelativeRect(
            Rectangle.Empty, new Rectangle(195, 176, 126, 21)));
    }
}
