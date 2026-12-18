namespace Sholto.App;

/// <summary>The beat length of each deck's beat-synced effects (roll, echo, trans), and which of them the BEAT arrows steer.</summary>
public interface IBeatFxLengths
{
    /// <summary>Make <paramref name="effectId"/> the deck's selected beat effect (a pad press does this) and report its length.</summary>
    void Select(int deck, string effectId);

    /// <summary>Halve (-1) or double (+1) the selected beat effect's length, clamped to its supported range. Deck -1 is the
    /// deck whose beat effect was selected last. Reports the new length.</summary>
    void Step(int deck, int steps);
}
