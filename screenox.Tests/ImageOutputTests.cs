using System.Drawing;
using ScreenOx.Capture;
using ScreenOx.Output;

namespace ScreenOx.Tests;

public class ImageOutputTests
{
    [Fact]
    public void NormalizeFormat_DefaultsToPng()
    {
        Assert.Equal("png", ImageOutput.NormalizeFormat(null));
        Assert.Equal("png", ImageOutput.NormalizeFormat("png"));
        Assert.Equal("png", ImageOutput.NormalizeFormat(" PNG "));
    }

    [Fact]
    public void NormalizeFormat_AcceptsJpegAliases()
    {
        Assert.Equal("jpeg", ImageOutput.NormalizeFormat("jpeg"));
        Assert.Equal("jpeg", ImageOutput.NormalizeFormat("jpg"));
        Assert.Equal("jpeg", ImageOutput.NormalizeFormat("JPEG"));
    }

    [Fact]
    public void NormalizeFormat_RejectsBmpAndUnknown()
    {
        Assert.Throws<ArgumentException>(() => ImageOutput.NormalizeFormat("bmp"));
        Assert.Throws<ArgumentException>(() => ImageOutput.NormalizeFormat("gif"));
    }

    [Fact]
    public void ResolvePath_SwapsExtension()
    {
        Assert.Equal("window.png", ImageOutput.ResolvePath("window.png", "png"));
        Assert.Equal("window.jpg", ImageOutput.ResolvePath("window.png", "jpeg"));
        Assert.Equal("a/b.jpg", ImageOutput.ResolvePath("a/b.png", "jpeg").Replace('\\', '/'));
    }

    [Fact]
    public void IsBlank_UniformBitmap_IsBlank()
    {
        using var bmp = new Bitmap(64, 64);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.FromArgb(0, 0, 0, 0));
        Assert.True(ScreenCapture.IsBlank(bmp));
    }

    [Fact]
    public void IsBlank_VariedBitmap_IsNotBlank()
    {
        using var bmp = new Bitmap(64, 64);
        for (var y = 0; y < 64; y++)
            for (var x = 0; x < 64; x++)
                bmp.SetPixel(x, y, Color.FromArgb(x * 4 % 256, y * 4 % 256, (x + y) % 256));
        Assert.False(ScreenCapture.IsBlank(bmp));
    }

    [Fact]
    public void CaptureSink_SavesWithResolvedExtension()
    {
        var dir = Path.Combine(Path.GetTempPath(), "screenox-sink-" + Guid.NewGuid().ToString("N"));
        try
        {
            var sink = new CaptureSink(dir, "jpeg");
            using var bmp = new Bitmap(8, 8);
            var rel = sink.Save(bmp, "elements/e1_Button.png");
            Assert.Equal("elements/e1_Button.jpg", rel);
            Assert.True(File.Exists(Path.Combine(dir, "elements", "e1_Button.jpg")));
            Assert.False(File.Exists(Path.Combine(dir, "elements", "e1_Button.png")));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void CaptureSink_RejectsBmp()
    {
        var dir = Path.Combine(Path.GetTempPath(), "screenox-sink-" + Guid.NewGuid().ToString("N"));
        Assert.Throws<ArgumentException>(() => new CaptureSink(dir, "bmp"));
    }
}
