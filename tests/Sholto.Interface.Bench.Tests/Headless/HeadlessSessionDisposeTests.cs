using System.Text.Json;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Scenario;

namespace Sholto.Interface.Bench.Tests.Headless;

/// <summary>A <see cref="HeadlessSession"/> owns its decks: disposing it unloads both, closing the loaded
/// track's streaming source file. Probed with <see cref="FileShare.None"/>, which .NET on Linux backs with
/// an exclusive flock, so a still-open deck stream makes the probe throw there as well as on Windows.</summary>
public sealed class HeadlessSessionDisposeTests : IDisposable
{
    private readonly string _wav = Path.Combine(Path.GetTempPath(), $"dispose-{Guid.NewGuid():N}.wav");

    public HeadlessSessionDisposeTests() => new ToneFixture(440, 2).WriteWav(_wav);

    public void Dispose() => File.Delete(_wav);

    private IHeadlessHostFactory NewFactory() => new HeadlessTestHostFactory().Create();

    private HeadlessSession RunLoadScenario() =>
        NewFactory().Create().RunScenario(new ScenarioFactory().Create(
            "{ \"actions\": [ { \"action\": \"load\", \"deck\": 1, \"track\": " + JsonSerializer.Serialize(_wav) + ", \"value\": 1.0 }, " +
            "{ \"action\": \"wait\", \"seconds\": 0.2 } ] }"));

    private void OpenExclusive()
    {
        using var probe = File.Open(_wav, FileMode.Open, FileAccess.Read, FileShare.None);
    }

    /// <summary>After a dispose the deck's own stream is closed, but the track's background analysis (which decodes the
    /// file for a moment, longer now that the beat tracker runs) may still be reading it; the file is free as soon as that
    /// ends, so wait for it rather than race it. A deck stream that was never closed would hold it for the full wait.</summary>
    private void OpenExclusiveOnceAnalysisLetsGo()
    {
        var deadline = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < deadline)
        {
            try { OpenExclusive(); return; }
            catch (IOException) { Thread.Sleep(50); }
        }
        OpenExclusive();
    }

    [Fact]
    public void Undisposed_session_holds_the_loaded_track_open()
    {
        using var session = RunLoadScenario();

        Assert.ThrowsAny<IOException>(OpenExclusive);
    }

    [Fact]
    public void Dispose_closes_the_loaded_track()
    {
        var session = RunLoadScenario();

        session.Dispose();

        OpenExclusiveOnceAnalysisLetsGo();
    }

    [Fact]
    public void A_second_dispose_is_harmless()
    {
        var session = RunLoadScenario();

        session.Dispose();
        session.Dispose();

        OpenExclusiveOnceAnalysisLetsGo();
    }
}
