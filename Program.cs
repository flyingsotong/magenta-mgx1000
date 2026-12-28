using Mgx1000Bridge.Core;
using Mgx1000Bridge.Native;

namespace Mgx1000Bridge;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Log.Init();

        if (args.Any(a => a.Equals("--probe", StringComparison.OrdinalIgnoreCase)))
            return RunProbe(args);

        using var mutex = new Mutex(true, "Local\\Magenta_MGX1000_Bridge", out bool isNew);
        if (!isNew)
        {
            Log.Info("Another instance is already running; exiting.");
            return 0;
        }

        ApplicationConfiguration.Initialize();

        var profilesDir = Path.Combine(AppContext.BaseDirectory, "profiles");
        using var app = new TrayApp(profilesDir);
        Application.Run(app);
        return 0;
    }

    private static int RunProbe(string[] args)
    {
        Win32.AttachConsole(-1);
        int seconds = 15;
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i].Equals("--seconds", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(args[i + 1], out int s) && s > 0)
                seconds = s;
        }

        Console.WriteLine($"MGX1000 HID Probe — listening for {seconds}s (press buttons or turn knobs)...");
        using var hid = new Mgx1000Hid();
        hid.ConnectionChanged += ok =>
            Console.WriteLine(ok ? $"[CONNECTED] {hid.DeviceName}" : "[DISCONNECTED]");
        hid.ButtonPressed += (id, name) =>
            Console.WriteLine($"  PRESS   #{id,2}  {name}");
        hid.ButtonReleased += (id, name) =>
            Console.WriteLine($"  RELEASE #{id,2}  {name}");

        hid.Start();
        Thread.Sleep(seconds * 1000);
        Console.WriteLine("Probe finished.");
        return 0;
    }
}
