using System.Drawing;
using System.Windows.Forms;
using Jeopardy.App.Controls;
using Jeopardy.App.Theme;
using Jeopardy.Core.Entities;

namespace Jeopardy.App.Forms;

// Man hinh CATEGORY EDITOR lay cam hung tu jeopardyplay.com: 5 slot chip, thanh tim kiem, card chu de co thong ke E/M/H & cau mau
public sealed class FrmCategoryPicker : Form
{
    private readonly IReadOnlyList<CategoryPack> _allCategories;
    private readonly List<string> _selectedIds;
    private readonly List<CategoryCardButton> _allCards = new();
    private readonly NeonButton[] _slotChips = new NeonButton[5];
    private readonly Label _lblCounter;
    private readonly TextBox _txtSearch;
    private readonly NeonButton _btnFill;
    private readonly NeonButton _btnApply;
    private readonly AuroraTableLayoutPanel _cardsGrid;

    public IReadOnlyList<string> SelectedCategoryIds => _selectedIds.AsReadOnly();

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x02000000;
            return cp;
        }
    }

    public FrmCategoryPicker(IReadOnlyList<CategoryPack> allCategories, IEnumerable<string> currentSelection)
    {
        _allCategories = allCategories;
        _selectedIds = currentSelection.Distinct(StringComparer.OrdinalIgnoreCase).Take(5).ToList();

        Text = "Category Editor — Choose 5 Categories";
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(960, 680);
        ClientSize = new Size(1060, 760);
        BackColor = AuroraTheme.CanvasDark;
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        AuroraTheme.AttachPopupFadeIn(this);

        var root = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(24, 16, 24, 18),
            BackColor = Color.Transparent
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));   // Top bar
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58f));   // 5 Selected Slots Strip
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));   // Search bar
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));   // 2-Column Rich Category Cards

        // === ROW 0: TOP BAR (BACK | TITLE + COUNTER | FILL RANDOM | SAVE & APPLY) ===
        var topBar = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Color.Transparent };
        topBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 128f));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 168f));
        topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 184f));

        var btnBack = new NeonButton
        {
            Text = "← BACK",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 8, 4),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(10f)
        };
        btnBack.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        topBar.Controls.Add(btnBack, 0, 0);

        _lblCounter = AuroraTheme.CreateLabel(
            string.Empty,
            AuroraTheme.CreateDisplayFont(14f),
            AuroraTheme.NeonGreen,
            ContentAlignment.MiddleCenter);
        topBar.Controls.Add(_lblCounter, 1, 0);

        _btnFill = new NeonButton
        {
            Text = "FILL RANDOM",
            Dock = DockStyle.Fill,
            Margin = new Padding(6, 4, 6, 4),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(9.5f)
        };
        _btnFill.Click += (_, _) => FillRemainingRandom();
        topBar.Controls.Add(_btnFill, 2, 0);

        _btnApply = new NeonButton
        {
            Text = "SAVE & APPLY",
            Dock = DockStyle.Fill,
            Margin = new Padding(6, 4, 0, 4),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            IsPrimary = true,
            Font = AuroraTheme.CreateDisplayFont(10f)
        };
        _btnApply.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };
        topBar.Controls.Add(_btnApply, 3, 0);
        root.Controls.Add(topBar, 0, 0);

        // === ROW 1: 5 SELECTED SLOTS STRIP (click chip de go bo nhanh) ===
        var slotsStrip = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            Padding = new Padding(0, 6, 0, 6),
            BackColor = Color.Transparent
        };
        slotsStrip.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        for (int s = 0; s < 5; s++)
        {
            slotsStrip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
            var chip = new NeonButton
            {
                Text = $"Slot {s + 1}: Empty",
                Dock = DockStyle.Fill,
                Margin = new Padding(4),
                SurfaceBackColor = AuroraTheme.CanvasDark,
                SingleLineFit = true,
                CornerRadius = 10,
                Font = AuroraTheme.CreateBodyFont(9.2f, FontStyle.Bold)
            };
            int capturedSlot = s;
            chip.Click += (_, _) => RemoveSlotAt(capturedSlot);
            _slotChips[s] = chip;
            slotsStrip.Controls.Add(chip, s, 0);
        }
        root.Controls.Add(slotsStrip, 0, 1);

        // === ROW 2: SEARCH BAR ===
        var searchCard = new AuroraCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 0, 8),
            Padding = new Padding(14, 6, 14, 6),
            CornerRadius = 10,
            FillColor = AuroraTheme.CardSurfaceAlt
        };
        var searchRow = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = AuroraTheme.CardSurfaceAlt };
        searchRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84f));
        searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        searchRow.Controls.Add(
            AuroraTheme.CreateLabel("SEARCH:", AuroraTheme.CreateDisplayFont(9.5f), AuroraTheme.NeonGreen, ContentAlignment.MiddleLeft, backColor: AuroraTheme.CardSurfaceAlt),
            0, 0);

        _txtSearch = new TextBox
        {
            PlaceholderText = "Filter categories or sample clues (e.g., History, Science, Python...)",
            Font = AuroraTheme.CreateBodyFont(10.5f, FontStyle.Regular),
            BackColor = AuroraTheme.CardSurfaceAlt,
            ForeColor = AuroraTheme.TextPrimary,
            BorderStyle = BorderStyle.None,
            Dock = DockStyle.Fill
        };
        _txtSearch.TextChanged += (_, _) => RebuildFilteredCards();
        searchRow.Controls.Add(_txtSearch, 1, 0);
        searchCard.Controls.Add(searchRow);
        root.Controls.Add(searchCard, 0, 2);

        // === ROW 3: 2-COLUMN CATEGORY CARDS GRID ===
        _cardsGrid = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5,
            BackColor = Color.Transparent
        };
        _cardsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        _cardsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        for (int r = 0; r < 5; r++)
            _cardsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 20f));

        foreach (CategoryPack pack in _allCategories)
        {
            var card = new CategoryCardButton(pack)
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(6)
            };
            card.Click += (_, _) => ToggleCategory(card.CategoryId);
            _allCards.Add(card);
        }

        root.Controls.Add(_cardsGrid, 0, 3);
        Controls.Add(root);

        RebuildFilteredCards();
        SyncSelectionState();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        AuroraTheme.PaintAuroraBackground(e.Graphics, ClientRectangle);
    }

    private void RebuildFilteredCards()
    {
        string query = _txtSearch.Text.Trim();
        var matching = string.IsNullOrEmpty(query)
            ? _allCards
            : _allCards.Where(c =>
                c.CategoryTitle.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                c.SampleClue.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();

        _cardsGrid.SuspendLayout();
        _cardsGrid.Controls.Clear();
        for (int i = 0; i < matching.Count && i < 10; i++)
        {
            _cardsGrid.Controls.Add(matching[i], i % 2, i / 2);
        }
        _cardsGrid.ResumeLayout(true);
    }

    private void ToggleCategory(string categoryId)
    {
        int existingIdx = _selectedIds.FindIndex(id => string.Equals(id, categoryId, StringComparison.OrdinalIgnoreCase));
        if (existingIdx >= 0)
        {
            _selectedIds.RemoveAt(existingIdx);
        }
        else
        {
            if (_selectedIds.Count >= 5) return;
            _selectedIds.Add(categoryId);
        }

        SyncSelectionState();
    }

    private void RemoveSlotAt(int slotIndex)
    {
        if (slotIndex >= 0 && slotIndex < _selectedIds.Count)
        {
            _selectedIds.RemoveAt(slotIndex);
            SyncSelectionState();
        }
    }

    private void FillRemainingRandom()
    {
        if (_selectedIds.Count >= 5)
        {
            _selectedIds.Clear();
        }

        var remaining = _allCategories
            .Where(c => !_selectedIds.Contains(c.CategoryId, StringComparer.OrdinalIgnoreCase))
            .OrderBy(_ => Random.Shared.Next())
            .Take(5 - _selectedIds.Count);

        foreach (var c in remaining)
            _selectedIds.Add(c.CategoryId);

        SyncSelectionState();
    }

    private void SyncSelectionState()
    {
        foreach (var card in _allCards)
        {
            card.IsSelected = _selectedIds.Contains(card.CategoryId, StringComparer.OrdinalIgnoreCase);
        }

        for (int i = 0; i < 5; i++)
        {
            if (i < _selectedIds.Count)
            {
                string id = _selectedIds[i];
                string title = _allCategories.First(c => string.Equals(c.CategoryId, id, StringComparison.OrdinalIgnoreCase)).CategoryName;
                _slotChips[i].Text = $"{title}  ×";
                _slotChips[i].IsSelected = true;
                _slotChips[i].Enabled = true;
            }
            else
            {
                _slotChips[i].Text = $"Slot {i + 1}: Empty";
                _slotChips[i].IsSelected = false;
                _slotChips[i].Enabled = false;
            }
        }

        _lblCounter.Text = $"CATEGORY EDITOR  •  {_selectedIds.Count} / 5 SELECTED";
        _lblCounter.ForeColor = _selectedIds.Count == 5 ? AuroraTheme.NeonGreen : AuroraTheme.GoldAccent;
        _btnFill.Text = _selectedIds.Count == 5 ? "SHUFFLE 5" : "FILL RANDOM";
        _btnApply.Enabled = _selectedIds.Count == 5;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            foreach (var card in _allCards)
                card.Dispose();
            _allCards.Clear();
        }
        base.Dispose(disposing);
    }
}
