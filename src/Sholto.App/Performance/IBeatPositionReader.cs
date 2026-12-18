using Sholto.App.Decks;

namespace Sholto.App.Performance;

/// <summary>Reads where a deck's playhead is on its beat grid, from the same arrays the magnet snaps on and the waveform draws.</summary>
public interface IBeatPositionReader
{
    BeatPosition Read(IDeckSession deck);
}
