namespace Sholto.App.SystemResources;

/// <summary>The sampler for a platform with no reader (Windows today): never a reading, so the dot never shows.</summary>
public sealed class NullResourceSampler : IResourceSampler
{
    public ResourceSample? Sample() => null;
}
