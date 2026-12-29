using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Jeopardy.App.Theme;

namespace Jeopardy.App.Controls;

// Lop phu tam dung (Pause) dang kinh mo (frosted blur):
// Chup man hinh hien tai roi lam mo manh de khong the doc duoc noi dung cau hoi hay bang diem phia duoi
public sealed class PauseOverlayControl : Panel
{
    private readonly NeonButton _btnResume;
    private readonly AuroraCardPanel _dialogCard;
    private Bitmap? _blurredSnapshot;
    private Control? _hiddenContent;

    public event EventHandler? ResumeRequested;

    public PauseOverlayControl()
    {
        Dock = DockStyle.Fill;
        Visible = false;
        DoubleBuffered = true;
        BackColor = Color.FromArgb(20, 30, 26);

        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.UserPaint |
            ControlStyles.ResizeRedraw,
            true);

        _dialogCard = new AuroraCardPanel
        {
            Size = new Size(540, 290),
            CornerRadius = 24,
            FillColor = Color.FromArgb(236, 15, 27, 22),
            BorderColor = AuroraTheme.NeonGreen,
            BorderWidth = 2.2f,
            Padding = new Padding(36, 28, 36, 28)
        };

        var inner = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.Transparent
        };
        inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 62f));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 60f));

        var pauseIcon = new PauseGlyphControl { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        inner.Controls.Add(pauseIcon, 0, 0);

        var lblTitle = AuroraTheme.CreateLabel(
            "Game Paused!",
            AuroraTheme.CreateDisplayFont(28f),
            AuroraTheme.NeonGreen,
            ContentAlignment.MiddleCenter);
        inner.Controls.Add(lblTitle, 0, 1);

        var lblSub = AuroraTheme.CreateLabel(
            "Resume the game to reveal what's hidden below\nand keep playing from right where you left off.",
            AuroraTheme.CreateBodyFont(11.5f, FontStyle.Bold),
            AuroraTheme.TextSecondary,
            ContentAlignment.MiddleCenter);
        inner.Controls.Add(lblSub, 0, 2);

        var btnHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        _btnResume = new NeonButton
        {
            Text = "▶   RESUME GAME",
            Size = new Size(276, 52),
            SurfaceBackColor = Color.FromArgb(15, 27, 22),
            SingleLineFit = true,
            IsPrimary = true,
            CornerRadius = 14,
            Font = AuroraTheme.CreateDisplayFont(13f)
        };
        _btnResume.Click += (_, _) => ResumeRequested?.Invoke(this, EventArgs.Empty);
        btnHost.Resize += (_, _) =>
        {
            _btnResume.Location = new Point((btnHost.Width - _btnResume.Width) / 2, (btnHost.Height - _btnResume.Height) / 2);
        };
        btnHost.Controls.Add(_btnResume);
        inner.Controls.Add(btnHost, 0, 3);

        _dialogCard.Controls.Add(inner);
        Controls.Add(_dialogCard);
        CenterCard();
    }

    public void ShowPaused(Form hostForm, Control? contentToHide = null)
    {
        Visible = false;
        _hiddenContent = contentToHide;

        if (_hiddenContent != null)
            _hiddenContent.Visible = true;

        CaptureAndBlurHost(hostForm);

        // An noi dung goc khi dang Pause de dam bao khong lo chu hay bi loi Z-order duoi WS_EX_COMPOSITED
        if (_hiddenContent != null)
            _hiddenContent.Visible = false;

        CenterCard();
        BringToFront();
        Visible = true;
        Invalidate();
        Update();
        _btnResume.Focus();
    }

    public void HidePaused()
    {
        Visible = false;
        if (_hiddenContent != null && !_hiddenContent.IsDisposed)
        {
            _hiddenContent.Visible = true;
            _hiddenContent = null;
        }
        _blurredSnapshot?.Dispose();
        _blurredSnapshot = null;
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        CenterCard();
    }

    private void CenterCard()
    {
        if (_dialogCard == null) return;
        _dialogCard.Location = new Point(
            Math.Max(0, (Width - _dialogCard.Width) / 2),
            Math.Max(0, (Height - _dialogCard.Height) / 2));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_blurredSnapshot != null)
        {
            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(_blurredSnapshot, ClientRectangle);
        }
        else
        {
            AuroraTheme.PaintAuroraBackground(e.Graphics, ClientRectangle);
        }

        // Lop kinh mo trong suot phu tren anh da blur de chu phia duoi khong the doc duoc nhung van thay anh sac nen
        using var veil = new SolidBrush(Color.FromArgb(148, 8, 16, 13));
        e.Graphics.FillRectangle(veil, ClientRectangle);
    }

    private void CaptureAndBlurHost(Form hostForm)
    {
        _blurredSnapshot?.Dispose();
        _blurredSnapshot = null;

        int w = hostForm.ClientSize.Width;
        int h = hostForm.ClientSize.Height;
        if (w <= 4 || h <= 4) return;

        using var raw = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        hostForm.DrawToBitmap(raw, new Rectangle(0, 0, w, h));

        // Giam do phan giai manh (1/14) + box blur 2 luot de lam mo hoan toan chu nhung van giu tone mau tong the
        int smallW = Math.Max(24, w / 14);
        int smallH = Math.Max(18, h / 14);
        using var small = new Bitmap(smallW, smallH, PixelFormat.Format32bppArgb);
        using (var gs = Graphics.FromImage(small))
        {
            gs.InterpolationMode = InterpolationMode.HighQualityBilinear;
            gs.DrawImage(raw, new Rectangle(0, 0, smallW, smallH));
        }

        ApplyFastBoxBlur(small, passes: 2);

        var upscaled = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var gu = Graphics.FromImage(upscaled))
        {
            gu.InterpolationMode = InterpolationMode.HighQualityBicubic;
            gu.DrawImage(small, new Rectangle(0, 0, w, h));
        }

        _blurredSnapshot = upscaled;
    }

    // Box blur 3x3 nhanh tren bo nho de lam mo an toan, khong dung unsafe pointer
    private static void ApplyFastBoxBlur(Bitmap bmp, int passes)
    {
        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        try
        {
            int stride = data.Stride;
            int byteCount = Math.Abs(stride) * bmp.Height;
            byte[] src = new byte[byteCount];
            byte[] dst = new byte[byteCount];
            Marshal.Copy(data.Scan0, src, 0, byteCount);

            for (int p = 0; p < passes; p++)
            {
                for (int y = 0; y < bmp.Height; y++)
                {
                    int yMin = Math.Max(0, y - 1);
                    int yMax = Math.Min(bmp.Height - 1, y + 1);
                    for (int x = 0; x < bmp.Width; x++)
                    {
                        int xMin = Math.Max(0, x - 1);
                        int xMax = Math.Min(bmp.Width - 1, x + 1);
                        int b = 0, g = 0, r = 0, count = 0;
                        for (int ny = yMin; ny <= yMax; ny++)
                        {
                            int rowOff = ny * stride;
                            for (int nx = xMin; nx <= xMax; nx++)
                            {
                                int idx = rowOff + nx * 4;
                                b += src[idx];
                                g += src[idx + 1];
                                r += src[idx + 2];
                                count++;
                            }
                        }
                        int outIdx = y * stride + x * 4;
                        dst[outIdx] = (byte)(b / count);
                        dst[outIdx + 1] = (byte)(g / count);
                        dst[outIdx + 2] = (byte)(r / count);
                        dst[outIdx + 3] = 255;
                    }
                }
                Buffer.BlockCopy(dst, 0, src, 0, byteCount);
            }

            Marshal.Copy(src, 0, data.Scan0, byteCount);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _blurredSnapshot?.Dispose();
            _blurredSnapshot = null;
        }
        base.Dispose(disposing);
    }

    private sealed class PauseGlyphControl : Control
    {
        public PauseGlyphControl()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int cx = Width / 2;
            int cy = Height / 2;
            using var brush = new SolidBrush(AuroraTheme.NeonGreen);
            using var p1 = BuildRoundedBar(new Rectangle(cx - 16, cy - 16, 11, 32), 4);
            using var p2 = BuildRoundedBar(new Rectangle(cx + 5, cy - 16, 11, 32), 4);
            e.Graphics.FillPath(brush, p1);
            e.Graphics.FillPath(brush, p2);
        }

        private static GraphicsPath BuildRoundedBar(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
