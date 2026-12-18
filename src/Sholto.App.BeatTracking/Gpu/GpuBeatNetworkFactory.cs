using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Sholto.App.BeatTracking.Logging;
using Sholto.App.BeatTracking.Model;

namespace Sholto.App.BeatTracking.Gpu;

/// <summary>Builds the ONNX Runtime CUDA session for the beat graph. TF32 is off (on, it moved logits by up to 0.09 and one beat),
/// video memory is capped, and the weights stay in the .sbm file (the graph links its tensors into it by offset).</summary>
public sealed class GpuBeatNetworkFactory(
    IOnnxRuntimeActivator activator, IOptions<BeatTrackerOptions> options, IBeatLog log, string appFolder) : IGpuBeatNetworkFactory
{
    private const string WeightsFolderKey = "session.model_external_initializers_file_folder_path";
    private const string ShaMetadataKey = "sholto.weights_sha256";
    private const int WarmUpFrames = 1500;

    private readonly IOnnxRuntimeActivator _activator = activator;
    private readonly BeatTrackerOptions _options = options.Value;
    private readonly IBeatLog _log = log;
    private readonly string _appFolder = appFolder;

    public IBeatNetwork? Create(string weightsPath)
    {
        try
        {
            if (!_activator.Activate()) return null;
            var graph = Path.Combine(_appFolder, "models", _options.GraphFileName);
            if (!File.Exists(graph))
            {
                _log.Info("GPU graph not found, using the processor: " + graph);
                return null;
            }
            return Build(File.ReadAllBytes(graph), weightsPath);
        }
        catch (Exception ex) when (ex is OnnxRuntimeException or DllNotFoundException or EntryPointNotFoundException or IOException)
        {
            _log.Info("GPU unavailable, using the processor: " + ex.Message);
            return null;
        }
    }

    private OnnxBeatNetwork? Build(byte[] graph, string weightsPath)
    {
        // The environment (and its default logger) must exist before any options object is made.
        OrtEnv.Instance().EnvLogLevel = OrtLoggingLevel.ORT_LOGGING_LEVEL_ERROR;
        using var cuda = new OrtCUDAProviderOptions();
        cuda.UpdateOptions(new Dictionary<string, string>
        {
            ["use_tf32"] = "0",
            ["gpu_mem_limit"] = _options.GpuMemoryLimitBytes.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["arena_extend_strategy"] = "kSameAsRequested",
        });
        using var sessionOptions = new SessionOptions
        {
            GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
            LogSeverityLevel = OrtLoggingLevel.ORT_LOGGING_LEVEL_ERROR,
        };
        sessionOptions.AddSessionConfigEntry(WeightsFolderKey, Path.GetDirectoryName(Path.GetFullPath(weightsPath))!);
        sessionOptions.AppendExecutionProvider_CUDA(cuda);
        var session = new InferenceSession(graph, sessionOptions);
        try
        {
            if (_options.ModelSha256.Length > 0 &&
                !(session.ModelMetadata.CustomMetadataMap.TryGetValue(ShaMetadataKey, out var sha) &&
                  string.Equals(sha, _options.ModelSha256, StringComparison.OrdinalIgnoreCase)))
            {
                _log.Info("GPU graph does not match the model weights, using the processor.");
                session.Dispose();
                return null;
            }
            var network = new OnnxBeatNetwork(session);
            network.Forward(new float[WarmUpFrames * 128], WarmUpFrames, new ParallelOptions());
            return network;
        }
        catch
        {
            session.Dispose();
            throw;
        }
    }
}
