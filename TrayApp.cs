using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using Mgx1000Bridge.Core;
using Mgx1000Bridge.Native;

namespace Mgx1000Bridge;

public sealed class TrayApp : ApplicationContext
{
    private const int LongPressThresholdMs = 700;

    private readonly NotifyIcon _tray;
    private readonly ContextMenuStrip _menu;
    private readonly Mgx1000Hid _hid;
    private readonly SimConnectApi _sim;
    private readonly ProfileManager _profiles;
    private readonly SynchronizationContext _ui;
    private readonly OsdToast _osd;
    private bool _osdEnabled = true;

    private readonly object _pressGate = new();
    private readonly Dictionary<string, CancellationTokenSource> _holdTimers = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, bool> _longFired = new(StringComparer.OrdinalIgnoreCase);

    private Icon? _currentIcon;
    private (bool Hid, bool Sim)? _lastIconState;

    public TrayApp(string profilesDir)
    {
        _ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();

        _profiles = new ProfileManager(profilesDir);
        _hid = new Mgx1000Hid();
        _sim = new SimConnectApi();
        _osd = new OsdToast();

        _menu = new ContextMenuStrip();
        _tray = new NotifyIcon
        {
            ContextMenuStrip = _menu,
            Visible = true
        };

        _hid.ConnectionChanged += _ => PostRefresh();
        _sim.ConnectionChanged += _ => PostRefresh();
        _sim.AircraftChanged += (title, model) => _profiles.OnAircraftChanged(title, model);
        _profiles.StateChanged += PostRefresh;
        _profiles.StatusFlash += (label, value) =>
        {
            if (_osdEnabled) _ui.Post(_ => _osd.Flash(label, value), null);
        };

        _hid.ButtonPressed += OnButtonPressed;
        _hid.ButtonReleased += OnButtonReleased;

        RefreshTray();

        _hid.Start();
        _sim.Start();
    }

    private void OnButtonPressed(int id, string name)
    {
        if (_profiles.DebugLogging)
            Log.Info($"HID PRESS #{id} ({name})");

        if (!_profiles.HasLongPress(name))
        {
            _profiles.Execute(name, isLongPress: false, _sim);
            return;
        }

        // Button has a long-press binding: wait to see if held >= LongPressThresholdMs
        CancellationTokenSource cts;
        lock (_pressGate)
        {
            _longFired[name] = false;
            if (_holdTimers.Remove(name, out var old))
            {
                old.Cancel();
                old.Dispose();
            }
            cts = new CancellationTokenSource();
            _holdTimers[name] = cts;
        }

        Task.Delay(LongPressThresholdMs, cts.Token).ContinueWith(t =>
        {
            if (t.IsCanceled) return;
            bool shouldFire = false;
            lock (_pressGate)
            {
                if (_holdTimers.TryGetValue(name, out var activeCts) && ReferenceEquals(activeCts, cts))
                {
                    _longFired[name] = true;
                    shouldFire = true;
                }
            }
            if (shouldFire)
                _profiles.Execute(name, isLongPress: true, _sim);
        }, TaskScheduler.Default);
    }

    private void OnButtonReleased(int id, string name)
    {
        bool fireShort = false;
        lock (_pressGate)
        {
            if (_holdTimers.Remove(name, out var cts))
            {
                cts.Cancel();
                cts.Dispose();
            }

            if (_longFired.Remove(name, out var fired) && !fired)
                fireShort = true;
        }

        if (fireShort)
            _profiles.Execute(name, isLongPress: false, _sim);
    }

    private void PostRefresh()
    {
        _ui.Post(_ => RefreshTray(), null);
    }

    private void RefreshTray()
    {
        var active = _profiles.ActiveProfile;
        bool hidOk = _hid.Connected;
        bool simOk = _sim.Connected;

        // Tray tooltip (max 63 chars in WinForms NotifyIcon)
        bool isG1000 = active.Id.Contains("g1000", StringComparison.OrdinalIgnoreCase);
        string profileLabel = isG1000 ? $"{active.Name} ({_profiles.G1000Unit})" : active.Name;
        string hwText = hidOk ? "MGX1000" : "MGX1000 (no panel)";
        string simText = simOk
            ? (string.IsNullOrWhiteSpace(_sim.AircraftTitle) ? "MSFS" : _sim.AircraftTitle)
            : "Waiting for MSFS";
        string tip = $"{hwText} | {profileLabel} | {simText}";
        if (tip.Length > 63) tip = tip.Substring(0, 60) + "...";
        _tray.Text = tip;

        // Update dynamic status icon only when connection state actually changes
        var iconState = (hidOk, simOk);
        if (_lastIconState != iconState)
        {
            _lastIconState = iconState;
            var newIcon = CreateTrayIcon(hidOk, simOk);
            _tray.Icon = newIcon;
            if (_currentIcon != null)
            {
                Win32.DestroyIcon(_currentIcon.Handle);
                _currentIcon.Dispose();
            }
            _currentIcon = newIcon;
        }

        RebuildMenu();
    }

