using Sholto.Data;

namespace Sholto.App.Lifecycle;

/// <summary>An <see cref="ITutorialProgressStore"/> for hosts with no database (the harness, tests): it starts
/// not started and answers the last progress saved, for as long as it lives.</summary>
public sealed class MemoryTutorialProgressStore : ITutorialProgressStore
{
    private TutorialProgress _progress = new(TutorialStatus.NotStarted, null, []);

    public void Handle(in SaveTutorialProgress command) => _progress = command.Progress;

    public Task<TutorialProgress> Handle(in GetTutorialProgress query) => Task.FromResult(_progress);
}
