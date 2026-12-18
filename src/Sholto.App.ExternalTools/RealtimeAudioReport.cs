namespace Sholto.App.ExternalTools;

/// <summary>What the real-time audio probe found.</summary>
/// <param name="State">Whether PipeWire's data-loop threads are real-time.</param>
/// <param name="FixCommand">For <see cref="RealtimeAudioState.NotRealtime"/>, the exact command that fixes it,
/// or null when none applies (the user is already in the group and only needs to log out and in).</param>
public sealed record RealtimeAudioReport(RealtimeAudioState State, string? FixCommand = null);
