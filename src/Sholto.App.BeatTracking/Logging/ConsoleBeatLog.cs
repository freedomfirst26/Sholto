namespace Sholto.App.BeatTracking.Logging;

public sealed class ConsoleBeatLog : IBeatLog
{
    public void Info(string message) => Console.Error.WriteLine("beats: " + message);
}
