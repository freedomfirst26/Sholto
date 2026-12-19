namespace Sholto.Interface.Bench.Channels;

public interface IChannelTestCommand
{
    /// <summary>`channel-test --channel &lt;1-4&gt; [--device "&lt;name&gt;"] [--seconds 3] [--exclusive]`: plays a tone on one output
    /// channel of a 4-channel device, prints what was opened as JSON and returns 0; returns 2 on no such device or a channel
    /// outside 1-4.</summary>
    int Run(string[] args);
}