    private void RebuildMenu()
    {
        _menu.Items.Clear();

        var hwItem = new ToolStripMenuItem(_hid.Connected
            ? $"Hardware: {_hid.DeviceName}"
            : "Hardware: MGX1000 not detected")
        { Enabled = false };
        _menu.Items.Add(hwItem);

        var simLabel = _sim.Connected
            ? (string.IsNullOrWhiteSpace(_sim.AircraftTitle)
                ? "Sim: MSFS Connected"
                : $"Sim: {_sim.AircraftTitle}")
            : "Sim: Waiting for MSFS 2024...";
        _menu.Items.Add(new ToolStripMenuItem(simLabel) { Enabled = false });

        _menu.Items.Add(new ToolStripSeparator());

        // Profile selector submenu
        var active = _profiles.ActiveProfile;
        var modeLabel = _profiles.ManualProfileId == null ? $"Auto ({active.Name})" : $"Locked: {active.Name}";
        var profileMenu = new ToolStripMenuItem($"Profile: {modeLabel}");

        var autoItem = new ToolStripMenuItem("Auto-Detect by Aircraft")
        {
            Checked = _profiles.ManualProfileId == null
        };
        autoItem.Click += (_, _) => _profiles.SetManualProfile(null);
        profileMenu.DropDownItems.Add(autoItem);
        profileMenu.DropDownItems.Add(new ToolStripSeparator());

        foreach (var p in _profiles.Profiles)
        {
            var item = new ToolStripMenuItem(p.Name)
            {
                Checked = string.Equals(_profiles.ManualProfileId, p.Id, StringComparison.OrdinalIgnoreCase)
            };
            string pid = p.Id;
            item.Click += (_, _) => _profiles.SetManualProfile(pid);
            profileMenu.DropDownItems.Add(item);
        }
        _menu.Items.Add(profileMenu);

        // Quick state toggles
        var comItem = new ToolStripMenuItem($"COM Tuning Bank: COM{_profiles.ComBank} (click to swap)");
        comItem.Click += (_, _) => _profiles.ToggleComBank();
        _menu.Items.Add(comItem);

        var navItem = new ToolStripMenuItem($"NAV Tuning Bank: NAV{_profiles.NavBank} (click to swap)");
        navItem.Click += (_, _) => _profiles.ToggleNavBank();
        _menu.Items.Add(navItem);

        var unitItem = new ToolStripMenuItem($"G1000 Target: {_profiles.G1000Unit} (click to swap)");
        unitItem.Click += (_, _) => _profiles.ToggleG1000Unit();
        _menu.Items.Add(unitItem);

        _menu.Items.Add(new ToolStripSeparator());

        var reloadItem = new ToolStripMenuItem("Reload Profiles");
        reloadItem.Click += (_, _) => _profiles.Reload();
        _menu.Items.Add(reloadItem);

        var openProfiles = new ToolStripMenuItem("Open Profiles Folder");
        openProfiles.Click += (_, _) => OpenPath(_profiles.ProfilesDir);
        _menu.Items.Add(openProfiles);

        var openLog = new ToolStripMenuItem("Open Log File");
        openLog.Click += (_, _) => OpenPath(Log.LogPath);
        _menu.Items.Add(openLog);

        var debugLog = new ToolStripMenuItem("Log Button Presses (Debug)")
        {
            Checked = _profiles.DebugLogging
        };
        debugLog.Click += (_, _) =>
        {
            _profiles.DebugLogging = !_profiles.DebugLogging;
            Log.Info($"Button debug logging {(_profiles.DebugLogging ? "enabled" : "disabled")}");
            RefreshTray();
        };
        _menu.Items.Add(debugLog);

        var osdItem = new ToolStripMenuItem("On-Screen Mode Pill (HUD)")
        {
            Checked = _osdEnabled
        };
        osdItem.Click += (_, _) =>
        {
            _osdEnabled = !_osdEnabled;
            RefreshTray();
        };
        _menu.Items.Add(osdItem);

        bool wasmInstalled = ModuleInstaller.IsInstalled();
        var wasmMenu = new ToolStripMenuItem(wasmInstalled
            ? "WASM Gauge Module: Installed"
            : "WASM Gauge Module: Not Installed");

        var installWasmItem = new ToolStripMenuItem(wasmInstalled
            ? "Reinstall WASM Module"
            : "Install WASM Module (for G1000/G3X/GNS530)");
        installWasmItem.Click += (_, _) =>
        {
            var err = ModuleInstaller.Install();
            if (err == null)
            {
                _tray.ShowBalloonTip(4000, "Magenta MGX1000",
                    "WASM Gauge Module installed. Restart MSFS if it is already running.",
                    ToolTipIcon.Info);
            }
            else
            {
                _tray.ShowBalloonTip(5000, "Magenta MGX1000", err, ToolTipIcon.Warning);
            }
            RefreshTray();
        };
        wasmMenu.DropDownItems.Add(installWasmItem);

        var pickCommunityItem = new ToolStripMenuItem("Choose MSFS Community Folder...");
        pickCommunityItem.Click += (_, _) =>
        {
            using var dlg = new FolderBrowserDialog
            {
                Description = "Select your MSFS Community folder",
                UseDescriptionForTitle = true,
                SelectedPath = ModuleInstaller.CommunityFolder() ?? ""
            };
            if (dlg.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(dlg.SelectedPath))
            {
                ModuleInstaller.SetCommunityOverride(dlg.SelectedPath);
                Log.Info($"Community folder set to {dlg.SelectedPath}");
                RefreshTray();
            }
        };
        wasmMenu.DropDownItems.Add(pickCommunityItem);
        _menu.Items.Add(wasmMenu);

        var startupItem = new ToolStripMenuItem("Start with Windows")
        {
            Checked = Startup.IsEnabled
        };
        startupItem.Click += (_, _) =>
        {
            Startup.SetEnabled(!Startup.IsEnabled);
            RefreshTray();
        };
        _menu.Items.Add(startupItem);

        _menu.Items.Add(new ToolStripSeparator());

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitThread();
        _menu.Items.Add(exitItem);
    }

