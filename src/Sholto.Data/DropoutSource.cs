namespace Sholto.Data;

/// <summary>What noticed an audio dropout (a tear, a crackle). More than one can have seen the same one.</summary>
[Flags]
public enum DropoutSource
{
    None = 0,

    /// <summary>Sholto's own audio callback arrived much later than its buffer length after the one before.</summary>
    LateCallback = 1,

    /// <summary>PipeWire counted an xrun (a missed cycle) on Sholto's own stream.</summary>
    StreamXrun = 2,

    /// <summary>PipeWire counted an xrun on the device Sholto plays to, or on the driver of its graph.</summary>
    SinkXrun = 4,
}
