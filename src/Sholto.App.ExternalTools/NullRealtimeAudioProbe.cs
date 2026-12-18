namespace Sholto.App.ExternalTools;

/// <summary>Probe for platforms without PipeWire: reports nothing.</summary>
public sealed class NullRealtimeAudioProbe : IRealtimeAudioProbe
{
    public RealtimeAudioReport Probe() => new(RealtimeAudioState.NotApplicable);
}
