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
}
