using System.Drawing;
using System.Drawing.Drawing2D;

namespace Jeopardy.App.Theme;

// Ve hoa tiet nen chim (watermark doodle) nghieng nhe kieu Microsoft Office theo dung chu de cau hoi
// Tat ca net ve duoc cache theo (categoryId, width, height) de dam bao muot ma, khong lag, khong loa mat
public static class CategoryDoodleRenderer
{
    private static Bitmap? _cachedBitmap;
    private static string _cachedKey = string.Empty;
    private static int _cachedWidth;
    private static int _cachedHeight;

    private readonly record struct DoodlePalette(Color Stroke, Color SoftFill);

    public static void PaintCategoryWatermark(Graphics g, Rectangle bounds, string? categoryId, string? categoryName, int alphaBoost = 0)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        string normalizedKey = NormalizeCategoryKey(categoryId, categoryName);
        string cacheKey = $"{normalizedKey}:{alphaBoost}";

        if (_cachedBitmap == null || _cachedKey != cacheKey || _cachedWidth != bounds.Width || _cachedHeight != bounds.Height)
        {
            _cachedBitmap?.Dispose();
            _cachedBitmap = BuildDoodleBitmap(bounds.Width, bounds.Height, normalizedKey, alphaBoost);
            _cachedKey = cacheKey;
            _cachedWidth = bounds.Width;
            _cachedHeight = bounds.Height;
        }

