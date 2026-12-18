namespace Sholto.App.BeatTracking.Tracking;

public sealed class PeakPicker : IPeakPicker
{
    private const int Reach = 3;

    public IReadOnlyList<double> Pick(float[] logits)
    {
        var maxima = new List<int>();
        for (int t = 0; t < logits.Length; t++)
        {
            if (!(logits[t] > 0)) continue;
            float max = float.NegativeInfinity;
            for (int k = Math.Max(0, t - Reach); k <= Math.Min(logits.Length - 1, t + Reach); k++) max = Math.Max(max, logits[k]);
            if (logits[t] == max) maxima.Add(t);
        }
        var result = new List<double>();
        if (maxima.Count == 0) return result;
        double mean = maxima[0];
        int count = 1;
        for (int i = 1; i < maxima.Count; i++)
        {
            int next = maxima[i];
            if (next - mean <= 1)
            {
                count++;
                mean += (next - mean) / count;
            }
            else
            {
                result.Add(mean);
                mean = next;
                count = 1;
            }
        }
        result.Add(mean);
        return result;
    }
}
