using Microsoft.Extensions.Options;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Recording;
using Sholto.Data;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Backends.MiniAudio.Devices;
using SoundFlow.Backends.MiniAudio.Enums;
using SoundFlow.Enums;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio;

/// <summary>
/// Wraps a SoundFlow MiniAudioEngine + one playback device. Every attached
/// <see cref="Deck"/>'s component is added to the device's MasterMixer
/// so their audio is summed at the output.
/// </summary>
public sealed class AudioEngine : IAudioOutput
{
    /// <summary>Decks always render internally in stereo. The device may be
    /// opened with more channels (see <see cref="Start(string)"/>) — the cue
    /// mix lands on channels 3-4 there — but each deck's own chain is 2ch.
    /// Built once by the composition root and handed in.</summary>
    private readonly AudioFormat _deckFormat;

    private readonly IReadOnlyList<IEngineDeck> _decks;
    private readonly SfEngine _engine;
    private readonly AudioBackendLogLine _startedLine;
    private readonly IPipeWireRouter _pipeWireRouter;
    private readonly IControllerSoundCard _controllerCard;
    private AudioPlaybackDevice? _playbackDevice;
    private readonly ICueOutputRouterFactory _cueRouterFactory;
    // The mix recording's tap: handed to every router Start builds, so a device switch keeps recording.
    private readonly IMasterTap _masterTap;
    private readonly ILog _log;
    private readonly AudioOutputOptions _output;
    private readonly IAudioTimingReporter _timingReporter;
    private readonly IChannelLayoutCheck _layoutCheck;
    private CueOutputRouter? _router;
    private bool _running;
    // MASTER CUE state, kept here so it survives a device switch (which builds a
    // fresh router) — passed into the new router's constructor in Start.
    private bool _masterCueActive;
    // Set while the controller is open AND its master bus has been PipeWire-routed
    // to a separate speaker sink (see Start/ApplyPipeWireMasterRoute). Used by
    // Stop() to relink master back onto the controller before the device closes.
    private string? _routedControllerNode;

    public bool IsRunning => _running;
    public SfEngine Engine => _engine;

    /// <summary>Every <see cref="INeedsAudioEngine"/> is handed the SoundFlow engine
    /// this constructor creates, the same way each deck is (see <c>Deck.AttachEngine</c>
    /// below). FLAC decoding is the only such collaborator today; the engine does not
    /// know or care which format that is.</summary>
    public AudioEngine(IEnumerable<INeedsAudioEngine> engineDependents, IPipeWireRouter pipeWireRouter, IControllerSoundCard controllerCard, ICueOutputRouterFactory cueRouterFactory, IMasterTap masterTap, AudioFormat deckFormat, IOptions<AudioOutputOptions> output, IAudioTimingReporter timingReporter, IChannelLayoutCheck layoutCheck, ILog log, params IEngineDeck[] decks)
    {
        _log = log;
        _output = output.Value;
        _timingReporter = timingReporter;
        _layoutCheck = layoutCheck;
        _deckFormat = deckFormat;
        _decks = decks;
        _pipeWireRouter = pipeWireRouter;
        _controllerCard = controllerCard;
        _cueRouterFactory = cueRouterFactory;
        _masterTap = masterTap;
        // Must come before the MiniAudioEngine: libpulse reads PULSE_PROP when the engine's context is created.
        if (!_pipeWireRouter.PrepareDirectChannelStream(_controllerCard))
            _log.Info("controller stream keeps PipeWire's default channel remix (no pw-link, or no controller)");
        var miniEngine = new MiniAudioEngine();
        _engine = miniEngine;
        // The backend is only named once a device is open (see Start): the probe reads the
        // context the device runs on. It is built here because this is where the engine is born.
        _startedLine = new AudioBackendLogLine(new MiniAudioBackendProbe(miniEngine));
        foreach (var dependent in engineDependents) dependent.AttachEngine(miniEngine);
        _log.Info($"audio engine created; decks={decks.Length}");
        foreach (var deck in _decks) deck.AttachEngine(_engine, _deckFormat);
    }

    /// <summary>The most output channels any of the device's supported formats
    /// reports, unclamped; 0 if it reports none.</summary>
    private int ReportedOutputChannels(DeviceInfo d)
    {
        int max = 0;
        var fmts = d.SupportedDataFormats;
        if (fmts is not null)
            foreach (var f in fmts)
                if ((int)f.Channels > max) max = (int)f.Channels;
        return max;
    }

    /// <summary>4 if the device exposes ≥4 output channels (e.g. a DJ controller:
    /// master 1-2 + headphone cue 3-4), otherwise 2 (stereo master only).</summary>
    private int DeviceOutputChannels(int reportedChannels) => reportedChannels >= 4 ? 4 : 2;

    public void Start() => Start(masterSpeakerName: null);

