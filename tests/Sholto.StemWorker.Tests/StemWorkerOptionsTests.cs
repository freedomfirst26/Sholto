namespace Sholto.StemWorker.Tests;

public sealed class StemWorkerOptionsTests
{
    [Fact]
    public void Defaults_are_pinned()
    {
        var o = new StemWorkerOptions();

        Assert.Equal("htdemucs", o.ModelDir);
        Assert.Equal("htdemucs_core.onnx", o.GraphFileName);
        Assert.Equal("htdemucs_manifest.json", o.ManifestFileName);
        Assert.Equal("htdemucs_core.weights", o.WeightsFileName);
        Assert.Equal("https://dl.fbaipublicfiles.com/demucs/hybrid_transformer/955717e8-8726e21a.th", o.SourceUrl);
        Assert.Equal("htdemucs", o.ModelFolderName);
        Assert.Equal(4, o.CpuThreads);
        Assert.Equal(11_025, o.ShiftOffset);
        Assert.Equal(3, o.PipelineDepth);
        Assert.Equal("ffmpeg", o.FfmpegPath);
        Assert.Equal(TimeSpan.FromMinutes(15), o.DownloadTimeout);
        Assert.Equal(TimeSpan.FromSeconds(10), o.SelfTestLength);
        Assert.Equal("SHOLTO_GPU_PACK", o.GpuPackVariable);
    }
}
