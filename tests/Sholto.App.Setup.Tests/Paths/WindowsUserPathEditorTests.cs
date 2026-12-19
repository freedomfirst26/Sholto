using System.Runtime.Versioning;
using Microsoft.Win32;
using Sholto.App.Setup.Paths;
using Sholto.TestSupport.Platform;

namespace Sholto.App.Setup.Tests.Paths;

public class WindowsUserPathEditorTests
{
    [WindowsOnlyFact("Writes HKCU in the Windows registry")]
    [SupportedOSPlatform("windows")]
    public void It_appends_once_and_keeps_the_kind_and_the_variables()
    {
        var keyName = @"Software\SholtoTests\" + Guid.NewGuid().ToString("N");
        var processPath = Environment.GetEnvironmentVariable("PATH");
        var broadcaster = new CountingBroadcaster();
        try
        {
            using (var key = Registry.CurrentUser.CreateSubKey(keyName))
                key.SetValue("Path", @"%USERPROFILE%\bin", RegistryValueKind.ExpandString);
            var editor = new WindowsUserPathEditor(keyName, new UserPathEntries(), broadcaster);

            Assert.True(editor.Add(@"C:\SholtoTestFf\bin"));
            Assert.True(editor.Add(@"C:\SholtoTestFf\bin"));

            using (var key = Registry.CurrentUser.OpenSubKey(keyName)!)
            {
                Assert.Equal(RegistryValueKind.ExpandString, key.GetValueKind("Path"));
                Assert.Equal(@"%USERPROFILE%\bin;C:\SholtoTestFf\bin",
                    key.GetValue("Path", "", RegistryValueOptions.DoNotExpandEnvironmentNames));
            }
            Assert.Equal(1, broadcaster.Count);
            Assert.StartsWith(@"C:\SholtoTestFf\bin;", Environment.GetEnvironmentVariable("PATH"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("PATH", processPath);
            Registry.CurrentUser.DeleteSubKeyTree(keyName, throwOnMissingSubKey: false);
        }
    }

    private sealed class CountingBroadcaster : ISettingChangeBroadcaster
    {
        public int Count { get; private set; }

        public void EnvironmentChanged() => Count++;
    }
}
