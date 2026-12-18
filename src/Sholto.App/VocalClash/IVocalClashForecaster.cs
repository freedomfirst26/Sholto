namespace Sholto.App.VocalClash;

/// <summary>Projects both decks' vocal regions forward in real time and finds where they overlap. Pure; allocates nothing per call.</summary>
public interface IVocalClashForecaster
{
    /// <summary>Forecast from the two snapshots (both decks playing is the caller's gate). <paramref name="bpm"/> is the reference BPM for bars. The returned instance is reused by the next call.</summary>
    VocalClashForecast Forecast(in DeckVocalSnapshot deck1, in DeckVocalSnapshot deck2, double bpm);
}
