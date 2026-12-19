using Sholto.App.Settings;
using Sholto.Data;

namespace Sholto.App.Lifecycle;

/// <inheritdoc />
/// <remarks>Stored under <see cref="SettingsKeys.TutorialProgress"/> as <see cref="ITutorialProgressCodec"/> text.
/// Writes run in the order they were sent, and a read waits behind them, so progress asked for after a save
/// includes it. When the database is unavailable nothing is saved and the progress reads as not started.</remarks>
public sealed class TutorialProgressStore(ILibraryDatabase database, ITutorialProgressCodec codec, ILogFactory logs)
    : ITutorialProgressStore
{
    private readonly ILibraryDatabase _database = database;
    private readonly ITutorialProgressCodec _codec = codec;
    private readonly ILog _log = logs.Create("TutorialProgressStore");
    private readonly SemaphoreSlim _turn = new(1, 1);

    public void Handle(in SaveTutorialProgress command) => _ = SaveAsync(command.Progress);

    public Task<TutorialProgress> Handle(in GetTutorialProgress query) => ReadAsync();

    private async Task SaveAsync(TutorialProgress progress)
    {
        await _turn.WaitAsync();
        try
        {
            var opened = await _database.Opened;
            if (opened is null) return;
            await opened.Settings.SetAsync(SettingsKeys.TutorialProgress, _codec.Encode(progress));
        }
        catch (Exception ex) { _log.Error($"persist failed: {ex.Message}"); }
        finally { _turn.Release(); }
    }

    private async Task<TutorialProgress> ReadAsync()
    {
        await _turn.WaitAsync();
        try
        {
            var opened = await _database.Opened;
            return _codec.Decode(opened is null ? null : await opened.Settings.GetAsync(SettingsKeys.TutorialProgress));
        }
        catch (Exception ex)
        {
            _log.Error($"read failed: {ex.Message}");
            return _codec.Decode(null);
        }
        finally { _turn.Release(); }
    }
}
