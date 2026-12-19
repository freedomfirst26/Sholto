namespace Sholto.App.Setup.Dependencies;

/// <summary>Finds the real <c>ffmpeg.exe</c> on Windows, for putting its folder on the User PATH.</summary>
public interface IFfmpegLocator
{
    /// <summary>The real <c>ffmpeg.exe</c> (behind any WinGet <c>Links</c> symlink) on <paramref name="path"/>, else the
    /// one under winget's package folder; null when there is none.</summary>
    string? Find(string path);
}
