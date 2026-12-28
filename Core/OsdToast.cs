using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace Mgx1000Bridge.Core;

/// <summary>
/// Tiny, click-through, non-focus-stealing HUD pill that fades in briefly when switching
/// G1000 PFD/MFD mode or COM1/COM2 / NAV1/NAV2 tuning banks. Never steals focus from MSFS
/// and never appears in Alt-Tab or the taskbar.
/// </summary>
internal sealed class OsdToast : Form
{
    private const int WsExNoActivate = 0x08000000;
    private const int WsExTopMost = 0x00000008;
    private const int WsExTransparent = 0x00000020;
    private const int WsExToolWindow = 0x00000080;

    private readonly System.Windows.Forms.Timer _timer;
    private string _label = "";
    private string _value = "";
    private int _ticksRemaining;

    public OsdToast()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(14, 16, 20);
        Size = new Size(210, 44);
        Opacity = 0;

        _timer = new System.Windows.Forms.Timer { Interval = 30 };
        _timer.Tick += OnTick;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WsExNoActivate | WsExTopMost | WsExTransparent | WsExToolWindow;
            return cp;
        }
    }

    public void Flash(string label, string value)
    {
        _label = label;
        _value = value;

        // Position near bottom-center of primary screen, cleanly above taskbar
        var area = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
        Location = new Point(
            area.Left + (area.Width - Width) / 2,
            area.Bottom - Height - 36);

        // Rounded window region
        using (var path = CreateRoundedPath(new Rectangle(0, 0, Width, Height), 12))
            Region = new Region(path);

        _ticksRemaining = 48; // ~1.44s total (hold ~1.0s, fade ~0.44s)
        Opacity = 0.94;
        Invalidate();
        if (!Visible) Show();
        _timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        _ticksRemaining--;
        if (_ticksRemaining <= 0)
        {
            _timer.Stop();
            Opacity = 0;
            Hide();
            return;
        }

        if (_ticksRemaining < 15)
        {
            Opacity = 0.94 * (_ticksRemaining / 15.0);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(1, 1, Width - 3, Height - 3);
        using var bg = new SolidBrush(Color.FromArgb(11, 12, 15));
        using var border = new Pen(Color.FromArgb(217, 70, 239), 1.75f);
        using var path = CreateRoundedPath(rect, 11);

        g.FillPath(bg, path);
        g.DrawPath(border, path);

        using var labelFont = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        using var valueFont = new Font("Segoe UI Semibold", 11.5f, FontStyle.Bold);
        using var labelBrush = new SolidBrush(Color.FromArgb(170, 176, 188));
        using var valueBrush = new SolidBrush(Color.FromArgb(217, 70, 239));

        var labelSize = g.MeasureString(_label, labelFont);
        var valueSize = g.MeasureString(_value, valueFont);
        float gap = 8f;
        float totalW = labelSize.Width + gap + valueSize.Width;
        float startX = (Width - totalW) / 2f;

        g.DrawString(_label, labelFont, labelBrush, startX, (Height - labelSize.Height) / 2f);
        g.DrawString(_value, valueFont, valueBrush, startX + labelSize.Width + gap, (Height - valueSize.Height) / 2f);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }

    private static GraphicsPath CreateRoundedPath(Rectangle r, int radius)
    {
        int d = radius * 2;
        var p = new GraphicsPath();
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}
