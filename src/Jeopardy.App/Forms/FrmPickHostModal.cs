using System.Drawing;
using System.Windows.Forms;
using Jeopardy.App.Controls;
using Jeopardy.App.Theme;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.App.Forms;

// Hop thoai tung xuc sac chon Host & luot dau tien (lay cam hung tu nut Pick a Host tren jeopardyplay.com)
public sealed class FrmPickHostModal : Form
{
    private readonly IReadOnlyList<string> _participantNames;
    private readonly IRandomProvider _random;
    private readonly IAudioService? _audio;

    private readonly AuroraDiceControl _diceControl;
    private readonly Label _lblHeadline;
    private readonly Label _lblSelectedTeam;
    private readonly Label _lblSubMessage;
    private readonly NeonButton _btnReroll;
    private readonly NeonButton _btnDone;
    private readonly System.Windows.Forms.Timer _rollTimer;

    private int _tickCount;
    private int _targetIndex;
    private int _targetFace;
    private bool _rolling;

    public int SelectedParticipantIndex { get; private set; }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x02000000;
            return cp;
        }
    }

    public FrmPickHostModal(
        IReadOnlyList<string> participantNames,
        IRandomProvider random,
        IAudioService? audio = null)
    {
        _participantNames = participantNames ?? throw new ArgumentNullException(nameof(participantNames));
        if (_participantNames.Count < 2)
            throw new ArgumentException("At least 2 participants are required to pick a host.", nameof(participantNames));
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _audio = audio;

        Text = "Pick a Host — Dice Roll";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(520, 440);
        BackColor = AuroraTheme.CanvasDark;
        DoubleBuffered = true;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        AuroraTheme.AttachPopupFadeIn(this);

        var root = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(26, 20, 26, 20),
            BackColor = Color.Transparent
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));

        _lblHeadline = AuroraTheme.CreateLabel(
            "ROLLING FOR FIRST TURN...",
            AuroraTheme.CreateDisplayFont(15.5f),
            AuroraTheme.NeonGreen,
            ContentAlignment.MiddleCenter);
        root.Controls.Add(_lblHeadline, 0, 0);

        var centerCard = new AuroraCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 0, 12),
            Padding = new Padding(20, 14, 20, 14),
            CornerRadius = 18
        };
        var centerGrid = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = AuroraTheme.CardSurface
        };
        centerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        centerGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 58f));
        centerGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));
        centerGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 42f));

        var diceHost = new Panel { Dock = DockStyle.Fill, BackColor = AuroraTheme.CardSurface };
        _diceControl = new AuroraDiceControl
        {
            Size = new Size(148, 148),
            BackColor = AuroraTheme.CardSurface
        };
        diceHost.Resize += (_, _) => _diceControl.Location = new Point((diceHost.Width - _diceControl.Width) / 2, (diceHost.Height - _diceControl.Height) / 2);
        diceHost.Controls.Add(_diceControl);
        centerGrid.Controls.Add(diceHost, 0, 0);

        _lblSelectedTeam = AuroraTheme.CreateLabel(
            _participantNames[0].ToUpperInvariant(),
            AuroraTheme.CreateDisplayFont(20f),
            AuroraTheme.GoldAccent,
            ContentAlignment.MiddleCenter,
            backColor: AuroraTheme.CardSurface);
        centerGrid.Controls.Add(_lblSelectedTeam, 0, 1);

        _lblSubMessage = AuroraTheme.CreateLabel(
            "Rolling the dice to pick the host & first turn...",
            AuroraTheme.CreateBodyFont(10.5f, FontStyle.Bold),
            AuroraTheme.TextSecondary,
            ContentAlignment.MiddleCenter,
            backColor: AuroraTheme.CardSurface);
        centerGrid.Controls.Add(_lblSubMessage, 0, 2);

        centerCard.Controls.Add(centerGrid);
        root.Controls.Add(centerCard, 0, 1);

        var footer = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        _btnReroll = new NeonButton
        {
            Text = "RE-ROLL",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 6, 2),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            ShowDiceIcon = true,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(11f)
        };
        _btnReroll.Click += (_, _) => StartRollAnimation();

        _btnDone = new NeonButton
        {
            Text = "DONE",
            Dock = DockStyle.Fill,
            Margin = new Padding(6, 2, 0, 2),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            IsPrimary = true,
            Font = AuroraTheme.CreateDisplayFont(11.5f)
        };
        _btnDone.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };

        footer.Controls.Add(_btnReroll, 0, 0);
        footer.Controls.Add(_btnDone, 1, 0);
        root.Controls.Add(footer, 0, 2);
        Controls.Add(root);

        _rollTimer = new System.Windows.Forms.Timer { Interval = 32 };
        _rollTimer.Tick += OnRollTick;

        KeyDown += (_, e) =>
        {
            if (_rolling) return;
            if (e.KeyCode == Keys.R) StartRollAnimation();
            else if (e.KeyCode is Keys.Enter or Keys.Space)
            {
                if (_btnReroll.Focused) return;
                DialogResult = DialogResult.OK;
                Close();
            }
            else if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
        };

        Shown += (_, _) => StartRollAnimation();
    }

    public void StartRollAnimation()
    {
        _rolling = true;
        _tickCount = 0;
        _targetIndex = _random.NextInt(0, _participantNames.Count);
        _targetFace = _random.NextInt(1, 7);

        _btnReroll.Enabled = false;
        _btnDone.Enabled = false;
        _lblHeadline.Text = "ROLLING FOR FIRST TURN...";
        _lblHeadline.ForeColor = AuroraTheme.NeonGreen;
        _lblSubMessage.Text = "Tossing the Aurora dice to choose who opens the board...";
        _lblSubMessage.ForeColor = AuroraTheme.TextSecondary;
        _diceControl.IsRolling = true;
        _diceControl.IsLanded = false;
        _rollTimer.Start();
    }

    private void OnRollTick(object? sender, EventArgs e)
    {
        _tickCount++;
        const int totalTicks = 34; // ~1.1s smooth easing roll

        if (_tickCount < totalTicks)
        {
            // Giam dan tan suat doi mat & doi ten theo tien trinh (ease-out)
            int changeInterval = _tickCount < 16 ? 2 : (_tickCount < 26 ? 3 : 5);
            if (_tickCount % changeInterval == 0)
            {
                _diceControl.CurrentFace = _random.NextInt(1, 7);
                int previewIdx = (_tickCount / changeInterval) % _participantNames.Count;
                _lblSelectedTeam.Text = _participantNames[previewIdx].ToUpperInvariant();
                _audio?.PlaySfx(SoundEffectType.TileSelect);
            }

            float progress = _tickCount / (float)totalTicks;
            float angleDecay = (1f - progress) * 26f;
            _diceControl.AngleDegrees = (float)(Math.Sin(_tickCount * 0.85) * angleDecay);
            _diceControl.ScaleFactor = 1.0f + (float)(Math.Sin(progress * Math.PI) * 0.14);
            return;
        }

        // Chot ket qua xuc sac & doi duoc chon
        _rollTimer.Stop();
        _rolling = false;
        SelectedParticipantIndex = _targetIndex;

        _diceControl.CurrentFace = _targetFace;
        _diceControl.AngleDegrees = 0f;
        _diceControl.ScaleFactor = 1.08f;
        _diceControl.IsRolling = false;
        _diceControl.IsLanded = true;

        string winnerName = _participantNames[_targetIndex];
        _lblHeadline.Text = "FIRST TURN SELECTED!";
        _lblHeadline.ForeColor = AuroraTheme.GoldAccent;
        _lblSelectedTeam.Text = winnerName.ToUpperInvariant();
        _lblSubMessage.Text = $"{winnerName} won the dice roll and picks the very first clue on the board!";
        _lblSubMessage.ForeColor = AuroraTheme.TextPrimary;

        _btnReroll.Enabled = true;
        _btnDone.Enabled = true;
        _btnDone.Focus();
        _audio?.PlaySfx(SoundEffectType.AnswerCorrect);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        AuroraTheme.PaintAuroraBackground(e.Graphics, ClientRectangle);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _rollTimer.Stop();
            _rollTimer.Tick -= OnRollTick;
            _rollTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
