using System.Drawing;
using ScreenOx.Commands;
using ScreenOx.Native;

namespace ScreenOx.Tests;

public class CaptureTargetsTests
{
    private static WindowInfo Win(long handle, string title) =>
        new(new IntPtr(handle), title, "SomeClass", 42, "proc", new Rectangle(0, 0, 100, 100), false);

    [Fact]
    public void OutDir_ExplicitDir_ReturnsIt()
    {
        var dir = Path.Combine(Path.GetTempPath(), "screenox-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            var result = CaptureTargets.OutDir("ignored", dir);
            Assert.Equal(dir, result);
            Assert.True(Directory.Exists(dir));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void OutDir_NoTargets_UnderArtifactsWithPrefix()
    {
        var dir = CaptureTargets.OutDir("test", null);
        try
        {
            Assert.StartsWith(".artifacts", dir);
            Assert.Contains("test-", dir);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void OutDir_WithTargets_IncludesAppName()
    {
        var targets = new[] { Win(0x1A2B, "Calculator") };
        var dir = CaptureTargets.OutDir("window", null, targets);
        try
        {
            Assert.StartsWith(".artifacts", dir);
            Assert.Contains("window-Calculator-", dir);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void OutDir_MillisecondResolution_AvoidsCollision()
    {
        var dir1 = CaptureTargets.OutDir("test", null);
        var dir2 = CaptureTargets.OutDir("test", null);
        try
        {
            Assert.NotEqual(dir1, dir2);
        }
        finally
        {
            if (Directory.Exists(dir1)) Directory.Delete(dir1, recursive: true);
            if (Directory.Exists(dir2)) Directory.Delete(dir2, recursive: true);
        }
    }

    [Fact]
    public void Resolve_SingleMatch_FlatIntoBaseDir()
    {
        var targets = new[] { Win(0x1A2B, "Calculator") };
        var result = CaptureTargets.Resolve(targets, "base");
        Assert.Single(result);
        Assert.Equal("base", result[0].Dir);
        Assert.Equal("Calculator", result[0].Info.Title);
    }

    [Fact]
    public void Resolve_MultipleMatches_EachGetsSubfolder()
    {
        var targets = new[] { Win(0x1, "App One"), Win(0x2, "App Two") };
        var result = CaptureTargets.Resolve(targets, "base");
        Assert.Equal(2, result.Count);
        Assert.StartsWith("base", result[0].Dir);
        Assert.Contains("1-App One-0x1", result[0].Dir);
        Assert.Contains("2-App Two-0x2", result[1].Dir);
    }
}
