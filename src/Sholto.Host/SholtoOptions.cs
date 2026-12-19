using Sholto.App.Audio;
using Sholto.App.Audio.Dropouts;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Scheduling;
using Sholto.App.Analysis.Scheduling;
using Sholto.App;
using Sholto.App.Decks;
using Sholto.App.VocalClash;
using Sholto.App.SystemResources;
using Microsoft.Extensions.Options;
using Sholto.App.ExternalTools;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.BeatTracking;
using Sholto.App.Analysis.Analyzers.Complement;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.Interface.Controller.Mappings;
using Sholto.Interface.Controller.WinMm;
using Sholto.Interface.MainUI.Controls.WaveformStyles;

using Sholto.Interface.MainUI;
using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Data;

namespace Sholto.Host;

/// <summary>One place that holds the app's configured options objects, so every
/// composition root — the real <c>App</c> and <c>tools/Sholto.Interface.Bench</c>'s
/// composers — constructs the same defaults instead of each declaring its own
/// <c>new XOptions()</c>.
///
/// <para>Bench already references <c>Sholto.Interface.MainUI</c>, which already references
/// <c>Sholto.Interface.Controller.Mappings</c>, so all options types here are visible
/// from Bench today: no new project is needed to construct one there. The one
/// condition that would change that: if <c>Sholto.App.Audio</c> or <c>Sholto.Interface.Controller</c> ever needed to READ configured
/// values, they could not reference <c>Sholto.Interface.MainUI</c> without inverting the
/// onion. Not true today.</para></summary>
public sealed class SholtoOptions
{
    public IOptions<FeatureOptions> Feature { get; }
    public IOptions<ControllerMappingsOptions> Controllers { get; }
    public IOptions<ScratchOptions> Scratch { get; }
    public IOptions<MagnetismOptions> Magnetism { get; }

    /// <summary>Thresholds of the vocal-clash warning.</summary>
    public IOptions<VocalClashOptions> VocalClash { get; }
    public IOptions<GlanceOptions> Glance { get; }
    public IOptions<WaveformBandOptions> WaveformBands { get; }
    public IOptions<WaveformDetailOptions> WaveformDetail { get; }
    public IOptions<KeyAnalysisOptions> KeyAnalysis { get; }

    /// <summary>How the beat tempo and phase are fitted to a tracker's detected beats.</summary>
    public IOptions<BeatFitOptions> BeatFit { get; }

    /// <summary>The thresholds of the grid health verdict.</summary>
    public IOptions<GridHealthOptions> GridHealth { get; }
    public IOptions<RenderingOptions> Rendering { get; }
    public IOptions<LoadOptions> Load { get; }
    public IOptions<HotCueOptions> HotCue { get; }
    public IOptions<BeatJumpOptions> BeatJump { get; }
    public IOptions<GlanceViewOptions> GlanceView { get; }
    public IOptions<DeckViewOptions> DeckView { get; }
    public IOptions<WaveformStyleOptions> WaveformStyle { get; }
    public IOptions<StemSeparationOptions> StemSeparation { get; }

    /// <summary>The built-in beat tracker: model file, threads, concurrent runs.</summary>
    public IOptions<BeatTrackerOptions> BeatTracker { get; }
    public IOptions<LoopOptions> Loop { get; }
    public IOptions<AudioTimingOptions> AudioTiming { get; }

    /// <summary>Idle-priority analysis: threads, tool wrappers, pausing while a deck plays.</summary>
    public IOptions<BackgroundWorkOptions> BackgroundWork { get; }

    /// <summary>How the audio callback thread is promoted.</summary>
    public IOptions<AudioPriorityOptions> AudioPriority { get; }

    /// <summary>The output device's period and period count.</summary>
    public IOptions<AudioOutputOptions> AudioOutput { get; }
    public IOptions<AnalysisFolderOptions> AnalysisFolder { get; }
    public IOptions<FoldersPanelOptions> FoldersPanel { get; }
    public IOptions<WinMmMidiOptions> WinMmMidi { get; }
    public IOptions<ComplementOptions> Complement { get; }
    public IOptions<MixRecordingOptions> MixRecording { get; }
    public IOptions<VarispeedOptions> Varispeed { get; }
    public IOptions<ResourceOptions> Resources { get; }

