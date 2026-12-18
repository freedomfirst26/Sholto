namespace Sholto.App.VocalClash;

/// <summary>A reusable list of (start, end) pairs in seconds, filled by the forecaster; adding past the capacity is dropped.</summary>
public sealed class ClashSpanBuffer(int capacity)
{
    private readonly double[] _starts = new double[capacity];
    private readonly double[] _ends = new double[capacity];

    public int Count { get; private set; }

    public double Start(int i) => _starts[i];

    public double End(int i) => _ends[i];

    public void Clear() => Count = 0;

    /// <summary>False when the buffer is full.</summary>
    public bool Add(double start, double end)
    {
        if (Count >= _starts.Length) return false;
        _starts[Count] = start;
        _ends[Count] = end;
        Count++;
        return true;
    }

    public void Set(int i, double start, double end)
    {
        _starts[i] = start;
        _ends[i] = end;
    }

    public void Truncate(int count) => Count = count;

    /// <summary>Extend the last pair's end (for merging touching intervals).</summary>
    public void SetLastEnd(double end) => _ends[Count - 1] = end;
}
