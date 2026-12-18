namespace Sholto.Data;

/// <summary>A deck's output level as a meter shows it: the post-fader peak, linear (1.0 = full scale, may exceed it),
/// with a fall-off applied so it can be drawn directly. Published about 30 times a second, only while the value
/// changes; 0 once it has fallen silent. A plain event: nothing is replayed to a late subscriber.</summary>
public readonly record struct DeckLevelChanged(int Deck, double Level) : IEvent;
