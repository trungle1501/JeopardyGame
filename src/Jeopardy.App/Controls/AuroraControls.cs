using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Jeopardy.App.Theme;
using Jeopardy.Core.Entities;

namespace Jeopardy.App.Controls;

// TableLayoutPanel da bat DoubleBuffered tuyet doi giup resize / phong to / thu nho muot ma, 0 nhap nhay duong ke
public sealed class AuroraTableLayoutPanel : TableLayoutPanel
{
    public AuroraTableLayoutPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        DoubleBuffered = true;
    }
}

// Panel bo goc chong nhay phong cach the kinh Galaxy Aurora (su dung BackColor cua Parent hoac nen dac de 0 giat)
public sealed class AuroraCardPanel : Panel
{
    public int CornerRadius { get; set; } = 16;
    public Color FillColor { get; set; } = AuroraTheme.CardSurface;
    public Color BorderColor { get; set; } = AuroraTheme.CardBorder;
    public float BorderWidth { get; set; } = 1.4f;

    public AuroraCardPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
        BackColor = AuroraTheme.CanvasDark;
        Padding = new Padding(16);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (Parent is Form)
        {
            // Blit dung phan vung cua the tu Bitmap nen Aurora da cache (sieu nhanh, 0 flicker)
            var state = e.Graphics.Save();
            e.Graphics.TranslateTransform(-Left, -Top);
            AuroraTheme.PaintAuroraBackground(e.Graphics, Parent.ClientRectangle);
            e.Graphics.Restore(state);
        }
        else
        {
            using var b = new SolidBrush(Parent?.BackColor ?? AuroraTheme.CanvasDark);
            e.Graphics.FillRectangle(b, ClientRectangle);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        var rect = new Rectangle(2, 2, Width - 5, Height - 5);
        if (rect.Width <= 4 || rect.Height <= 4) return;

        using var path = AuroraTheme.CreateRoundedRectPath(rect, CornerRadius);
        using var fill = new SolidBrush(FillColor);
        using var pen = new Pen(BorderColor, BorderWidth);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(pen, path);
    }
}

// Trang thai o diem sau khi da tra loi (giong bang claimed xanh/do tren jeopardyplay.com)
public enum TileClaimVisualState
{
    Available = 0,
    ClaimedCorrect = 1,
    ClaimedWrong = 2
}

// Nut bam bo goc thuan Control GDI+ (KHONG ke thua Button Win32 de loai bo 100% loi 2 goc vuong ben phai duoi WS_EX_COMPOSITED)
public sealed class NeonButton : Control
{
    private bool _isHovered;
    private bool _isPressed;
    private bool _isSelected;
    private bool _isBotHighlighted;
    private TileClaimVisualState _claimState = TileClaimVisualState.Available;

    public int CornerRadius { get; set; } = 12;
    public bool IsPrimary { get; set; }
    public bool IsDanger { get; set; }
    public Color SurfaceBackColor { get; set; } = AuroraTheme.CardSurface;
    public bool SingleLineFit { get; set; } = false;
    public bool ShowDiceIcon { get; set; } = false;

