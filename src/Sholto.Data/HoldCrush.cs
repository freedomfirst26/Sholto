namespace Sholto.Data;

/// <summary>Bitcrusher on a deck: engaged while <see cref="Pressed"/>, released when it goes false.</summary>
public readonly record struct HoldCrush(int Deck, bool Pressed, Origin Origin) : ICommand;
