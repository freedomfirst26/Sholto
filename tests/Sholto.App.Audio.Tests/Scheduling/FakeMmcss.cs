using Sholto.App.Audio.Scheduling;

namespace Sholto.App.Audio.Tests.Scheduling;

/// <summary>Records which task was asked for, how often, and from which managed thread; answers with a set result.</summary>
public sealed class FakeMmcss(MmcssJoin result) : IMmcss
{
    private readonly MmcssJoin _result = result;

    public string? Task { get; private set; }
    public int Calls { get; private set; }
    public int ThreadId { get; private set; }

    public MmcssJoin Join(string taskName)
    {
        Task = taskName;
        Calls++;
        ThreadId = Environment.CurrentManagedThreadId;
        return _result;
    }
}