    public TileClaimVisualState ClaimState
    {
        get => _claimState;
        set
        {
            if (_claimState != value)
            {
                _claimState = value;
                Invalidate();
            }
        }
    }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                Invalidate();
            }
        }
    }

    public bool IsBotHighlighted
    {
        get => _isBotHighlighted;
        set
        {
            if (_isBotHighlighted != value)
            {
                _isBotHighlighted = value;
                Invalidate();
            }
        }
    }

    public NeonButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        DoubleBuffered = true;
        TabStop = true;
        Cursor = Cursors.Hand;
        BackColor = AuroraTheme.CardSurface;
        ForeColor = AuroraTheme.TextPrimary;
        Font = AuroraTheme.CreateDisplayFont(11f);
    }

    public void PerformClick()
    {
        if (Enabled && Visible)
        {
            OnClick(EventArgs.Empty);
        }
    }

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _isHovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _isHovered = false;
        _isPressed = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && Enabled)
        {
            _isPressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_isPressed)
        {
            _isPressed = false;
            Invalidate();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (Enabled && (e.KeyCode is Keys.Enter or Keys.Space))
        {
            PerformClick();
            e.Handled = true;
        }
    }

    protected override void OnPaintBackground(PaintEventArgs pevent)
    {
        Form? hostForm = FindForm();
        if (hostForm != null && SurfaceBackColor == AuroraTheme.CanvasDark)
        {
            Point screenPt = PointToScreen(Point.Empty);
            Point formPt = hostForm.PointToClient(screenPt);
            var state = pevent.Graphics.Save();
            pevent.Graphics.TranslateTransform(-formPt.X, -formPt.Y);
            AuroraTheme.PaintAuroraBackground(pevent.Graphics, hostForm.ClientRectangle);
            pevent.Graphics.Restore(state);
        }
        else
        {
            using var b = new SolidBrush(SurfaceBackColor);
            pevent.Graphics.FillRectangle(b, ClientRectangle);
        }
    }

    protected override void OnPaint(PaintEventArgs pevent)
    {
        var g = pevent.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(2, 2, Width - 5, Height - 5);
        if (rect.Width <= 4 || rect.Height <= 4) return;

        Color bg;
        Color border;
        Color txt;

        if (_isBotHighlighted)
        {
            bg = Color.FromArgb(46, 130, 118);
            border = AuroraTheme.GoldAccent;
            txt = AuroraTheme.TextOnPrimary;
        }
        else if (_claimState == TileClaimVisualState.ClaimedCorrect)
        {
            bg = Color.FromArgb(20, 56, 40);
            border = Color.FromArgb(58, 138, 96);
            txt = Color.FromArgb(148, 224, 182);
        }
        else if (_claimState == TileClaimVisualState.ClaimedWrong)
        {
            bg = Color.FromArgb(44, 20, 22);
            border = Color.FromArgb(132, 58, 62);
            txt = Color.FromArgb(216, 138, 138);
        }
        else if (!Enabled)
        {
            bg = AuroraTheme.DisabledTile;
            border = Color.FromArgb(30, 48, 40);
            txt = AuroraTheme.DisabledText;
        }
        else if (IsDanger)
        {
            bg = _isHovered ? Color.FromArgb(156, 52, 56) : AuroraTheme.DangerFill;
            border = AuroraTheme.DangerRed;
            txt = AuroraTheme.TextOnPrimary;
        }
        else if (IsPrimary)
        {
            bg = _isHovered ? Color.FromArgb(56, 158, 102) : AuroraTheme.PrimaryFill;
            border = AuroraTheme.NeonGreen;
            txt = AuroraTheme.TextOnPrimary;
        }
        else if (_isSelected)
        {
            bg = _isHovered ? Color.FromArgb(46, 122, 86) : AuroraTheme.SelectedFill;
            border = AuroraTheme.NeonGreen;
            txt = AuroraTheme.TextOnPrimary;
        }
        else
        {
            bg = _isHovered ? Color.FromArgb(34, 56, 46) : AuroraTheme.CardSurfaceAlt;
            border = _isHovered ? AuroraTheme.NeonGreen : AuroraTheme.CardBorder;
            txt = AuroraTheme.TextPrimary;
        }

        using var path = AuroraTheme.CreateRoundedRectPath(rect, CornerRadius);
        using var fill = new SolidBrush(bg);
        using var pen = new Pen(border, _isBotHighlighted || _isSelected || IsPrimary || _isHovered ? 2f : 1.3f);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);

        var textBounds = new RectangleF(
            rect.X + 10,
            rect.Y + 4,
            Math.Max(4, rect.Width - (ShowDiceIcon ? 48 : 20)),
            Math.Max(4, rect.Height - 8));
        using var fittedFont = AuroraTheme.CreateFittedFont(g, Text, Font, textBounds.Size, SingleLineFit, minSize: 7.5f);
        using var txtBrush = new SolidBrush(txt);
        using var sf = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.None
        };
        g.DrawString(Text, fittedFont, txtBrush, textBounds, sf);

        // Ve bieu tuong xuc sac 5 cham bang vector GDI+ o ben phai nut Pick a Host (khong loi font emoji)
        if (ShowDiceIcon && rect.Width >= 80 && rect.Height >= 24)
        {
            int dieSize = Math.Min(22, rect.Height - 12);
            var dieRect = new Rectangle(rect.Right - dieSize - 14, rect.Y + (rect.Height - dieSize) / 2, dieSize, dieSize);
            using var diePath = AuroraTheme.CreateRoundedRectPath(dieRect, 4);
            using var diePen = new Pen(txt, 1.4f);
            g.DrawPath(diePen, diePath);

            int pad = Math.Max(4, dieSize / 4);
            float pipR = Math.Max(2.2f, dieSize / 7f);
            using var pipBrush = new SolidBrush(txt);
            (int px, int py)[] pips =
            {
                (dieRect.Left + pad, dieRect.Top + pad),
                (dieRect.Right - pad, dieRect.Top + pad),
                (dieRect.Left + dieSize / 2, dieRect.Top + dieSize / 2),
                (dieRect.Left + pad, dieRect.Bottom - pad),
                (dieRect.Right - pad, dieRect.Bottom - pad)
            };
            foreach (var (px, py) in pips)
                g.FillEllipse(pipBrush, px - pipR / 2f, py - pipR / 2f, pipR, pipR);
        }
    }
}

