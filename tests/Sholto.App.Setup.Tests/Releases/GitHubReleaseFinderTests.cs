using System.Net;
using Sholto.App.Setup.Releases;
using Sholto.App.Setup.Tests.Fakes;

namespace Sholto.App.Setup.Tests.Releases;

public sealed class GitHubReleaseFinderTests
{
    private const string Api = "https://api.github.com/repos/freedomfirst26/sholto/releases";
    private const string Archive = "sholto-linux-x64.tar.gz";

    private static string Release(string tag) => $$"""
        {
          "tag_name": "{{tag}}",
          "assets": [
            { "name": "sholto-{{tag}}-linux-x64.tar.gz", "browser_download_url": "https://example.test/{{tag}}/versioned.tar.gz" },
            { "name": "sholto-linux-x64.tar.gz", "browser_download_url": "https://example.test/{{tag}}/sholto-linux-x64.tar.gz" },
            { "name": "sholto-windows-x64.zip", "browser_download_url": "https://example.test/{{tag}}/sholto-windows-x64.zip" }
          ]
        }
        """;

    private readonly StubHttpHandler _handler = new();
    private readonly RecordingConsole _console = new();

    private GitHubReleaseFinder Finder(string archive = Archive) =>
        new(new HttpClient(_handler), _console, new SetupOptions(), archive);

    [Fact]
    public async Task Latest_picks_the_asset_named_exactly()
    {
        _handler.Add(Api + "/latest", Release("v1.4.2"));

        var asset = await Finder().FindAsync(null, CancellationToken.None);

        Assert.Equal(new ReleaseAsset("v1.4.2", new Uri("https://example.test/v1.4.2/sholto-linux-x64.tar.gz")), asset);
    }

    [Fact]
    public async Task A_tag_asks_for_that_tag()
    {
        _handler.Add(Api + "/tags/v1.5.0-rc.1", Release("v1.5.0-rc.1"));

        var asset = await Finder("sholto-windows-x64.zip").FindAsync("v1.5.0-rc.1", CancellationToken.None);

        Assert.Equal(1, _handler.RequestsTo(Api + "/tags/v1.5.0-rc.1"));
        Assert.Equal("v1.5.0-rc.1", asset?.Tag);
        Assert.Equal("https://example.test/v1.5.0-rc.1/sholto-windows-x64.zip", asset?.Url.ToString());
    }

    [Fact]
    public async Task No_release_says_so()
    {
        var asset = await Finder().FindAsync(null, CancellationToken.None);

        Assert.Null(asset);
        Assert.Contains("warn: no release yet - see https://github.com/freedomfirst26/sholto/releases", _console.Lines);
    }

    [Fact]
    public async Task Rate_limited_says_try_later()
    {
        _handler.Add(Api + "/latest", HttpStatusCode.Forbidden, []);

        var asset = await Finder().FindAsync(null, CancellationToken.None);

        Assert.Null(asset);
        Assert.Contains(_console.Lines, line => line.StartsWith("warn: ", StringComparison.Ordinal) && line.Contains("rate limit"));
    }

    [Fact]
    public async Task A_release_without_the_archive_says_which()
    {
        _handler.Add(Api + "/latest", Release("v1.4.2"));

        var asset = await Finder("sholto-macos.zip").FindAsync(null, CancellationToken.None);

        Assert.Null(asset);
        Assert.Contains(_console.Lines, line => line.StartsWith("warn: ", StringComparison.Ordinal)
                                                && line.Contains("v1.4.2") && line.Contains("sholto-macos.zip"));
    }

    [Fact]
    public async Task No_network_says_so()
    {
        _handler.FailFirst = 1;

        var asset = await Finder().FindAsync(null, CancellationToken.None);

        Assert.Null(asset);
        Assert.Contains(_console.Lines,
            line => line.StartsWith("warn: could not reach GitHub to find the latest release", StringComparison.Ordinal));
    }
}
