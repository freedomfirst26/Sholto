namespace Sholto.App.Analysis.Scheduling;

/// <summary>The writing side of <see cref="IPlaybackActivity"/>: the app tells it each time a deck starts or stops.</summary>
public interface IPlaybackActivityReporter
{
    void SetDeckPlaying(int deck, bool playing);
}
