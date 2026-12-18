namespace Sholto.App.BeatTracking.Frontend;

public sealed class MelFilterBankFactory : IMelFilterBankFactory
{
    private const double FSp = 200.0 / 3;
    private const double MinLogHz = 1000;
    private const double MinLogMel = MinLogHz / FSp;

    private readonly double _logStep = Math.Log(6.4) / 27.0;

    public MelFilterBank Create(int mels, int fftSize, int sampleRate, double minHz, double maxHz)
    {
        int bins = fftSize / 2 + 1;
        double mMin = HzToMel(minHz), mMax = HzToMel(maxHz);
        var edges = new double[mels + 2];
        for (int i = 0; i < edges.Length; i++) edges[i] = MelToHz(mMin + (mMax - mMin) * i / (mels + 1));

        var starts = new int[mels];
        var weights = new double[mels][];
        for (int m = 0; m < mels; m++)
        {
            var w = new double[bins];
            int first = -1, last = -1;
            for (int k = 0; k < bins; k++)
            {
                double f = (sampleRate / 2.0) * k / (bins - 1);
                double down = (f - edges[m]) / (edges[m + 1] - edges[m]);
                double up = (edges[m + 2] - f) / (edges[m + 2] - edges[m + 1]);
                w[k] = Math.Max(0, Math.Min(down, up));
                if (w[k] > 0)
                {
                    if (first < 0) first = k;
                    last = k;
                }
            }
            starts[m] = Math.Max(first, 0);
            weights[m] = first < 0 ? [] : w[first..(last + 1)];
        }
        return new MelFilterBank(starts, weights);
    }

    private double HzToMel(double f) => f >= MinLogHz ? MinLogMel + Math.Log(f / MinLogHz) / _logStep : f / FSp;

    private double MelToHz(double m) => m >= MinLogMel ? MinLogHz * Math.Exp(_logStep * (m - MinLogMel)) : FSp * m;
}
