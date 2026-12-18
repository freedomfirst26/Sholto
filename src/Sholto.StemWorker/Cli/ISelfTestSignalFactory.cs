using Sholto.StemWorker.Input;

namespace Sholto.StemWorker.Cli;

public interface ISelfTestSignalFactory
{
    StereoAudio Create(TimeSpan length);
}
