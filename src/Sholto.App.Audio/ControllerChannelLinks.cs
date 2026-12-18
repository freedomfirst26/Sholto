namespace Sholto.App.Audio;

/// <summary>
/// Which of Sholto's PipeWire stream ports must reach which controller-sink port. CueOutputRouter writes
/// [masterL, masterR, cueL, cueR]; miniaudio's default 4ch client map is FL,FR,FC,BC and the pulse stream map is
/// FL,FC,FR,RC, so the ports leave the process as FL=masterL, FC=cueL, FR=masterR, RC=cueR. The sink is FL,FR,RL,RR.
/// </summary>
public sealed class ControllerChannelLinks
{
    /// <summary>The stream port miniaudio emits each router-buffer index on (index 0..3 = masterL, masterR, cueL, cueR). Read in port order FL,FC,FR,RC these are buffer indices 0,2,1,3.</summary>
    public IReadOnlyList<string> BufferPorts { get; } = ["FL", "FR", "FC", "RC"];

    /// <summary>Stream port labels that get linked; paired index-wise with <see cref="SinkLabels"/>.</summary>
    public IReadOnlyList<string> StreamLabels { get; } = ["FL", "FR", "FC", "RC"];

    /// <summary>The controller sink port each entry of <see cref="StreamLabels"/> must be linked to.</summary>
    public IReadOnlyList<string> SinkLabels { get; } = ["FL", "FR", "RL", "RR"];

    /// <summary>Stream ports carrying master L and R (re-linked to a separate speaker card).</summary>
    public IReadOnlyList<string> MasterLabels { get; } = ["FL", "FR"];

    /// <summary>Links a running 51148f3 build made that are wrong now (stream label, sink label); removed when mapping.</summary>
    public IReadOnlyList<(string Stream, string Sink)> StaleLinks { get; } = [("FC", "FR"), ("FR", "RL")];

    /// <summary>The sink port that router-buffer index <paramref name="bufferIndex"/> ends up on.</summary>
    public string SinkForBufferIndex(int bufferIndex)
    {
        var port = BufferPorts[bufferIndex];
        return SinkLabels[StreamLabels.ToList().IndexOf(port)];
    }
}
