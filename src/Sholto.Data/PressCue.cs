namespace Sholto.Data;

/// <summary>The deck's transport CUE button went down or up. Paused away from the cue point it sets the cue
/// point at the playhead; paused on it, it plays while held and returns to it at release; playing, it jumps
/// back to the cue point and pauses.</summary>
public readonly record struct PressCue(int Deck, bool Pressed, Origin Origin) : ICommand;
