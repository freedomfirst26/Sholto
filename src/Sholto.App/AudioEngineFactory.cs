using Microsoft.Extensions.Options;
using Sholto.App.Audio;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Recording;
using SoundFlow.Structs;
using Sholto.Data;

namespace Sholto.App;

/// <summary>Constructs the <see cref="AudioEngine"/>; the arguments are passed through
/// unchanged, plus the cue-router factory and the mix recording's master tap it was composed with, the device
/// buffer options, the callback timing reporter and the controller channel-layout check.</summary>
public sealed class AudioEngineFactory(
    ICueOutputRouterFactory cueRouterFactory,
    ILogFactory logs,
    IMasterTap masterTap,
    IOptions<AudioOutputOptions> output,
    IAudioTimingReporter timingReporter,
    IChannelLayoutCheck layoutCheck) : IAudioEngineFactory
{
    private readonly ICueOutputRouterFactory _cueRouterFactory = cueRouterFactory;
    private readonly ILogFactory _logs = logs;
    private readonly IMasterTap _masterTap = masterTap;
    private readonly IOptions<AudioOutputOptions> _output = output;
    private readonly IAudioTimingReporter _timingReporter = timingReporter;
    private readonly IChannelLayoutCheck _layoutCheck = layoutCheck;

    public AudioEngine Create(IEnumerable<INeedsAudioEngine> engineDependents, IPipeWireRouter pipeWireRouter,
        IControllerSoundCard controllerCard, AudioFormat deckFormat, params IEngineDeck[] decks) =>
        new(engineDependents, pipeWireRouter, controllerCard, _cueRouterFactory, _masterTap, deckFormat, _output, _timingReporter, _layoutCheck, _logs.Create("AudioEngine"), decks);
}
