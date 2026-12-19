namespace Sholto.Interface.Bench.Scenario;

public sealed class Scenario
{
    public IReadOnlyList<ScenarioAction> Actions { get; init; } = [];

    /// <summary>ui host: the performance clock (magnet, jog recency) follows deck time: it starts at a fixed
    /// instant and moves only on "wait", by exactly the span the decks move. Off (the default), it reads wall
    /// time, so a frame that takes half a second to render ages the magnet's lock check by half a second while
    /// the decks move by one wait step. Frame-by-frame captures want it on.</summary>
    public bool DeckClock { get; init; }
}
