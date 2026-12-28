using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using Mgx1000Bridge.Core;

namespace Mgx1000Bridge.Native;

/// <summary>
/// Overlapped USB HID reader for the MOZA MGX1000 Instrument Panel (VID 0x346E, PID 0x1304).
/// Opens the HID game controller interface with shared read/write so MOZA Cockpit can remain
/// running in the background for other MOZA devices (e.g. AB6 FFB stick).
/// </summary>
public sealed class Mgx1000Hid : IDisposable
{
    public const ushort VendorId = 0x346E;
    public const ushort ProductId = 0x1304;
    private const ushort ExpectedUsagePage = 0x0001;
    private const ushort ExpectedUsage = 0x0004;

    private readonly CancellationTokenSource _cts = new();
    private Thread? _thread;
    private volatile bool _connected;
    private string _deviceName = "MOZA MGX1000";

    public bool Connected => _connected;
    public string DeviceName => _deviceName;

    public event Action<bool>? ConnectionChanged;
    public event Action<int, string>? ButtonPressed;
    public event Action<int, string>? ButtonReleased;

    public void Start()
    {
        if (_thread != null) return;
        _thread = new Thread(ReadLoop)
        {
            Name = "MGX1000-HID",
            IsBackground = true
        };
        _thread.Start();
    }

    public void Dispose()
    {
        _cts.Cancel();
        _thread?.Join(1500);
        _cts.Dispose();
    }

    private void SetConnected(bool value)
    {
        if (_connected == value) return;
        _connected = value;
        ConnectionChanged?.Invoke(value);
    }

    private void ReadLoop()
    {
        var token = _cts.Token;
        while (!token.IsCancellationRequested)
        {
            var path = FindDevicePath();
            if (path == null)
            {
                SetConnected(false);
                WaitCancelable(2000, token);
                continue;
            }

            SafeFileHandle? handle = null;
            IntPtr preparsed = IntPtr.Zero;
            IntPtr waitEvent = IntPtr.Zero;

            try
            {
                handle = Win32.CreateFile(
                    path,
                    Win32.GenericRead,
                    Win32.FileShareRead | Win32.FileShareWrite,
                    IntPtr.Zero,
                    Win32.OpenExisting,
                    Win32.FileFlagOverlapped,
                    IntPtr.Zero);

                if (handle.IsInvalid)
                {
                    Log.Warn($"MGX1000 open failed (win32 {Marshal.GetLastWin32Error()})");
                    SetConnected(false);
                    WaitCancelable(2000, token);
                    continue;
                }

                var prod = new StringBuilder(128);
                if (Win32.HidD_GetProductString(handle, prod, (uint)(prod.Capacity * 2)))
                {
                    var trimmed = prod.ToString().TrimEnd('\0').Trim();
                    if (trimmed.Length > 0) _deviceName = trimmed;
                }

                if (!Win32.HidD_GetPreparsedData(handle, out preparsed))
                {
                    Log.Warn("MGX1000 HidD_GetPreparsedData failed");
                    WaitCancelable(2000, token);
                    continue;
                }

                var caps = new Win32.HidpCaps();
                if (Win32.HidP_GetCaps(preparsed, ref caps) != Win32.HidpStatusSuccess || caps.InputReportByteLength == 0)
                {
                    Log.Warn("MGX1000 HidP_GetCaps failed");
                    WaitCancelable(2000, token);
                    continue;
                }

                waitEvent = Win32.CreateEvent(IntPtr.Zero, true, false, null);
                if (waitEvent == IntPtr.Zero)
                {
                    WaitCancelable(2000, token);
                    continue;
                }

                Log.Info($"MGX1000 connected: {_deviceName} (report {caps.InputReportByteLength} bytes)");
                SetConnected(true);

                var buffer = new byte[caps.InputReportByteLength];
                var usages = new ushort[128];
                var prevPressed = new HashSet<int>();
                var currPressed = new HashSet<int>();
                bool firstReport = true;

                while (!token.IsCancellationRequested)
                {
                    Win32.ResetEvent(waitEvent);
                    var ov = new NativeOverlapped { EventHandle = waitEvent };

                    bool ok = Win32.ReadFile(handle, buffer, (uint)buffer.Length, out uint bytesRead, ref ov);
                    if (!ok)
                    {
                        int err = Marshal.GetLastWin32Error();
                        if (err != Win32.ErrorIoPending)
                        {
                            Log.Warn($"MGX1000 read failed (win32 {err}) — reconnecting");
                            break;
                        }

                        while (!token.IsCancellationRequested)
                        {
                            uint wait = Win32.WaitForSingleObject(waitEvent, 250);
                            if (wait == Win32.WaitObject0) break;
                            if (wait != Win32.WaitTimeout) break;
                        }

                        if (token.IsCancellationRequested)
                        {
                            Win32.CancelIoEx(handle, ref ov);
                            Win32.GetOverlappedResult(handle, ref ov, out _, true);
                            break;
                        }

                        if (!Win32.GetOverlappedResult(handle, ref ov, out bytesRead, false))
                        {
                            int err2 = Marshal.GetLastWin32Error();
                            Log.Warn($"MGX1000 overlapped read ended (win32 {err2}) — reconnecting");
                            break;
                        }
                    }

                    if (bytesRead == 0) continue;

                    uint usageCount = (uint)usages.Length;
                    int status = Win32.HidP_GetUsages(
                        Win32.HidpInput,
                        Win32.UsagePageButton,
                        0,
                        usages,
                        ref usageCount,
                        preparsed,
                        buffer,
                        bytesRead);

                    if (status != Win32.HidpStatusSuccess) continue;

                    currPressed.Clear();
                    for (int i = 0; i < usageCount; i++)
                        currPressed.Add(usages[i]);

                    if (firstReport)
                    {
                        // Sync initial state without firing spurious presses
                        prevPressed.Clear();
                        foreach (var id in currPressed) prevPressed.Add(id);
                        firstReport = false;
                        continue;
                    }

                    foreach (var id in currPressed)
                    {
                        if (!prevPressed.Contains(id))
                            ButtonPressed?.Invoke(id, MgxControls.NameOf(id));
                    }

                    foreach (var id in prevPressed)
                    {
                        if (!currPressed.Contains(id))
                            ButtonReleased?.Invoke(id, MgxControls.NameOf(id));
                    }

                    prevPressed.Clear();
                    foreach (var id in currPressed) prevPressed.Add(id);
                }
            }
            catch (Exception ex)
            {
                Log.Error("MGX1000 HID loop error", ex);
            }
            finally
            {
                SetConnected(false);
                if (waitEvent != IntPtr.Zero) Win32.CloseHandle(waitEvent);
                if (preparsed != IntPtr.Zero) Win32.HidD_FreePreparsedData(preparsed);
                handle?.Dispose();
            }

            WaitCancelable(1500, token);
        }
    }

