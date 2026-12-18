namespace Sholto.App.BeatTracking.Model;

public interface IRotaryTableFactory
{
    RotaryTable Create(float[] frequencies, int maxPosition);
}
