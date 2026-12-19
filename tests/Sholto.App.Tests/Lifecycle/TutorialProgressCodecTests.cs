using Sholto.App.Lifecycle;
using Sholto.Data;

namespace Sholto.App.Tests;

public class TutorialProgressCodecTests
{
    private readonly TutorialProgressCodec _codec = new();

    [Fact]
    public void Encodes_status_step_and_chapters()
    {
        var text = _codec.Encode(new TutorialProgress(TutorialStatus.InProgress, "search.fit", ["screen", "library"]));

        Assert.Equal("InProgress|search.fit|screen,library", text);
    }

    [Fact]
    public void A_null_step_and_no_chapters_encode_as_empty_fields()
    {
        Assert.Equal("Declined||", _codec.Encode(new TutorialProgress(TutorialStatus.Declined, null, [])));
    }

    [Fact]
    public void Decodes_what_it_encodes()
    {
        var decoded = _codec.Decode(_codec.Encode(
            new TutorialProgress(TutorialStatus.InProgress, "search.fit", ["screen", "library"])));

        Assert.Equal(TutorialStatus.InProgress, decoded.Status);
        Assert.Equal("search.fit", decoded.StepId);
        Assert.Equal(["screen", "library"], decoded.DoneChapters);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Bogus|x|y")]
    [InlineData("InProgress")]
    [InlineData("1|x|y")]
    [InlineData("inprogress|x|y")]
    [InlineData("InProgress|x|y|z")]
    public void Unreadable_values_decode_as_not_started(string? stored)
    {
        var decoded = _codec.Decode(stored);

        Assert.Equal(TutorialStatus.NotStarted, decoded.Status);
        Assert.Null(decoded.StepId);
        Assert.Empty(decoded.DoneChapters);
    }

    [Fact]
    public void A_known_status_keeps_an_unknown_step()
    {
        var decoded = _codec.Decode("Finished|bogus.step|x");

        Assert.Equal(TutorialStatus.Finished, decoded.Status);
        Assert.Equal("bogus.step", decoded.StepId);
        Assert.Equal(["x"], decoded.DoneChapters);
    }
}
