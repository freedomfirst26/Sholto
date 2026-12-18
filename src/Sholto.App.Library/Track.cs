namespace Sholto.App.Library;

public sealed record Track(
    string FilePath,
    string Title,
    string Artist,
    TimeSpan Duration,
    string Genre = "",
    int Rating = 0
);
