namespace Sholto.App.Audio.Output;

/// <summary>Reads the controller endpoint through <see cref="IEndpointFormatProbe"/> and judges it against miniaudio's
/// 4-channel layout FL FR FC BC. First match wins: fewer than 4 channels opened, no endpoint, an endpoint that is not
/// 4 channels or has no mask, the exact FL FR FC BC mask, then anything else (Windows' converter spreads the cue).</summary>
public sealed class ChannelLayoutCheck(IEndpointFormatProbe probe) : IChannelLayoutCheck
{
    /// <summary>SPEAKER_FRONT_LEFT | SPEAKER_FRONT_RIGHT | SPEAKER_FRONT_CENTER | SPEAKER_BACK_CENTER (a Windows format fact).</summary>
    private const uint FrontLeftRightCenterBackCenter = 0x107;
    private const int CueChannels = 4;

    private readonly IEndpointFormatProbe _probe = probe;

    public ChannelLayoutReading Check(string deviceName, int openedChannels)
    {
        if (openedChannels < CueChannels) return new ChannelLayoutReading(null, ChannelLayoutVerdict.NoCueChannels);
        var endpoint = _probe.Probe(deviceName);
        var verdict = endpoint switch
        {
            null => ChannelLayoutVerdict.Unknown,
            { Channels: not CueChannels } or { ChannelMask: 0 } => ChannelLayoutVerdict.Unknown,
            { ChannelMask: FrontLeftRightCenterBackCenter } => ChannelLayoutVerdict.Passthrough,
            _ => ChannelLayoutVerdict.CueLeaksIntoMaster,
        };
        return new ChannelLayoutReading(endpoint, verdict);
    }
}
