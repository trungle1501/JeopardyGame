using System.Drawing;
using System.Windows.Forms;
using Jeopardy.App.Controllers;
using Jeopardy.App.Controls;
using Jeopardy.App.Theme;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;

namespace Jeopardy.App.Forms;

// Man hinh Settings: quan ly am luong/mute (keo tha & cuon chuot), 2 Save Slots va Top 3 High Scores
public sealed class FrmSettings : Form
{
    private readonly GameController _controller;
    private readonly AuroraSlider _sliderVolume;
    private readonly Label _lblVolumeValue;
    private readonly NeonButton _btnMute;
    private readonly AuroraTableLayoutPanel _slotsContainer;
    private readonly AuroraTableLayoutPanel _scoresContainer;

    public int? RequestedLoadSlot { get; private set; }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x02000000;
            return cp;
        }
    }

    public FrmSettings(GameController controller)
    {
        _controller = controller ?? throw new ArgumentNullException(nameof(controller));

        Text = "Settings, Saved Sessions & High Scores";
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(780, 620);
        ClientSize = new Size(840, 650);
        BackColor = AuroraTheme.CanvasDark;
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        AuroraTheme.AttachPopupFadeIn(this);

        var root = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(24, 16, 24, 18),
            BackColor = Color.Transparent
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 114f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 55f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 45f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56f));

        root.Controls.Add(
            AuroraTheme.CreateLabel("SETTINGS & ARCHIVE", AuroraTheme.CreateDisplayFont(19f), AuroraTheme.NeonGreen, ContentAlignment.MiddleCenter),
            0, 0);

        // 1. Audio Card
        var audioCard = new AuroraCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 10), Padding = new Padding(16, 12, 16, 12) };
        var audioGrid = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = AuroraTheme.CardSurface };
        audioGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        audioGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
        audioGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        audioGrid.Controls.Add(AuroraTheme.CreateLabel("AUDIO & VOLUME (DRAG OR SCROLL)", AuroraTheme.CreateDisplayFont(11.5f), AuroraTheme.NeonGreen, backColor: AuroraTheme.CardSurface), 0, 0);

        var volRow = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = AuroraTheme.CardSurface };
        volRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        volRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        volRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70f));
        volRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150f));

        _sliderVolume = new AuroraSlider { Minimum = 0, Maximum = 100, Value = _controller.Audio.VolumePercent, Dock = DockStyle.Fill, Margin = new Padding(0, 6, 8, 6), BackColor = AuroraTheme.CardSurface };
        _lblVolumeValue = AuroraTheme.CreateLabel($"{_controller.Audio.VolumePercent}%", AuroraTheme.CreateBodyFont(11f, FontStyle.Bold), AuroraTheme.TextPrimary, ContentAlignment.MiddleCenter, backColor: AuroraTheme.CardSurface);
        _btnMute = new NeonButton
        {
            Text = _controller.Audio.IsMuted ? "UNMUTE" : "MUTE",
            Dock = DockStyle.Fill,
            Margin = new Padding(4),
            SurfaceBackColor = AuroraTheme.CardSurface,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(10f),
            IsSelected = _controller.Audio.IsMuted
        };

        _sliderVolume.ValueChanged += (_, _) =>
        {
            _controller.Audio.SetVolume(_sliderVolume.Value);
            _lblVolumeValue.Text = $"{_sliderVolume.Value}%";
        };
        _btnMute.Click += (_, _) =>
        {
            bool next = !_controller.Audio.IsMuted;
            _controller.Audio.SetMuted(next);
            _btnMute.Text = next ? "UNMUTE" : "MUTE";
            _btnMute.IsSelected = next;
        };

        volRow.Controls.Add(_sliderVolume, 0, 0);
        volRow.Controls.Add(_lblVolumeValue, 1, 0);
        volRow.Controls.Add(_btnMute, 2, 0);
        audioGrid.Controls.Add(volRow, 0, 1);
        audioCard.Controls.Add(audioGrid);
        root.Controls.Add(audioCard, 0, 1);

        // 2. Saved Sessions Card
        var saveCard = new AuroraCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(16, 12, 16, 12) };
        var saveGrid = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = AuroraTheme.CardSurface };
        saveGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        saveGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
        saveGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        saveGrid.Controls.Add(AuroraTheme.CreateLabel("SAVED SESSIONS (MAX 2 SLOTS — OLDEST OVERWRITTEN WHEN FULL)", AuroraTheme.CreateDisplayFont(10.5f), AuroraTheme.NeonGreen, backColor: AuroraTheme.CardSurface), 0, 0);

        _slotsContainer = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(0, 6, 0, 0), BackColor = AuroraTheme.CardSurface };
        _slotsContainer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _slotsContainer.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        _slotsContainer.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        saveGrid.Controls.Add(_slotsContainer, 0, 1);
        saveCard.Controls.Add(saveGrid);
        root.Controls.Add(saveCard, 0, 2);

        // 3. Top 3 High Scores Card
        var scoreCard = new AuroraCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(16, 12, 16, 12) };
        var scoreGrid = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = AuroraTheme.CardSurface };
        scoreGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        scoreGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
        scoreGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        scoreGrid.Controls.Add(AuroraTheme.CreateLabel("HALL OF FAME — TOP 3 WINNING SCORES", AuroraTheme.CreateDisplayFont(10.5f), AuroraTheme.GoldAccent, backColor: AuroraTheme.CardSurface), 0, 0);

        _scoresContainer = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(0, 4, 0, 0), BackColor = AuroraTheme.CardSurface };
        _scoresContainer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        for (int r = 0; r < 3; r++) _scoresContainer.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
        scoreGrid.Controls.Add(_scoresContainer, 0, 1);
        scoreCard.Controls.Add(scoreGrid);
        root.Controls.Add(scoreCard, 0, 3);

        // 4. Close footer
        var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        var btnClose = new NeonButton
        {
            Text = "CLOSE",
            Size = new Size(176, 46),
            Dock = DockStyle.Right,
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            IsPrimary = true,
            Font = AuroraTheme.CreateDisplayFont(11f)
        };
        btnClose.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };
        footer.Controls.Add(btnClose);
        root.Controls.Add(footer, 0, 4);

        Controls.Add(root);
        RefreshSlots();
        RefreshHighScores();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        AuroraTheme.PaintAuroraBackground(e.Graphics, ClientRectangle);
    }

    private void RefreshSlots()
    {
        AuroraTheme.ClearAndDispose(_slotsContainer.Controls);
        IReadOnlyList<SavedSessionSlotInfo> slots = _controller.GetSaveSlots();

        for (int i = 0; i < slots.Count && i < 2; i++)
        {
            SavedSessionSlotInfo slot = slots[i];
            var rowPanel = new AuroraTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0, 4, 0, 4),
                Padding = new Padding(10, 4, 6, 4),
                BackColor = AuroraTheme.CardSurfaceAlt
            };
            rowPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            rowPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rowPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 108f));
            rowPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 114f));

            string timeStr = slot.SavedAtUtc.HasValue
                ? slot.SavedAtUtc.Value.ToLocalTime().ToString("dd/MM HH:mm")
                : "-";

            var lblInfo = AuroraTheme.CreateLabel(
                $"SLOT {slot.SlotIndex}: {slot.SummaryText}  [{timeStr}]",
                AuroraTheme.CreateBodyFont(9.3f, slot.IsOccupied ? FontStyle.Bold : FontStyle.Regular),
                slot.IsOccupied ? AuroraTheme.TextPrimary : AuroraTheme.TextSecondary,
                backColor: AuroraTheme.CardSurfaceAlt);
            rowPanel.Controls.Add(lblInfo, 0, 0);

            int capturedSlot = slot.SlotIndex;
            var btnLoad = new NeonButton
            {
                Text = "LOAD",
                Dock = DockStyle.Fill,
                Margin = new Padding(4),
                SurfaceBackColor = AuroraTheme.CardSurfaceAlt,
                SingleLineFit = true,
                Font = AuroraTheme.CreateDisplayFont(9f),
                IsPrimary = true,
                Enabled = slot.IsOccupied && slot.SavedAtUtc.HasValue
            };
            btnLoad.Click += (_, _) =>
            {
                RequestedLoadSlot = capturedSlot;
                DialogResult = DialogResult.OK;
                Close();
            };
            rowPanel.Controls.Add(btnLoad, 1, 0);

            var btnDel = new NeonButton
            {
                Text = "DELETE",
                Dock = DockStyle.Fill,
                Margin = new Padding(4),
                SurfaceBackColor = AuroraTheme.CardSurfaceAlt,
                SingleLineFit = true,
                Font = AuroraTheme.CreateDisplayFont(9f),
                IsDanger = true,
                Enabled = slot.IsOccupied
            };
            btnDel.Click += (_, _) =>
            {
                _controller.DeleteSaveSlot(capturedSlot);
                RefreshSlots();
            };
            rowPanel.Controls.Add(btnDel, 2, 0);

            _slotsContainer.Controls.Add(rowPanel, 0, i);
        }
    }

    private void RefreshHighScores()
    {
        AuroraTheme.ClearAndDispose(_scoresContainer.Controls);
        IReadOnlyList<HighScoreRecord> scores;
        try
        {
            scores = _controller.GetTopHighScores();
        }
        catch (SaveCorruptedException ex)
        {
            _scoresContainer.Controls.Add(
                AuroraTheme.CreateLabel($"High score data error: {ex.Message}", AuroraTheme.CreateBodyFont(9.5f), AuroraTheme.DangerRed, ContentAlignment.MiddleCenter, backColor: AuroraTheme.CardSurface),
                0, 0);
            return;
        }

        if (scores.Count == 0)
        {
            _scoresContainer.Controls.Add(
                AuroraTheme.CreateLabel("No winning games recorded yet. Finish a match to claim a spot!", AuroraTheme.CreateBodyFont(10f, FontStyle.Italic), AuroraTheme.TextSecondary, ContentAlignment.MiddleCenter, backColor: AuroraTheme.CardSurface),
                0, 1);
            return;
        }

        for (int i = 0; i < scores.Count && i < 3; i++)
        {
            HighScoreRecord rec = scores[i];
            var lbl = AuroraTheme.CreateLabel(
                $"#{i + 1}   {rec.WinnerName}   —   {rec.Score:N0} pts   ({rec.Mode} | {rec.AchievedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm})",
                AuroraTheme.CreateBodyFont(10.5f, i == 0 ? FontStyle.Bold : FontStyle.Regular),
                i == 0 ? AuroraTheme.GoldAccent : AuroraTheme.TextPrimary,
                backColor: AuroraTheme.CardSurface);
            _scoresContainer.Controls.Add(lbl, 0, i);
        }
    }
}
