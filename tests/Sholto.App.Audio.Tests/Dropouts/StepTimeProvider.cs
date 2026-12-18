namespace Sholto.App.Audio.Tests.Dropouts;

/// <summary>A clock a test moves by hand.</summary>
internal sealed class StepTimeProvider : TimeProvider
{
    private DateTimeOffset _now = new(2026, 12, 16, 21, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public void Advance(TimeSpan by) => _now += by;
}
