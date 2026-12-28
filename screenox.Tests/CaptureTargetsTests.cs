using System.Drawing;
using ScreenOx.Commands;
using ScreenOx.Native;

namespace ScreenOx.Tests;

public class CaptureTargetsTests
{
    private static WindowInfo Win(long handle, string title) =>
        new(new IntPtr(handle), title, "SomeClass", 42, "proc", new Rectangle(0, 0, 100, 100), false);

    private static string TempDir(string name) =>
        Path.Combine(Path.GetTempPath(), $"screenox-tests-{name}-{Guid.NewGuid():N}");

    private static string WriteConfig(string json)
    {
        var path = Path.Combine(Path.GetTempPath(), $"screenox-test-config-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        return path;
    }

    private static void DeleteIfExists(string? path)
    {
        if (path is null) return;
        if (Directory.Exists(path)) Directory.Delete(path, recursive: true);
        if (File.Exists(path)) File.Delete(path);
    }

    // ----- output directory precedence -----

    [Fact]
    public void OutDir_ExplicitAbsoluteDir_ReturnsExactFolder()
    {
        var dir = TempDir("explicit");
        try
        {
            var result = CaptureTargets.OutDir("ignored", dir, null, "C:\\env", "C:\\config.json", "C:\\default");
            Assert.Equal(dir, result);
            Assert.True(Directory.Exists(dir));
        }
        finally { DeleteIfExists(dir); }
    }

    [Fact]
    public void OutDir_ExplicitRelativeDir_ResolvesToAbsolute()
    {
        var name = $"screenox-tests-rel-{Guid.NewGuid():N}";
        try
        {
            var result = CaptureTargets.OutDir("ignored", name, null, "C:\\env", "C:\\config.json", "C:\\default");
            Assert.Equal(Path.GetFullPath(name), result);
            Assert.True(Path.IsPathFullyQualified(result));
            Assert.True(Directory.Exists(result));
        }
        finally { DeleteIfExists(Path.GetFullPath(name)); }
    }

    [Fact]
    public void OutDir_ExplicitEmpty_ThrowsActionable()
    {
        var ex = Assert.Throws<ArgumentException>(
            () => CaptureTargets.OutDir("test", "   ", null, null, null, null));
        Assert.Contains("must not be empty", ex.Message);
    }

    [Fact]
    public void OutDir_EnvVar_CreatesUniqueSubfolderUnderEnvDir()
    {
        var envDir = TempDir("env");
        var defaultDir = TempDir("default");
        try
        {
            var result = CaptureTargets.OutDir("test", null, null, envDir, null, defaultDir);
            Assert.StartsWith(envDir, result);
            Assert.NotEqual(envDir, result);
            Assert.Contains("test-", result);
            Assert.True(Directory.Exists(result));
        }
        finally { DeleteIfExists(envDir); DeleteIfExists(defaultDir); }
    }

    [Fact]
    public void OutDir_EnvVarOverridesConfig()
    {
        var envDir = TempDir("env");
        var configDir = TempDir("config");
        var config = WriteConfig($"{{ \"output_directory\": \"{configDir.Replace("\\", "\\\\")}\" }}");
        try
        {
            var result = CaptureTargets.OutDir("test", null, null, envDir, config, TempDir("default"));
            Assert.StartsWith(envDir, result);
        }
        finally { DeleteIfExists(envDir); DeleteIfExists(configDir); DeleteIfExists(config); }
    }

    [Fact]
    public void OutDir_ConfigUsedWhenEnvMissing()
    {
        var configDir = TempDir("config");
        var config = WriteConfig($"{{ \"output_directory\": \"{configDir.Replace("\\", "\\\\")}\" }}");
        try
        {
            var result = CaptureTargets.OutDir("test", null, null, null, config, TempDir("default"));
            Assert.StartsWith(configDir, result);
            Assert.True(Directory.Exists(result));
        }
        finally { DeleteIfExists(configDir); DeleteIfExists(config); }
    }

    [Fact]
    public void OutDir_ConfigInvalidJson_ThrowsActionable()
    {
        var config = WriteConfig("{ not json");
        try
        {
            var ex = Assert.Throws<InvalidOperationException>(
                () => CaptureTargets.OutDir("test", null, null, null, config, TempDir("default")));
            Assert.Contains("not valid JSON", ex.Message);
            Assert.Contains(config, ex.Message);
        }
        finally { DeleteIfExists(config); }
    }

    [Fact]
    public void OutDir_ConfigRelativeOutputDirectory_ThrowsActionable()
    {
        var config = WriteConfig("{ \"output_directory\": \"relative\\\\dir\" }");
        try
        {
            var ex = Assert.Throws<InvalidOperationException>(
                () => CaptureTargets.OutDir("test", null, null, null, config, TempDir("default")));
            Assert.Contains("absolute path", ex.Message);
        }
        finally { DeleteIfExists(config); }
    }

    [Fact]
    public void OutDir_EnvVarRelativePath_ThrowsActionable()
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => CaptureTargets.OutDir("test", null, null, "relative\\dir", null, TempDir("default")));
        Assert.Contains("SCREENOX_OUTPUT_DIR", ex.Message);
        Assert.Contains("absolute path", ex.Message);
    }

    [Fact]
    public void OutDir_DefaultUsedWhenNoEnvNoConfig()
    {
        var defaultDir = TempDir("default");
        var missingConfig = Path.Combine(Path.GetTempPath(), $"screenox-missing-{Guid.NewGuid():N}.json");
        try
        {
            var result = CaptureTargets.OutDir("test", null, null, null, missingConfig, defaultDir);
            Assert.StartsWith(defaultDir, result);
            Assert.True(Directory.Exists(result));
        }
        finally { DeleteIfExists(defaultDir); }
    }

    [Fact]
    public void OutDir_WithTargets_IncludesAppName()
    {
        var defaultDir = TempDir("default");
        var targets = new[] { Win(0x1A2B, "Calculator") };
        try
        {
            var result = CaptureTargets.OutDir("window", null, targets, null, null, defaultDir);
            Assert.Contains("window-Calculator-", result);
        }
        finally { DeleteIfExists(defaultDir); }
    }

    [Fact]
    public void OutDir_RapidCalls_NeverCollide()
    {
        var defaultDir = TempDir("default");
        try
        {
            var dir1 = CaptureTargets.OutDir("test", null, null, null, null, defaultDir);
            var dir2 = CaptureTargets.OutDir("test", null, null, null, null, defaultDir);
            Assert.NotEqual(dir1, dir2);
            Assert.True(Directory.Exists(dir1));
            Assert.True(Directory.Exists(dir2));
        }
        finally { DeleteIfExists(defaultDir); }
    }

    // ----- target resolution -----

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
