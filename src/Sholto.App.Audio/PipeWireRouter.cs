using System.Diagnostics;
using Sholto.Data;

namespace Sholto.App.Audio;

/// <summary>
/// Linux/PipeWire-only helper for the dual-sound-card master routing scenario:
/// the DJ controller stays open as the 4ch playback device (master 1-2 + headphone
/// cue 3-4 — see <see cref="AudioEngine"/>), and this class re-links just the
/// master FL/FR ports to a separate speaker sink via the <c>pw-link</c> CLI so
/// master plays on a real speaker card while cue keeps coming out the controller.
/// RL/RR are never touched.
///
/// Shells out to <c>pw-link</c>/<c>pactl</c> rather than binding libpipewire —
/// this is a small, occasional, best-effort operation, not a hot path. Every
/// method here is guarded: a missing tool, an absent sink, or a shell failure
/// degrades to "master stays on the controller" and is logged, never thrown.
/// Off Linux (<paramref name="isLinux"/> false; the composition root passes
/// <see cref="OperatingSystem.IsLinux"/>) nothing is ever started: the router reports
/// unavailable and every method returns empty/null/false.
/// </summary>
public sealed class PipeWireRouter(PipeWireOwnPorts ownPorts, int processId, bool isLinux, IProcessEnvironment processEnvironment, ILogFactory logs, ControllerChannelLinks? channelLinks = null) : IPipeWireRouter
{
    private readonly ControllerChannelLinks _links = channelLinks ?? new ControllerChannelLinks();
    private readonly IProcessEnvironment _processEnvironment = processEnvironment;
    // True once PrepareDirectChannelStream asked for stream.dont-remix: the stream's ports then keep miniaudio's labels
    // (FL=masterL, FR=masterR, FC=cueL, RC=cueR) and MapStreamChannels must link FC/RC onto the sink's RL/RR.
    private bool _directStream;
    private readonly PipeWireOwnPorts _ownPorts = ownPorts;
    private readonly int _processId = processId;
    private readonly bool _isLinux = isLinux;
    private readonly ILog _log = logs.Create("PipeWire");

    /// <inheritdoc/>
    public string UnavailableReason => _isLinux
        ? "pw-link not available (not on PipeWire?)"
        : "a separate master speaker needs PipeWire, which is Linux only";

    /// <summary>True if this is Linux and <c>pw-link</c> is on PATH. Everything else
    /// here no-ops (returns null/false/empty) when this is false.</summary>
    public bool IsAvailable()
    {
        if (!_isLinux) return false;
        try
        {
            using var p = Process.Start(StartInfo("pw-link", "--version"));
            if (p is null) return false;
            p.WaitForExit(2000);
            return p.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    public bool PrepareDirectChannelStream(IControllerSoundCard card)
    {
        if (!IsAvailable() || FindControllerSink(card) is null) return false;
        var existing = Environment.GetEnvironmentVariable("PULSE_PROP");
        var value = string.IsNullOrWhiteSpace(existing) ? "stream.dont-remix=true" : existing + " stream.dont-remix=true";
        _directStream = _processEnvironment.Set("PULSE_PROP", value);
        return _directStream;
    }

    public bool MapStreamChannels(string controllerNode, out string log)
    {
        if (!_directStream) { log = "stream was not opened with dont-remix; nothing to map"; return true; }
        var streamLabels = _links.StreamLabels.ToArray();
        var ports = FindOwnChannelPorts(streamLabels);
        if (ports is null)
        {
            log = "this process's 4 PipeWire output ports never appeared";
            _log.Warn(log);
            return false;
        }
        // dont-remix auto-links FL->FL and FR->FR by name, which is right. Drop the wrong links a 51148f3 build left (harmless if absent),
        // then link the cue channels (FC->RL, RC->RR).
        foreach (var (stream, sinkLabel) in _links.StaleLinks)
            Run("pw-link", "-d", ports[Array.IndexOf(streamLabels, stream)], $"{controllerNode}:playback_{sinkLabel}");
        bool ok = true;
        var lines = new List<string>();
        for (int i = 0; i < streamLabels.Length; i++)
        {
            var sink = $"{controllerNode}:playback_{_links.SinkLabels[i]}";
            if (i >= _links.MasterLabels.Count && !Run("pw-link", ports[i], sink)) ok = false;
            lines.Add($"{streamLabels[i]}->{_links.SinkLabels[i]}");
        }
        log = (ok ? "channels linked 1:1: " : "failed to link: ") + string.Join(", ", lines);
        _log.Write(ok ? LogLevel.Info : LogLevel.Error, log);
        return ok;
    }

    /// <summary>This process's output ports for the given channel labels, in that order, polled for ~3s; null if any never appears.</summary>
    private string[]? FindOwnChannelPorts(string[] labels)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            var inputs = RunCapture("pactl", "list", "sink-inputs");
            var node = inputs is null ? null : _ownPorts.NodeNameForProcess(inputs, _processId);
            var text = node is null ? null : RunCapture("pw-link", "-o");
            if (node is not null && text is not null)
            {
                var all = _ownPorts.ChannelPorts(text, node);
                if (labels.All(all.ContainsKey)) return labels.Select(l => all[l]).ToArray();
            }
            if (attempt < 9) Thread.Sleep(300);
        }
        return null;
    }

