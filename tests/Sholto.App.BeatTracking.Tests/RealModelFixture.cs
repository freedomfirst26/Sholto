using Microsoft.Extensions.Options;

using Sholto.App.BeatTracking.Kernels;
using Sholto.App.BeatTracking.Model;
using Sholto.App.BeatTracking.Weights;

namespace Sholto.App.BeatTracking.Tests;

/// <summary>Loads the real converted weights for the golden tests, or fails with how to get them.</summary>
public sealed class RealModelFixture
{
    private readonly Lazy<IBeatNetwork> _network;

    public RealModelFixture()
    {
        _network = new Lazy<IBeatNetwork>(() =>
        {
            var options = new BeatTrackerOptions();
            var locator = new BeatModelLocator(Options.Create(options), AppContext.BaseDirectory,
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "sholto"));
            var path = locator.Find() ?? throw new FileNotFoundException(
                "The beat model file is missing: fetch it with `just beat-model` (it is saved to " + locator.DownloadPath + ").");
            var math = new VectorMath();
            var weights = new BeatModelWeightsFactory(new PackedLinearFactory()).Create(File.ReadAllBytes(path), options.ModelSha256);
            return new BeatNetworkFactory(new Gemm(), math, new AttentionKernel(math), new RotaryTableFactory()).Create(weights);
        });
    }

    public IBeatNetwork Network => _network.Value;

    public string Fixture(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    public float[] ReadFloats(string name)
    {
        var bytes = File.ReadAllBytes(Fixture(name));
        var floats = new float[bytes.Length / 4];
        Buffer.BlockCopy(bytes, 0, floats, 0, bytes.Length);
        return floats;
    }
}
