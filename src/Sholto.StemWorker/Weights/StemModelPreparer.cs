namespace Sholto.StemWorker.Weights;

/// <summary>First-use preparation: download Meta's htdemucs checkpoint, convert it to the weights file locally, delete the
/// checkpoint, and put a copy of the shipped graph beside the weights (ONNX Runtime resolves a graph's external data
/// relative to the graph's own folder).</summary>
public sealed class StemModelPreparer(
    StemWorkerOptions options, IStemModelLocator locator, IStemManifestFactory manifests,
    IStemModelDownloader downloader, IStemWeightsWriter writer) : IStemModelPreparer
{
    private readonly StemWorkerOptions _options = options;
    private readonly IStemModelLocator _locator = locator;
    private readonly IStemManifestFactory _manifests = manifests;
    private readonly IStemModelDownloader _downloader = downloader;
    private readonly IStemWeightsWriter _writer = writer;

    public bool WeightsPresent() => File.Exists(_locator.WeightsPath);

    public string EnsureReady(CancellationToken ct)
    {
        if (!File.Exists(_locator.ShippedGraphPath) || !File.Exists(_locator.ManifestPath))
            throw new StemModelUnavailableException(
                $"The stem model graph is missing from {Path.GetDirectoryName(_locator.ShippedGraphPath)}. Reinstall Sholto.");
        var manifest = _manifests.Create(File.ReadAllText(_locator.ManifestPath));

        var weights = new FileInfo(_locator.WeightsPath);
        if (!weights.Exists || weights.Length != manifest.WeightsBytes)
        {
            Console.Error.WriteLine("Downloading Meta's htdemucs weights (first use only)...");
            _downloader.Download(string.IsNullOrEmpty(_options.SourceUrl) ? manifest.Source : _options.SourceUrl,
                _locator.CheckpointPath, manifest.SourceBytes, manifest.SourceSha256, ct);
            try { _writer.Write(_locator.CheckpointPath, manifest, _locator.WeightsPath); }
            finally { if (File.Exists(_locator.CheckpointPath)) File.Delete(_locator.CheckpointPath); }
        }

        var shipped = new FileInfo(_locator.ShippedGraphPath);
        var working = new FileInfo(_locator.GraphPath);
        if (!working.Exists || working.Length != shipped.Length || working.LastWriteTimeUtc < shipped.LastWriteTimeUtc)
            File.Copy(_locator.ShippedGraphPath, _locator.GraphPath, overwrite: true);
        return _locator.GraphPath;
    }
}
