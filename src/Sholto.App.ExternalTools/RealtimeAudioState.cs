namespace Sholto.App.ExternalTools;

/// <summary>Whether PipeWire's audio threads run with a real-time scheduling policy.</summary>
public enum RealtimeAudioState
{
    /// <summary>No PipeWire to judge (not Linux, or it is not running as this user): nothing is reported.</summary>
    NotApplicable,

    /// <summary>PipeWire's data-loop threads run SCHED_FIFO or SCHED_RR.</summary>
    Realtime,

    /// <summary>PipeWire's data-loop threads run at normal priority, so sound can drop out under load.</summary>
    NotRealtime,
}
