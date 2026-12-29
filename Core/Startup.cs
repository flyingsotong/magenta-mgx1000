using Microsoft.Win32;

namespace Mgx1000Bridge.Core;

public static class Startup
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "MagentaMGX1000";

    public static string Command =>
        $"\"{Environment.ProcessPath ?? "MagentaMGX1000.exe"}\"";

    public static bool IsEnabled
    {
        get
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKey);
                return key?.GetValue(ValueName) is string v && v.Length > 0;
            }
            catch { return false; }
        }
    }

    public static bool SetEnabled(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true)
                            ?? Registry.CurrentUser.CreateSubKey(RunKey);
            if (key == null) return false;
            if (enabled) key.SetValue(ValueName, Command);
            else key.DeleteValue(ValueName, throwOnMissingValue: false);
            key.DeleteValue("MGX1000Bridge", throwOnMissingValue: false);
            return true;
        }
        catch (Exception ex)
        {
            Log.Warn($"Startup toggle failed: {ex.Message}");
            return false;
        }
    }
}
