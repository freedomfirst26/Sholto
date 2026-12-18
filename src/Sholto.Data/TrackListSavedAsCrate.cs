namespace Sholto.Data;

/// <summary>The Track List was saved as a crate (a toast-worthy fact). <paramref name="CrateName"/> is the name the
/// crate got; <paramref name="Count"/> is how many songs it holds.</summary>
public readonly record struct TrackListSavedAsCrate(string CrateName, int Count) : IEvent;
