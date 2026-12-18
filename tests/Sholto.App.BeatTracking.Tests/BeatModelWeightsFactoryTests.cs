using Sholto.App.BeatTracking.Model;
using Sholto.App.BeatTracking.Weights;

namespace Sholto.App.BeatTracking.Tests;

public sealed class BeatModelWeightsFactoryTests
{
    private readonly BeatModelWeightsFactory _factory = new(new PackedLinearFactory());

    [Fact]
    public void A_file_without_the_magic_is_rejected() =>
        Assert.Contains("SHBM", Assert.Throws<InvalidDataException>(() => _factory.Create(new byte[64], "")).Message);

    [Fact]
    public void A_wrong_checksum_is_rejected() =>
        Assert.Contains("SHA-256", Assert.Throws<InvalidDataException>(() => _factory.Create(new byte[64], "00")).Message);

    [Fact]
    public void A_future_version_is_rejected()
    {
        var file = new byte[64];
        "SHBM"u8.CopyTo(file);
        file[4] = 9;
        Assert.Contains("version", Assert.Throws<InvalidDataException>(() => _factory.Create(file, "")).Message);
    }

    [Fact]
    public void A_missing_tensor_is_named()
    {
        var header = "{\"tensors\":[]}"u8.ToArray();
        var file = new byte[12 + header.Length];
        "SHBM"u8.CopyTo(file);
        file[4] = 1;
        BitConverter.GetBytes(header.Length).CopyTo(file, 8);
        header.CopyTo(file, 12);
        Assert.Contains("frontend.stem.bn1d.weight", Assert.Throws<InvalidDataException>(() => _factory.Create(file, "")).Message);
    }
}
