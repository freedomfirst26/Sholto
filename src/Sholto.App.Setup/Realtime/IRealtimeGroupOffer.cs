namespace Sholto.App.Setup.Realtime;

/// <summary>Offers to add the user to PipeWire's real-time group (Linux), for glitch-free audio.</summary>
public interface IRealtimeGroupOffer
{
    /// <summary>Asks, and on yes adds the user; without a terminal prints the command and runs nothing.</summary>
    void Offer();

    /// <summary>Says whether real-time audio is available now.</summary>
    void Report();
}
