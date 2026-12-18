using Sholto.Data;

namespace Sholto.App.Audio.Dropouts;

/// <summary>Where a dropout detector says "the audio just tore". Safe from any thread except the audio callback.</summary>
public interface IDropoutReporter
{
    /// <summary>Counts <paramref name="count"/> dropouts seen by <paramref name="source"/>, which happened within
    /// <paramref name="lookback"/> before now.</summary>
    void Report(DropoutSource source, TimeSpan lookback, int count);
}
