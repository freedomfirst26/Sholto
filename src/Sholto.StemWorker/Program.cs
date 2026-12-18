using Sholto.StemWorker.Cli;

namespace Sholto.StemWorker;

/// <summary>Entry point of sholto-stems: builds the worker's object graph once and hands it the command line.
/// <c>Main</c> is static because the runtime requires it.</summary>
public sealed class Program
{
    public static async Task<int> Main(string[] args)
    {
        using var cancel = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancel.Cancel(); };
        var cli = new StemWorkerCliFactory().Create();
        return await cli.RunAsync(args, cancel.Token);
    }
}
