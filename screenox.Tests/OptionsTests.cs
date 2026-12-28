namespace ScreenOx.Tests;

public class OptionsTests
{
    [Fact]
    public void Parse_PositionalArgs()
    {
        var opts = Options.Parse(new[] { "Calculator", "e12" });
        Assert.Equal(2, opts.Positional.Count);
        Assert.Equal("Calculator", opts.Positional[0]);
        Assert.Equal("e12", opts.Positional[1]);
    }

    [Fact]
    public void Parse_Flag()
    {
        var opts = Options.Parse(new[] { "--parts" });
        Assert.True(opts.Has("parts"));
        Assert.Null(opts.Get("parts"));
    }

    [Fact]
    public void Parse_KeyValue_SeparateAndEquals()
    {
        var opts = Options.Parse(new[] { "--out", "dir1", "--monitor=2" });
        Assert.Equal("dir1", opts.Get("out"));
        Assert.Equal("2", opts.Get("monitor"));
    }

    [Fact]
    public void Parse_ValueOption_ConsumesNextArg()
    {
        var opts = Options.Parse(new[] { "--max-depth", "3", "pos" });
        Assert.Equal(3, opts.GetInt("max-depth"));
        Assert.Equal("pos", opts.Positional[0]);
    }

    [Fact]
    public void Parse_UnknownLongOption_BecomesFlag()
    {
        var opts = Options.Parse(new[] { "--open-pane" });
        Assert.True(opts.Has("open-pane"));
    }

    [Fact]
    public void GetInt_InvalidValue_ReturnsNull()
    {
        var opts = Options.Parse(new[] { "--max-depth", "abc" });
        Assert.Null(opts.GetInt("max-depth"));
    }

    [Fact]
    public void RequiredPositional_Missing_Throws()
    {
        var opts = Options.Parse(Array.Empty<string>());
        Assert.Throws<ArgumentException>(() => opts.RequiredPositional(0, "query"));
    }

    [Fact]
    public void OutDir_ExplicitOut_ReturnsIt()
    {
        var dir = Path.Combine(Path.GetTempPath(), "screenox-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            var opts = Options.Parse(new[] { "--out", dir });
            Assert.Equal(dir, opts.OutDir("ignored"));
            Assert.True(Directory.Exists(dir));
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void OutDir_Default_UnderArtifacts()
    {
        var opts = Options.Parse(Array.Empty<string>());
        var dir = opts.OutDir("test");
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
}