        g.DrawImageUnscaled(_cachedBitmap, bounds.X, bounds.Y);
    }

    public static void DisposeCache()
    {
        _cachedBitmap?.Dispose();
        _cachedBitmap = null;
        _cachedKey = string.Empty;
    }

    private static string NormalizeCategoryKey(string? categoryId, string? categoryName)
    {
        string raw = $"{categoryId} {categoryName}".ToLowerInvariant();
        if (raw.Contains("animal") || raw.Contains("wildlife")) return "animals";
        if (raw.Contains("computer") || raw.Contains("tech")) return "computers";
        if (raw.Contains("film") || raw.Contains("movie")) return "film";
        if (raw.Contains("geo")) return "geography";
        if (raw.Contains("history")) return "history";
        if (raw.Contains("music") || raw.Contains("pop")) return "music";
        if (raw.Contains("science") || raw.Contains("nature")) return "science_nature";
        if (raw.Contains("sport")) return "sports";
        if (raw.Contains("video") || raw.Contains("game")) return "video_games";
        return "general_knowledge";
    }

    // Chon mau nhe diu bat khoi nen toi nhung khong gay choi hay anh huong do doc cau hoi
    private static DoodlePalette GetPalette(string key, int alphaBoost)
    {
        int baseAlpha = Math.Clamp(38 + alphaBoost, 18, 62);
        int fillAlpha = Math.Clamp(12 + alphaBoost / 3, 6, 22);

        Color baseRgb = key switch
        {
            "animals" => Color.FromArgb(118, 222, 146),          // Xanh la thao moc diu
            "computers" => Color.FromArgb(100, 210, 220),        // Xanh cyan cong nghe diu
            "film" => Color.FromArgb(230, 198, 120),             // Vang am dien anh diu
            "geography" => Color.FromArgb(108, 206, 196),        // Xanh ngoc ban do
            "history" => Color.FromArgb(222, 188, 132),          // Vang da co dien
            "music" => Color.FromArgb(130, 224, 186),            // Mint giai dieu
            "science_nature" => Color.FromArgb(124, 228, 168),   // Xanh la khoa hoc
            "sports" => Color.FromArgb(228, 192, 118),           // Vang huy chuong diu
            "video_games" => Color.FromArgb(112, 222, 178),      // Xanh ngoc arcade
            _ => Color.FromArgb(132, 214, 170)                   // Xanh Aurora trung tinh
        };

        return new DoodlePalette(
            Color.FromArgb(baseAlpha, baseRgb),
            Color.FromArgb(fillAlpha, baseRgb));
    }

    private static Bitmap BuildDoodleBitmap(int width, int height, string categoryKey, int alphaBoost)
    {
        var bmp = new Bitmap(width, height);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        DoodlePalette palette = GetPalette(categoryKey, alphaBoost);
        using var pen = new Pen(palette.Stroke, 1.9f)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        using var thinPen = new Pen(Color.FromArgb((int)(palette.Stroke.A * 0.72), palette.Stroke), 1.35f)
        {
            LineJoin = LineJoin.Round,
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        using var softBrush = new SolidBrush(palette.SoftFill);

        // Luoi lech dong (staggered) + goc nghieng ngau nhien co chu dich (deterministic) tao cam giac ve tay tu nhien
        const int cellW = 148;
        const int cellH = 128;
        int cols = (width / cellW) + 2;
        int rows = (height / cellH) + 2;
        float[] angles = { -20f, 14f, -11f, 22f, -16f, 9f };

        int idx = 0;
        for (int r = 0; r < rows; r++)
        {
            float rowOffset = (r % 2 == 1) ? cellW * 0.5f : 0f;
            for (int c = 0; c < cols; c++)
            {
                float cx = c * cellW + rowOffset + 18f;
                float cy = r * cellH + 22f;
                int hash = (r * 7 + c * 13 + idx) % 6;
                float angle = angles[(r * 3 + c * 5) % angles.Length];
                float scale = (idx % 3 == 0) ? 1.08f : ((idx % 3 == 1) ? 0.90f : 1.0f);

                GraphicsState state = g.Save();
                g.TranslateTransform(cx, cy);
                g.RotateTransform(angle);
                g.ScaleTransform(scale, scale);

                DrawCategoryMotif(g, pen, thinPen, softBrush, categoryKey, hash);

                g.Restore(state);
                idx++;
            }
        }

        return bmp;
    }

    private static void DrawCategoryMotif(Graphics g, Pen pen, Pen thinPen, Brush brush, string categoryKey, int variant)
    {
        switch (categoryKey)
        {
            case "animals": DrawAnimalMotif(g, pen, thinPen, brush, variant); break;
            case "computers": DrawComputerMotif(g, pen, thinPen, brush, variant); break;
            case "film": DrawFilmMotif(g, pen, thinPen, brush, variant); break;
            case "geography": DrawGeographyMotif(g, pen, thinPen, brush, variant); break;
            case "history": DrawHistoryMotif(g, pen, thinPen, brush, variant); break;
            case "music": DrawMusicMotif(g, pen, thinPen, brush, variant); break;
            case "science_nature": DrawScienceMotif(g, pen, thinPen, brush, variant); break;
            case "sports": DrawSportsMotif(g, pen, thinPen, brush, variant); break;
            case "video_games": DrawVideoGameMotif(g, pen, thinPen, brush, variant); break;
            default: DrawGeneralMotif(g, pen, thinPen, brush, variant); break;
        }
    }

    // --- 1. WILDLIFE & ANIMALS ---
    private static void DrawAnimalMotif(Graphics g, Pen pen, Pen thinPen, Brush brush, int v)
    {
        switch (v % 5)
        {
            case 0: // Dau chan thu (Paw print)
                g.FillEllipse(brush, -14, -4, 28, 22);
                g.DrawEllipse(pen, -14, -4, 28, 22);
                g.DrawEllipse(pen, -22, -16, 11, 13);
                g.DrawEllipse(pen, -9, -24, 11, 14);
                g.DrawEllipse(pen, 5, -23, 11, 14);
                g.DrawEllipse(pen, 15, -13, 10, 12);
                break;
            case 1: // Chim bay (Flying bird)
                g.DrawArc(pen, -28, -12, 28, 22, 200, 150);
                g.DrawArc(pen, 0, -12, 28, 22, 190, 150);
                g.DrawLine(thinPen, -10, 2, 0, 10);
                g.DrawLine(thinPen, 10, 2, 0, 10);
                break;
            case 2: // Ca (Fish)
                g.FillEllipse(brush, -20, -13, 36, 26);
                g.DrawEllipse(pen, -20, -13, 36, 26);
                g.DrawPolygon(pen, new[] { new PointF(15, 0), new PointF(28, -11), new PointF(28, 11) });
                g.DrawEllipse(thinPen, -12, -5, 4, 4);
                g.DrawArc(thinPen, -4, -9, 10, 18, 110, 140);
                break;
            case 3: // Buom (Butterfly)
                g.FillEllipse(brush, -26, -18, 24, 20);
                g.FillEllipse(brush, 2, -18, 24, 20);
                g.DrawEllipse(pen, -26, -18, 24, 20);
                g.DrawEllipse(pen, 2, -18, 24, 20);
                g.DrawEllipse(pen, -20, 0, 18, 16);
                g.DrawEllipse(pen, 2, 0, 18, 16);
                g.DrawLine(pen, 0, -14, 0, 16);
                g.DrawArc(thinPen, -10, -24, 10, 10, 270, 90);
                g.DrawArc(thinPen, 0, -24, 10, 10, 180, 90);
                break;
            default: // Dau meo / cao (Cat/Fox head)
                g.DrawPolygon(pen, new[]
                {
                    new PointF(-20, -4), new PointF(-18, -24), new PointF(-6, -12),
                    new PointF(6, -12), new PointF(18, -24), new PointF(20, -4),
                    new PointF(16, 14), new PointF(0, 20), new PointF(-16, 14)
                });
                g.DrawEllipse(thinPen, -9, -2, 4, 4);
                g.DrawEllipse(thinPen, 5, -2, 4, 4);
                g.DrawLine(thinPen, -3, 7, 3, 7);
                g.DrawLine(thinPen, -14, 6, -24, 4);
                g.DrawLine(thinPen, 14, 6, 24, 4);
                break;
        }
    }

    // --- 2. COMPUTERS & TECH ---
    private static void DrawComputerMotif(Graphics g, Pen pen, Pen thinPen, Brush brush, int v)
    {
        switch (v % 5)
        {
            case 0: // Laptop
                g.FillRectangle(brush, -22, -16, 44, 26);
                g.DrawRectangle(pen, -22, -16, 44, 26);
                g.DrawPolygon(pen, new[] { new PointF(-28, 16), new PointF(-22, 10), new PointF(22, 10), new PointF(28, 16) });
                g.DrawLine(thinPen, -14, -6, 10, -6);
                g.DrawLine(thinPen, -14, 1, 2, 1);
                break;
            case 1: // CPU Chip
                g.FillRectangle(brush, -14, -14, 28, 28);
                g.DrawRectangle(pen, -14, -14, 28, 28);
                g.DrawRectangle(thinPen, -7, -7, 14, 14);
                for (int i = -8; i <= 8; i += 8)
                {
                    g.DrawLine(pen, i, -22, i, -14);
                    g.DrawLine(pen, i, 14, i, 22);
                    g.DrawLine(pen, -22, i, -14, i);
                    g.DrawLine(pen, 14, i, 22, i);
                }
                break;
            case 2: // Code brackets </>
                g.DrawLines(pen, new[] { new PointF(-12, -14), new PointF(-26, 0), new PointF(-12, 14) });
                g.DrawLines(pen, new[] { new PointF(12, -14), new PointF(26, 0), new PointF(12, 14) });
                g.DrawLine(pen, 5, -18, -5, 18);
                break;
            case 3: // Wifi waves
                g.DrawArc(pen, -26, -16, 52, 52, 225, 90);
                g.DrawArc(pen, -17, -7, 34, 34, 225, 90);
                g.DrawArc(pen, -8, 2, 16, 16, 225, 90);
                g.FillEllipse(brush, -3, 14, 6, 6);
                g.DrawEllipse(pen, -3, 14, 6, 6);
                break;
            default: // Chuot may tinh (Mouse)
                g.FillEllipse(brush, -13, -20, 26, 40);
                g.DrawEllipse(pen, -13, -20, 26, 40);
                g.DrawLine(thinPen, -12, -4, 12, -4);
                g.DrawLine(thinPen, 0, -20, 0, -4);
                break;
        }
    }

    // --- 3. MOVIES & FILM ---
    private static void DrawFilmMotif(Graphics g, Pen pen, Pen thinPen, Brush brush, int v)
    {
        switch (v % 4)
        {
            case 0: // Clapperboard
                g.FillRectangle(brush, -22, -6, 44, 26);
                g.DrawRectangle(pen, -22, -6, 44, 26);
                g.DrawRectangle(pen, -22, -18, 44, 12);
                g.DrawLine(thinPen, -14, -18, -6, -6);
                g.DrawLine(thinPen, 0, -18, 8, -6);
                g.DrawLine(thinPen, 12, -18, 20, -6);
                break;
            case 1: // Film strip
                g.DrawRectangle(pen, -28, -14, 56, 28);
                g.DrawLine(thinPen, -28, -7, 28, -7);
                g.DrawLine(thinPen, -28, 7, 28, 7);
                for (int x = -20; x <= 20; x += 10)
                {
                    g.DrawLine(thinPen, x, -14, x, -7);
                    g.DrawLine(thinPen, x, 7, x, 14);
                }
                break;
            case 2: // Play button circle
                g.FillEllipse(brush, -20, -20, 40, 40);
                g.DrawEllipse(pen, -20, -20, 40, 40);
                g.DrawPolygon(pen, new[] { new PointF(-6, -10), new PointF(11, 0), new PointF(-6, 10) });
                break;
            default: // Star award
                DrawStar(g, pen, brush, 0, 0, 22, 10);
                break;
        }
    }

    // --- 4. WORLD GEOGRAPHY ---
    private static void DrawGeographyMotif(Graphics g, Pen pen, Pen thinPen, Brush brush, int v)
    {
        switch (v % 4)
        {
            case 0: // Globe
                g.FillEllipse(brush, -21, -21, 42, 42);
                g.DrawEllipse(pen, -21, -21, 42, 42);
                g.DrawEllipse(thinPen, -10, -21, 20, 42);
                g.DrawLine(thinPen, -21, 0, 21, 0);
                g.DrawArc(thinPen, -18, -12, 36, 12, 190, 160);
                break;
            case 1: // Mountains
                g.DrawPolygon(pen, new[] { new PointF(-28, 16), new PointF(-8, -18), new PointF(12, 16) });
                g.DrawPolygon(pen, new[] { new PointF(-4, 16), new PointF(12, -10), new PointF(28, 16) });
                g.DrawLine(thinPen, -14, -8, -8, -5);
                g.DrawLine(thinPen, -8, -5, -2, -8);
                break;
            case 2: // Compass
                g.DrawEllipse(pen, -20, -20, 40, 40);
                g.DrawPolygon(pen, new[] { new PointF(0, -14), new PointF(6, 0), new PointF(0, 14), new PointF(-6, 0) });
                g.DrawLine(thinPen, -20, 0, -13, 0);
                g.DrawLine(thinPen, 13, 0, 20, 0);
                break;
            default: // Map Pin
                g.FillEllipse(brush, -12, -20, 24, 24);
                g.DrawArc(pen, -14, -22, 28, 28, 140, 260);
                g.DrawLine(pen, -11, 1, 0, 22);
                g.DrawLine(pen, 11, 1, 0, 22);
                g.DrawEllipse(thinPen, -5, -13, 10, 10);
                break;
        }
    }

    // --- 5. WORLD HISTORY ---
    private static void DrawHistoryMotif(Graphics g, Pen pen, Pen thinPen, Brush brush, int v)
    {
        switch (v % 4)
        {
            case 0: // Crown
                g.DrawPolygon(pen, new[]
                {
                    new PointF(-22, 12), new PointF(-22, -10), new PointF(-10, 2),
                    new PointF(0, -14), new PointF(10, 2), new PointF(22, -10), new PointF(22, 12)
                });
                g.DrawLine(thinPen, -22, 16, 22, 16);
                break;
            case 1: // Hourglass
                g.DrawLine(pen, -14, -20, 14, -20);
                g.DrawLine(pen, -14, 20, 14, 20);
                g.DrawPolygon(pen, new[] { new PointF(-12, -20), new PointF(12, -20), new PointF(0, 0) });
                g.DrawPolygon(pen, new[] { new PointF(0, 0), new PointF(12, 20), new PointF(-12, 20) });
                g.DrawLine(thinPen, 0, -4, 0, 14);
                break;
            case 2: // Scroll
                g.FillRectangle(brush, -18, -16, 36, 32);
                g.DrawRectangle(pen, -18, -16, 36, 32);
                g.DrawLine(thinPen, -11, -8, 11, -8);
                g.DrawLine(thinPen, -11, 0, 11, 0);
                g.DrawLine(thinPen, -11, 8, 6, 8);
                break;
            default: // Shield
                g.DrawPolygon(pen, new[]
                {
                    new PointF(-16, -18), new PointF(16, -18), new PointF(16, 2),
                    new PointF(0, 22), new PointF(-16, 2)
                });
                g.DrawLine(thinPen, 0, -18, 0, 22);
                g.DrawLine(thinPen, -16, -2, 16, -2);
                break;
        }
    }

    // --- 6. MUSIC & POP ---
    private static void DrawMusicMotif(Graphics g, Pen pen, Pen thinPen, Brush brush, int v)
    {
        switch (v % 4)
        {
            case 0: // Not nhac doi (Beamed notes)
                g.FillEllipse(brush, -20, 6, 13, 10);
                g.FillEllipse(brush, 7, 2, 13, 10);
                g.DrawEllipse(pen, -20, 6, 13, 10);
                g.DrawEllipse(pen, 7, 2, 13, 10);
                g.DrawLine(pen, -7, 10, -7, -16);
                g.DrawLine(pen, 20, 6, 20, -20);
                g.DrawLine(pen, -7, -16, 20, -20);
                g.DrawLine(thinPen, -7, -10, 20, -14);
                break;
            case 1: // Tai nghe (Headphones)
                g.DrawArc(pen, -20, -20, 40, 38, 180, 180);
                g.FillRectangle(brush, -24, 0, 9, 18);
                g.FillRectangle(brush, 15, 0, 9, 18);
                g.DrawRectangle(pen, -24, 0, 9, 18);
                g.DrawRectangle(pen, 15, 0, 9, 18);
                break;
            case 2: // Dia vinyl (Vinyl record)
                g.DrawEllipse(pen, -21, -21, 42, 42);
                g.DrawEllipse(thinPen, -14, -14, 28, 28);
                g.FillEllipse(brush, -7, -7, 14, 14);
                g.DrawEllipse(pen, -7, -7, 14, 14);
                break;
            default: // Not nhac don (Eighth note)
                g.FillEllipse(brush, -12, 6, 14, 10);
                g.DrawEllipse(pen, -12, 6, 14, 10);
                g.DrawLine(pen, 2, 10, 2, -20);
                g.DrawBezier(pen, new PointF(2, -20), new PointF(18, -14), new PointF(16, -2), new PointF(8, 2));
                break;
        }
    }

    // --- 7. SCIENCE & NATURE ---
    private static void DrawScienceMotif(Graphics g, Pen pen, Pen thinPen, Brush brush, int v)
    {
        switch (v % 4)
        {
            case 0: // Nguyen tu (Atom)
                g.FillEllipse(brush, -5, -5, 10, 10);
                g.DrawEllipse(pen, -5, -5, 10, 10);
                for (int i = 0; i < 3; i++)
                {
                    GraphicsState s = g.Save();
                    g.RotateTransform(i * 60f);
                    g.DrawEllipse(thinPen, -25, -9, 50, 18);
                    g.Restore(s);
                }
                break;
            case 1: // Binh tam giac (Flask)
                g.DrawLine(pen, -7, -20, 7, -20);
                g.DrawLine(pen, -5, -20, -5, -6);
                g.DrawLine(pen, 5, -20, 5, -6);
                g.DrawLine(pen, -5, -6, -20, 18);
                g.DrawLine(pen, 5, -6, 20, 18);
                g.DrawLine(pen, -20, 18, 20, 18);
                g.DrawLine(thinPen, -13, 6, 13, 6);
                break;
            case 2: // La cay (Leaf)
                g.DrawBezier(pen, new PointF(-18, 16), new PointF(-20, -14), new PointF(10, -22), new PointF(20, -14));
                g.DrawBezier(pen, new PointF(-18, 16), new PointF(10, 22), new PointF(22, -4), new PointF(20, -14));
                g.DrawLine(thinPen, -18, 16, 14, -10);
                break;
            default: // Vong luc giac hoa hoc (Hexagon)
                var pts = new PointF[6];
                for (int i = 0; i < 6; i++)
                {
                    double a = i * Math.PI / 3.0;
                    pts[i] = new PointF((float)(Math.Cos(a) * 19), (float)(Math.Sin(a) * 19));
                }
                g.FillPolygon(brush, pts);
                g.DrawPolygon(pen, pts);
                g.DrawEllipse(thinPen, -10, -10, 20, 20);
                break;
        }
    }

    // --- 8. SPORTS & GAMES ---
    private static void DrawSportsMotif(Graphics g, Pen pen, Pen thinPen, Brush brush, int v)
    {
        switch (v % 4)
        {
            case 0: // Cup vo dich (Trophy)
                g.DrawArc(pen, -14, -18, 28, 26, 0, 180);
                g.DrawLine(pen, -14, -18, 14, -18);
                g.DrawLine(pen, 0, 8, 0, 18);
                g.DrawLine(pen, -12, 18, 12, 18);
                g.DrawArc(thinPen, -22, -16, 12, 14, 90, 180);
                g.DrawArc(thinPen, 10, -16, 12, 14, 270, 180);
                break;
            case 1: // Bong da / bong ro (Ball)
                g.FillEllipse(brush, -20, -20, 40, 40);
                g.DrawEllipse(pen, -20, -20, 40, 40);
                g.DrawLine(thinPen, -20, 0, 20, 0);
                g.DrawLine(thinPen, 0, -20, 0, 20);
                g.DrawArc(thinPen, -16, -24, 32, 24, 200, 140);
                break;
            case 2: // Bia muc tieu (Target)
                g.DrawEllipse(pen, -21, -21, 42, 42);
                g.DrawEllipse(thinPen, -13, -13, 26, 26);
                g.FillEllipse(brush, -5, -5, 10, 10);
                g.DrawEllipse(pen, -5, -5, 10, 10);
                break;
            default: // Huy chuong (Medal)
                g.DrawLine(thinPen, -10, -22, -3, -4);
                g.DrawLine(thinPen, 10, -22, 3, -4);
                g.FillEllipse(brush, -13, -6, 26, 26);
                g.DrawEllipse(pen, -13, -6, 26, 26);
                break;
        }
    }

    // --- 9. VIDEO GAMES ---
    private static void DrawVideoGameMotif(Graphics g, Pen pen, Pen thinPen, Brush brush, int v)
    {
        switch (v % 4)
        {
            case 0: // Tay cam game (Controller)
                g.DrawArc(pen, -26, -12, 24, 24, 90, 180);
                g.DrawArc(pen, 2, -12, 24, 24, 270, 180);
                g.DrawLine(pen, -14, -12, 14, -12);
                g.DrawLine(pen, -14, 12, 14, 12);
                g.DrawLine(thinPen, -18, 0, -8, 0);
                g.DrawLine(thinPen, -13, -5, -13, 5);
                g.DrawEllipse(thinPen, 10, -4, 4, 4);
                g.DrawEllipse(thinPen, 16, 1, 4, 4);
                break;
            case 1: // Trai tim mang (Heart)
                g.FillEllipse(brush, -16, -14, 18, 18);
                g.FillEllipse(brush, -2, -14, 18, 18);
                g.DrawArc(pen, -17, -14, 18, 18, 150, 210);
                g.DrawArc(pen, -1, -14, 18, 18, 180, 210);
                g.DrawLine(pen, -16, 2, 0, 19);
                g.DrawLine(pen, 16, 2, 0, 19);
                break;
            case 2: // Tia set nang luong (Lightning)
                g.DrawPolygon(pen, new[]
                {
                    new PointF(3, -20), new PointF(-12, 2), new PointF(-1, 2),
                    new PointF(-6, 20), new PointF(13, -4), new PointF(1, -4)
                });
                break;
            default: // Ngoi sao bonus (Star)
                DrawStar(g, pen, brush, 0, 0, 21, 9);
                break;
        }
    }

    // --- 10. GENERAL KNOWLEDGE (Phong cach van phong/tri thuc giong anh minh hoa) ---
    private static void DrawGeneralMotif(Graphics g, Pen pen, Pen thinPen, Brush brush, int v)
    {
        switch (v % 5)
        {
            case 0: // But chi (Pencil)
                g.DrawRectangle(pen, -22, -6, 36, 12);
                g.DrawPolygon(pen, new[] { new PointF(14, -6), new PointF(26, 0), new PointF(14, 6) });
                g.DrawLine(thinPen, -15, -6, -15, 6);
                g.DrawLine(thinPen, -22, 0, 14, 0);
                break;
            case 1: // Bong den y tuong (Lightbulb)
                g.FillEllipse(brush, -14, -20, 28, 26);
                g.DrawArc(pen, -14, -20, 28, 26, 125, 290);
                g.DrawLine(pen, -8, 4, -6, 14);
                g.DrawLine(pen, 8, 4, 6, 14);
                g.DrawLine(pen, -7, 14, 7, 14);
                g.DrawLine(thinPen, -5, 19, 5, 19);
                break;
            case 2: // So tay (Notebook)
                g.FillRectangle(brush, -16, -20, 32, 40);
                g.DrawRectangle(pen, -16, -20, 32, 40);
                g.DrawLine(thinPen, -10, -20, -10, 20);
                g.DrawLine(thinPen, -5, -8, 10, -8);
                g.DrawLine(thinPen, -5, 0, 10, 0);
                g.DrawLine(thinPen, -5, 8, 6, 8);
                break;
            case 3: // Kinh lup (Magnifying glass)
                g.FillEllipse(brush, -16, -16, 26, 26);
                g.DrawEllipse(pen, -16, -16, 26, 26);
                g.DrawLine(pen, 6, 6, 20, 20);
                break;
            default: // Kep giay (Paperclip)
                g.DrawArc(pen, -9, -20, 18, 18, 180, 180);
                g.DrawLine(pen, -9, -11, -9, 12);
                g.DrawLine(pen, 9, -11, 9, 10);
                g.DrawArc(pen, -9, 4, 18, 16, 0, 180);
                g.DrawLine(thinPen, -4, -10, -4, 10);
                g.DrawArc(thinPen, -4, -14, 8, 8, 180, 180);
                break;
        }
    }

    private static void DrawStar(Graphics g, Pen pen, Brush brush, float cx, float cy, float outerR, float innerR)
    {
        var pts = new PointF[10];
        for (int i = 0; i < 10; i++)
        {
            double angle = -Math.PI / 2.0 + i * Math.PI / 5.0;
            float r = (i % 2 == 0) ? outerR : innerR;
            pts[i] = new PointF(cx + (float)(Math.Cos(angle) * r), cy + (float)(Math.Sin(angle) * r));
        }
        g.FillPolygon(brush, pts);
        g.DrawPolygon(pen, pts);
    }
}
