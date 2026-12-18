using Microsoft.Extensions.Options;

using Sholto.App.BeatTracking.Weights;

namespace Sholto.App.BeatTracking.Tests;

public sealed class BeatModelLocatorTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "sholto-locator-" + Guid.NewGuid().ToString("N"));

    private BeatModelLocator Locator() =>
        new(Options.Create(new BeatTrackerOptions()), Path.Combine(_root, "app"), Path.Combine(_root, "user"));

    [Fact]
    public void Nothing_is_found_when_neither_folder_has_the_file() => Assert.Null(Locator().Find());

    [Fact]
    public void The_app_folder_wins_over_the_user_folder()
    {
        var locator = Locator();
        Directory.CreateDirectory(Path.Combine(_root, "app", "models"));
        Directory.CreateDirectory(Path.GetDirectoryName(locator.DownloadPath)!);
        File.WriteAllText(Path.Combine(_root, "app", "models", "beat-this-final0.sbm"), "a");
        File.WriteAllText(locator.DownloadPath, "u");
        Assert.Equal(Path.Combine(_root, "app", "models", "beat-this-final0.sbm"), locator.Find());
    }

    [Fact]
    public void A_downloaded_file_in_the_user_folder_is_found()
    {
        var locator = Locator();
        Directory.CreateDirectory(Path.GetDirectoryName(locator.DownloadPath)!);
        File.WriteAllText(locator.DownloadPath, "u");
        Assert.Equal(locator.DownloadPath, locator.Find());
    }

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }
}
