using Sholto.Data;

namespace Sholto.App.Performance;

/// <summary>Publishes the magnet's link changes on the bus as <see cref="MagnetLinkChanged"/>.
/// The magnet raises its event from the frame tick, on the app thread. Created and kept alive by its
/// subscription to the magnet.</summary>
public sealed class MagnetLinkPublisher
{
    private readonly IEventPublisher _publisher;

    public MagnetLinkPublisher(IMagnetSnap magnet, IEventPublisher publisher)
    {
        _publisher = publisher;
        magnet.LinkChanged += OnLinkChanged;
    }

    private void OnLinkChanged(MagnetLink link) => _publisher.Publish(new MagnetLinkChanged(link));
}
