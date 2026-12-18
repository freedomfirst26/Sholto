using Sholto.App.BeatTracking;
using Sholto.App.BeatTracking.Weights;
using Sholto.App.Analysis.Analyzers.Beats;
using Xunit;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.ToolBoundary;
using Sholto.TestSupport.Platform;

namespace Sholto.Host.Tests;

public class StemPathHashTests
{
    // HashPath is the stem-directory encoding ExternalToolStackFactory owns; built as AppStackFactory builds it.
    private readonly ExternalToolStackFactory _toolStacks = new(
        new ExternalToolFinderFactory(),
        new BeatModelLocator(Microsoft.Extensions.Options.Options.Create(new BeatTrackerOptions()), "/nonexistent", "/nonexistent"),
        new ToolOutcomeFactory(),
        Microsoft.Extensions.Options.Options.Create(new StemSeparationOptions()),
        Microsoft.Extensions.Options.Options.Create(new BeatTrackerOptions()),
        new AnalysisFolder(), new RecordingLogFactory());

    [Fact]
    public void SamePath_HashesSame_BothTimes()
    {
        string a = _toolStacks.HashPath("/Music/Golden Track.mp3");
        string b = _toolStacks.HashPath("/Music/Golden Track.mp3");
        Assert.Equal(a, b);
    }

    [Fact]
    public void Result_Is16UppercaseHexChars()
    {
        string hash = _toolStacks.HashPath("/Music/Golden Track.mp3");
        Assert.Equal(16, hash.Length);
        Assert.Matches("^[0-9A-F]{16}$", hash);
    }

    [Fact]
    public void SpaceVsUnderscore_ProduceDifferentHashes()
    {
        // This is the exact collision the change was made to fix: the old
        // "replace unsafe chars with _" scheme mapped both ' ' and '_' to '_',
        // so these two distinct tracks collided into one stem directory and
        // the second track silently inherited the first's stems. The hash
        // encoding must keep them apart.
        string spaceHash = _toolStacks.HashPath("/Music/My Track.mp3");
        string underscoreHash = _toolStacks.HashPath("/Music/My_Track.mp3");
        Assert.NotEqual(spaceHash, underscoreHash);
    }

    [Fact]
    public void LongPath_StillProduces16CharResult()
    {
        string deepPath = "/" + string.Join('/', Enumerable.Repeat("a-very-long-library-folder-name", 20)) + "/track.mp3";
        string hash = _toolStacks.HashPath(deepPath);
        Assert.Equal(16, hash.Length);
    }

    [LinuxOnlyFact("HashPath runs Path.GetFullPath, which prefixes a drive letter to /Music/... on Windows, so the pinned hash is of a Linux path.")]
    public void KnownInput_HashesToPinnedValue()
    {
        // CONTRACT: this encoding names every stem directory on disk. Changing
        // HashPath's algorithm orphans every user's cached stems and forces
        // stem worker to re-run across their entire library. Do not change this
        // expected value without accepting that consequence.
        //
        // Input is already an absolute Linux path, so Path.GetFullPath is a
        // no-op and this assertion doesn't depend on the working directory.
        // Expected value computed by running the real HashPath expression
        // (SHA256 of the UTF-8 bytes of "/Music/Golden Track.mp3", truncated
        // to 16 hex chars, uppercase) — not invented.
        string hash = _toolStacks.HashPath("/Music/Golden Track.mp3");
        Assert.Equal("207A951272CE0E65", hash);
    }
}