// Control xuc sac 3D phang GDI+ co hieu ung xoay, nay va phat sang cuc quang khi tung chon Host
public sealed class AuroraDiceControl : Control
{
    private int _face = 5;
    private float _angleDegrees;
    private float _scale = 1.0f;
    private bool _isRolling;
    private bool _isLanded;

    public int CurrentFace
    {
        get => _face;
        set { _face = Math.Clamp(value, 1, 6); Invalidate(); }
    }

    public float AngleDegrees
    {
        get => _angleDegrees;
        set { _angleDegrees = value; Invalidate(); }
    }

    public float ScaleFactor
    {
        get => _scale;
        set { _scale = Math.Clamp(value, 0.7f, 1.35f); Invalidate(); }
    }

    public bool IsRolling
    {
        get => _isRolling;
        set { _isRolling = value; Invalidate(); }
    }

    public bool IsLanded
    {
        get => _isLanded;
        set { _isLanded = value; Invalidate(); }
    }

    public AuroraDiceControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
        BackColor = AuroraTheme.CardSurface;
        Size = new Size(140, 140);
    }

    protected override void OnPaintBackground(PaintEventArgs pevent)
    {
        using var b = new SolidBrush(BackColor);
        pevent.Graphics.FillRectangle(b, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float cx = Width / 2f;
        float cy = Height / 2f;
        float baseSize = Math.Min(Width, Height) * 0.64f * _scale;

        var state = g.Save();
        g.TranslateTransform(cx, cy);

        // Vong hao quang khi tung hoac khi da chot ket qua
        if (_isRolling || _isLanded)
        {
            float haloR = baseSize * 0.72f;
            Color haloColor = _isLanded ? Color.FromArgb(65, AuroraTheme.GoldAccent) : Color.FromArgb(55, AuroraTheme.NeonGreen);
            using var haloPen = new Pen(haloColor, 3.0f);
            g.DrawEllipse(haloPen, -haloR, -haloR, haloR * 2f, haloR * 2f);
        }

        g.RotateTransform(_angleDegrees);

        // Bong do nhe ben duoi vien xuc sac
        var shadowRect = new Rectangle((int)(-baseSize / 2f) + 4, (int)(-baseSize / 2f) + 6, (int)baseSize, (int)baseSize);
        using (var shadowPath = AuroraTheme.CreateRoundedRectPath(shadowRect, 16))
        using (var shadowBrush = new SolidBrush(Color.FromArgb(80, 0, 0, 0)))
        {
            g.FillPath(shadowBrush, shadowPath);
        }

        // Than xuc sac bo goc
        var dieRect = new Rectangle((int)(-baseSize / 2f), (int)(-baseSize / 2f), (int)baseSize, (int)baseSize);
        Color dieFill = _isLanded ? Color.FromArgb(26, 62, 46) : AuroraTheme.CardSurfaceAlt;
        Color dieBorder = _isLanded ? AuroraTheme.GoldAccent : (_isRolling ? AuroraTheme.NeonGreen : AuroraTheme.CardBorder);

        using var diePath = AuroraTheme.CreateRoundedRectPath(dieRect, 16);
        using var fillBrush = new SolidBrush(dieFill);
        using var borderPen = new Pen(dieBorder, _isLanded || _isRolling ? 2.6f : 1.8f);
        g.FillPath(fillBrush, diePath);
        g.DrawPath(borderPen, diePath);

        // Cac cham xuc sac 1..6 theo luoi chuan 3x3
        float offset = baseSize * 0.26f;
        float pipR = baseSize * 0.095f;
        Color pipColor = _isLanded ? AuroraTheme.GoldAccent : AuroraTheme.NeonGreen;
        using var pipBrush = new SolidBrush(pipColor);

        void DrawPip(float x, float y) => g.FillEllipse(pipBrush, x - pipR, y - pipR, pipR * 2f, pipR * 2f);

        if (_face is 1 or 3 or 5)
            DrawPip(0, 0);
        if (_face >= 2)
        {
            DrawPip(-offset, -offset);
            DrawPip(offset, offset);
        }
        if (_face >= 4)
        {
            DrawPip(offset, -offset);
            DrawPip(-offset, offset);
        }
        if (_face == 6)
        {
            DrawPip(-offset, 0);
            DrawPip(offset, 0);
        }

        g.Restore(state);
    }
}

