namespace Sholto.App.BeatTracking.Tracking;

public sealed class DownbeatSnapper : IDownbeatSnapper
{
    public double[] Snap(IReadOnlyList<double> beats, IReadOnlyList<double> downbeats)
    {
        if (beats.Count == 0) return [];
        var snapped = new double[downbeats.Count];
        for (int i = 0; i < snapped.Length; i++)
        {
            int best = 0;
            double bestDistance = double.MaxValue;
            for (int j = 0; j < beats.Count; j++)
            {
                double d = Math.Abs(beats[j] - downbeats[i]);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = j;
                }
            }
            snapped[i] = beats[best];
        }
        return snapped.Distinct().Order().ToArray();
    }
}
