using System.Drawing;
using System.Text.Json;
using ScreenOx.Output;

namespace ScreenOx.Tests;

public class ManifestTests
{
    [Fact]
    public void Add_AndWrite_ProducesExpectedJson()
    {
        var manifest = new Manifest
        {
            TargetKind = "window",
            Mode = "wgc",
            TargetTitle = "Calculator",
            TargetHandle = "0x1A2B",
            TargetProcess = "Calculator",
            TargetRect = new RectInfo(10, 10, 400, 600)
        };
        manifest.Add("window.png", "window", "Calculator", new Rectangle(10, 10, 400, 600));

        var path = Path.Combine(Path.GetTempPath(), "screenox-manifest-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            manifest.Write(path);
            var json = File.ReadAllText(path);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            Assert.Equal("screenox", root.GetProperty("Tool").GetString());
            Assert.Equal("window", root.GetProperty("TargetKind").GetString());
            Assert.Equal("wgc", root.GetProperty("Mode").GetString());
            Assert.Equal("0x1A2B", root.GetProperty("TargetHandle").GetString());

            var images = root.GetProperty("Images");
            Assert.Equal(1, images.GetArrayLength());
            var image = images[0];
            Assert.Equal("window.png", image.GetProperty("File").GetString());
            Assert.Equal("window", image.GetProperty("Kind").GetString());
            Assert.Equal(400, image.GetProperty("Rect").GetProperty("Width").GetInt32());
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Add_WithNode_IncludesElementFields()
    {
        var node = new ScreenOx.Automation.UiaNode(
            7, 3, 2, null, "Button", "Equals", "equalButton", "", new Rectangle(1, 2, 30, 30), 0);
        var manifest = new Manifest { TargetKind = "element" };
        manifest.Add("elements/e7.png", "element", "Equals", new Rectangle(1, 2, 30, 30), node);

        var entry = Assert.Single(manifest.Images);
        Assert.Equal("e7", entry.ElementId);
        Assert.Equal("Button", entry.ControlType);
        Assert.Equal("equalButton", entry.AutomationId);
        Assert.Equal("Equals", entry.Name);
    }

    [Fact]
    public void Add_WithoutNode_OmitsElementFields()
    {
        var manifest = new Manifest { TargetKind = "desktop" };
        manifest.Add("desktop.png", "desktop", "all monitors", new Rectangle(0, 0, 1920, 1080));

        var entry = Assert.Single(manifest.Images);
        Assert.Null(entry.ElementId);
        Assert.Null(entry.ControlType);
        Assert.Null(entry.AutomationId);
    }

    [Fact]
    public void AddSkipped_RecordsElementAndReason()
    {
        var node = new ScreenOx.Automation.UiaNode(
            3, 0, 1, null, "MenuItem", "System", "", "", Rectangle.Empty, 0);
        var manifest = new Manifest { TargetKind = "window-elements" };
        manifest.AddSkipped(node, "no visible bounds (nonvisual, offscreen, or empty)");

        var entry = Assert.Single(manifest.Skipped);
        Assert.Equal("e3", entry.ElementId);
        Assert.Equal("MenuItem", entry.ControlType);
        Assert.Equal("System", entry.Name);
        Assert.Equal("no visible bounds (nonvisual, offscreen, or empty)", entry.Reason);
    }

    [Fact]
    public void Add_WithNote_SerializesNoteAndOmitsItWhenNull()
    {
        var manifest = new Manifest { TargetKind = "window-elements" };
        manifest.Add("elements/e14.png", "element", "Error Correction:",
            new Rectangle(198, 179, 103, 15), note: "bounds corrected: UIA reported parent-relative rect (3,3 103x15)");
        manifest.Add("elements/e13.png", "element", "Error Correction:",
            new Rectangle(195, 176, 126, 21));

        var path = Path.Combine(Path.GetTempPath(), "screenox-manifest-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            manifest.Write(path);
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var images = doc.RootElement.GetProperty("Images");
            Assert.Equal("bounds corrected: UIA reported parent-relative rect (3,3 103x15)",
                images[0].GetProperty("Note").GetString());
            Assert.False(images[1].TryGetProperty("Note", out _));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
