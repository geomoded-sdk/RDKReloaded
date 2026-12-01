using System.Drawing.Drawing2D;
using System.Drawing.Text;
using RdkReloaded.Experience;

namespace RdkReloaded.Preview;

internal sealed class DashboardPreviewForm : Form
{
    private const int SurfaceWidth = 1280;
    private const int SurfaceHeight = 720;

    private readonly Dashboard _dashboard = new();
    private readonly Dictionary<int, Font> _fonts = new();
    private readonly System.Windows.Forms.Timer _clock;
    private readonly Font _bootTitle;
    private readonly Font _bootStatus;
    private readonly Font _bootSmall;

    private BootExperience _boot = new();
    private bool _booting = true;

    public DashboardPreviewForm()
    {
        Text = "RDK Reloaded - Xbox 360 preview  (setas/WASD, Enter, Tab, H, Esc, Q)";
        ClientSize = new Size(SurfaceWidth, SurfaceHeight);
        MinimumSize = new Size(640, 360);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.Black;
        DoubleBuffered = true;
        KeyPreview = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

        _bootTitle = new Font("Segoe UI", 64, FontStyle.Bold, GraphicsUnit.Pixel);
        _bootStatus = new Font("Segoe UI", 22, FontStyle.Regular, GraphicsUnit.Pixel);
        _bootSmall = new Font("Segoe UI", 16, FontStyle.Regular, GraphicsUnit.Pixel);
        _clock = new System.Windows.Forms.Timer { Interval = 16 };
        _clock.Tick += OnClockTick;
        _clock.Start();
    }

    private void OnClockTick(object? sender, EventArgs e)
    {
        _boot.Update(TimeSpan.FromMilliseconds(_clock.Interval));
        if (_boot.Complete) EndBoot();
        Invalidate();
    }

    private void EndBoot()
    {
        _booting = false;
        _clock.Stop();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (_booting)
        {
            switch (keyData)
            {
                case Keys.Q:
                    Close();
                    return true;
                case Keys.F:
                    _boot.ReducedMotion = !_boot.ReducedMotion;
                    _boot.Reset();
                    Invalidate();
                    return true;
                default:
                    _boot.Skip();
                    EndBoot();
                    Invalidate();
                    return true;
            }
        }

        var handled = true;
        switch (keyData)
        {
            case Keys.Q: Close(); break;
            case Keys.R: _boot.Reset(); _booting = true; _clock.Start(); break;
            case Keys.F: _boot.ReducedMotion = !_boot.ReducedMotion; break;
            case Keys.Left: case Keys.A: _dashboard.Handle(InputButton.Left); break;
            case Keys.Right: case Keys.D: _dashboard.Handle(InputButton.Right); break;
            case Keys.Up: case Keys.W: _dashboard.Handle(InputButton.Up); break;
            case Keys.Down: case Keys.S: _dashboard.Handle(InputButton.Down); break;
            case Keys.Enter: case Keys.Space: _dashboard.Handle(InputButton.Confirm); break;
            case Keys.Escape: case Keys.Back: _dashboard.Handle(InputButton.Back); break;
            case Keys.Tab: _dashboard.Handle(InputButton.QuickMenu); break;
            case Keys.H: _dashboard.Handle(InputButton.SecretAbout); break;
            default: handled = false; break;
        }
        if (handled) Invalidate();
        return handled || base.ProcessCmdKey(ref msg, keyData);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.SmoothingMode = SmoothingMode.None;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

        var scale = Math.Min((float)ClientSize.Width / SurfaceWidth, (float)ClientSize.Height / SurfaceHeight);
        var offsetX = (ClientSize.Width - SurfaceWidth * scale) / 2f;
        var offsetY = (ClientSize.Height - SurfaceHeight * scale) / 2f;
        g.TranslateTransform(offsetX, offsetY);
        g.ScaleTransform(scale, scale);

        if (_booting)
        {
            DrawBoot(g);
            return;
        }

        var composition = Xbox360Composer.Compose(_dashboard.Frame);
        foreach (var command in composition.Commands)
        {
            var color = ToColor(command.Color);
            if (command.Kind == Xbox360DrawKind.Clear)
            {
                using var clear = new SolidBrush(color);
                g.FillRectangle(clear, 0, 0, SurfaceWidth, SurfaceHeight);
                continue;
            }
            if (command.Kind == Xbox360DrawKind.FillRect)
            {
                using var brush = new SolidBrush(color);
                g.FillRectangle(brush, command.Rect.X, command.Rect.Y, command.Rect.Width, command.Rect.Height);
                continue;
            }
            if (command.Kind == Xbox360DrawKind.Text && !string.IsNullOrEmpty(command.Text))
                DrawText(g, command, color);
        }
    }

