namespace Sholto.App.Audio;

/// <summary>Sets environment variables in the real process environment, the one native libraries such as libpulse
/// read with getenv. <see cref="Environment.SetEnvironmentVariable(string, string?)"/> does not reach them on Linux.</summary>
public interface IProcessEnvironment
{
    /// <summary>Sets <paramref name="name"/> to <paramref name="value"/> for native code; false if it could not.</summary>
    bool Set(string name, string value);
}
