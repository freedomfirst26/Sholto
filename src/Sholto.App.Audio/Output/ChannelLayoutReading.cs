namespace Sholto.App.Audio.Output;

/// <summary>The controller endpoint's format as read (null when it was not found) and the verdict on it.</summary>
public sealed record ChannelLayoutReading(EndpointFormat? Endpoint, ChannelLayoutVerdict Verdict)
{
    /// <summary>The verdict as one log line, saying what to try when the cue leaks.</summary>
    public string Describe() => Verdict switch
    {
        ChannelLayoutVerdict.NoCueChannels => "controller opened with fewer than 4 channels: no cue output",
        _ when Endpoint is null => "controller endpoint format unknown",
        ChannelLayoutVerdict.Passthrough => $"{Prefix(Endpoint)}: master and cue map 1:1",
        ChannelLayoutVerdict.CueLeaksIntoMaster => $"{Prefix(Endpoint)}: Windows mixes cue into master; try SHOLTO_AUDIO_SHARE_MODE=exclusive",
        _ => $"{Prefix(Endpoint)}: channel layout unknown, run Bench channel-test",
    };

    private string Prefix(EndpointFormat endpoint) => $"controller endpoint is {endpoint.Channels}ch mask 0x{endpoint.ChannelMask:X}";
}
