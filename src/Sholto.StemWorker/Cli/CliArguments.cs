using Sholto.StemWorker.Inference;

namespace Sholto.StemWorker.Cli;

/// <summary>The parsed command line. <see cref="Input"/> and <see cref="OutDirectory"/> are null only for the probe modes.</summary>
public sealed record CliArguments(
    StemDevicePreference Device, string? OutDirectory, string FileNameTemplate, string? Input,
    bool ProbeDevice, bool ProbeWeights, bool SelfTest, bool Timings, int? ShiftOffset, int? Threads);
