using Sholto.App.Setup.Output;

namespace Sholto.App.Setup.Tests.Output;

public sealed class SetupConsoleTests
{
    private readonly SetupGlyphs _glyphs = new("✓", "·", "✗");

    [Fact]
    public void Lines_carry_the_glyph_then_the_text()
    {
        var output = new StringWriter();
        var console = new SetupConsole(output, new StringReader(""), _glyphs, canAsk: false);

        console.Ok("done");
        console.Info("note");
        console.Warn("broken");

        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(["  ✓ done", "  · note", "  ✗ broken"], lines);
    }

    [Theory]
    [InlineData("y", true)]
    [InlineData("YES", true)]
    [InlineData(" yes ", true)]
    [InlineData("", false)]
    [InlineData("n", false)]
    [InlineData(null, false)]
    public void Confirm_is_yes_only_for_y_or_yes(string? answer, bool expected)
    {
        var input = new StringReader(answer is null ? "" : answer + "\n");
        var console = new SetupConsole(new StringWriter(), input, _glyphs, canAsk: true);

        Assert.Equal(expected, console.Confirm("Add you to the group?"));
    }

    [Fact]
    public void Without_a_person_confirm_is_no_and_reads_nothing()
    {
        var input = new StringReader("y\n");
        var console = new SetupConsole(new StringWriter(), input, _glyphs, canAsk: false);

        Assert.False(console.CanAsk);
        Assert.False(console.Confirm("Add you to the group?"));
        Assert.Equal("y", input.ReadLine());
    }
}
