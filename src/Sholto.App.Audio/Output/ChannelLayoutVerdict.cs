namespace Sholto.App.Audio.Output;

/// <summary>What the controller endpoint's channel layout means for the cue/master split.</summary>
public enum ChannelLayoutVerdict
{
    /// <summary>The endpoint was not found, or its layout says nothing certain.</summary>
    Unknown,
    /// <summary>The endpoint is FL FR FC BC: the four channels Sholto writes reach it 1:1.</summary>
    Passthrough,
    /// <summary>The endpoint has four channels at other positions: Windows remixes the cue into master.</summary>
    CueLeaksIntoMaster,
    /// <summary>The device was opened with fewer than four channels, so there is no cue output at all.</summary>
    NoCueChannels,
}
