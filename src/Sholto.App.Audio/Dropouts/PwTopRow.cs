namespace Sholto.App.Audio.Dropouts;

/// <summary>One node's line in <c>pw-top -b</c>.</summary>
/// <param name="Id">PipeWire's object id.</param>
/// <param name="Name">The node name.</param>
/// <param name="Errors">The ERR column: xruns counted since the node started.</param>
/// <param name="IsFollower">The name has a "+" in front: the node runs in the graph of the driver row above it.</param>
public sealed record PwTopRow(int Id, string Name, int Errors, bool IsFollower);
