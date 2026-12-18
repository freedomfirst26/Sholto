using Sholto.App.Audio.Dropouts;

namespace Sholto.App.Audio.Tests.Dropouts;

public class OwnStreamFactoryTests
{
    private const string Dump = """
        [
          { "id": 39, "info": { "props": { "media.class": "Audio/Sink" } } },
          { "id": 158, "info": { "props": { "application.process.id": 755222, "media.class": "Stream/Output/Audio", "target.object": "alsa_output.usb-FLX4" } } },
          { "id": 200, "info": { "props": { "application.process.id": 999, "media.class": "Stream/Output/Audio" } } },
          { "id": 201, "info": { "props": { "application.process.id": 755222, "media.class": "Stream/Input/Audio" } } }
        ]
        """;

    [Fact]
    public void Finds_the_playback_stream_of_the_process_and_its_target()
    {
        Assert.Equal(new OwnStream(158, "alsa_output.usb-FLX4"), new OwnStreamFactory().Create(Dump, 755222));
    }

    [Fact]
    public void Another_process_or_no_stream_is_null()
    {
        Assert.Null(new OwnStreamFactory().Create(Dump, 1));
    }

    [Fact]
    public void Garbage_is_null() => Assert.Null(new OwnStreamFactory().Create("not json", 1));
}
