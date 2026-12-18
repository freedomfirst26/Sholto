using Sholto.App.Audio.Dropouts;

namespace Sholto.App.Audio.Tests.Dropouts;

public class PwTopRowFactoryTests
{
    private readonly PwTopRowFactory _factory = new();

    [Fact]
    public void A_follower_with_a_format_reads_id_errors_and_name()
    {
        var row = _factory.Create("R  158    240  48000  21.4us   8.6us  0.01  0.00  35    S24LE 4 48000  + Sholto");

        Assert.Equal(new PwTopRow(158, "Sholto", 35, true), row);
    }

    [Fact]
    public void A_driver_has_no_plus()
    {
        var row = _factory.Create("R   39    128  48000  66.1us   6.9us  0.02  0.00  3659    S32LE 2 48000 alsa_output.pci-0000_2d_00.4.analog-stereo");

        Assert.Equal(new PwTopRow(39, "alsa_output.pci-0000_2d_00.4.analog-stereo", 3659, false), row);
    }

    [Fact]
    public void An_idle_node_with_no_format_still_reads()
    {
        var row = _factory.Create("C   29      0      0    ---     ---   ---   ---     0                  Dummy-Driver");

        Assert.Equal(new PwTopRow(29, "Dummy-Driver", 0, false), row);
    }

    [Fact]
    public void The_header_is_a_header_and_not_a_row()
    {
        const string header = "S   ID  QUANT   RATE    WAIT    BUSY   W/Q   B/Q  ERR FORMAT           NAME ";

        Assert.True(_factory.IsHeader(header));
        Assert.Null(_factory.Create(header));
        Assert.False(_factory.IsHeader("R   39    128  48000  66.1us   6.9us  0.02  0.00  3659    S32LE 2 48000 x"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("pw-top: connection refused")]
    public void Anything_else_is_not_a_row(string line) => Assert.Null(_factory.Create(line));
}
