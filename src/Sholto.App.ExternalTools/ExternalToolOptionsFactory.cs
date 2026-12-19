namespace Sholto.App.ExternalTools;

/// <summary>
/// Builds <see cref="ExternalToolOptions"/> — the platform defaults, and the env-var
/// overrides on top of them.
///
/// Split out so the options type is a plain value: a POCO that carries settings and
/// decides nothing. Knowing what a Linux box looks like, what a Windows box looks
/// like, which one we are on, and which environment variables may override it, is a
/// separate job from being the settings — and it is a job that happens exactly once,
/// at the composition root.
/// </summary>
public sealed class ExternalToolOptionsFactory(IExternalToolCatalog catalog) : IExternalToolOptionsFactory
{
    private readonly IExternalToolCatalog _catalog = catalog;

    /// <summary>Prepended to the search directories when set, so an override binary is
    /// found before every platform default without touching <c>~/.local/bin</c>.</summary>
    public const string ToolPathVariable = "SHOLTO_TOOL_PATH";

    /// <summary>Replaces the cache root entirely when set.</summary>
    public const string CacheRootVariable = "SHOLTO_CACHE_ROOT";

    /// <summary>What the composition root calls: platform defaults with any env-var
    /// overrides applied. Both variables default to today's values, so an unset
    /// environment behaves exactly as before.
    ///
    /// Deliberately NOT extended to <c>StemWorkerTool.ModelDir</c> or the stem filenames —
    /// those are the stem worker's own pinned output contract (mirrored by
    /// <c>sholto-deps.sh</c>), not a machine fact. A settable knob there would be a
    /// silent-failure mode, not a convenience.</summary>
    public ExternalToolOptions FromEnvironment()
    {
        var defaults = ForCurrentPlatform();
        var toolPath = Environment.GetEnvironmentVariable(ToolPathVariable);
        var cacheRoot = Environment.GetEnvironmentVariable(CacheRootVariable);
        if (toolPath is null && cacheRoot is null) return defaults;

        return new ExternalToolOptions
        {
            SearchDirectories = toolPath is null
                ? defaults.SearchDirectories
                : new[] { toolPath }.Concat(defaults.SearchDirectories).ToList(),
            ExecutableSuffix = defaults.ExecutableSuffix,
            CacheRoot = cacheRoot ?? defaults.CacheRoot,
            Tools = defaults.Tools,
        };
    }

    /// <summary>Defaults for the platform this process is actually running on.</summary>
    public ExternalToolOptions ForCurrentPlatform() =>
        OperatingSystem.IsWindows() ? Windows() : Linux();

    /// <summary>Search order: <c>~/.local/bin</c>, <c>/usr/local/bin</c>, <c>/usr/bin</c>,
    /// then <c>PATH</c>. <c>sholto-deps.sh</c>'s <c>deps_find_binary</c> mirrors this
    /// order — the two must not drift.</summary>
    public ExternalToolOptions Linux() => new()
    {
        SearchDirectories =
        [
            AppContext.BaseDirectory,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin"),
            "/usr/local/bin",
            "/usr/bin",
        ],
        ExecutableSuffix = "",
        Tools = _catalog.All,
        CacheRoot = DefaultCacheRoot(),
    };

    /// <summary>The folder of the running executable first (the stem worker ships beside it), then `%USERPROFILE%\.local\bin`.
    /// ffmpeg is left to <c>PATH</c>: Windows has no convention of dropping a bare executable into a well-known root.</summary>
    public ExternalToolOptions Windows() => new()
    {
        SearchDirectories =
        [
            AppContext.BaseDirectory,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin"),
        ],
        ExecutableSuffix = ".exe",
        Tools = _catalog.All,
        CacheRoot = DefaultCacheRoot(),
    };

    private string DefaultCacheRoot() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "sholto");
}
