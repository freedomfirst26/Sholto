namespace Sholto.App.Audio.Dropouts;

/// <summary>Reads the lines <c>pw-top -b</c> prints.</summary>
public interface IPwTopRowFactory
{
    /// <summary>The row a node's line describes; null for the header line, a blank line or anything else.</summary>
    PwTopRow? Create(string line);

    /// <summary>The column-header line that starts each one-second block.</summary>
    bool IsHeader(string line);
}
