using Sholto.App.Performance;

namespace Sholto.App.Tests;

/// <summary>Jog recency the test sets.</summary>
internal sealed class StubJogRecency : IJogRecencyReader
{
    public int LastJoggedDeck { get; set; } = -1;
    public DateTime LastJogAt { get; set; } = DateTime.MinValue;
    public DateTime LastJogAt1 { get; set; } = DateTime.MinValue;
    public DateTime LastJogAt2 { get; set; } = DateTime.MinValue;
    public TimeSpan ActiveJogWindow { get; set; } = TimeSpan.FromMilliseconds(250);
    public bool BothDecksActivelyJogging { get; set; }
}
