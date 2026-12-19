namespace Sholto.Data;

/// <summary>Published once by the App when the folders question and the output-device question are both over,
/// answered or not (starting audio may even have failed). The UI waits for it before offering the first-run
/// tour, so the tour never opens on top of a startup question. State: a late subscriber is told it has
/// happened.</summary>
public readonly record struct StartupSettled() : IStateEvent
{
    public int Slot => 0;
}
