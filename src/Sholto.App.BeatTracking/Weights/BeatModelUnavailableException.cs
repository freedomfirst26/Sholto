namespace Sholto.App.BeatTracking.Weights;

/// <summary>The beat model file is missing and could not be fetched. The message says where to get it.</summary>
public sealed class BeatModelUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
