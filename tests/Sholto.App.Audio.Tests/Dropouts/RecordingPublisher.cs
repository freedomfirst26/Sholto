using Sholto.Data;

namespace Sholto.App.Audio.Tests.Dropouts;

/// <summary>An <see cref="IEventPublisher"/> that keeps the <see cref="AudioDropout"/>s it is given.</summary>
internal sealed class RecordingPublisher : IEventPublisher
{
    public List<AudioDropout> Dropouts { get; } = [];

    public void Publish<T>(in T e) where T : struct, IEvent
    {
        if (e is AudioDropout dropout) Dropouts.Add(dropout);
    }
}