    private static string? FindDevicePath()
    {
        Win32.HidD_GetHidGuid(out var hidGuid);
        var set = Win32.SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero,
            Win32.DigcfPresent | Win32.DigcfDeviceInterface);
        if (set == IntPtr.Zero || set == new IntPtr(-1)) return null;

        try
        {
            uint idx = 0;
            var iface = new Win32.SpDeviceInterfaceData { cbSize = Marshal.SizeOf<Win32.SpDeviceInterfaceData>() };

            while (Win32.SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref hidGuid, idx++, ref iface))
            {
                Win32.SetupDiGetDeviceInterfaceDetail(set, ref iface, IntPtr.Zero, 0, out uint req, IntPtr.Zero);
                if (req == 0) continue;

                IntPtr detail = Marshal.AllocHGlobal((int)req);
                try
                {
                    Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                    if (!Win32.SetupDiGetDeviceInterfaceDetail(set, ref iface, detail, req, out _, IntPtr.Zero))
                        continue;

                    string path = Marshal.PtrToStringUni(IntPtr.Add(detail, 4)) ?? "";
                    if (!path.Contains("vid_346e", StringComparison.OrdinalIgnoreCase) ||
                        !path.Contains("pid_1304", StringComparison.OrdinalIgnoreCase))
                        continue;

                    using var probe = Win32.CreateFile(
                        path, 0, Win32.FileShareRead | Win32.FileShareWrite,
                        IntPtr.Zero, Win32.OpenExisting, 0, IntPtr.Zero);
                    if (probe.IsInvalid) continue;

                    var attr = new Win32.HidAttributes { Size = Marshal.SizeOf<Win32.HidAttributes>() };
                    if (!Win32.HidD_GetAttributes(probe, ref attr)) continue;
                    if (attr.VendorID != VendorId || attr.ProductID != ProductId) continue;

                    if (Win32.HidD_GetPreparsedData(probe, out var ppd))
                    {
                        try
                        {
                            var caps = new Win32.HidpCaps();
                            if (Win32.HidP_GetCaps(ppd, ref caps) == Win32.HidpStatusSuccess &&
                                caps.UsagePage == ExpectedUsagePage &&
                                caps.Usage == ExpectedUsage)
                            {
                                return path;
                            }
                        }
                        finally
                        {
                            Win32.HidD_FreePreparsedData(ppd);
                        }
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(detail);
                }
            }
        }
        finally
        {
            Win32.SetupDiDestroyDeviceInfoList(set);
        }

        return null;
    }

    private static void WaitCancelable(int ms, CancellationToken token)
    {
        try { token.WaitHandle.WaitOne(ms); } catch { }
    }
}