    /// <summary>
    /// Opens the playback device and starts the graph.
    /// <paramref name="masterSpeakerName"/> is the user's chosen MASTER
    /// SPEAKER (the "Choose Audio Output" picker in the UI excludes the
    /// controller — see App.axaml.cs) — not necessarily the device that gets
    /// opened:
    /// <list type="bullet">
    /// <item>If the controller is connected, it is ALWAYS the device miniaudio
    /// opens (4ch: master 1-2 + headphone cue 3-4 — it's also the shared
    /// clock for cue). <paramref name="masterSpeakerName"/> is then applied
    /// as a PipeWire re-route of just the master FL/FR ports onto that
    /// speaker sink, via <see cref="PipeWireRouter"/>; RL/RR (cue) stay on
    /// the controller. If routing isn't possible (tool missing, sink not found,
    /// not on Linux/PipeWire) this degrades to master+cue both on the controller —
    /// today's behaviour.</item>
    /// <item>If the controller is NOT connected, <paramref name="masterSpeakerName"/>
    /// is opened directly (2ch, no cue bus) — no PipeWire routing involved.</item>
    /// </list>
    /// Returns where master really plays and why (the route above can fail and leave it on the controller).
    /// </summary>
    public MasterRoute Start(string? masterSpeakerName)
    {
        var devices = RefreshPlaybackDevices();
        var controller = ResolveControllerCard(devices);
        bool haveController = controller.Name is not null;
        var target = haveController ? controller : Resolve(devices, masterSpeakerName);
        int reportedChannels = ReportedOutputChannels(target);
        int channels = DeviceOutputChannels(reportedChannels);
        var deviceFormat = new AudioFormat
        {
            SampleRate = AudioFileDecoder.TargetSampleRate,
            Channels = channels,
            Format = SampleFormat.F32,
        };

        // The period and count come from AudioOutputOptions (20 ms x 3 by default). On PipeWire the 60 ms total is
        // not what runs: pipewire-pulse turns the period into node.latency = period / 4, so 20 ms means a 128-frame
        // (2.7 ms) graph cycle; 22-42 ms gives 256 frames, 43 ms or more 512. See AudioOutputOptions.
        var cfg = new MiniAudioDeviceConfig
        {
            PeriodSizeInMilliseconds = (uint)Math.Max(1, _output.PeriodMs),
            Periods = (uint)Math.Max(2, _output.Periods),
        };
        // Exclusive (Windows, SHOLTO_AUDIO_SHARE_MODE=exclusive) offers the driver miniaudio's own FL FR FC BC mask, so
        // nothing remixes the cue into master. A driver that refuses it must never leave Sholto silent: reopen shared.
        cfg.Playback.ShareMode = _output.ShareMode;

        try
        {
            _playbackDevice = _engine.InitializePlaybackDevice(target, deviceFormat, cfg);
        }
        catch (Exception ex) when (cfg.Playback.ShareMode == ShareMode.Exclusive)
        {
            _log.Warn($"exclusive mode refused by '{target.Name}' ({ex.Message}); using shared mode");
            cfg.Playback.ShareMode = ShareMode.Shared;
            _playbackDevice = _engine.InitializePlaybackDevice(target, deviceFormat, cfg);
        }
        // One router is the device's source: it pulls each deck's post-EQ stereo
        // and composes master (ch1-2) + PFL cue (ch3-4). Decks are NOT added to
        // the mixer directly (that would sum them to stereo and double-process).
        _router = _cueRouterFactory.Create(_engine, deviceFormat, _decks, _masterCueActive, _masterTap);
        _playbackDevice.MasterMixer.AddComponent(_router);
        _playbackDevice.Start();
        _running = true;
        var started = _router;
        _timingReporter.Start(() => started.GetTimingSummary());
        _log.Info(_startedLine.DeviceStarted(target.Name, reportedChannels, channels, cfg.PeriodSizeInMilliseconds, cfg.Periods));
        if (haveController)
        {
            var reading = _layoutCheck.Check(target.Name, channels);
            if (reading.Endpoint is not null) _log.Info(reading.Describe());
            MapControllerChannels();
        }

        if (!haveController)
        {
            string why = masterSpeakerName is null || masterSpeakerName == target.Name
                ? "no controller connected"
                : $"no controller connected and '{masterSpeakerName}' not found, so the default device";
            return new MasterRoute(target.Name, "opened directly: " + why);
        }
        if (masterSpeakerName is null)
            return new MasterRoute(target.Name, "on the controller: no separate speaker chosen");
        if (_controllerCard.Matches(masterSpeakerName))
            return new MasterRoute(target.Name, "on the controller: it was chosen");

        // Controller open + a distinct master speaker chosen → re-link master FL/FR
        // onto that speaker via PipeWire (best-effort; see PipeWireRouter).
        return ApplyPipeWireMasterRoute(target.Name, masterSpeakerName);
    }

