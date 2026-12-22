using Microsoft.Win32;

namespace AudioGateway;

/// <summary>The per-user "run at sign-in" entry in the registry.</summary>
public static class Startup
{
    public const string BackgroundFlag = "--background";
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "AudioGateway";
    private static string Command => $"\"{Environment.ProcessPath}\" {BackgroundFlag}";

    public static bool Enabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
            return key?.GetValue(ValueName) as string == Command;
        }
        set
        {
            using var key = Registry.CurrentUser.CreateSubKey(KeyPath);
            if (value) key.SetValue(ValueName, Command);
            else key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}
