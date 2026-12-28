using System.Drawing;
using ScreenOx.Native;

namespace ScreenOx.Tests;

public class WindowFinderTests
{
    private static WindowInfo Win(long handle, uint pid, string title, string process) =>
        new(new IntPtr(handle), title, "SomeClass", pid, process, new Rectangle(0, 0, 100, 100), false);

    [Fact]
    public void MatchesQuery_HexHandle()
    {
        var w = Win(0x1A2B, 42, "Calculator", "Calculator");
        Assert.True(WindowFinder.MatchesQuery(w, "0x1A2B"));
        Assert.True(WindowFinder.MatchesQuery(w, "0x1a2b"));
        Assert.False(WindowFinder.MatchesQuery(w, "0x1A2C"));
    }

    [Fact]
    public void MatchesQuery_DecimalHandle()
    {
        var w = Win(0x1A2B, 42, "Calculator", "Calculator");
        Assert.True(WindowFinder.MatchesQuery(w, "6699")); // 0x1A2B = 6699
    }

    [Fact]
    public void MatchesQuery_ProcessId()
    {
        var w = Win(0x1A2B, 42, "Calculator", "Calculator");
        Assert.True(WindowFinder.MatchesQuery(w, "42"));
        Assert.False(WindowFinder.MatchesQuery(w, "43"));
    }

    [Fact]
    public void MatchesQuery_TitleSubstring_CaseInsensitive()
    {
        var w = Win(1, 42, "Calculator", "Calculator");
        Assert.True(WindowFinder.MatchesQuery(w, "calc"));
        Assert.True(WindowFinder.MatchesQuery(w, "CALCULATOR"));
        Assert.False(WindowFinder.MatchesQuery(w, "notepad"));
    }

    [Fact]
    public void MatchesQuery_ProcessNameSubstring()
    {
        var w = Win(1, 42, "", "ApplicationFrameHost");
        Assert.True(WindowFinder.MatchesQuery(w, "framehost"));
    }

    [Fact]
    public void MatchesQuery_FuzzyTokens_AllMustMatch()
    {
        var w = Win(1, 42, "Calculator", "ApplicationFrameHost");
        Assert.True(WindowFinder.MatchesQuery(w, "calc frame"));      // token in title, token in process
        Assert.True(WindowFinder.MatchesQuery(w, "host calculator")); // order-independent
        Assert.False(WindowFinder.MatchesQuery(w, "calc notepad"));   // second token matches nothing
        Assert.False(WindowFinder.MatchesQuery(w, ""));
    }
}
