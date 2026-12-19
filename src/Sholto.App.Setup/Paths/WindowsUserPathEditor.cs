using System.Runtime.Versioning;
using System.Security;
using Microsoft.Win32;

namespace Sholto.App.Setup.Paths;

/// <summary>Adds a folder to <c>HKCU\&lt;environmentKey&gt;</c> <c>Path</c>: read with
/// <see cref="RegistryValueOptions.DoNotExpandEnvironmentNames"/> and written back as <c>REG_EXPAND_SZ</c>, so the
/// value keeps its type and its <c>%VARIABLES%</c> (<see cref="Environment.SetEnvironmentVariable(string, string?, EnvironmentVariableTarget)"/>
/// would flatten both). Then tells running programs the environment changed. The folder also goes at the front of this
/// process's PATH (install-deps.ps1's <c>Add-SholtoSessionPath</c>), so the self-test it starts finds the tool.</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsUserPathEditor(string environmentKey, UserPathEntries entries, ISettingChangeBroadcaster broadcaster)
    : IUserPathEditor
{
    private const string PathValue = "Path";
    private const string ProcessPathVariable = "PATH";

    private readonly string _environmentKey = environmentKey;
    private readonly UserPathEntries _entries = entries;
    private readonly ISettingChangeBroadcaster _broadcaster = broadcaster;

    public bool Add(string folder)
    {
        try
        {
            using (var key = Registry.CurrentUser.CreateSubKey(_environmentKey, writable: true))
            {
                var raw = key.GetValue(PathValue, "", RegistryValueOptions.DoNotExpandEnvironmentNames) as string ?? "";
                var next = _entries.WithFolder(raw, folder);
                if (next is not null)
                {
                    key.SetValue(PathValue, next, RegistryValueKind.ExpandString);
                    _broadcaster.EnvironmentChanged();
                }
            }
            AddToProcess(folder);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SecurityException)
        {
            return false;
        }
    }

    private void AddToProcess(string folder)
    {
        var current = Environment.GetEnvironmentVariable(ProcessPathVariable) ?? "";
        var rest = current.Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Where(entry => !string.Equals(entry.TrimEnd('\\'), folder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));
        Environment.SetEnvironmentVariable(ProcessPathVariable, string.Join(';', rest.Prepend(folder)));
    }
}
