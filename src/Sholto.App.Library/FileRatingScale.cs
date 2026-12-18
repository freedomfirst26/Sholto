namespace Sholto.App.Library;

/// <inheritdoc cref="IFileRatingScale"/>
public sealed class FileRatingScale : IFileRatingScale
{
    public int StarsFromPopm(int popm) => Math.Clamp(popm, 0, 255) switch
    {
        0 => 0,
        < 32 => 1,
        < 96 => 2,
        < 160 => 3,
        < 224 => 4,
        _ => 5,
    };

    public int StarsFromPopularity(float? popularity) =>
        popularity is { } p && !float.IsNaN(p) && p > 0
            ? StarsFromPopm((int)Math.Round(Math.Min(p, 1f) * 255))
            : 0;
}
