using System.Globalization;

namespace Sholto.App.SystemResources;

/// <summary>Linux sampler: CPU from the first line of <c>/proc/stat</c> (busy time over total time since the previous
/// call), memory from <c>MemTotal</c> and <c>MemAvailable</c> in <c>/proc/meminfo</c>. Two small file reads per call.
/// Any read or parse failure is no reading.</summary>
public sealed class ProcResourceSampler(string statPath, string meminfoPath) : IResourceSampler
{
    private readonly string _statPath = statPath;
    private readonly string _meminfoPath = meminfoPath;
    private long _lastTotal;
    private long _lastIdle;
    private bool _primed;

    public ResourceSample? Sample()
    {
        try
        {
            if (!TryReadCpu(out var total, out var idle)) return null;
            double? cpu = null;
            if (_primed && total > _lastTotal)
                cpu = 100.0 * (1.0 - (double)(idle - _lastIdle) / (total - _lastTotal));
            _lastTotal = total;
            _lastIdle = idle;
            _primed = true;
            if (cpu is not { } c || !TryReadMemoryUsedPercent(out var mem)) return null;
            return new ResourceSample(Math.Clamp(c, 0, 100), mem);
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private bool TryReadCpu(out long total, out long idle)
    {
        total = idle = 0;
        using var reader = new StreamReader(_statPath);
        var parts = reader.ReadLine()?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        // cpu user nice system idle iowait irq softirq steal ...
        if (parts is not { Length: >= 9 } || parts[0] != "cpu") return false;
        for (int i = 1; i <= 8; i++)
        {
            if (!long.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out var v)) return false;
            total += v;
            if (i is 4 or 5) idle += v;
        }
        return true;
    }

    private bool TryReadMemoryUsedPercent(out double usedPercent)
    {
        usedPercent = 0;
        long totalKb = 0, availableKb = -1;
        foreach (var line in File.ReadLines(_meminfoPath))
        {
            if (line.StartsWith("MemTotal:", StringComparison.Ordinal)) totalKb = KbOf(line);
            else if (line.StartsWith("MemAvailable:", StringComparison.Ordinal)) availableKb = KbOf(line);
            if (totalKb > 0 && availableKb >= 0) break;
        }
        if (totalKb <= 0 || availableKb < 0) return false;
        usedPercent = Math.Clamp(100.0 * (1.0 - (double)availableKb / totalKb), 0, 100);
        return true;
    }

    private long KbOf(string line)
    {
        var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length >= 2 && long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var v) ? v : 0;
    }
}