    /// <summary>Links the controller stream's 4 channels 1:1 onto the sink's FL FR RL RR, so cue (ch3-4) never lands on master. Best-effort.</summary>
    private void MapControllerChannels()
    {
        var node = _pipeWireRouter.FindControllerSink(_controllerCard);
        if (node is null) { _log.Warn("channel map: controller sink not found via pactl"); return; }
        if (!_pipeWireRouter.MapStreamChannels(node, out var mapLog)) _log.Error($"channel map failed, cue may leak onto master: {mapLog}");
    }

    /// <summary>Best-effort: finds the controller's and the chosen speaker's PipeWire
    /// sink node names and asks PipeWireRouter to relink master FL/FR between
    /// them. Any failure leaves master on the controller and says why in the result —
    /// never throws, never blocks longer than PipeWireRouter's own port poll.</summary>
    private MasterRoute ApplyPipeWireMasterRoute(string controllerName, string masterSpeakerName)
    {
        if (!_pipeWireRouter.IsAvailable())
            return StayedOnController("pw-link not available (not on PipeWire?)");
        var controllerNode = _pipeWireRouter.FindControllerSink(_controllerCard);
        if (controllerNode is null)
            return StayedOnController("controller not found via pactl");
        var speaker = _pipeWireRouter.EnumerateSpeakerSinks(_controllerCard).FirstOrDefault(s => s.Desc == masterSpeakerName);
        if (speaker.Node is null)
            return StayedOnController($"'{masterSpeakerName}' not found among PipeWire sinks");
        if (!_pipeWireRouter.ApplyMasterRoute(controllerNode, speaker.Node, out var log))
            return StayedOnController($"route to '{masterSpeakerName}' failed: {log}");

        _routedControllerNode = controllerNode;
        return new MasterRoute(masterSpeakerName, $"routed to speakers: {log}");

        MasterRoute StayedOnController(string why) => new(controllerName, $"on the controller: {why}");
    }

    /// <summary>Stop, then <see cref="Start(string)"/> on <paramref name="masterSpeakerName"/>; returns its result.</summary>
    public MasterRoute SwitchDevice(string masterSpeakerName)
    {
        // Rebuild the graph so the new device's channel count (and therefore cue
        // availability) takes effect — a 2ch device has no ch3-4. Start() below
        // re-applies (or skips) the PipeWire master route as appropriate.
        Stop();
        return Start(masterSpeakerName);
    }

    /// <summary>MASTER CUE toggle — fold the master mix into the headphone cue
    /// (ch3-4) so you can monitor the speakers' output in your phones. Remembered
    /// here so it survives a device switch (passed to the fresh router's
    /// constructor in Start); also forwarded to the live router directly so a
    /// toggle takes effect immediately without waiting for a rebuild.</summary>
    public void SetMasterCue(bool on)
    {
        _masterCueActive = on;
        if (_router is not null) _router.MasterCueActive = on;
        _log.Info($"master cue {(on ? "ON" : "off")}");
    }

    /// <summary>Finds the controller's sound card among playback devices (matched by
    /// name — see <see cref="ControllerSoundCard"/> — not a fixed device name, since the
    /// node name embeds the unit's serial number). Returned DeviceInfo has a
    /// null Name if no controller is connected, matching the FirstOrDefault-on-struct
    /// pattern used by <see cref="Resolve"/> below.</summary>
    private DeviceInfo ResolveControllerCard(IReadOnlyList<DeviceInfo> devices)
        => devices.FirstOrDefault(d => _controllerCard.Matches(d.Name));

    /// <summary>The single place the SoundFlow device list is refreshed
    /// (<c>UpdateAudioDevicesInfo</c> mutates <c>PlaybackDevices</c>). Called once
    /// per <see cref="Start"/>; the resolvers below are pure lookups on its result.</summary>
    private IReadOnlyList<DeviceInfo> RefreshPlaybackDevices()
    {
        _engine.UpdateAudioDevicesInfo();
        return _engine.PlaybackDevices;
    }

    private DeviceInfo Resolve(IReadOnlyList<DeviceInfo> devices, string? deviceName)
    {
        if (deviceName is not null)
        {
            var match = devices.FirstOrDefault(d => d.Name == deviceName);
            if (match.Name is not null) return match;
            _log.Warn($"device '{deviceName}' not found; using default");
        }
        var def = devices.FirstOrDefault(d => d.IsDefault);
        if (def.Name is null)
            throw new InvalidOperationException("No playback devices found.");
        return def;
    }

    public void Stop()
    {
        // Undo any PipeWire master re-route before the device (and its ports)
        // go away, so a stale link isn't left dangling on the speaker sink.
        if (_routedControllerNode is not null)
        {
            _pipeWireRouter.ResetMasterRoute(_routedControllerNode, _controllerCard);
            _routedControllerNode = null;
        }
        _timingReporter.Stop();
        if (_playbackDevice is not null)
        {
            if (_router is not null) _playbackDevice.MasterMixer.RemoveComponent(_router);
            _playbackDevice.Dispose();
            _playbackDevice = null;
            _router = null;
        }
        _running = false;
    }

    public void Dispose()
    {
        Stop();
        _engine.Dispose();
    }
}
