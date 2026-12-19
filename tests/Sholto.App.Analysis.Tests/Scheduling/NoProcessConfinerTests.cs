using System.Diagnostics;
using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.Analysis.Tests.Scheduling;

public class NoProcessConfinerTests
{
    [Fact]
    public void Confine_leaves_the_process_alone()
    {
        using var self = Process.GetCurrentProcess();
        var before = self.PriorityClass;
        using (new NoProcessConfiner().Confine(self)) { }
        Assert.Equal(before, self.PriorityClass);
    }
}