// The chu de giong CATEGORY EDITOR tren jeopardyplay.com: hien thi tieu de, so cau E/M/H, cau hoi mau & trang thai chon
public sealed class CategoryCardButton : Control
{
    private bool _hovered;
    private bool _selected;

    public string CategoryId { get; }
    public string CategoryTitle { get; }
    public string StatsText { get; }
    public string SampleClue { get; }

    public bool IsSelected
    {
        get => _selected;
        set
        {
            if (_selected != value)
            {
                _selected = value;
                Invalidate();
            }
        }
    }

    public CategoryCardButton(CategoryPack pack)
    {
        CategoryId = pack.CategoryId;
        CategoryTitle = pack.CategoryName;
        int easy = pack.Questions.Count(q => q.Difficulty == "easy");
        int med = pack.Questions.Count(q => q.Difficulty == "medium");
        int hard = pack.Questions.Count(q => q.Difficulty == "hard");
        StatsText = $"{pack.Questions.Count} Clues  •  E:{easy}  M:{med}  H:{hard}";
        SampleClue = $"Sample: {pack.Questions[0].Prompt}";

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        BackColor = AuroraTheme.CanvasDark;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs pevent)
    {
        using var b = new SolidBrush(AuroraTheme.CanvasDark);
        pevent.Graphics.FillRectangle(b, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(2, 2, Width - 5, Height - 5);
        if (rect.Width <= 10 || rect.Height <= 10) return;

        Color bg = _selected
            ? Color.FromArgb(30, 82, 58)
            : (_hovered ? Color.FromArgb(26, 42, 35) : AuroraTheme.CardSurface);
        Color border = _selected ? AuroraTheme.NeonGreen : (_hovered ? AuroraTheme.EmeraldSoft : AuroraTheme.CardBorder);

        using var path = AuroraTheme.CreateRoundedRectPath(rect, 12);
        using var fillBrush = new SolidBrush(bg);
        using var borderPen = new Pen(border, _selected || _hovered ? 2f : 1.3f);
        g.FillPath(fillBrush, path);
        g.DrawPath(borderPen, path);

        // Tieu de chu de ben trai + dau tich hoac so luong ben phai
        var titleRect = new RectangleF(rect.X + 14, rect.Y + 8, Math.Max(20, rect.Width - 62), 26);
        using var baseTitleFont = AuroraTheme.CreateDisplayFont(11f);
        using var titleFont = AuroraTheme.CreateFittedFont(g, CategoryTitle, baseTitleFont, titleRect.Size, singleLine: true, minSize: 8.5f);
        using var titleBrush = new SolidBrush(_selected ? AuroraTheme.TextOnPrimary : AuroraTheme.NeonGreen);
        using var leftSf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
        g.DrawString(CategoryTitle, titleFont, titleBrush, titleRect, leftSf);

        if (_selected)
        {
            var checkRect = new Rectangle(rect.Right - 36, rect.Y + 9, 24, 24);
            using var checkPath = AuroraTheme.CreateRoundedRectPath(checkRect, 12);
            using var checkBg = new SolidBrush(AuroraTheme.NeonGreen);
            using var checkTxt = new SolidBrush(AuroraTheme.CanvasDark);
            using var centerSf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var checkFont = AuroraTheme.CreateBodyFont(10f, FontStyle.Bold);
            g.FillPath(checkBg, checkPath);
            g.DrawString("✓", checkFont, checkTxt, checkRect, centerSf);
        }

        // Thong ke E/M/H
        var statsRect = new RectangleF(rect.X + 14, rect.Y + 31, Math.Max(20, rect.Width - 28), 18);
        using var statsFont = AuroraTheme.CreateBodyFont(8.5f, FontStyle.Bold);
        using var statsBrush = new SolidBrush(AuroraTheme.GoldAccent);
        g.DrawString(StatsText, statsFont, statsBrush, statsRect, leftSf);

        // Cau hoi mau (tu dong co font nhe hoac cat duoi gon gang trong 1-2 dong khong cham vien)
        var sampleRect = new RectangleF(rect.X + 14, rect.Y + 50, Math.Max(20, rect.Width - 28), Math.Max(16, rect.Height - 56));
        using var sampleFont = AuroraTheme.CreateBodyFont(8.3f, FontStyle.Regular);
        using var sampleBrush = new SolidBrush(_selected ? AuroraTheme.TextPrimary : AuroraTheme.TextSecondary);
        using var wrapSf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter };
        g.DrawString(SampleClue, sampleFont, sampleBrush, sampleRect, wrapSf);
    }
}