    /// <summary>Parses the <c>Name:</c>/<c>Description:</c> lines out of
    /// `pactl list sinks` text. Pure and side-effect-free.</summary>
    private IReadOnlyList<(string Node, string Desc)> ParseSinks(string pactlListSinksOutput)
    {
        var sinks = new List<(string Node, string Desc)>();
        string? pendingNode = null;
        foreach (var rawLine in pactlListSinksOutput.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("Name:", StringComparison.Ordinal))
            {
                pendingNode = line["Name:".Length..].Trim();
            }
            else if (line.StartsWith("Description:", StringComparison.Ordinal) && pendingNode is not null)
            {
                sinks.Add((pendingNode, line["Description:".Length..].Trim()));
                pendingNode = null; // one Name→Description pair consumed per sink block
            }
        }
        return sinks;
    }

    /// <summary>All playback sinks except the controller's own sound card
    /// (<paramref name="exclude"/>) — i.e. the master-speaker choices
    /// the user is allowed to pick from. Returns empty (never throws) if
    /// <c>pactl</c> isn't available.</summary>
    public IReadOnlyList<(string Node, string Desc)> EnumerateSpeakerSinks(IControllerSoundCard exclude)
    {
        if (!_isLinux) return Array.Empty<(string, string)>();
        var text = RunCapture("pactl", "list", "sinks");
        if (text is null) return Array.Empty<(string, string)>();
        return ParseSinks(text).Where(s => !exclude.Matches(s.Node) && !exclude.Matches(s.Desc)).ToList();
    }

    /// <summary>The controller's PipeWire sink node name, or null if it isn't
    /// currently connected/enumerated by PipeWire.</summary>
    public string? FindControllerSink(IControllerSoundCard card)
    {
        if (!_isLinux) return null;
        var text = RunCapture("pactl", "list", "sinks");
        if (text is null) return null;
        var match = ParseSinks(text).FirstOrDefault(s => card.Matches(s.Node) || card.Matches(s.Desc));
        return match.Node;
    }

    /// <summary>Re-link Sholto's master FL/FR output ports from the controller to
    /// <paramref name="speakerNode"/>. RL/RR (cue) are left connected to the
    /// controller. Polls for this process's ports for ~3s since they only exist once the
    /// device is actively streaming (call this after <c>Start()</c>).
    /// Never throws; returns false + a log line on any failure.</summary>
    public bool ApplyMasterRoute(string controllerNode, string speakerNode, out string log)
    {
        var logLines = new List<string>();
        void Log(LogLevel level, string s) { _log.Write(level, s); logLines.Add(s); }

        if (!IsAvailable())
        {
            Log(LogLevel.Warn, _isLinux
                ? "pw-link not on PATH — master stays on the controller"
                : "not on Linux — no PipeWire routing; master stays on the controller");
            log = string.Join("; ", logLines);
            return false;
        }

        var (fl, fr) = FindOwnOutputPorts();
        if (fl is null || fr is null)
        {
            Log(LogLevel.Warn, "this process's PipeWire output ports never appeared — master stays on the controller");
            log = string.Join("; ", logLines);
            return false;
        }

        bool ok = true;
        foreach (var (port, chan) in new[] { (fl, "FL"), (fr, "FR") })
        {
            // Disconnect from the controller first. Ignore its exit code: it's a
            // (harmless) non-zero no-op if the port wasn't linked there.
            Run("pw-link", "-d", port, $"{controllerNode}:playback_{chan}");
            if (Run("pw-link", port, $"{speakerNode}:playback_{chan}"))
            {
                Log(LogLevel.Info, $"{port} -> {speakerNode}:playback_{chan}");
            }
            else
            {
                Log(LogLevel.Error, $"failed to link {port} -> {speakerNode}:playback_{chan}");
                ok = false;
            }
        }
        log = string.Join("; ", logLines);
        return ok;
    }

    /// <summary>Relink master FL/FR back onto the controller (undo
    /// <see cref="ApplyMasterRoute"/>). We don't track which speaker sink
    /// master was last routed to, so this best-effort disconnects from every
    /// currently-enumerated speaker sink before relinking to the controller.</summary>
    public void ResetMasterRoute(string controllerNode, IControllerSoundCard card)
    {
        if (!IsAvailable()) return;
        var (fl, fr) = FindOwnOutputPorts();
        if (fl is null || fr is null)
        {
            _log.Warn("reset: own output ports not found — nothing to relink");
            return;
        }

        var speakers = EnumerateSpeakerSinks(card);
        foreach (var (port, chan) in new[] { (fl, "FL"), (fr, "FR") })
        {
            foreach (var sink in speakers)
                Run("pw-link", "-d", port, $"{sink.Node}:playback_{chan}");
            if (Run("pw-link", port, $"{controllerNode}:playback_{chan}"))
                _log.Info($"{port} -> {controllerNode}:playback_{chan} (reset to controller)");
        }
    }

    /// <summary>Finds this process's output FL/FR ports: resolves our stream's node name from
    /// <c>pactl list sink-inputs</c> by process id (the node is named after the binary, not
    /// necessarily "sholto"), then lists its ports via <c>pw-link -o</c>. They only exist while the
    /// playback device is actively streaming, so this polls for up to ~3s.</summary>
    private (string? FL, string? FR) FindOwnOutputPorts()
    {
        const int attempts = 10;
        const int delayMs = 300; // 10 × 300ms ≈ 3s total
        string masterLeft = _links.MasterLabels[0], masterRight = _links.MasterLabels[1];
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            var inputs = RunCapture("pactl", "list", "sink-inputs");
            var node = inputs is null ? null : _ownPorts.NodeNameForProcess(inputs, _processId);
            if (node is not null)
            {
                var text = RunCapture("pw-link", "-o");
                if (text is not null)
                {
                    var all = _ownPorts.ChannelPorts(text, node);
                    if (all.TryGetValue(masterLeft, out var fl) && all.TryGetValue(masterRight, out var fr)) return (fl, fr);
                }
            }
            if (attempt < attempts - 1) Thread.Sleep(delayMs);
        }
        return (null, null);
    }

    /// <summary>Builds a <see cref="ProcessStartInfo"/> with <paramref name="args"/>
    /// passed via <see cref="ProcessStartInfo.ArgumentList"/> rather than a single
    /// interpolated command-line string — no shell is involved, so a node/sink name
    /// containing a quote, space, or shell metacharacter is passed through verbatim
    /// instead of breaking (or being interpreted as) the command line.</summary>
    private ProcessStartInfo StartInfo(string exe, params string[] args)
    {
        var psi = new ProcessStartInfo(exe)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var arg in args) psi.ArgumentList.Add(arg);
        return psi;
    }

    /// <summary>Runs a command, ignoring stdout, returning whether it exited 0.</summary>
    private bool Run(string exe, params string[] args)
    {
        try
        {
            using var p = Process.Start(StartInfo(exe, args));
            if (p is null) return false;
            p.WaitForExit(3000);
            return p.ExitCode == 0;
        }
        catch (Exception ex)
        {
            _log.Error($"'{exe} {string.Join(' ', args)}' failed: {ex.Message}");
            return false;
        }
    }

    /// <summary>Runs a command and returns its captured stdout, or null on failure.</summary>
    private string? RunCapture(string exe, params string[] args)
    {
        try
        {
            using var p = Process.Start(StartInfo(exe, args));
            if (p is null) return null;
            string stdout = p.StandardOutput.ReadToEnd();
            p.WaitForExit(5000);
            return stdout;
        }
        catch (Exception ex)
        {
            _log.Error($"'{exe} {string.Join(' ', args)}' failed: {ex.Message}");
            return null;
        }
    }
}
