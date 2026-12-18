namespace Sholto.App.Library.Markers;

/// <summary>The one cue point saved per track (the position the transport CUE button returns to).</summary>
public interface ICuePointStore
{
    /// <summary>The track's cue point in seconds; null when none was ever set.</summary>
    Task<double?> GetAsync(Guid trackId);

    /// <summary>Save the cue point, replacing the track's earlier one.</summary>
    Task SetAsync(Guid trackId, double positionSec);
}
