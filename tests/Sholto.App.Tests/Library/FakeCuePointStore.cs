using Sholto.App.Library.Markers;

namespace Sholto.App.Tests;

/// <summary>Cue points held in memory, per track.</summary>
internal sealed class FakeCuePointStore : ICuePointStore
{
    private readonly Dictionary<Guid, double> _points = [];

    public List<string> Calls { get; } = [];

    public Task<double?> GetAsync(Guid trackId) =>
        Task.FromResult<double?>(_points.TryGetValue(trackId, out var sec) ? sec : null);

    public Task SetAsync(Guid trackId, double positionSec)
    {
        Calls.Add($"set {positionSec:0.###}");
        _points[trackId] = positionSec;
        return Task.CompletedTask;
    }
}
