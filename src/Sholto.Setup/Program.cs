using System.Text;
using Sholto.Setup.Cli;

namespace Sholto.Setup;

/// <summary>Entry point of sholto-setup: UTF-8 output (the ✓ · ✗ glyphs), Ctrl+C cancels the running step (downloads
/// and staging clean up), then the command line runs.</summary>
public sealed class Program
{
    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        using var cancel = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cancel.Cancel();
        };

        try
        {
            return await new SetupCliFactory().Create().RunAsync(args, cancel.Token);
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        {
            await Console.Error.WriteLineAsync("sholto-setup: cancelled");
            return App.Setup.SetupExitCodes.Failed;
        }
    }
}
