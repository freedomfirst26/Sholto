namespace Sholto.Interface.MainUI.ViewModels;

public sealed class GridFitMarkFactory : IGridFitMarkFactory
{
    private const int BeatsPerBar = 4;

    public (double Start, double End)[] Create(double[] rawBeats, double firstDownbeatSec, double barPeriodSec, int totalBars, double thresholdSec)
    {
        if (rawBeats.Length == 0 || barPeriodSec <= 0 || totalBars <= 0) return [];

        double beatPeriod = barPeriodSec / BeatsPerBar;
        var perBar = new List<double>[totalBars];
        foreach (var t in rawBeats)
        {
            int bar = (int)Math.Floor((t - firstDownbeatSec) / barPeriodSec);
            if (bar < 0 || bar >= totalBars) continue;
            double beats = (t - firstDownbeatSec) / beatPeriod;
            double residual = (beats - Math.Round(beats)) * beatPeriod;
            (perBar[bar] ??= []).Add(residual);
        }

        var marks = new List<(double, double)>();
        for (int bar = 0; bar < totalBars; bar++)
        {
            var r = perBar[bar];
            if (r is null || r.Count < 2) continue;
            r.Sort();
            if (Math.Abs(r[r.Count / 2]) <= thresholdSec) continue;
            double start = firstDownbeatSec + bar * barPeriodSec;
            marks.Add((start, start + barPeriodSec));
        }
        return marks.ToArray();
    }
}
