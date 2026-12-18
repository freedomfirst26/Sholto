namespace Sholto.Data;

/// <summary>Halve (<see cref="Steps"/> = -1) or double (+1) the beat length of the selected beat effect (roll, echo or
/// trans). <see cref="Deck"/> -1 means the deck whose beat effect was used last, since the BEAT arrows are shared by both decks.</summary>
public readonly record struct ChangeBeatFxLength(int Deck, int Steps, Origin Origin) : ICommand;
