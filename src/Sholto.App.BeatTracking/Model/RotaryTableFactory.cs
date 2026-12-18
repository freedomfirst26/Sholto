namespace Sholto.App.BeatTracking.Model;

public sealed class RotaryTableFactory : IRotaryTableFactory
{
    public RotaryTable Create(float[] frequencies, int maxPosition)
    {
        if (frequencies.Length != RotaryTable.Pairs) throw new ArgumentException("Expected 16 rotary frequencies.", nameof(frequencies));
        var cos = new float[maxPosition * RotaryTable.Pairs];
        var sin = new float[maxPosition * RotaryTable.Pairs];
        for (int p = 0; p < maxPosition; p++)
        {
            for (int i = 0; i < RotaryTable.Pairs; i++)
            {
                float angle = (float)p * frequencies[i];
                cos[p * RotaryTable.Pairs + i] = (float)Math.Cos(angle);
                sin[p * RotaryTable.Pairs + i] = (float)Math.Sin(angle);
            }
        }
        return new RotaryTable(cos, sin, maxPosition);
    }
}
