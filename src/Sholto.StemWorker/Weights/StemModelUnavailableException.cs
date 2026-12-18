namespace Sholto.StemWorker.Weights;

/// <summary>The stem model is missing or could not be prepared. The message says what to do.</summary>
public sealed class StemModelUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
