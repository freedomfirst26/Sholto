using Microsoft.Extensions.Options;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Scheduling;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio;

/// <summary>Default <see cref="ICueOutputRouterFactory"/>. Reads the callback-timing switch once. The two overloads
/// without a tap (the offline renders) give the router a <see cref="NullMasterTap"/>. Routers it builds announce their audio
/// thread to <paramref name="promoter"/> (none in the offline renders).</summary>
public sealed class CueOutputRouterFactory(IOptions<AudioTimingOptions> timing, IAudioThreadPromoter? promoter = null) : ICueOutputRouterFactory
{
    private readonly bool _timingEnabled = timing.Value.Enabled;
    private readonly double _lateGap = timing.Value.LateGapBufferMultiple;
    private readonly IAudioThreadPromoter? _promoter = promoter;
    private readonly IMasterTap _noTap = new NullMasterTap();

    CueOutputRouter ICueOutputRouterFactory.Create(SfEngine engine, AudioFormat format, IReadOnlyList<IMixSource> decks) =>
        new(engine, format, decks, _timingEnabled, _noTap, false, null, _lateGap);

    CueOutputRouter ICueOutputRouterFactory.Create(SfEngine engine, AudioFormat format, IReadOnlyList<IMixSource> decks, bool masterCueActive) =>
        new(engine, format, decks, _timingEnabled, _noTap, masterCueActive, null, _lateGap);

    CueOutputRouter ICueOutputRouterFactory.Create(SfEngine engine, AudioFormat format, IReadOnlyList<IMixSource> decks, bool masterCueActive,
        IMasterTap masterTap) =>
        new(engine, format, decks, _timingEnabled, masterTap, masterCueActive, _promoter, _lateGap);
}
