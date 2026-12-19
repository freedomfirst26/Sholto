namespace Sholto.App.Setup.Releases;

/// <summary>Where an installed Sholto lives.</summary>
/// <param name="Root">The install folder (<c>~/sholto</c>, or <c>%LOCALAPPDATA%\Sholto</c>).</param>
/// <param name="AppDir">The folder the release is unpacked into (the root on Linux, <c>app</c> under it on Windows).</param>
/// <param name="VersionFile">The file that records the installed release tag.</param>
/// <param name="AppExecutable">The Sholto executable.</param>
/// <param name="SetupExecutable">The sholto-setup executable shipped with the app.</param>
/// <param name="ReplaceWholeAppDir">True when <paramref name="AppDir"/> holds nothing but the app, so an update may
/// replace it whole (Windows); false when the user's own files may sit beside it (Linux).</param>
public sealed record InstallLayout(string Root, string AppDir, string VersionFile, string AppExecutable,
    string SetupExecutable, bool ReplaceWholeAppDir);
