namespace Sholto.App.ExternalTools;

/// <summary>
/// Linux probe: finds this user's <c>pipewire</c> processes under <c>/proc</c> and reads the scheduling policy
/// (field 41 of <c>/proc/&lt;pid&gt;/task/&lt;tid&gt;/stat</c>) of each thread whose name contains "data-loop". Real-time
/// means policy 1 (SCHED_FIFO) or 2 (SCHED_RR). When it is not, the fix is the group the distro's PipeWire limits
/// file (<c>/etc/security/limits.d/*pw*rlimits*</c>, a line <c>@group - rtprio N</c>) grants real-time to, so the
/// command names the group that file really names (pipewire on Ubuntu/Debian, audio or realtime elsewhere).
/// Reads files only; the roots are parameters so a test can point them at a fake tree.
/// </summary>
public sealed class LinuxRealtimeAudioProbe(string procRoot, string limitsDir, string groupFile, string userName) : IRealtimeAudioProbe
{
    private const int SchedFifo = 1;
    private const int SchedRr = 2;

    private readonly string _procRoot = procRoot;
    private readonly string _limitsDir = limitsDir;
    private readonly string _groupFile = groupFile;
    private readonly string _userName = userName;

    public LinuxRealtimeAudioProbe()
        : this("/proc", "/etc/security/limits.d", "/etc/group", Environment.UserName)
    {
    }

    public RealtimeAudioReport Probe()
    {
        try
        {
            var policies = DataLoopPolicies().ToList();
            if (policies.Count == 0) return new(RealtimeAudioState.NotApplicable);
            if (policies.Any(p => p is SchedFifo or SchedRr)) return new(RealtimeAudioState.Realtime);
            return new(RealtimeAudioState.NotRealtime, FixCommandFor(LimitsGroup()));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new(RealtimeAudioState.NotApplicable);
        }
    }

    private IEnumerable<int> DataLoopPolicies()
    {
        var myUid = Uid(Path.Combine(_procRoot, "self", "status"));
        foreach (var proc in Directory.EnumerateDirectories(_procRoot).Where(d => int.TryParse(Path.GetFileName(d), out _)))
        {
            if (ReadFirstLine(Path.Combine(proc, "comm")) != "pipewire") continue;
            if (myUid is not null && Uid(Path.Combine(proc, "status")) != myUid) continue;
            foreach (var task in SafeEnumerate(Path.Combine(proc, "task")))
            {
                var name = ReadFirstLine(Path.Combine(task, "comm"));
                if (name is null || !name.Contains("data-loop", StringComparison.Ordinal)) continue;
                var policy = PolicyOf(ReadFirstLine(Path.Combine(task, "stat")));
                if (policy is not null) yield return policy.Value;
            }
        }
    }

    /// <summary>The policy is field 41; the thread name in field 2 may contain spaces and parentheses, so count
    /// from the last ')' (after it, field 3 comes first).</summary>
    private int? PolicyOf(string? stat)
    {
        if (stat is null) return null;
        var close = stat.LastIndexOf(')');
        if (close < 0) return null;
        var fields = stat[(close + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return fields.Length > 38 && int.TryParse(fields[38], out var policy) ? policy : null;
    }

    private string? Uid(string statusFile)
    {
        var line = SafeLines(statusFile).FirstOrDefault(l => l.StartsWith("Uid:", StringComparison.Ordinal));
        return line?.Split('\t', StringSplitOptions.RemoveEmptyEntries).Skip(1).FirstOrDefault();
    }

    /// <summary>The group a limits file grants <c>rtprio</c> to, from a line such as <c>@pipewire - rtprio 95</c>.</summary>
    private string? LimitsGroup()
    {
        if (!Directory.Exists(_limitsDir)) return null;
        foreach (var file in Directory.EnumerateFiles(_limitsDir, "*pw*rlimits*").Order(StringComparer.Ordinal))
        foreach (var line in SafeLines(file))
        {
            var parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 4 && parts[0].StartsWith('@') && parts[2] == "rtprio" && !parts[0].StartsWith('#'))
                return parts[0][1..];
        }
        return null;
    }

    private string? FixCommandFor(string? group)
    {
        if (group is null) return null;
        // Already listed in the group file but not in this session: only a fresh log-in is needed.
        var listed = SafeLines(_groupFile).Any(l =>
        {
            var p = l.Split(':');
            return p.Length >= 4 && p[0] == group && p[3].Split(',').Contains(_userName);
        });
        return listed ? null : $"sudo usermod -aG {group} $USER";
    }

    private string? ReadFirstLine(string path)
    {
        try { return File.Exists(path) ? File.ReadLines(path).FirstOrDefault()?.Trim() : null; }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }

    private IEnumerable<string> SafeLines(string path)
    {
        try { return File.Exists(path) ? File.ReadAllLines(path) : []; }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }
    }

    private IEnumerable<string> SafeEnumerate(string dir)
    {
        try { return Directory.Exists(dir) ? Directory.GetDirectories(dir) : []; }
        catch (IOException) { return []; }
        catch (UnauthorizedAccessException) { return []; }
    }
}
