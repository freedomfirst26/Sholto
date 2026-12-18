using System.Globalization;
using Sholto.StemWorker.Separation;

namespace Sholto.StemWorker.Cli;

/// <summary>Prints tqdm-shaped lines (<c> 40%|####      | 10/25</c>) on stderr, the shape the app's progress parser reads.</summary>
public sealed class ConsoleSeparationProgress : ISeparationProgress
{
    public void Report(int segmentsDone, int segmentsTotal)
    {
        int percent = segmentsTotal == 0 ? 100 : segmentsDone * 100 / segmentsTotal;
        int filled = percent / 5;
        Console.Error.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"{percent,3}%|{new string('#', filled)}{new string(' ', 20 - filled)}| {segmentsDone}/{segmentsTotal}"));
    }
}
