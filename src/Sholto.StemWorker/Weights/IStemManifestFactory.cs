namespace Sholto.StemWorker.Weights;

public interface IStemManifestFactory
{
    StemManifest Create(string json);
}
