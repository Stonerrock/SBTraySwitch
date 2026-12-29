using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using SBTraySwitch.Models;

namespace SBTraySwitch.UI;

public static class TrayIconRenderer
{
    private static readonly Color BadgeTop = Color.FromArgb(255, 39, 39, 46);
    private static readonly Color BadgeBottom = Color.FromArgb(255, 20, 20, 24);
    private static readonly Color BadgeBorder = Color.FromArgb(210, 96, 102, 118);

    public static readonly Color HeadphonesAccent = Color.FromArgb(255, 56, 189, 248);  // #38BDF8
    public static readonly Color SpeakersAccent = Color.FromArgb(255, 245, 158, 11);   // #F59E0B
    public static readonly Color DisconnectedAccent = Color.FromArgb(255, 148, 163, 184);
    public static readonly Color ErrorDotColor = Color.FromArgb(255, 239, 68, 68);     // #EF4444

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon CreateTrayIcon(OutputMode mode, bool connected, int size = 32)
    {
        using Bitmap bitmap = RenderBadgeBitmap(mode, connected, size);
        IntPtr hIcon = bitmap.GetHicon();
        try
        {
            using Icon temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    public static Bitmap RenderBadgeBitmap(OutputMode mode, bool connected, int size)
    {
        var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);

        float s = size;
        float pad = s * 0.04f;
        float d = s - 2f * pad;

        using (var bgBrush = new LinearGradientBrush(new PointF(0, 0), new PointF(s, s), BadgeTop, BadgeBottom))
        {
            g.FillEllipse(bgBrush, pad, pad, d, d);
        }

        using (var borderPen = new Pen(BadgeBorder, Math.Max(1f, s * 0.04f)))
        {
            float inset = pad + s * 0.02f;
            g.DrawEllipse(borderPen, inset, inset, d - s * 0.04f, d - s * 0.04f);
        }

        if (!connected || mode == OutputMode.Unknown)
        {
            DrawHeadphonesGlyph(g, s, DisconnectedAccent);
            using var dotBrush = new SolidBrush(ErrorDotColor);
            float dotSize = s * 0.28f;
            g.FillEllipse(dotBrush, s - dotSize - pad, s - dotSize - pad, dotSize, dotSize);
            using var dotBorder = new Pen(BadgeBottom, Math.Max(1f, s * 0.04f));
            g.DrawEllipse(dotBorder, s - dotSize - pad, s - dotSize - pad, dotSize, dotSize);
        }
        else if (mode == OutputMode.Headphones)
        {
            DrawHeadphonesGlyph(g, s, HeadphonesAccent);
        }
        else
        {
            DrawSpeakersGlyph(g, s, SpeakersAccent);
        }

        return bmp;
    }

    public static Bitmap RenderAppLogoBitmap(int size = 128)
    {
        var bmp = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.Clear(Color.Transparent);

        float s = size;
        float pad = s * 0.04f;
        float d = s - 2f * pad;

        using (var bgBrush = new LinearGradientBrush(new PointF(0, 0), new PointF(s, s), BadgeTop, BadgeBottom))
        {
            g.FillEllipse(bgBrush, pad, pad, d, d);
        }

        using (var borderPen = new Pen(BadgeBorder, Math.Max(1f, s * 0.04f)))
        {
            float inset = pad + s * 0.015f;
            g.DrawEllipse(borderPen, inset, inset, d - s * 0.03f, d - s * 0.03f);
        }

        float hpPenW = Math.Max(1.5f, s * 0.095f);
        using (var hpPen = new Pen(HeadphonesAccent, hpPenW) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawArc(hpPen, s * 0.22f, s * 0.22f, s * 0.56f, s * 0.56f, 180f, 125f);
        }

        using (var hpBrush = new SolidBrush(HeadphonesAccent))
        {
            g.FillRectangle(hpBrush, s * 0.17f, s * 0.48f, s * 0.15f, s * 0.26f);
            g.FillEllipse(hpBrush, s * 0.17f, s * 0.43f, s * 0.15f, s * 0.10f);
            g.FillEllipse(hpBrush, s * 0.17f, s * 0.69f, s * 0.15f, s * 0.10f);
        }

        using (var spBrush = new SolidBrush(SpeakersAccent))
        {
            PointF[] pts =
            {
                new(s * 0.44f, s * 0.47f),
                new(s * 0.53f, s * 0.47f),
                new(s * 0.65f, s * 0.36f),
                new(s * 0.65f, s * 0.72f),
                new(s * 0.53f, s * 0.61f),
                new(s * 0.44f, s * 0.61f)
            };
            g.FillPolygon(spBrush, pts);
        }

        float wavePenW = Math.Max(1.2f, s * 0.065f);
        using (var wavePen = new Pen(SpeakersAccent, wavePenW) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawArc(wavePen, s * 0.59f, s * 0.42f, s * 0.18f, s * 0.24f, -55f, 110f);
            if (size >= 32)
            {
                g.DrawArc(wavePen, s * 0.61f, s * 0.34f, s * 0.26f, s * 0.40f, -50f, 100f);
            }
        }

        return bmp;
    }

    private static void DrawHeadphonesGlyph(Graphics g, float s, Color color)
    {
        float arcW = Math.Max(1.8f, s * 0.095f);
        using var arcPen = new Pen(color, arcW)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        g.DrawArc(arcPen, s * 0.22f, s * 0.21f, s * 0.56f, s * 0.50f, 180f, 180f);

        using var cupBrush = new SolidBrush(color);
        FillRoundedRect(g, cupBrush, s * 0.17f, s * 0.45f, s * 0.16f, s * 0.30f, s * 0.06f);
        FillRoundedRect(g, cupBrush, s * 0.67f, s * 0.45f, s * 0.16f, s * 0.30f, s * 0.06f);
    }

    private static void DrawSpeakersGlyph(Graphics g, float s, Color color)
    {
        using var brush = new SolidBrush(color);
        PointF[] cone =
        {
            new(s * 0.19f, s * 0.41f),
            new(s * 0.32f, s * 0.41f),
            new(s * 0.49f, s * 0.26f),
            new(s * 0.49f, s * 0.74f),
            new(s * 0.32f, s * 0.59f),
            new(s * 0.19f, s * 0.59f)
        };
        g.FillPolygon(brush, cone);

        float waveW = Math.Max(1.6f, s * 0.075f);
        using var wavePen = new Pen(color, waveW)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        g.DrawArc(wavePen, s * 0.43f, s * 0.36f, s * 0.22f, s * 0.28f, -55f, 110f);
        g.DrawArc(wavePen, s * 0.43f, s * 0.24f, s * 0.38f, s * 0.52f, -50f, 100f);
    }

    private static void FillRoundedRect(Graphics g, Brush brush, float x, float y, float w, float h, float radius)
    {
        float d = radius * 2f;
        using var path = new GraphicsPath();
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        g.FillPath(brush, path);
    }
}
