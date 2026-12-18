namespace Sholto.StemWorker.Weights;

public interface IStemModelLocator
{
    /// <summary>The graph shipped beside the executable (<c>models/htdemucs_core.onnx</c>).</summary>
    string ShippedGraphPath { get; }

    /// <summary>The manifest shipped beside it.</summary>
    string ManifestPath { get; }

    /// <summary>Where the weights and the working copy of the graph live: <c>&lt;userData&gt;/models/htdemucs</c>.</summary>
    string ModelFolder { get; }

    /// <summary>The generated fp32 weights file.</summary>
    string WeightsPath { get; }

    /// <summary>The working copy of the graph, next to the weights, where ONNX Runtime finds its external data.</summary>
    string GraphPath { get; }

    /// <summary>Where Meta's checkpoint is downloaded to before it is converted and deleted.</summary>
    string CheckpointPath { get; }
}
