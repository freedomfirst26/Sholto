using Sholto.App.Decks;
using Sholto.App.Library.Markers;

namespace Sholto.App.Tests;

/// <summary>A cue point that does nothing, for tests of something else.</summary>
internal sealed class NullDeckCuePoint : IDeckCuePoint
{
    public void Attach(ICuePointStore store) { }
    public void Press(int deck, bool pressed) { }
    public bool LatchPreview(int deck) => false;
}
