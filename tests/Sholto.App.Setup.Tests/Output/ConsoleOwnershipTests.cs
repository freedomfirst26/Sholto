using System.Runtime.Versioning;
using Sholto.App.Setup.Output;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Setup.Tests.Output;

public class ConsoleOwnershipTests
{
    [WindowsOnlyFact("Calls kernel32's GetConsoleProcessList")]
    [SupportedOSPlatform("windows")]
    public void It_answers_without_throwing()
    {
        var exception = Record.Exception(() => new WindowsConsoleOwnership().OwnsConsole());

        Assert.Null(exception);
    }

    [Fact]
    public void Linux_never_owns_the_console() => Assert.False(new NullConsoleOwnership().OwnsConsole());
}
