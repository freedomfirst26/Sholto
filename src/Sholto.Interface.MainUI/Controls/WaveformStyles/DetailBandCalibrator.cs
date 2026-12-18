namespace Sholto.Interface.MainUI.Controls.WaveformStyles;

/// <summary>Default <see cref="IDetailBandCalibrator"/>: a 256-bucket histogram percentile, shared by the RGB and 3-BAND detail bakes.</summary>
public sealed class DetailBandCalibrator : IDetailBandCalibrator
{
    public float Reference(byte[] band, float percentile)
    {
        var counts = new int[256];
        foreach (var v in band) counts[v]++;
        long target = (long)MathF.Ceiling(percentile * band.Length);
        long seen = 0;
        for (int level = 0; level < 256; level++)
        {
            seen += counts[level];
            if (seen >= target) return Math.Max(1, level);
        }
        return 255f;
    }
}