// Thanh truot am luong GDI+: ho tro CA keo tha chuot (drag & drop) + click nhay vi tri + lan con lan chuot (MouseWheel)
public sealed class AuroraSlider : Control
{
    private int _value = 50;
    private bool _dragging;
    private bool _hovered;

    public event EventHandler? ValueChanged;

    public int Minimum { get; set; } = 0;
    public int Maximum { get; set; } = 100;

    public int Value
    {
        get => _value;
        set
        {
            int clamped = Math.Clamp(value, Minimum, Maximum);
            if (_value != clamped)
            {
                _value = clamped;
                Invalidate();
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public AuroraSlider()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        BackColor = AuroraTheme.CardSurface;
        Height = 34;
        MinimumSize = new Size(100, 30);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button == MouseButtons.Left)
        {
            _dragging = true;
            Capture = true;
            UpdateValueFromX(e.X);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging)
        {
            UpdateValueFromX(e.X);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_dragging)
        {
            _dragging = false;
            Capture = false;
            Invalidate();
        }
    }

    // Ho tro song song lan con lan chuot de tang giam +/-5%
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        int delta = e.Delta > 0 ? 5 : -5;
        Value = Math.Clamp(_value + delta, Minimum, Maximum);
    }

    private void UpdateValueFromX(int mouseX)
    {
        int trackLeft = 14;
        int trackRight = Math.Max(trackLeft + 1, Width - 14);
        double ratio = Math.Clamp((mouseX - trackLeft) / (double)(trackRight - trackLeft), 0.0, 1.0);
        Value = Minimum + (int)Math.Round(ratio * (Maximum - Minimum));
    }

