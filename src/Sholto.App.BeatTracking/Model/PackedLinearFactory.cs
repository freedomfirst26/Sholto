namespace Sholto.App.BeatTracking.Model;

public sealed class PackedLinearFactory : IPackedLinearFactory
{
    public PackedLinear Create(ReadOnlySpan<float> weight, int outputs, int inputs, ReadOnlySpan<float> bias)
    {
        if (weight.Length != outputs * inputs) throw new ArgumentException("Weight length does not match outputs x inputs.", nameof(weight));
        if (!bias.IsEmpty && bias.Length != outputs) throw new ArgumentException("Bias length does not match outputs.", nameof(bias));
        int panels = (outputs + 15) / 16;
        var packed = new float[(long)panels * inputs * 16];
        for (int o = 0; o < outputs; o++)
        {
            int panel = o / 16, column = o % 16;
            for (int k = 0; k < inputs; k++) packed[((long)panel * inputs + k) * 16 + column] = weight[o * inputs + k];
        }
        return new PackedLinear(inputs, outputs, packed, bias.IsEmpty ? null : bias.ToArray());
    }
}
