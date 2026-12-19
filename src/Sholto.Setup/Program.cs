using Sholto.App.Setup;

namespace Sholto.Setup;

/// <summary>Entry point of sholto-setup. A stub until the command line and composition root land (plan Task 10).</summary>
public sealed class Program
{
    public static int Main(string[] args)
    {
        Console.Error.WriteLine("sholto-setup: not built yet");
        return SetupExitCodes.Usage;
    }
}