    protected override void OnPaintBackground(PaintEventArgs pevent)
    {
        using var b = new SolidBrush(BackColor);
        pevent.Graphics.FillRectangle(b, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int trackLeft = 14;
        int trackWidth = Math.Max(10, Width - 28);
        int trackY = Height / 2 - 4;
        var trackRect = new Rectangle(trackLeft, trackY, trackWidth, 8);

        using var trackPath = AuroraTheme.CreateRoundedRectPath(trackRect, 4);
        using var trackBrush = new SolidBrush(AuroraTheme.CardSurfaceAlt);
        using var trackBorder = new Pen(AuroraTheme.CardBorder, 1f);
        g.FillPath(trackBrush, trackPath);
        g.DrawPath(trackBorder, trackPath);

        double ratio = Maximum > Minimum ? (_value - Minimum) / (double)(Maximum - Minimum) : 0.0;
        int fillW = Math.Max(8, (int)(trackWidth * ratio));
        var fillRect = new Rectangle(trackLeft, trackY, fillW, 8);
        using var fillPath = AuroraTheme.CreateRoundedRectPath(fillRect, 4);
        using var fillBrush = new SolidBrush(AuroraTheme.NeonGreen);
        g.FillPath(fillBrush, fillPath);

        int knobX = trackLeft + (int)(trackWidth * ratio);
        int knobR = _dragging || _hovered ? 10 : 8;
        var knobRect = new Rectangle(knobX - knobR, Height / 2 - knobR, knobR * 2, knobR * 2);
        using var knobBrush = new SolidBrush(AuroraTheme.TextOnPrimary);
        using var knobPen = new Pen(AuroraTheme.NeonGreen, 2.4f);
        g.FillEllipse(knobBrush, knobRect);
        g.DrawEllipse(knobPen, knobRect);
    }
}

// The dap an phong cach Quizizz: noi dung dap an luon can giua chuan trong o va tu dong co chu khong bi cat
public sealed class QuizizzOptionButton : Control
{
    private bool _hovered;
    private int _visualState; // 0 = Normal, 1 = Correct, 2 = Wrong, 3 = Dimmed

    public string OptionKey { get; set; } = "A";
    public string OptionText { get; set; } = string.Empty;
    public Color BaseColor { get; set; } = AuroraTheme.QuizOptionColors[0];
    public int OptionIndex { get; set; }

    public QuizizzOptionButton()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        BackColor = AuroraTheme.CanvasDark;
        Font = AuroraTheme.CreateBodyFont(13.5f, FontStyle.Bold);
    }

    public void SetVisualState(int state)
    {
        _visualState = state;
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hovered = false;
        Invalidate();
    }

    protected override void OnPaintBackground(PaintEventArgs pevent)
    {
        using var b = new SolidBrush(AuroraTheme.CanvasDark);
        pevent.Graphics.FillRectangle(b, ClientRectangle);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        var rect = new Rectangle(2, 2, Width - 5, Height - 5);
        if (rect.Width <= 6 || rect.Height <= 6) return;

        Color fill = _visualState switch
        {
            1 => AuroraTheme.PrimaryFill,
            2 => AuroraTheme.DangerFill,
            3 => Color.FromArgb(19, 28, 24),
            _ => _hovered ? ControlPaint.Light(BaseColor, 0.10f) : BaseColor
        };

        Color border = _visualState switch
        {
            1 => AuroraTheme.NeonGreen,
            2 => AuroraTheme.DangerRed,
            3 => Color.FromArgb(34, 48, 42),
            _ => _hovered ? AuroraTheme.NeonGreen : Color.FromArgb(55, 255, 255, 255)
        };

        Color textColor = _visualState switch
        {
            1 => AuroraTheme.TextOnPrimary,
            2 => AuroraTheme.TextOnPrimary,
            3 => AuroraTheme.DisabledText,
            _ => AuroraTheme.TextPrimary
        };

        using var path = AuroraTheme.CreateRoundedRectPath(rect, 14);
        using var fillBrush = new SolidBrush(fill);
        using var borderPen = new Pen(border, _hovered || _visualState is 1 or 2 ? 2.4f : 1.4f);
        g.FillPath(fillBrush, path);
        g.DrawPath(borderPen, path);

        // Huy hieu chu cai A/B/C/D o goc trai
        var badgeRect = new Rectangle(rect.X + 14, rect.Y + (rect.Height - 38) / 2, 38, 38);
        using var badgePath = AuroraTheme.CreateRoundedRectPath(badgeRect, 10);
        using var badgeBrush = new SolidBrush(_visualState == 1 ? Color.FromArgb(50, 0, 0, 0) : Color.FromArgb(70, 0, 0, 0));
        g.FillPath(badgeBrush, badgePath);

        using var badgeFont = AuroraTheme.CreateDisplayFont(13f);
        using var txtBrush = new SolidBrush(textColor);
        using var centerSf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(OptionKey, badgeFont, txtBrush, badgeRect, centerSf);

        // Can giua noi dung dap an trong phan con lai (doi xung 2 ben 64px de can tam the)
        int sideMargin = Math.Min(64, Math.Max(54, rect.Width / 7));
        var textRect = new RectangleF(rect.X + sideMargin, rect.Y + 8, Math.Max(20, rect.Width - sideMargin * 2), Math.Max(16, rect.Height - 16));
        using var fittedFont = AuroraTheme.CreateFittedFont(g, OptionText, Font, textRect.Size, singleLine: false, minSize: 8.5f);
        g.DrawString(OptionText, fittedFont, txtBrush, textRect, centerSf);
    }
}

