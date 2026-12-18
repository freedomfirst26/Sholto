namespace Sholto.Data;

/// <summary>One deck's stem status: the state, how far separation is (only for <see cref="StemsState.Separating"/>),
/// and a detail line (the failure reason for <see cref="StemsState.Failed"/>).</summary>
/// <param name="Percent">0..100, in steps of 5.</param>
public sealed record StemsStatus(StemsState State, int Percent = 0, string? Detail = null);
