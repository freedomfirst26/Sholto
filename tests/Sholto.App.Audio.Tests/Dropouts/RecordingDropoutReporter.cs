using Sholto.Data;

namespace Sholto.App.Audio.Tests.Dropouts;

internal sealed class RecordingDropoutReporter : Sholto.App.Audio.Dropouts.IDropoutReporter
{
    public List<(DropoutSource Source, TimeSpan Lookback, int Count)> Reports { get; } = [];

    public void Report(DropoutSource source, TimeSpan lookback, int count) => Reports.Add((source, lookback, count));
}
