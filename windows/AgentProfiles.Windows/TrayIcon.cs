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

    /// <summary>The bars fill by what is left, or by what is used when <paramref name="showUsed"/>.
    /// With a <paramref name="metric"/>, its percentage is drawn above them.</summary>
    public void Update(double? session, double? weekly, string tooltip, bool showUsed = false, string? metric = null)
    {
        var next = Render(session, weekly, showUsed, metric);
        icon.Icon = next;
        current?.Dispose();
        current = next;
        // Windows cuts tooltips at 127 characters.
        icon.Text = tooltip.Length > 127 ? tooltip[..126] + "…" : tooltip;
    }

    public void Notify(string title, string text, bool error = false) =>
        icon.ShowBalloonTip(5000, title, text, error ? Forms.ToolTipIcon.Warning : Forms.ToolTipIcon.Info);

    /// <summary>The share the number shows, falling back to the other window as the Mac does.</summary>
    static double? Metric(string metric, double? session, double? weekly) => metric switch
    {
        "weekly" => weekly ?? session,
        "tighter" => session is { } a && weekly is { } b ? Math.Min(a, b) : session ?? weekly,
        _ => session ?? weekly,
    };

    public static Icon Render(double? session, double? weekly, bool showUsed, string? metric = null, int? pixels = null)
    {
        // Drawn at the size the taskbar shows (16 px at 100%, 20 at 125%), so nothing is resampled.
        var size = pixels ?? Math.Max(16, Forms.SystemInformation.SmallIconSize.Width);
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
            // Unknown numbers keep the dimmed bars: there is nothing to write.
            if (metric is not null && Metric(metric, session, weekly) is { } share)
            {
                // The Mac has the meters and the number side by side; a square icon stacks them.
                var bar = Math.Max(2, Pixels(2.4));
                var between = Math.Max(1, Pixels(1));
                var meters = size - 2 * bar - between;
                DrawNumber(graphics, size, meters - between, Math.Clamp(showUsed ? 100 - share : share, 0, 100));
                DrawThinBar(graphics, new Rectangle(0, meters, size, bar), session, showUsed);
                DrawThinBar(graphics, new Rectangle(0, meters + bar + between, size, bar), weekly, showUsed);
            }
            else
            {
                DrawBar(graphics, new RectangleF(x, y, width, top), line, session, dimmed, showUsed);
                DrawBar(graphics, new RectangleF(x, y + top + gap, width, bottom), line, weekly, dimmed, showUsed);
            }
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

    /// <summary>Two or three pixels high: a track and a solid fill, with no room for an outline.</summary>
    static void DrawThinBar(Graphics graphics, Rectangle bounds, double? left, bool showUsed)
    {
        var ink = Theme.TaskbarIsLight ? Color.Black : Color.White;
        using (var track = new SolidBrush(Color.FromArgb(90, ink)))
            graphics.FillRectangle(track, bounds);
        if (left is not { } value) return;
        var shown = Math.Clamp(showUsed ? 100 - value : value, 0, 100);
        if (shown <= 0) return;
        using var fill = new SolidBrush(ink);
        graphics.FillRectangle(fill, bounds.X, bounds.Y, (int)Math.Max(1, Math.Round(bounds.Width * shown / 100)), bounds.Height);
    }

    /// <summary>The whole percent, as large as the space above the meters holds.</summary>
    static void DrawNumber(Graphics graphics, int size, int height, double share)
    {
        using var path = new GraphicsPath();
        using var family = new FontFamily("Segoe UI");
        path.AddString(Math.Round(share, MidpointRounding.AwayFromZero).ToString("0"), family, (int)FontStyle.Bold, 100,
                       PointF.Empty, StringFormat.GenericTypographic);
        var text = path.GetBounds();
        var scale = Math.Min(size / text.Width, height / text.Height);
        using var fit = new Matrix();
        fit.Translate((size - text.Width * scale) / 2, (height - text.Height * scale) / 2);
        fit.Scale(scale, scale);
        fit.Translate(-text.X, -text.Y);
        path.Transform(fit);
        using var brush = new SolidBrush(Theme.TaskbarIsLight ? Color.Black : Color.White);
        graphics.FillPath(brush, path);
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
