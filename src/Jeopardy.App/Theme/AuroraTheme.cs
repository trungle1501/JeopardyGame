using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Jeopardy.App.Theme;

// He thong chu de giao dien Galaxy Aurora (Den than + Xanh la diu mat, KHONG nga tim) va bo nap font Bungee
public static class AuroraTheme
{
    // Bang mau Galaxy Aurora diu mat (giam do tuong phan gat, giu net moc mac, uyen chuyen)
    public static readonly Color CanvasDark = Color.FromArgb(11, 17, 14);          // #0B110E
    public static readonly Color CanvasDeepGreen = Color.FromArgb(18, 30, 24);     // #121E18
    public static readonly Color CardSurface = Color.FromArgb(20, 32, 27);         // #14201B
    public static readonly Color CardSurfaceAlt = Color.FromArgb(27, 43, 36);      // #1B2B24
    public static readonly Color CardBorder = Color.FromArgb(44, 72, 60);          // #2C483C
    public static readonly Color NeonGreen = Color.FromArgb(82, 199, 136);         // #52C788 (Xanh cuc quang diu mat)
    public static readonly Color SelectedFill = Color.FromArgb(38, 105, 74);       // #26694A (Nen nut dang chon diu mat)
    public static readonly Color PrimaryFill = Color.FromArgb(46, 139, 87);        // #2E8B57 (Nut chinh START/APPLY)
    public static readonly Color EmeraldSoft = Color.FromArgb(52, 168, 122);       // #34A87A
    public static readonly Color AuroraCyan = Color.FromArgb(94, 196, 182);        // #5EC4B6
    public static readonly Color GoldAccent = Color.FromArgb(226, 183, 91);        // #E2B75B (Vang am diu)
    public static readonly Color DangerRed = Color.FromArgb(217, 98, 98);          // #D96262 (Do diu)
    public static readonly Color DangerFill = Color.FromArgb(128, 42, 46);         // #802A2E
    public static readonly Color DangerDark = Color.FromArgb(34, 15, 17);          // #220F11
    public static readonly Color TextPrimary = Color.FromArgb(226, 236, 231);      // #E2ECE7
    public static readonly Color TextSecondary = Color.FromArgb(154, 181, 168);    // #9AB5A8
    public static readonly Color TextOnPrimary = Color.FromArgb(242, 250, 246);    // #F2FAF6
    public static readonly Color DisabledTile = Color.FromArgb(17, 25, 21);        // #111915
    public static readonly Color DisabledText = Color.FromArgb(74, 98, 86);        // #4A6256

    // 4 mau the dap an kieu Quizizz diu mat, hai hoa voi phong cach Galaxy Xanh-Den
    public static readonly Color[] QuizOptionColors =
    {
        Color.FromArgb(24, 78, 68),   // A - Deep Sage Teal
        Color.FromArgb(28, 72, 92),   // B - Muted Ocean Slate
        Color.FromArgb(98, 76, 32),   // C - Soft Amber Ochre
        Color.FromArgb(30, 86, 56)    // D - Calm Forest Green
    };

    private static PrivateFontCollection? _fontCollection;
    private static FontFamily? _displayFamily;
    private static bool _initialized;

    // Bo nho dem Bitmap nen Aurora theo kich thuoc Form de resize/fullscreen muot ma 0ms giat lag
    private static readonly object _bgLock = new();
    private static Bitmap? _cachedBackground;
    private static Size _cachedBgSize;

    public static void InitializeFonts(string baseDirectory)
    {
        if (_initialized) return;
        _initialized = true;

        try
        {
            string fontPath = Path.Combine(baseDirectory, "assets", "fonts", "Bungee-Regular.ttf");
            if (File.Exists(fontPath))
            {
                _fontCollection = new PrivateFontCollection();
                _fontCollection.AddFontFile(fontPath);
                if (_fontCollection.Families.Length > 0)
                {
                    _displayFamily = _fontCollection.Families[0];
                }
            }
        }
        catch (Exception)
        {
            _displayFamily = null;
        }
    }

    public static Font CreateDisplayFont(float size, FontStyle style = FontStyle.Regular)
    {
        if (_displayFamily != null)
        {
            FontStyle safeStyle = _displayFamily.IsStyleAvailable(style) ? style : FontStyle.Regular;
            return new Font(_displayFamily, size, safeStyle, GraphicsUnit.Point);
        }
        return new Font("Bahnschrift", size, FontStyle.Bold, GraphicsUnit.Point);
    }

