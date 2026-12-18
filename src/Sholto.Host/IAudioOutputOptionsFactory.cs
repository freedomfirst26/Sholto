using Sholto.App.Audio;

namespace Sholto.Host;

/// <summary>Builds the audio-output options.</summary>
public interface IAudioOutputOptionsFactory
{
    AudioOutputOptions Create();
}
