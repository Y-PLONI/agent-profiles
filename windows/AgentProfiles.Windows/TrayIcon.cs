using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace AgentProfiles.Windows;

/// <summary>
/// The notification-area icon: two bars, the session window on top and the
/// weekly one below, drawn as the Mac menu bar icon (UsageIcon.swift): one ink,
/// dark or light with the taskbar, dimmed for old or missing numbers. The
/// tooltip carries the numbers.
/// </summary>
public sealed class TrayIcon : IDisposable
{
    readonly Forms.NotifyIcon icon = new() { Visible = true, Text = "Agent Profiles" };
    Icon? current;

    public event Action? Clicked;
    public event Action? OpenSettings;
    public event Action? RefreshRequested;
    public event Action? QuitRequested;

    public TrayIcon()
    {
        icon.MouseUp += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) Clicked?.Invoke();
        };
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(L10n.Tr("Open"), null, (_, _) => Clicked?.Invoke());
        menu.Items.Add(L10n.Tr("Refresh"), null, (_, _) => RefreshRequested?.Invoke());
        menu.Items.Add(L10n.Tr("Settings…"), null, (_, _) => OpenSettings?.Invoke());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(L10n.Tr("Quit Agent Profiles"), null, (_, _) => QuitRequested?.Invoke());
        Rtl.Apply(menu);
        icon.ContextMenuStrip = menu;
        Update(null, null, "Agent Profiles");
    }

    /// <summary>The bars fill by what is left, or by what is used when <paramref name="showUsed"/>.</summary>
    public void Update(double? session, double? weekly, string tooltip, bool showUsed = false)
    {
        var next = Render(session, weekly, showUsed);
        icon.Icon = next;
        current?.Dispose();
        current = next;
        // Windows cuts tooltips at 127 characters.
        icon.Text = tooltip.Length > 127 ? tooltip[..126] + "…" : tooltip;
    }

    public void Notify(string title, string text, bool error = false) =>
        icon.ShowBalloonTip(5000, title, text, error ? Forms.ToolTipIcon.Warning : Forms.ToolTipIcon.Info);

    public static Icon Render(double? session, double? weekly, bool showUsed)
    {
        // Drawn at the size the taskbar shows (16 px at 100%, 20 at 125%), so nothing is resampled.
        var size = Math.Max(16, Forms.SystemInformation.SmallIconSize.Width);
        // The Mac's meters are 15×6 and 15×4 with 3 between them, snapped here to whole pixels.
        var scale = size / 16.0;
        int Pixels(double units) => (int)Math.Round(units * scale, MidpointRounding.AwayFromZero);
        int width = Pixels(15), top = Pixels(6), gap = Pixels(3), bottom = Pixels(4), line = Math.Max(1, Pixels(1));
        var x = (size - width) / 2;
        var y = (size - top - gap - bottom) / 2;
        // Old or failed numbers arrive as unknown, and dim the icon as on the Mac.
        var dimmed = session is null && weekly is null;
        using var bitmap = new Bitmap(size, size);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.Clear(Color.Transparent);
            DrawBar(graphics, new RectangleF(x, y, width, top), line, session, dimmed, showUsed);
            DrawBar(graphics, new RectangleF(x, y + top + gap, width, bottom), line, weekly, dimmed, showUsed);
        }
        var handle = bitmap.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(handle).Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    /// <summary>A faint track, a 1 pt outline, and a square-ended fill clipped to the capsule.</summary>
    static void DrawBar(Graphics graphics, RectangleF bounds, float line, double? left, bool dimmed, bool showUsed)
    {
        var ink = Theme.TaskbarIsLight ? Color.Black : Color.White;
        Color Ink(double alpha) => Color.FromArgb((int)Math.Round(alpha * 255), ink);
        using var path = Rounded(bounds);
        using (var brush = new SolidBrush(Ink(dimmed ? 0.18 : 0.28)))
            graphics.FillPath(brush, path);
        var inner = RectangleF.Inflate(bounds, -line / 2, -line / 2);
        using (var outline = Rounded(inner))
        using (var pen = new Pen(Ink(dimmed ? 0.28 : 0.44), line))
            graphics.DrawPath(pen, outline);
        if (left is not { } value) return;
        var shown = Math.Clamp(showUsed ? 100 - value : value, 0, 100);
        if (shown <= 0) return;
        var filled = (float)Math.Max(1, Math.Round(bounds.Width * shown / 100));
        graphics.SetClip(new RectangleF(bounds.X, bounds.Y, filled, bounds.Height));
        using (var brush = new SolidBrush(Ink(dimmed ? 0.55 : 1)))
            graphics.FillPath(brush, path);
        graphics.ResetClip();
    }

    static GraphicsPath Rounded(RectangleF bounds)
    {
        var radius = bounds.Height / 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, radius * 2, bounds.Height, 90, 180);
        path.AddArc(bounds.Right - radius * 2, bounds.Y, radius * 2, bounds.Height, 270, 180);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr handle);

    public void Dispose()
    {
        icon.Visible = false;
        icon.Dispose();
        current?.Dispose();
    }
}