    protected override void ExitThreadCore()
    {
        lock (_pressGate)
        {
            foreach (var cts in _holdTimers.Values)
            {
                cts.Cancel();
                cts.Dispose();
            }
            _holdTimers.Clear();
            _longFired.Clear();
        }
        _tray.Visible = false;
        _hid.Dispose();
        _sim.Dispose();
        _profiles.Dispose();
        _osd.Dispose();
        _tray.Dispose();
        if (_currentIcon != null)
        {
            Win32.DestroyIcon(_currentIcon.Handle);
            _currentIcon.Dispose();
        }
        base.ExitThreadCore();
    }

    private static void OpenPath(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Log.Warn($"Could not open {path}: {ex.Message}");
        }
    }

    private static Icon CreateTrayIcon(bool hidOk, bool simOk)
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            // Dark instrument bezel with Magenta Debrief accent
            using var bg = new SolidBrush(Color.FromArgb(11, 12, 15));
            using var border = new Pen(hidOk && simOk
                ? Color.FromArgb(217, 70, 239)   // Brand magenta: both live
                : hidOk
                    ? Color.FromArgb(135, 58, 145) // Dim magenta: hardware ready, waiting for sim
                    : Color.FromArgb(90, 95, 105), 2.5f); // Grey: hardware disconnected

            g.FillRoundedRectangle(bg, 2, 2, 28, 28, 6);
            g.DrawRoundedRectangle(border, 2, 2, 28, 28, 6);

            // Inner status indicator
            using var accent = new SolidBrush(hidOk && simOk
                ? Color.FromArgb(217, 70, 239)
                : hidOk
                    ? Color.FromArgb(155, 70, 165)
                    : Color.FromArgb(120, 125, 135));
            g.FillEllipse(accent, 11, 11, 10, 10);
        }

        IntPtr hIcon = bmp.GetHicon();
        return Icon.FromHandle(hIcon);
    }
}

internal static class GraphicsExtensions
{
    public static void FillRoundedRectangle(this Graphics g, Brush brush, float x, float y, float w, float h, float r)
    {
        using var path = RoundedRect(x, y, w, h, r);
        g.FillPath(brush, path);
    }

    public static void DrawRoundedRectangle(this Graphics g, Pen pen, float x, float y, float w, float h, float r)
    {
        using var path = RoundedRect(x, y, w, h, r);
        g.DrawPath(pen, path);
    }

    private static GraphicsPath RoundedRect(float x, float y, float w, float h, float r)
    {
        float d = r * 2;
        var path = new GraphicsPath();
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
