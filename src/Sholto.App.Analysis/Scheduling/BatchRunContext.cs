namespace Sholto.App.Analysis.Scheduling;

/// <summary><see cref="IBatchRunContext"/> over an <see cref="AsyncLocal{T}"/> held by this instance.</summary>
public sealed class BatchRunContext : IBatchRunContext
{
    private readonly AsyncLocal<bool> _inBatch = new();

    public bool InBatch => _inBatch.Value;

    public IDisposable Enter()
    {
        var previous = _inBatch.Value;
        _inBatch.Value = true;
        return new Restore(this, previous);
    }

    private sealed class Restore(BatchRunContext owner, bool previous) : IDisposable
    {
        public void Dispose() => owner._inBatch.Value = previous;
    }
}
