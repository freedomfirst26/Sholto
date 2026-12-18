namespace Sholto.App.Storage;

/// <summary>
/// Single entry point for opening the Sholto library database: migrates it and
/// returns a <see cref="DatabaseStack"/> exposing only ports.
/// </summary>
public interface ISholtoStorage
{
    Task<DatabaseStack> OpenAsync(string? overridePath = null, CancellationToken ct = default);

    string DefaultDbPath();

    /// <summary>One saved setting read straight from the library file with a read-only connection: no migration,
    /// no pooled context, so it is cheap enough to run before the first paint. Null when the file, the table
    /// or the key is missing, or the read fails.</summary>
    string? ReadSetting(string key);
}
