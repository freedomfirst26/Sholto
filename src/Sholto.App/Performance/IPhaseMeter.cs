using Sholto.Data;

namespace Sholto.App.Performance;

/// <summary>Publishes each deck's beat in its bar and the phase offset between the decks, once per frame, as <see cref="PhaseMeterFrame"/>.</summary>
public interface IPhaseMeter : IFrameTickHandler, IDisposable
{
    /// <summary>Subscribe to the frame clock at order 10: after the performance tick (0) has synced the play positions, before the interfaces (100+).</summary>
    void Start();
}
