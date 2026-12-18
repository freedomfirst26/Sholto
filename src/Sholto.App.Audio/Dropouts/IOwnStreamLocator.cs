namespace Sholto.App.Audio.Dropouts;

/// <summary>Asks PipeWire which node is Sholto's playback stream. Slow (runs a process): never on the audio thread.</summary>
public interface IOwnStreamLocator
{
    /// <summary>The stream, or null when there is none yet or PipeWire cannot be asked.</summary>
    OwnStream? Locate();
}
