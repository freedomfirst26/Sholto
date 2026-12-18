namespace Sholto.App.Library;

/// <summary>Turns the rating a music file carries into 0 to 5 stars.</summary>
public interface IFileRatingScale
{
    /// <summary>Stars for an ID3 POPM byte (0 to 255), the Windows Media way: 0 unrated, 1-31 one star, 32-95 two,
    /// 96-159 three, 160-223 four, 224-255 five. Out-of-range values are clamped.</summary>
    int StarsFromPopm(int popm);

    /// <summary>Stars for a tag library's popularity (0.0 to 1.0, where 1.0 is the top POPM byte); null or 0 is unrated.</summary>
    int StarsFromPopularity(float? popularity);
}
