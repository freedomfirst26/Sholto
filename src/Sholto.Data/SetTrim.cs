namespace Sholto.Data;

/// <summary>A deck's TRIM knob (the input gain ahead of the EQ), 0 to 1: 0 is silent, 0.5 is unity and the top is the most boost.</summary>
public readonly record struct SetTrim(int Deck, double Position, Origin Origin) : ICommand;
