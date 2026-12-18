using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Stems;
using Xunit;

namespace Sholto.App.Audio.Tests;

/// <summary>A scratch or backspin overrides an active loop's wrap while it lasts, then normal play resumes with the loop
/// still active when the playhead is still inside it. 120 BPM, a beat every 24000 frames, playhead on the beat at 1 s.</summary>
public class LoopWrapSuspendTests
{
    private const int Rate = 48000;
    private readonly StemMixDataProvider _stems = new(new StemSamples([], [], [], []), Rate, Options.Create(new LoopOptions()));
    private long _positionFrames = Rate;

    private DeckLooping MakeWithFourBeatLoop()
    {
        var analysis = new TrackAnalysis();
        var beats = Enumerable.Range(0, 80).Select(i => i * 0.5).ToArray();
        analysis.Set(new BasicAnalysis(null!, 120, beats, beats.Where((_, i) => i % 4 == 0).ToArray()));
        var looping = new DeckLooping(() => _stems, () => analysis, () => _positionFrames, () => 40L * Rate,
            Options.Create(new LoopOptions()), new RecordingLogFactory().Create("Deck"));
        looping.EnableBeatLoop(1);
        Assert.NotNull(looping.ActiveLoop);
        return looping;
    }

    [Fact]
    public void While_scratching_the_provider_does_not_wrap_but_the_loop_stays_active()
    {
        var looping = MakeWithFourBeatLoop();

        looping.SetWrapSuspended(true);

        Assert.Null(_stems.ActiveLoop);
        Assert.NotNull(looping.ActiveLoop);
    }

    [Fact]
    public void Releasing_inside_the_loop_resumes_the_wrap()
    {
        var looping = MakeWithFourBeatLoop();
        var loop = looping.ActiveLoop;
        looping.SetWrapSuspended(true);
        _positionFrames = Rate + 24000; // one beat further in, still inside the 4-beat loop

        looping.SetWrapSuspended(false);

        Assert.Equal(loop, _stems.ActiveLoop);
        Assert.Equal(loop, looping.ActiveLoop);
    }

    [Fact]
    public void Releasing_outside_the_loop_exits_it_instead_of_yanking_playback_back()
    {
        var looping = MakeWithFourBeatLoop();
        looping.SetWrapSuspended(true);
        _positionFrames = 30L * Rate;

        looping.SetWrapSuspended(false);

        Assert.Null(looping.ActiveLoop);
        Assert.Null(_stems.ActiveLoop);
    }

    [Fact]
    public void Suspending_with_no_loop_does_nothing()
    {
        var looping = new DeckLooping(() => _stems, () => new TrackAnalysis(), () => _positionFrames, () => 40L * Rate,
            Options.Create(new LoopOptions()), new RecordingLogFactory().Create("Deck"));

        looping.SetWrapSuspended(true);
        looping.SetWrapSuspended(false);

        Assert.Null(looping.ActiveLoop);
    }
}
