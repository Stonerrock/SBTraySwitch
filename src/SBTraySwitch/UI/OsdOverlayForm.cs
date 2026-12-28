using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SBTraySwitch.Localization;
using SBTraySwitch.Models;

namespace SBTraySwitch.UI;

public sealed class OsdOverlayForm : Form
{
    private const int WsExTopMost = 0x00000008;
    private const int WsExTransparent = 0x00000020;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;

    private const int HoldDurationMs = 1400;
    private const int FadeStepMs = 20;
    private const double TargetOpacity = 0.94;
    private const double FadeStepOpacity = 0.08;

    private readonly Timer _holdTimer;
    private readonly Timer _fadeTimer;

    private OutputMode _mode = OutputMode.Headphones;
    private string _title = string.Empty;
    private string? _subtitle;
    private Bitmap? _iconBitmap;

    public OsdOverlayForm()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(24, 24, 27);
        Size = new Size(276, 74);
        Opacity = 0.0;

        _holdTimer = new Timer { Interval = HoldDurationMs };
        _holdTimer.Tick += (_, _) =>
        {
            _holdTimer.Stop();
            _fadeTimer?.Start();
        };

        _fadeTimer = new Timer { Interval = FadeStepMs };
        _fadeTimer.Tick += (_, _) =>
        {
            double next = Opacity - FadeStepOpacity;
            if (next <= 0.02)
            {
                _fadeTimer.Stop();
                Opacity = 0.0;
                Hide();
            }
            else
            {
                Opacity = next;
            }
        };
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= WsExTopMost | WsExToolWindow | WsExNoActivate | WsExTransparent;
            return cp;
        }
    }

    public void ShowStatus(OutputMode mode, string title, bool directModeActive)
    {
        _holdTimer.Stop();
        _fadeTimer.Stop();

        _mode = mode;
        _title = title;
        _subtitle = directModeActive ? Strings.DirectModeBadge : null;

        _iconBitmap?.Dispose();
        _iconBitmap = TrayIconRenderer.RenderBadgeBitmap(mode, connected: mode != OutputMode.Unknown, size: 42);

        UpdateRoundedRegion();
        PositionBottomCenter();

        Opacity = TargetOpacity;
        if (!Visible)
        {
            Show();
        }

        Invalidate();
        _holdTimer.Start();
    }

    private void PositionBottomCenter()
    {
        Screen screen = Screen.PrimaryScreen ?? Screen.FromPoint(Cursor.Position);
        Rectangle area = screen.WorkingArea;
        int x = area.Left + (area.Width - Width) / 2;
        int y = area.Bottom - Height - 36;
        Location = new Point(x, y);
    }

    private void UpdateRoundedRegion()
    {
        const int radius = 16;
        int d = radius * 2;
        using var path = new GraphicsPath();
        path.AddArc(0, 0, d, d, 180, 90);
        path.AddArc(Width - d, 0, d, d, 270, 90);
        path.AddArc(Width - d, Height - d, d, d, 0, 90);
        path.AddArc(0, Height - d, d, d, 90, 90);
        path.CloseFigure();

        Region?.Dispose();
        Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using (var bgBrush = new SolidBrush(Color.FromArgb(24, 24, 27)))
        {
            g.FillRectangle(bgBrush, ClientRectangle);
        }

        Color accent = _mode == OutputMode.Headphones
            ? TrayIconRenderer.HeadphonesAccent
            : _mode == OutputMode.Speakers
                ? TrayIconRenderer.SpeakersAccent
                : TrayIconRenderer.DisconnectedAccent;

        using (var borderPen = new Pen(Color.FromArgb(95, 113, 113, 122), 1.5f))
        {
            const int radius = 15;
            int d = radius * 2;
            using var path = new GraphicsPath();
            path.AddArc(1, 1, d, d, 180, 90);
            path.AddArc(Width - d - 2, 1, d, d, 270, 90);
            path.AddArc(Width - d - 2, Height - d - 2, d, d, 0, 90);
            path.AddArc(1, Height - d - 2, d, d, 90, 90);
            path.CloseFigure();
            g.DrawPath(borderPen, path);
        }

        if (_iconBitmap != null)
        {
            int iconY = (Height - _iconBitmap.Height) / 2;
            g.DrawImage(_iconBitmap, 18, iconY, _iconBitmap.Width, _iconBitmap.Height);
        }

        int textLeft = 74;
        using var titleFont = new Font("Segoe UI Semibold", 13.5f, FontStyle.Regular, GraphicsUnit.Point);
        using var titleBrush = new SolidBrush(Color.FromArgb(250, 250, 250));

        if (!string.IsNullOrEmpty(_subtitle))
        {
            g.DrawString(_title, titleFont, titleBrush, new PointF(textLeft, 15f));
            using var subFont = new Font("Segoe UI", 9.0f, FontStyle.Regular, GraphicsUnit.Point);
            using var subBrush = new SolidBrush(accent);
            g.DrawString(_subtitle, subFont, subBrush, new PointF(textLeft, 41f));
        }
        else
        {
            SizeF measured = g.MeasureString(_title, titleFont);
            float textY = (Height - measured.Height) / 2f - 1f;
            g.DrawString(_title, titleFont, titleBrush, new PointF(textLeft, textY));
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _holdTimer.Stop();
            _holdTimer.Dispose();
            _fadeTimer.Stop();
            _fadeTimer.Dispose();
            _iconBitmap?.Dispose();
            _iconBitmap = null;
        }

        base.Dispose(disposing);
    }
}
