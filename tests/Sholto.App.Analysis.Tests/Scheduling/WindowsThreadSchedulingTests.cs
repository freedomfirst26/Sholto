using Sholto.App.Analysis.Scheduling;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Analysis.Tests.Scheduling;

public class WindowsThreadSchedulingTests
{
    [Fact]
    public void Rt_time_limit_is_not_a_Windows_concept()
        => Assert.False(new WindowsThreadScheduling().SetRtTimeLimit(200_000));

    [WindowsOnlyFact("kernel32")]
    public void Thread_ids_are_native_and_per_thread()
    {
        var scheduling = new WindowsThreadScheduling();
        var first = scheduling.CurrentThreadId();
        var again = scheduling.CurrentThreadId();
        var other = 0;
        var thread = new Thread(() => other = scheduling.CurrentThreadId());
        thread.Start();
        thread.Join();

        Assert.True(first > 0);
        Assert.Equal(first, again);
        Assert.True(other > 0);
        Assert.NotEqual(first, other);
    }

    [WindowsOnlyFact("kernel32")]
    public void A_thread_goes_idle_and_stays_idle_when_asked_again()
    {
        var scheduling = new WindowsThreadScheduling();
        var first = false;
        var second = false;
        var thread = new Thread(() =>
        {
            first = scheduling.SetCurrentThreadIdle();
            second = scheduling.SetCurrentThreadIdle();
        });
        thread.Start();
        thread.Join();

        Assert.True(first);
        Assert.True(second);
    }

    [WindowsOnlyFact("kernel32")]
    public void Naming_the_thread_does_not_throw()
    {
        var scheduling = new WindowsThreadScheduling();
        Exception? caught = null;
        var thread = new Thread(() => caught = Record.Exception(() => scheduling.NameCurrentThread("sholto-analysis")));
        thread.Start();
        thread.Join();

        Assert.Null(caught);
    }
}
