using Sholto.App.Performance;
using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>A magnet snap that does nothing but let the test raise its link event.</summary>
internal sealed class F9FakeMagnetSnap : IMagnetSnap
{
    public event Action<MagnetLink>? LinkChanged;

    public void Raise(MagnetLink link) => LinkChanged?.Invoke(link);

    public bool IsLocked { get; set; }

    public double Factor() => 1.0;

    public void Update()
    {
    }

    public bool SyncTo(int deck) => false;
}
