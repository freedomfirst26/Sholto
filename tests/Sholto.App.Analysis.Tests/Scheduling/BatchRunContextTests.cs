using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.Analysis.Tests.Scheduling;

public class BatchRunContextTests
{
    [Fact]
    public async Task Marks_the_flow_and_the_tasks_it_starts_until_disposed()
    {
        var context = new BatchRunContext();
        Assert.False(context.InBatch);
        Task<bool> inner;
        using (context.Enter())
        {
            Assert.True(context.InBatch);
            inner = Task.Run(() => context.InBatch);
        }
        Assert.True(await inner);
        Assert.False(context.InBatch);
    }

    [Fact]
    public async Task A_flow_started_outside_is_not_marked()
    {
        var context = new BatchRunContext();
        using (context.Enter()) { }
        Assert.False(await Task.Run(() => context.InBatch));
    }
}
