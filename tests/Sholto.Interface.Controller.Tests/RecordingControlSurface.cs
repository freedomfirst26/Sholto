using Sholto.Data;
using Sholto.Interface.Controller;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests;

/// <summary>An <see cref="IControlSurface"/> that remembers the last value written to each LED and
/// counts the writes. Fixed-size storage, so recording allocates nothing.</summary>
public sealed class RecordingControlSurface : IControlSurface
{
    public bool[] Play { get; } = new bool[2];
    public bool[] BeatSync { get; } = new bool[2];
    public bool[] Loop { get; } = new bool[2];
    public bool[] Loaded { get; } = new bool[2];
    public double[] Level { get; } = new double[2];
    /// <summary>The last light written to each pad: deck, page, pad.</summary>
    public PadLight[,,] Pads { get; } = new PadLight[2, 8, 8];
    public bool[] HeadphoneCue { get; } = new bool[2];
    public bool[] TransportCue { get; } = new bool[2];
    public bool MasterCue { get; private set; }
    public PadPage[] Page { get; } = [PadPage.HotCue, PadPage.HotCue];
    public int Writes { get; private set; }

    public event Action<ControllerEvent>? Action { add { } remove { } }
    public event Action<bool>? ConnectionChanged { add { } remove { } }
    public bool IsConnected => true;
    public bool Connect() => true;
    public void SetPlayLight(int deck, bool on) { Play[deck] = on; Writes++; }
    public void SetBeatSyncLight(int deck, bool on) { BeatSync[deck] = on; Writes++; }
    public void SetLoopLights(int deck, bool on) { Loop[deck] = on; Writes++; }
    public void SetTrackLoadedLight(int deck, bool on) { Loaded[deck] = on; Writes++; }
    public void SetLevelMeter(int deck, double level) { Level[deck] = level; Writes++; }
    public void SetPadLight(int deck, PadPage page, int pad, PadLight light) { Pads[deck, (int)page, pad] = light; Writes++; }
    public void SetHeadphoneCueLight(int deck, bool on) { HeadphoneCue[deck] = on; Writes++; }
    public void SetTransportCueLight(int deck, bool on) { TransportCue[deck] = on; Writes++; }
    public void SetMasterCueLight(bool on) { MasterCue = on; Writes++; }
    public void SetPadPage(int deck, PadPage page) { Page[deck] = page; Writes++; }
    public void Dispose() { }
}
