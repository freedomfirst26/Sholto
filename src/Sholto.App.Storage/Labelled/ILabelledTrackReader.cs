namespace Sholto.App.Storage.Labelled;

/// <summary>Reads a crate of hand-labelled tracks straight from a library file, without writing to it.</summary>
public interface ILabelledTrackReader
{
    /// <summary>The library file the app uses: <c>~/.local/share/sholto/library.db</c>.</summary>
    string DefaultDbPath();

    /// <summary>The tracks of the crate named <paramref name="crateName"/> (any letter case), in crate order, each with its cached
    /// analysis, saved grid correction and Memory markers. The file is opened read-only: it is never migrated, backed up or
    /// written. Throws when the file is missing or the crate does not exist (the message lists the crates there are).</summary>
    IReadOnlyList<LabelledTrack> ReadCrate(string dbPath, string crateName);
}
