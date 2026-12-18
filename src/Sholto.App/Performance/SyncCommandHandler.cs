using Sholto.Data;

namespace Sholto.App.Performance;

/// <summary>Executes <see cref="SyncDeck"/> (the BEAT SYNC button) through the magnet snap.</summary>
public sealed class SyncCommandHandler(IMagnetSnap magnet) : ICommandHandler<SyncDeck>
{
    private readonly IMagnetSnap _magnet = magnet;

    public void Handle(in SyncDeck command) => _magnet.SyncTo(command.Deck);
}
