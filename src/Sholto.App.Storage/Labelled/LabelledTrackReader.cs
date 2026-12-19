using Microsoft.Data.Sqlite;
using Sholto.App.Analysis.Analyzers;

namespace Sholto.App.Storage.Labelled;

/// <inheritdoc cref="ILabelledTrackReader"/>
/// <remarks>Plain SQL over a read-only connection rather than the EF context, because opening the context migrates the
/// file. The column names are those of the EF model (guids as lowercase text, marker kinds as their names).</remarks>
public sealed class LabelledTrackReader : ILabelledTrackReader
{
    private readonly IBasicAnalysisSerializer _serializer = new BasicAnalysisSerializer();

    public string DefaultDbPath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "sholto", "library.db");

    public IReadOnlyList<LabelledTrack> ReadCrate(string dbPath, string crateName)
    {
        if (!File.Exists(dbPath)) throw new FileNotFoundException($"library not found: {dbPath}");
        using var connection = new SqliteConnection($"Data Source={dbPath};Mode=ReadOnly;Pooling=False");
        connection.Open();

        long? crateId = CrateId(connection, crateName);
        if (crateId is null)
            throw new InvalidOperationException($"no crate named '{crateName}'; crates: {string.Join(", ", CrateNames(connection))}");

        var tracks = new List<LabelledTrack>();
        foreach (var row in TrackRows(connection, crateId.Value))
        {
            var (bpm, offset, version) = Adjustment(connection, row.Id);
            tracks.Add(new LabelledTrack(
                row.Path, row.Title, row.DurationSec, Analysis(connection, row.Id), bpm, offset, version, Markers(connection, row.Id)));
        }
        return tracks;
    }

    private readonly record struct TrackRow(string Id, string Path, string Title, double DurationSec);

    private long? CrateId(SqliteConnection connection, string name)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id FROM Crates WHERE Name = $name COLLATE NOCASE";
        command.Parameters.AddWithValue("$name", name);
        return command.ExecuteScalar() is long id ? id : null;
    }

    private List<string> CrateNames(SqliteConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Name FROM Crates ORDER BY Name";
        using var reader = command.ExecuteReader();
        var names = new List<string>();
        while (reader.Read()) names.Add(reader.GetString(0));
        return names;
    }

    private List<TrackRow> TrackRows(SqliteConnection connection, long crateId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT t.Id, t.Path, t.Title, t.DurationSecs
            FROM CrateTracks ct JOIN Tracks t ON t.Id = ct.TrackId
            WHERE ct.CrateId = $crate ORDER BY ct.Position
            """;
        command.Parameters.AddWithValue("$crate", crateId);
        using var reader = command.ExecuteReader();
        var rows = new List<TrackRow>();
        while (reader.Read()) rows.Add(new TrackRow(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetDouble(3)));
        return rows;
    }

    private BasicAnalysis? Analysis(SqliteConnection connection, string trackId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Data FROM BasicAnalyses WHERE TrackId = $id";
        command.Parameters.AddWithValue("$id", trackId);
        return command.ExecuteScalar() is byte[] blob ? _serializer.Decode(blob) : null;
    }

    private (double? BpmOverride, double OffsetSec, int? GridVersion) Adjustment(SqliteConnection connection, string trackId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT BpmOverride, OffsetSec, GridVersion FROM GridAdjustments WHERE TrackId = $id";
        command.Parameters.AddWithValue("$id", trackId);
        using var reader = command.ExecuteReader();
        if (!reader.Read()) return (null, 0, null);
        return (reader.IsDBNull(0) ? null : reader.GetDouble(0), reader.GetDouble(1), reader.GetInt32(2));
    }

    private List<double> Markers(SqliteConnection connection, string trackId)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT PositionSecs FROM Markers WHERE TrackId = $id AND Kind = 'Memory' ORDER BY PositionSecs";
        command.Parameters.AddWithValue("$id", trackId);
        using var reader = command.ExecuteReader();
        var positions = new List<double>();
        while (reader.Read()) positions.Add(reader.GetDouble(0));
        return positions;
    }
}
