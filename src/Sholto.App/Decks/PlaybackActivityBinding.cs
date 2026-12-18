using Sholto.App.Analysis.Scheduling;
using Sholto.Data;

namespace Sholto.App.Decks;

/// <summary>Tells <see cref="IPlaybackActivityReporter"/> whenever either deck starts or stops playing, so background analysis
/// can stand aside. Subscribes on construction; app thread.</summary>
public sealed class PlaybackActivityBinding
{
    public PlaybackActivityBinding(IDecks decks, IPlaybackActivityReporter reporter)
    {
        foreach (var deck in new[] { decks.Deck1, decks.Deck2 })
        {
            var session = deck;
            session.Changed += change =>
            {
                if (change == DeckChange.IsPlaying) reporter.SetDeckPlaying(session.Index, session.IsPlaying);
            };
        }
    }
}
