namespace Sholto.App.Analysis.Scheduling;

/// <summary>Does nothing: Windows and any platform without the Linux scheduling calls.</summary>
public sealed class NullThreadScheduling : IThreadScheduling
{
    public int CurrentThreadId() => 0;
    public void NameCurrentThread(string name) { }
    public bool SetCurrentThreadIdle() => false;
    public bool SetRtTimeLimit(long microseconds) => false;
}
