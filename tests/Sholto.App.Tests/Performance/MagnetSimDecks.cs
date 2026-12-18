using Sholto.App.Decks;

namespace Sholto.App.Tests;

internal sealed class MagnetSimDecks(IDeckSession deck1, IDeckSession deck2) : IDecks
{
    public IDeckSession Deck1 { get; } = deck1;
    public IDeckSession Deck2 { get; } = deck2;
    public IDeckSession DeckFor(int deck) => deck == 0 ? Deck1 : Deck2;
}