// Control ve bieu tuong Dau lau canh bao Cau hoi Tu than (Death Question) bang GDI+
public sealed class SkullIconControl : Control
{
    public SkullIconControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
        Size = new Size(120, 120);
        BackColor = AuroraTheme.DangerDark;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        int cx = Width / 2;
        int cy = Height / 2 - 4;
        int r = Math.Min(Width, Height) / 2 - 14;

        using var glowPen = new Pen(Color.FromArgb(140, AuroraTheme.DangerRed), 3f);
        g.DrawEllipse(glowPen, cx - r - 6, cy - r - 6, (r + 6) * 2, (r + 6) * 2);

        using var boneBrush = new SolidBrush(Color.FromArgb(238, 240, 236));
        g.FillEllipse(boneBrush, cx - r + 4, cy - r + 4, (r - 4) * 2, (int)((r - 4) * 1.65));

        var jawRect = new Rectangle(cx - r / 2, cy + r / 3, r, r / 2 + 4);
        using var jawPath = AuroraTheme.CreateRoundedRectPath(jawRect, 8);
        g.FillPath(boneBrush, jawPath);

        using var darkBrush = new SolidBrush(AuroraTheme.DangerDark);
        int eyeR = Math.Max(8, r / 4);
        g.FillEllipse(darkBrush, cx - r / 2 + 3, cy - eyeR / 2 - 2, eyeR * 2 - 2, eyeR * 2 - 2);
        g.FillEllipse(darkBrush, cx + r / 2 - eyeR * 2 - 1, cy - eyeR / 2 - 2, eyeR * 2 - 2, eyeR * 2 - 2);

        using var redGlow = new SolidBrush(AuroraTheme.DangerRed);
        g.FillEllipse(redGlow, cx - r / 2 + 8, cy - 2, 6, 6);
        g.FillEllipse(redGlow, cx + r / 2 - eyeR - 3, cy - 2, 6, 6);

        Point[] nose = { new(cx, cy + 8), new(cx - 6, cy + 20), new(cx + 6, cy + 20) };
        g.FillPolygon(darkBrush, nose);

        using var toothPen = new Pen(AuroraTheme.DangerDark, 2.2f);
        for (int i = -1; i <= 1; i++)
        {
            int tx = cx + i * (r / 4);
            g.DrawLine(toothPen, tx, jawRect.Bottom - 14, tx, jawRect.Bottom);
        }
    }
}

// Control ve buc vinh quang Podium phong cach Kahoot diu mat + nang buc muot ma
public sealed class PodiumStageControl : Control
{
    private readonly List<Participant> _standings = new();
    private readonly System.Windows.Forms.Timer _animTimer;
    private readonly List<(float X, float Y, float Vy, float Size, Color Color)> _confetti = new();
    private float _progress;