    private void DrawBoot(Graphics g)
    {
        var frame = _boot.Frame;
        var luma = frame.BackgroundLuma;
        using (var background = new SolidBrush(Color.FromArgb(luma, luma, luma)))
            g.FillRectangle(background, 0, 0, SurfaceWidth, SurfaceHeight);

        var foreground = luma > 127 ? Color.Black : Color.White;
        using var brush = new SolidBrush(foreground);
        using var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        g.DrawString(frame.Headline, _bootTitle, brush, new RectangleF(0, 230, SurfaceWidth, 120), center);
        g.DrawString(frame.Status, _bootStatus, brush, new RectangleF(0, 372, SurfaceWidth, 56), center);
        g.DrawString($"FAN {frame.FanPercent:0}%  {frame.FanRpm} RPM (SIMULATED)", _bootSmall, brush, new RectangleF(0, 444, SurfaceWidth, 40), center);

        var bar = new RectangleF(440, 520, 400, 12);
        using (var barBack = new SolidBrush(luma > 127 ? Color.FromArgb(60, 0, 0, 0) : Color.FromArgb(80, 255, 255, 255)))
            g.FillRectangle(barBack, bar);
        using (var barFill = new SolidBrush(luma > 127 ? Color.FromArgb(0x10, 0x7C, 0x10) : Color.FromArgb(0x4C, 0xD4, 0x4C)))
            g.FillRectangle(barFill, bar.X, bar.Y, (float)(bar.Width * frame.FanPercent / 100.0), bar.Height);

        g.DrawString("SPACE skip - F reduced flash - R replay", _bootSmall, brush, new RectangleF(0, 600, SurfaceWidth, 40), center);
    }

    private void DrawText(Graphics g, Xbox360DrawCommand command, Color color)
    {
        var font = GetFont(command.TextSizeSp);
        using var brush = new SolidBrush(color);
        using var format = new StringFormat(StringFormatFlags.NoWrap);
        format.Trimming = StringTrimming.EllipsisCharacter;
        switch (command.Role)
        {
            case "system-status":
                format.Alignment = StringAlignment.Far;
                format.LineAlignment = StringAlignment.Center;
                break;
            case "section-title":
            case "footer-text":
                format.LineAlignment = StringAlignment.Center;
                break;
            case "guide-row-detail":
                format.LineAlignment = StringAlignment.Far;
                break;
            default:
                format.LineAlignment = StringAlignment.Near;
                break;
        }
        var rect = new RectangleF(command.Rect.X, command.Rect.Y, command.Rect.Width, command.Rect.Height);
        g.DrawString(command.Text, font, brush, rect, format);
    }

    private Font GetFont(int sizeSp)
    {
        var size = Math.Clamp(sizeSp, 10, 72);
        if (!_fonts.TryGetValue(size, out var font))
        {
            font = new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel);
            _fonts[size] = font;
        }
        return font;
    }

    private static Color ToColor(Xbox360Color color) => Color.FromArgb(color.A, color.R, color.G, color.B);

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _clock.Dispose();
            _bootTitle.Dispose();
            _bootStatus.Dispose();
            _bootSmall.Dispose();
            foreach (var font in _fonts.Values) font.Dispose();
        }
        base.Dispose(disposing);
    }
}
