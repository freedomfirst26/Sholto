namespace Sholto.App.Audio.Dropouts;

/// <summary>Sholto's playback stream in the PipeWire graph.</summary>
/// <param name="Id">The node id (the ID column of pw-top).</param>
/// <param name="TargetSink">The name of the node it plays to (the stream's target.object), or null when it follows the default.</param>
public sealed record OwnStream(int Id, string? TargetSink);
