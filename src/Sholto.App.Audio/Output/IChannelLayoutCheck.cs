namespace Sholto.App.Audio.Output;

/// <summary>Judges whether the controller endpoint keeps master (ch 1-2) and cue (ch 3-4) apart.</summary>
public interface IChannelLayoutCheck
{
    ChannelLayoutReading Check(string deviceName, int openedChannels);
}
