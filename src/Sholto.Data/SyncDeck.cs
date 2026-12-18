namespace Sholto.Data;

/// <summary>BEAT SYNC: match <see cref="Deck"/>'s tempo to the other deck and phase-align its beat grid to it.</summary>
public readonly record struct SyncDeck(int Deck, Origin Origin) : ICommand;
