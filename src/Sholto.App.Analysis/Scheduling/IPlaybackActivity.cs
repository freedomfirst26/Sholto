namespace Sholto.App.Analysis.Scheduling;

/// <summary>Whether any deck is playing. Background analysis reads it to stand aside while music is on.</summary>
public interface IPlaybackActivity
{
    bool IsPlaying { get; }

    /// <summary>Raised (on the thread that changed it) when "any deck playing" flips; the argument is the new value.</summary>
    event Action<bool>? Changed;

    /// <summary>Completes at once when no deck is playing, otherwise when the last playing deck stops.</summary>
    Task WaitUntilIdleAsync(CancellationToken ct = default);
}
