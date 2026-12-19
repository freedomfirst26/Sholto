namespace Sholto.Data;

/// <summary>How close the audio callback has come to its deadline since the output device opened: the system report asks this
/// when it is opened. Answered with <see cref="AudioTimingReading.Available"/> false when no device is open or timing is off.</summary>
public readonly record struct GetAudioTiming : IQuery<AudioTimingReading>;
