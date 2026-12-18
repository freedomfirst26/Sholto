namespace Sholto.Data;

/// <summary>Trans (beat gate) on a deck: gating the sound in time with the beat while <see cref="Pressed"/>, open again when it goes false.</summary>
public readonly record struct HoldTrans(int Deck, bool Pressed, Origin Origin) : ICommand;
