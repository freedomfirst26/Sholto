using Sholto.App.Library.Markers;

namespace Sholto.App.Decks;

/// <summary>The transport CUE button of each deck, as Rekordbox does it: the cue point is set, returned to and
/// previewed from, kept per track, and the button's light and the waveform marker follow it. Publishes
/// <c>DeckCuePointChanged</c> and <c>DeckCueLightChanged</c>. Until <see cref="Attach"/> the cue point lives in memory only.</summary>
public interface IDeckCuePoint
{
    /// <summary>The database is up: from now on a track that finishes loading gets its saved cue point, and a set one is saved.</summary>
    void Attach(ICuePointStore store);

    /// <summary>CUE went down or up. Down while paused away from the cue point sets it at the playhead (snapped to the
    /// beat when quantize is on); down while paused on it plays from it until release, which pauses back on it (unless
    /// <see cref="LatchPreview"/> took the preview over); down while playing jumps to it and pauses. Nothing happens with no track loaded.</summary>
    void Press(int deck, bool pressed);

    /// <summary>PLAY was pressed on the deck. While a CUE preview is in progress this ends the preview without stopping it:
    /// the deck keeps playing and CUE's release no longer pauses. Returns true when it did, so PLAY does nothing else.</summary>
    bool LatchPreview(int deck);
}
