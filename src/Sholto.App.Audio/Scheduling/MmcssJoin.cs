namespace Sholto.App.Audio.Scheduling;

/// <summary>The outcome of asking MMCSS to take the calling thread into a task: whether it joined, the task index Windows
/// gave it, and the Win32 error when it did not (<c>-1</c> when avrt.dll could not be reached at all).</summary>
public readonly record struct MmcssJoin(bool Joined, uint TaskIndex, int Error);
