using Sholto.App.Analysis.Harmony;
using Sholto.App.Storage.Backup;

namespace Sholto.App.Storage.Tests;

/// <summary>Pins the default library database path: <c>~/.local/share/sholto/library.db</c>.</summary>
public class SholtoStorageDefaultPathTests
{
    private static SholtoStorage NewStorage() => new(
        new DatabaseStackFactory(new KeyFactory(), new RecordingLogFactory()),
        new SholtoDbContextOptionsFactory(),
        new LibraryBackup(),
        new RecordingLogFactory());

    [Fact]
    public void DefaultDbPath_is_local_share()
    {
        var expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "sholto", "library.db");

        Assert.Equal(expected, NewStorage().DefaultDbPath());
    }
}
