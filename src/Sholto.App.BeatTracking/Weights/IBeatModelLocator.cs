namespace Sholto.App.BeatTracking.Weights;

public interface IBeatModelLocator
{
    /// <summary>The model file if it exists: <c>&lt;app folder&gt;/models/&lt;name&gt;</c> first, then the user data folder.</summary>
    string? Find();

    /// <summary>Where a downloaded model is saved (the user data folder), whether or not it exists yet.</summary>
    string DownloadPath { get; }
}
