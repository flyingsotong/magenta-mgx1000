using System.Text;

namespace Mgx1000Bridge.Core;

internal static class Log
{
    private static readonly object Gate = new();
    private static string _logPath = "";

    public static string LogPath => _logPath;

    public static void Init()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MagentaMGX1000");
        Directory.CreateDirectory(dir);
        _logPath = Path.Combine(dir, "bridge.log");

        // Keep log tidy across launches (rotate if > 2 MB)
        try
        {
            if (File.Exists(_logPath) && new FileInfo(_logPath).Length > 2 * 1024 * 1024)
            {
                var prev = Path.Combine(dir, "bridge.prev.log");
                File.Move(_logPath, prev, overwrite: true);
            }
        }
        catch { /* non-fatal */ }

        Info("Magenta MGX1000 starting");
    }

    public static void Info(string msg) => Write("INFO", msg);
    public static void Warn(string msg) => Write("WARN", msg);
    public static void Error(string msg, Exception? ex = null) =>
        Write("ERR ", ex == null ? msg : $"{msg}: {ex.GetType().Name}: {ex.Message}");

    private static void Write(string level, string msg)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {msg}";
        lock (Gate)
        {
            try
            {
                if (!string.IsNullOrEmpty(_logPath))
                    File.AppendAllText(_logPath, line + Environment.NewLine, Encoding.UTF8);
            }
            catch { /* never crash on logging */ }
        }
    }
}
