namespace Sholto.StemWorker.Weights;

public sealed class StemModelLocator(StemWorkerOptions options, string appFolder, string userDataFolder) : IStemModelLocator
{
    private readonly StemWorkerOptions _options = options;
    private readonly string _appFolder = appFolder;
    private readonly string _userDataFolder = userDataFolder;

    public string ShippedGraphPath => Path.Combine(_appFolder, "models", _options.GraphFileName);
    public string ManifestPath => Path.Combine(_appFolder, "models", _options.ManifestFileName);
    public string ModelFolder => Path.Combine(_userDataFolder, "models", _options.ModelFolderName);
    public string WeightsPath => Path.Combine(ModelFolder, _options.WeightsFileName);
    public string GraphPath => Path.Combine(ModelFolder, _options.GraphFileName);
    public string CheckpointPath => Path.Combine(ModelFolder, "htdemucs.th.part");
}
