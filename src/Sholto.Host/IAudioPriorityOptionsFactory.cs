using Sholto.App.Audio.Scheduling;

namespace Sholto.Host;

/// <summary>Builds the audio-priority options.</summary>
public interface IAudioPriorityOptionsFactory
{
    AudioPriorityOptions Create();
}
