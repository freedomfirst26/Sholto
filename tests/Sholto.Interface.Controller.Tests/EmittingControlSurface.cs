using Sholto.Data;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests;

/// <summary>A control surface that emits whatever the test hands it.</summary>
internal sealed class EmittingControlSurface : IControlSurface
{
    public event Action<ControllerEvent>? Action;
    public event Action<bool>? ConnectionChanged { add { } remove { } }

    public bool IsConnected => true;

    public void Emit(ControllerEvent evt) => Action?.Invoke(evt);

    public bool Connect() => true;
    public void SetPlayLight(int deck, bool on) { }
    public void SetBeatSyncLight(int deck, bool on) { }
    public void SetLoopLights(int deck, bool on) { }
    public void SetTrackLoadedLight(int deck, bool on) { }
    public void SetLevelMeter(int deck, double level) { }
    public void SetPadLight(int deck, PadPage page, int pad, PadLight light) { }
    public void SetHeadphoneCueLight(int deck, bool on) { }
    public void SetTransportCueLight(int deck, bool on) { }
    public void SetMasterCueLight(bool on) { }
    public void SetPadPage(int deck, PadPage page) { }
    public void Dispose() { }
}
