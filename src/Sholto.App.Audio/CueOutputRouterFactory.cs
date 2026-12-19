using System.Diagnostics;
using Microsoft.Extensions.Options;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Scheduling;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio;

/// <summary>Default <see cref="ICueOutputRouterFactory"/>. Reads the callback-timing options once; each router gets its own fresh
/// timing recorder (none when timing is off). The two overloads without a tap (the offline renders) give the router a
/// <see cref="NullMasterTap"/>. Routers it builds announce their audio thread to <paramref name="promoter"/> (none in the offline renders).</summary>
public sealed class CueOutputRouterFactory(IOptions<AudioTimingOptions> timing, IAudioThreadPromoter? promoter = null) : ICueOutputRouterFactory
{
    private readonly AudioTimingOptions _timing = timing.Value;
    private readonly IAudioThreadPromoter? _promoter = promoter;
    private readonly IMasterTap _noTap = new NullMasterTap();

    CueOutputRouter ICueOutputRouterFactory.Create(SfEngine engine, AudioFormat format, IReadOnlyList<IMixSource> decks) =>
        new(engine, format, decks, Recorder(format), _noTap, false, null);

    CueOutputRouter ICueOutputRouterFactory.Create(SfEngine engine, AudioFormat format, IReadOnlyList<IMixSource> decks, bool masterCueActive) =>
        new(engine, format, decks, Recorder(format), _noTap, masterCueActive, null);

    CueOutputRouter ICueOutputRouterFactory.Create(SfEngine engine, AudioFormat format, IReadOnlyList<IMixSource> decks, bool masterCueActive,
        IMasterTap masterTap) =>
        new(engine, format, decks, Recorder(format), masterTap, masterCueActive, _promoter);

    private ICallbackTimingRecorder? Recorder(AudioFormat format) =>
        !_timing.Enabled
            ? null
            : new CallbackTimingRecorder(
                new CallbackTimingHistogram(_timing.BucketWidthMs, _timing.CallbackBucketCount),
                new CallbackTimingHistogram(_timing.BucketWidthMs, _timing.GapBucketCount),
                format.SampleRate, Stopwatch.Frequency, _timing.LateGapBufferMultiple);
}
