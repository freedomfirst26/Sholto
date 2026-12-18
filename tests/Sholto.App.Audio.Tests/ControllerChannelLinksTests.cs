using Xunit;

namespace Sholto.App.Audio.Tests;

/// <summary>Pins the port-to-sink link table. miniaudio's default 4ch client map is FL,FR,FC,BC and the pulse stream map is
/// FL,FC,FR,RC, so the buffer [masterL, masterR, cueL, cueR] leaves as FL=masterL, FC=cueL, FR=masterR, RC=cueR (proven with a
/// null-sink harness). Linking FC->FR / FR->RL (51148f3) put cue L on the right speaker.</summary>
public sealed class ControllerChannelLinksTests
{
    private readonly ControllerChannelLinks _links = new();

    [Fact]
    public void Stream_FL_FR_FC_RC_link_to_sink_FL_FR_RL_RR()
    {
        Assert.Equal(["FL", "FR", "FC", "RC"], _links.StreamLabels);
        Assert.Equal(["FL", "FR", "RL", "RR"], _links.SinkLabels);
    }

    [Fact]
    public void Master_ports_are_FL_and_FR_so_a_speaker_card_never_gets_cue()
    {
        Assert.Equal(["FL", "FR"], _links.MasterLabels);
    }

    [Fact]
    public void Wrong_links_from_the_old_table_are_removed()
    {
        Assert.Equal([("FC", "FR"), ("FR", "RL")], _links.StaleLinks);
    }

    // The assumption (miniaudio buffer index -> port name) and the link table are pinned together: changing either alone breaks this.
    [Fact]
    public void Miniaudio_port_order_FL_FC_FR_RC_plus_link_table_put_each_buffer_index_on_its_own_sink_channel()
    {
        // Ports in miniaudio/pulse order FL,FC,FR,RC carry buffer indices 0,2,1,3, i.e. index -> port is FL,FR,FC,RC.
        Assert.Equal(["FL", "FR", "FC", "RC"], _links.BufferPorts);
        // buffer idx: 0 masterL, 1 masterR, 2 cueL, 3 cueR  ->  sink FL, FR, RL, RR (hw ch1-2 speakers, ch3-4 phones)
        Assert.Equal("FL", _links.SinkForBufferIndex(0));
        Assert.Equal("FR", _links.SinkForBufferIndex(1));
        Assert.Equal("RL", _links.SinkForBufferIndex(2));
        Assert.Equal("RR", _links.SinkForBufferIndex(3));
    }
}
