using ScreenOx.Output;

namespace ScreenOx.Tests;

public class NamingTests
{
    [Fact]
    public void Sanitize_KeepsPlainNames()
    {
        Assert.Equal("Calculator", Naming.Sanitize("Calculator"));
    }

    [Fact]
    public void Sanitize_ReplacesInvalidFileNameChars()
    {
        Assert.Equal("a_b_c_d_e_f_g_h_i_j_k", Naming.Sanitize("a/b\\c:d*e?f\"g<h>i|j*k"));
    }

    [Fact]
    public void Sanitize_EmptyOrWhitespace_ReturnsUnnamed()
    {
        Assert.Equal("unnamed", Naming.Sanitize(""));
        Assert.Equal("unnamed", Naming.Sanitize("   "));
    }

    [Fact]
    public void Sanitize_TruncatesAt60Chars()
    {
        var longName = new string('x', 100);
        Assert.Equal(60, Naming.Sanitize(longName).Length);
    }
}
