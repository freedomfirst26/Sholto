using Sholto.App.BeatTracking.Frontend;

namespace Sholto.App.BeatTracking.Tests;

public sealed class MelFilterBankFactoryTests
{
    [Fact]
    public void Filters_are_Slaney_triangles_with_unit_peak_between_30_and_11000_Hz()
    {
        var bank = new MelFilterBankFactory().Create(128, 1024, 22050, 30, 11000);
        Assert.Equal(128, bank.Count);

        // Hand-computed Slaney scale: linear below 1 kHz (200/3 Hz per mel), logarithmic above (step ln(6.4)/27).
        double Mel(double f) => f >= 1000 ? 15 + Math.Log(f / 1000) / (Math.Log(6.4) / 27) : f / (200.0 / 3);
        double Hz(double m) => m >= 15 ? 1000 * Math.Exp(Math.Log(6.4) / 27 * (m - 15)) : 200.0 / 3 * m;
        double lo = Mel(30), hi = Mel(11000);
        double Edge(int i) => Hz(lo + (hi - lo) * i / 129);

        foreach (int m in new[] { 0, 40, 127 })
        {
            double left = Edge(m), centre = Edge(m + 1), right = Edge(m + 2);
            var w = bank.Weights[m];
            for (int j = 0; j < w.Length; j++)
            {
                double f = 11025.0 * (bank.Starts[m] + j) / 512;
                double expected = Math.Max(0, Math.Min((f - left) / (centre - left), (right - f) / (right - centre)));
                Assert.Equal(expected, w[j], 1e-9);
            }
        }
    }
}
