using Microsoft.Extensions.Options;

namespace Sholto.App.Analysis.Scheduling;

/// <summary>What a whole-library analysis needs to be polite: idle threads for its in-process work, whether a deck is playing,
/// the mark that tells its tool processes apart from a deck's own, and whether it should pause for playback at all.</summary>
public sealed class BatchScheduling(
    IBackgroundWork work,
    IPlaybackActivity playback,
    IBatchRunContext context,
    IOptions<BackgroundWorkOptions> options)
{
    public IBackgroundWork Work { get; } = work;
    public IPlaybackActivity Playback { get; } = playback;
    public IBatchRunContext Context { get; } = context;
    public bool PauseWhilePlaying { get; } = options.Value is { Enabled: true, PauseBatchWhilePlaying: true };
}