    public PodiumStageControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        DoubleBuffered = true;
        BackColor = AuroraTheme.CanvasDark;
        _animTimer = new System.Windows.Forms.Timer { Interval = 25 };
        _animTimer.Tick += OnAnimationTick;
    }

    public void SetStandingsAndAnimate(IReadOnlyList<Participant> rankedStandings)
    {
        _standings.Clear();
        _standings.AddRange(rankedStandings);
        _progress = 0.25f;
        InitConfetti();
        _animTimer.Start();
        Invalidate();
    }

    private void InitConfetti()
    {
        _confetti.Clear();
        var rng = new Random();
        Color[] colors = { AuroraTheme.NeonGreen, AuroraTheme.GoldAccent, AuroraTheme.EmeraldSoft, AuroraTheme.AuroraCyan, AuroraTheme.TextPrimary };
        for (int i = 0; i < 36; i++)
        {
            _confetti.Add((
                (float)rng.NextDouble(),
                (float)rng.NextDouble() * -0.6f,
                0.008f + (float)rng.NextDouble() * 0.011f,
                4f + (float)rng.NextDouble() * 4.5f,
                colors[i % colors.Length]));
        }
    }

    private void OnAnimationTick(object? sender, EventArgs e)
    {
        if (_progress < 1f)
            _progress = Math.Min(1f, _progress + 0.035f);

        for (int i = 0; i < _confetti.Count; i++)
        {
            var c = _confetti[i];
            float ny = c.Y + c.Vy;
            if (ny > 1.05f) ny = -0.05f;
            _confetti[i] = (c.X, ny, c.Vy, c.Size, c.Color);
        }

        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using (var bg = new SolidBrush(AuroraTheme.CardSurface))
            g.FillRectangle(bg, ClientRectangle);

        foreach (var c in _confetti)
        {
            if (c.Y < 0 || c.Y > 1) continue;
            using var b = new SolidBrush(Color.FromArgb(145, c.Color));
            g.FillRectangle(b, c.X * Width, c.Y * Height, c.Size, c.Size * 1.3f);
        }

        if (_standings.Count == 0) return;

        float eased = 1f - (float)Math.Pow(1f - _progress, 3);
        int baseBottom = Height - 18;
        int colW = Math.Min(220, (Width - 90) / 3);
        int gap = 22;
        int centerX = Width / 2;

        int maxH1 = Math.Max(80, Height - 102);
        int maxH2 = (int)(maxH1 * 0.72f);
        int maxH3 = (int)(maxH1 * 0.52f);

        if (_standings.Count >= 2)
            DrawPillar(g, centerX - colW / 2 - gap - colW, baseBottom, colW, (int)(maxH2 * eased), "2ND", _standings[1], AuroraTheme.AuroraCyan, Color.FromArgb(24, 52, 46));

        if (_standings.Count >= 1)
            DrawPillar(g, centerX - colW / 2, baseBottom, colW, (int)(maxH1 * eased), "1ST", _standings[0], AuroraTheme.GoldAccent, Color.FromArgb(26, 68, 48));

        if (_standings.Count >= 3)
            DrawPillar(g, centerX + colW / 2 + gap, baseBottom, colW, (int)(maxH3 * eased), "3RD", _standings[2], Color.FromArgb(186, 146, 98), Color.FromArgb(26, 42, 36));
    }

    private static void DrawPillar(Graphics g, int x, int bottom, int width, int height, string rankText, Participant team, Color accent, Color fill)
    {
        int safeH = Math.Max(42, height);
        int top = bottom - safeH;
        var pillarRect = new Rectangle(x, top, width, safeH);

        using var path = AuroraTheme.CreateRoundedRectPath(pillarRect, 14);
        using var bgBrush = new SolidBrush(fill);
        using var borderPen = new Pen(accent, 2.0f);
        g.FillPath(bgBrush, path);
        g.DrawPath(borderPen, path);

        using var rankFont = AuroraTheme.CreateDisplayFont(22f);
        using var accentBrush = new SolidBrush(accent);
        using var centerSf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString(rankText, rankFont, accentBrush, pillarRect, centerSf);

        var nameRect = new RectangleF(x - 10, top - 64, width + 20, 32);
        var scoreRect = new RectangleF(x - 10, top - 32, width + 20, 28);

        using var baseNameFont = AuroraTheme.CreateDisplayFont(11.5f);
        string displayName = team.IsEliminated ? $"{team.Name} (OUT)" : team.Name;
        using var fittedNameFont = AuroraTheme.CreateFittedFont(g, displayName, baseNameFont, nameRect.Size, singleLine: true, minSize: 8f);
        using var scoreFont = AuroraTheme.CreateBodyFont(12f, FontStyle.Bold);
        using var primaryBrush = new SolidBrush(AuroraTheme.TextPrimary);
        using var bottomSf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Far };
        using var topSf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near };

        g.DrawString(displayName, fittedNameFont, primaryBrush, nameRect, bottomSf);
        g.DrawString($"{team.Score:N0} pts", scoreFont, accentBrush, scoreRect, topSf);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _animTimer.Stop();
            _animTimer.Tick -= OnAnimationTick;
            _animTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
