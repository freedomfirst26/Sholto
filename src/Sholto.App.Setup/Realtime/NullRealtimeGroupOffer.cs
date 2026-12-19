namespace Sholto.App.Setup.Realtime;

/// <summary>The real-time offer where there is nothing to offer (Windows): says and does nothing.</summary>
public sealed class NullRealtimeGroupOffer : IRealtimeGroupOffer
{
    public void Offer()
    {
    }

    public void Report()
    {
    }
}