    /// <summary>How audio dropouts are detected and merged.</summary>
    public IOptions<DropoutOptions> Dropouts { get; }

    /// <summary>How the top-bar dropout indicator and the waveform ticks behave.</summary>
    public IOptions<DropoutDisplayOptions> DropoutDisplay { get; }

    /// <summary>How the tour's amber ring pulses and fades.</summary>
    public IOptions<GuideOptions> Guide { get; }

    /// <summary>Whether the tour is offered at first start, and how long a done try step shows its check.</summary>
    public IOptions<TutorialOptions> Tutorial { get; }

    /// <summary>The app's configured options, at their defaults. Each composition
    /// root (Program, Bench's composers) builds one instance and hands it down. An
    /// environment override is reported through <paramref name="logs"/>.</summary>
    public SholtoOptions(ILogFactory logs)
    {
        Feature = Options.Create(new FeatureOptions());
        Controllers = Options.Create(new ControllerMappingsOptions());
        // The one place the SHOLTO_SCRATCH_LOG and SHOLTO_AUDIO_TIMING environment switches are read.
        Scratch = Options.Create(new ScratchOptionsFactory(Environment.GetEnvironmentVariable).Create());
        Magnetism = Options.Create(new MagnetismOptions());
        VocalClash = Options.Create(new VocalClashOptions());
        Glance = Options.Create(new GlanceOptions());
        WaveformBands = Options.Create(new WaveformBandOptions());
        WaveformDetail = Options.Create(new WaveformDetailOptions());
        KeyAnalysis = Options.Create(new KeyAnalysisOptions());
        BeatFit = Options.Create(new BeatFitOptions());
        GridHealth = Options.Create(new GridHealthOptions());
        Rendering = Options.Create(new RenderingOptions());
        Load = Options.Create(new LoadOptions());
        HotCue = Options.Create(new HotCueOptions());
        BeatJump = Options.Create(new BeatJumpOptions());
        // One tempo for "no analysed BPM": the platter's and the LOAD TO slot's agree.
        GlanceView = Options.Create(new GlanceViewOptions
        {
            FallbackBpm = Scratch.Value.FallbackBpm,
            KeyboardShortcutsEnabled = Glance.Value.KeyboardShortcutsEnabled,
        });
        DeckView = Options.Create(new DeckViewOptions());
        WaveformStyle = Options.Create(new WaveformStyleOptions());
        StemSeparation = Options.Create(new StemSeparationOptions());
        BeatTracker = Options.Create(new BeatTrackerOptions());
        // The one place the SHOLTO_LOOP_* environment overrides are read.
        Loop = Options.Create(new LoopOptionsFactory(Environment.GetEnvironmentVariable, logs).Create());
        AudioTiming = Options.Create(new AudioTimingOptionsFactory(Environment.GetEnvironmentVariable).Create());
        // The one place SHOLTO_BACKGROUND_PRIORITY, SHOLTO_AUDIO_PRIORITY, SHOLTO_AUDIO_PERIOD_MS and SHOLTO_AUDIO_SHARE_MODE are read.
        BackgroundWork = Options.Create(new BackgroundWorkOptionsFactory(Environment.GetEnvironmentVariable).Create());
        AudioPriority = Options.Create(new AudioPriorityOptionsFactory(Environment.GetEnvironmentVariable).Create());
        AudioOutput = Options.Create(new AudioOutputOptionsFactory(Environment.GetEnvironmentVariable, OperatingSystem.IsWindows()).Create());
        AnalysisFolder = Options.Create(new AnalysisFolderOptions());
        FoldersPanel = Options.Create(new FoldersPanelOptions());
        WinMmMidi = Options.Create(new WinMmMidiOptions());
        Complement = Options.Create(new ComplementOptions());
        MixRecording = Options.Create(new MixRecordingOptions());
        Varispeed = Options.Create(new VarispeedOptions());
        Resources = Options.Create(new ResourceOptions());
        Dropouts = Options.Create(new DropoutOptions());
        DropoutDisplay = Options.Create(new DropoutDisplayOptions());
        Guide = Options.Create(new GuideOptions());
        Tutorial = Options.Create(new TutorialOptions());
    }
}