    public static Font CreateBodyFont(float size, FontStyle style = FontStyle.Regular)
    {
        return new Font("Segoe UI", size, style, GraphicsUnit.Point);
    }

    // Ve nen Galaxy Cuc Quang bang Bitmap cache (chi ve lai khi kich thuoc thuc su thay doi)
    public static void PaintAuroraBackground(Graphics g, Rectangle bounds)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        lock (_bgLock)
        {
            if (_cachedBackground == null || _cachedBgSize != bounds.Size)
            {
                _cachedBackground?.Dispose();
                _cachedBackground = RenderAuroraBitmap(bounds.Width, bounds.Height);
                _cachedBgSize = bounds.Size;
            }
            g.DrawImageUnscaled(_cachedBackground, 0, 0);
        }
    }

    private static Bitmap RenderAuroraBitmap(int width, int height)
    {
        var bmp = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, width, height);

        // 1. Nen gradient den than -> xanh reu toi diu mat
        using (var bgBrush = new LinearGradientBrush(rect, CanvasDark, CanvasDeepGreen, 135f))
        {
            g.FillRectangle(bgBrush, rect);
        }

        // 2. Dai cuc quang nhe nhang phia tren
        using (var path1 = new GraphicsPath())
        {
            path1.AddBezier(
                -width * 0.1f, height * 0.28f,
                width * 0.25f, height * 0.05f,
                width * 0.58f, height * 0.31f,
                width * 1.1f, height * 0.13f);
            path1.AddLine(width * 1.1f, height * 0.38f, -width * 0.1f, height * 0.52f);
            path1.CloseFigure();

            using var auroraBrush1 = new LinearGradientBrush(
                new Point(0, 0),
                new Point(width, height / 2),
                Color.FromArgb(18, 82, 199, 136),
                Color.FromArgb(6, 52, 168, 122));
            g.FillPath(auroraBrush1, path1);
        }

        // 3. Suong cuc quang mem o goc duoi phai
        using (var path2 = new GraphicsPath())
        {
            path2.AddEllipse(width * 0.48f, height * 0.52f, width * 0.65f, height * 0.55f);
            using var pgb = new PathGradientBrush(path2)
            {
                CenterColor = Color.FromArgb(14, 52, 168, 122),
                SurroundColors = new[] { Color.FromArgb(0, 11, 17, 14) }
            };
            g.FillPath(pgb, path2);
        }

        // 4. Cac cham sao nhe nhang moc mac
        using var starBrush = new SolidBrush(Color.FromArgb(48, 210, 240, 226));
        int[] starCoords =
        {
            7, 11, 14, 24, 22, 8, 31, 17, 45, 9, 58, 15, 72, 7, 84, 19, 92, 11,
            12, 68, 28, 82, 63, 77, 81, 88, 94, 62, 5, 44, 96, 36
        };
        for (int i = 0; i < starCoords.Length; i += 2)
        {
            float sx = width * (starCoords[i] / 100f);
            float sy = height * (starCoords[i + 1] / 100f);
            float sz = (i % 4 == 0) ? 2.0f : 1.3f;
            g.FillEllipse(starBrush, sx, sy, sz, sz);
        }

        return bmp;
    }

    // Tu dong co giam co chu neu van ban dai de dam bao KHONG BAO GIO bi cat chu hay dau "..."
    public static Font CreateFittedFont(Graphics g, string text, Font preferredFont, SizeF maxBounds, bool singleLine, float minSize = 7.5f)
    {
        if (string.IsNullOrEmpty(text) || maxBounds.Width <= 8 || maxBounds.Height <= 8)
            return new Font(preferredFont.FontFamily, preferredFont.Size, preferredFont.Style, GraphicsUnit.Point);

        using var sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        if (singleLine)
        {
            sf.FormatFlags = StringFormatFlags.NoWrap;
        }

        float size = preferredFont.Size;
        while (size > minSize)
        {
            using var candidate = new Font(preferredFont.FontFamily, size, preferredFont.Style, GraphicsUnit.Point);
            SizeF measured = singleLine
                ? g.MeasureString(text, candidate, new SizeF(10000, maxBounds.Height), sf)
                : g.MeasureString(text, candidate, (int)Math.Floor(maxBounds.Width), sf);

            if (measured.Width <= maxBounds.Width + 1f && measured.Height <= maxBounds.Height + 1f)
            {
                return new Font(preferredFont.FontFamily, size, preferredFont.Style, GraphicsUnit.Point);
            }
            size -= 0.75f;
        }

        return new Font(preferredFont.FontFamily, minSize, preferredFont.Style, GraphicsUnit.Point);
    }

    public static GraphicsPath CreateRoundedRectPath(Rectangle rect, int radius)
    {
        int safeR = Math.Max(1, Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2));
        int d = safeR * 2;
        var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    // Tao Label chuan Galaxy Aurora: UseCompatibleTextRendering = true (hien thi font Bungee khong cat dinh) & UseMnemonic = false (hien thi dau &)
    public static Label CreateLabel(
        string text,
        Font font,
        Color foreColor,
        ContentAlignment textAlign = ContentAlignment.MiddleLeft,
        DockStyle dock = DockStyle.Fill,
        Color? backColor = null)
    {
        return new Label
        {
            Text = text,
            Font = font,
            ForeColor = foreColor,
            TextAlign = textAlign,
            Dock = dock,
            AutoSize = false,
            UseMnemonic = false,
            UseCompatibleTextRendering = true,
            BackColor = backColor ?? Color.Transparent,
            Margin = new Padding(0)
        };
    }

    public static void ToggleFullscreen(Form form, ref bool isFullscreen)
    {
        isFullscreen = !isFullscreen;
        ApplyFullscreenState(form, isFullscreen);
    }

    public static void ApplyFullscreenState(Form form, bool isFullscreen)
    {
        form.SuspendLayout();
        if (isFullscreen)
        {
            form.FormBorderStyle = FormBorderStyle.None;
            form.WindowState = FormWindowState.Normal;
            form.Bounds = Screen.FromControl(form).Bounds;
        }
        else
        {
            form.FormBorderStyle = FormBorderStyle.Sizable;
            form.WindowState = FormWindowState.Maximized;
        }
        form.ResumeLayout(true);
    }

    // Hieu ung mo dan muot ma (Fade-in 120ms) cho cac cua so pop-up kieu jeopardyplay.com
    public static void AttachPopupFadeIn(Form form)
    {
        form.Opacity = 0.0;
        var fadeTimer = new System.Windows.Forms.Timer { Interval = 16 };
        fadeTimer.Tick += (_, _) =>
        {
            if (form.IsDisposed)
            {
                fadeTimer.Stop();
                fadeTimer.Dispose();
                return;
            }
            double next = form.Opacity + 0.14;
            if (next >= 1.0)
            {
                form.Opacity = 1.0;
                fadeTimer.Stop();
                fadeTimer.Dispose();
            }
            else
            {
                form.Opacity = next;
            }
        };
        form.Shown += (_, _) =>
        {
            if (!form.IsDisposed && form.Opacity < 1.0)
                fadeTimer.Start();
        };
        form.FormClosed += (_, _) =>
        {
            fadeTimer.Stop();
            fadeTimer.Dispose();
        };
        form.Disposed += (_, _) =>
        {
            fadeTimer.Stop();
            fadeTimer.Dispose();
        };
    }

    // Xoa va giai phong tai nguyen GDI+ cho toan bo control con truoc khi Clear() (chong leak HFONT/HWND)
    public static void ClearAndDispose(Control.ControlCollection controls)
    {
        while (controls.Count > 0)
        {
            Control child = controls[controls.Count - 1];
            controls.RemoveAt(controls.Count - 1);
            child.Dispose();
        }
    }

    // Cho async co ho tro tam dung (dung chung cho FrmGameBoard va FrmQuestionModal - DRY)
    public static async Task DelayWithPauseAsync(int totalMs, Func<bool> isPaused, CancellationToken ct)
    {
        int remaining = totalMs;
        while (remaining > 0)
        {
            await Task.Delay(100, ct);
            if (!isPaused())
                remaining -= 100;
        }
    }

    public static void DisposeResources()
    {
        lock (_bgLock)
        {
            _cachedBackground?.Dispose();
            _cachedBackground = null;
            _cachedBgSize = Size.Empty;
        }
        _fontCollection?.Dispose();
        _fontCollection = null;
        _displayFamily = null;
        _initialized = false;
        CategoryDoodleRenderer.DisposeCache();
    }
}
