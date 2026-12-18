namespace Sholto.App.BeatTracking.Model;

/// <summary>Pools the large float buffers of one network run so consecutive windows reuse them instead of
/// hitting the large object heap. Buffers come back uncleared: every user overwrites what it reads.
/// Thread-safe.</summary>
public sealed class ActivationArena
{
    private readonly Dictionary<long, Stack<float[]>> _free = [];
    private readonly object _gate = new();

    public float[] Rent(long length)
    {
        lock (_gate)
        {
            if (_free.TryGetValue(length, out var stack) && stack.Count > 0) return stack.Pop();
        }
        return new float[length];
    }

    public void Return(float[] buffer)
    {
        lock (_gate)
        {
            if (!_free.TryGetValue(buffer.Length, out var stack)) _free[buffer.Length] = stack = new Stack<float[]>();
            stack.Push(buffer);
        }
    }

    /// <summary>Drops every pooled buffer so the memory can be collected.</summary>
    public void Clear()
    {
        lock (_gate) _free.Clear();
    }
}
