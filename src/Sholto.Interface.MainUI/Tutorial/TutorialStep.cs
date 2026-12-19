using Sholto.Interface.MainUI.Controls.Guide;

namespace Sholto.Interface.MainUI.Tutorial;

/// <summary>One card of the tour.</summary>
/// <param name="Id">Unique across the script, e.g. <c>search.fit</c>.</param>
/// <param name="ChapterId">The chapter it belongs to.</param>
/// <param name="TargetId">The <see cref="GuideTarget"/> id it points at; null for a centred card.</param>
/// <param name="TargetDeck">0 or 1 for a per-deck target, -1 for any.</param>
/// <param name="Side">Where the card prefers to sit.</param>
/// <param name="Title">The card's title.</param>
/// <param name="Body">The card's words.</param>
/// <param name="Keys">Keycaps shown on the card, written as the key reads (<c>Space</c>, <c>Shift+1</c>).</param>
/// <param name="Advance">What moves it on.</param>
/// <param name="AdvanceDeck">The deck the move must happen on, -1 for any.</param>
/// <param name="ControlId">A Faceplate control to light (and, with <see cref="TutorialAdvance.ControlPressed"/>, to
/// wait for); null for none.</param>
public sealed record TutorialStep(string Id, string ChapterId, string? TargetId, int TargetDeck, CalloutSide Side,
    string Title, string Body, IReadOnlyList<string> Keys, TutorialAdvance Advance, int AdvanceDeck, string? ControlId)
{
    /// <summary>A try step: it waits for the DJ's move rather than Next.</summary>
    public bool IsTry => Advance != TutorialAdvance.Next;
}
