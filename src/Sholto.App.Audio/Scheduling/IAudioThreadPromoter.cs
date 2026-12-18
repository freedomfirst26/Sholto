namespace Sholto.App.Audio.Scheduling;

/// <summary>Raises the audio callback thread's priority.</summary>
public interface IAudioThreadPromoter
{
    /// <summary>Called by the audio thread itself, once per output device start, from inside its first callback. It only
    /// records who it is and hands the real work to another thread.</summary>
    void Announce();
}
