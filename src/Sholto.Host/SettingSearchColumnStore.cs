using Sholto.App.Lifecycle;
using Sholto.App.Settings;
using Sholto.Interface.MainUI.ViewModels.Glance;

namespace Sholto.Host;

/// <summary>Keeps the search column widths in the settings table. Reads before the database opens (as the saved theme
/// does); a save waits for it to open and is dropped if it never does.</summary>
public sealed class SettingSearchColumnStore(ILibraryDatabase database) : ISearchColumnStore
{
    private readonly ILibraryDatabase _database = database;

    public string? Load() => _database.PeekSetting(SettingsKeys.SearchColumnWidths);

    public void Save(string value) => _ = Task.Run(async () =>
    {
        var opened = await _database.Opened;
        if (opened is null) return;
        try { await opened.Settings.SetAsync(SettingsKeys.SearchColumnWidths, value); }
        catch (Exception) { /* A width that did not save is only a width the next run does not remember. */ }
    });
}
