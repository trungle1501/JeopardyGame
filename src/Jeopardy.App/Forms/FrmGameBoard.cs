using System.Drawing;
using System.Windows.Forms;
using Jeopardy.App.Controllers;
using Jeopardy.App.Controls;
using Jeopardy.App.Theme;
using Jeopardy.Core.Engine;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;

namespace Jeopardy.App.Forms;

// Man hinh ban choi chinh 5x5 Jeopardy: AuroraTableLayoutPanel chong giat nhay, Bot chon o cham de nguoi choi quan sat ro
public sealed class FrmGameBoard : Form
{
    private readonly GameController _controller;
    private readonly GameSession _session;
    private readonly CancellationTokenSource _botCts = new();

    private readonly AuroraTableLayoutPanel _rootLayout;
    private readonly AuroraTableLayoutPanel _scoreboardPanel;
    private readonly AuroraTableLayoutPanel _boardGrid;
    private readonly Label _lblTurnBanner;
    private readonly Label _lblStatusToast;
    private readonly NeonButton _btnPause;
    private readonly NeonButton _btnMute;
    private readonly NeonButton _btnFullscreen;
    private readonly NeonButton[,] _tileButtons = new NeonButton[5, 5];
    private readonly PauseOverlayControl _pauseOverlay;
    private readonly Font _tileValueFont = AuroraTheme.CreateDisplayFont(18f);
    private readonly Font _tileClaimedFont = AuroraTheme.CreateBodyFont(9.5f, FontStyle.Bold);

    private bool _isFullscreen;
    private bool _isPaused;
    private bool _exitingToStart;
    private bool _botBusy;
    private bool _podiumShown;
    private bool _pendingReattempt;
    private Participant? _pendingReattemptContender;
    private IReadOnlyList<Participant>? _pendingFinishStandings;
    private bool _disposed;

    public bool ReplaySameConfigRequested { get; private set; }
    public bool IsFullscreen => _isFullscreen;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED: ve dong bo chong giat/nhay khi phong to thu nho
            return cp;
        }
    }

    public FrmGameBoard(GameController controller, GameSession session, bool startInFullscreen = false)
    {
        _controller = controller ?? throw new ArgumentNullException(nameof(controller));
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _isFullscreen = startInFullscreen;

        Text = "JEOPARDY PLAY! — Game Board";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1060, 720);
        ClientSize = new Size(1280, 800);
        BackColor = AuroraTheme.CanvasDark;
        DoubleBuffered = true;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        AuroraTheme.ApplyFullscreenState(this, _isFullscreen);

        var root = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(22, 14, 22, 14),
            BackColor = Color.Transparent
        };
        _rootLayout = root;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 102f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));

        // === ROW 0: TOP HUD BAR ===
        var topHud = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        topHud.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        topHud.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 166f));
        topHud.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        topHud.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 134f));
        topHud.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150f));
        topHud.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 240f));

        var btnEndGame = new NeonButton
        {
            Text = "END GAME",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 8, 4),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            IsDanger = true,
            Font = AuroraTheme.CreateDisplayFont(11f)
        };
        btnEndGame.Click += (_, _) => HandleEndGameRequest();
        topHud.Controls.Add(btnEndGame, 0, 0);

        _lblTurnBanner = AuroraTheme.CreateLabel(
            string.Empty,
            AuroraTheme.CreateDisplayFont(12.5f),
            AuroraTheme.NeonGreen,
            ContentAlignment.MiddleCenter);
        topHud.Controls.Add(_lblTurnBanner, 1, 0);

        _btnPause = new NeonButton
        {
            Text = "PAUSE (P)",
            Dock = DockStyle.Fill,
            Margin = new Padding(6, 4, 4, 4),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(10f)
        };
        _btnPause.Click += (_, _) => TogglePause();
        topHud.Controls.Add(_btnPause, 2, 0);

        _btnMute = new NeonButton
        {
            Text = _controller.Audio.IsMuted ? "UNMUTE" : "MUTE SFX",
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 4, 4, 4),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(10f),
            IsSelected = _controller.Audio.IsMuted
        };
        _btnMute.Click += (_, _) =>
        {
            bool next = !_controller.Audio.IsMuted;
            _controller.Audio.SetMuted(next);
            _btnMute.Text = next ? "UNMUTE" : "MUTE SFX";
            _btnMute.IsSelected = next;
        };
        topHud.Controls.Add(_btnMute, 3, 0);

        _btnFullscreen = new NeonButton
        {
            Text = _isFullscreen ? "EXIT FULLSCREEN (ESC)" : "FULLSCREEN (F11)",
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 4, 0, 4),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(9.5f),
            IsSelected = _isFullscreen
        };
        _btnFullscreen.Click += (_, _) => ToggleFullscreenMode();
        topHud.Controls.Add(_btnFullscreen, 4, 0);
        root.Controls.Add(topHud, 0, 0);

        // === ROW 1: SCOREBOARD STRIP ===
        _scoreboardPanel = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 6, 0, 8),
            BackColor = Color.Transparent,
            RowCount = 1,
            ColumnCount = _session.Scoreboard.Participants.Count
        };
        _scoreboardPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        for (int i = 0; i < _session.Scoreboard.Participants.Count; i++)
        {
            _scoreboardPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / _session.Scoreboard.Participants.Count));
        }
        root.Controls.Add(_scoreboardPanel, 0, 1);

        // === ROW 2: 5x5 JEOPARDY BOARD ===
        var boardWrapper = new AuroraCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 2, 0, 6),
            Padding = new Padding(14),
            CornerRadius = 18
        };

        _boardGrid = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 6,
            BackColor = AuroraTheme.CardSurface
        };
        for (int c = 0; c < 5; c++)
            _boardGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
        _boardGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 18f));
        for (int r = 0; r < 5; r++)
            _boardGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 16.4f));

        for (int c = 0; c < 5; c++)
        {
            var headerCard = new AuroraCardPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(6, 4, 6, 8),
                Padding = new Padding(8, 4, 8, 4),
                CornerRadius = 12,
                BackColor = AuroraTheme.CardSurface,
                FillColor = AuroraTheme.CardSurfaceAlt
            };
            var header = AuroraTheme.CreateLabel(
                _session.Columns[c].CategoryName.ToUpperInvariant(),
                AuroraTheme.CreateDisplayFont(10.5f),
                AuroraTheme.NeonGreen,
                ContentAlignment.MiddleCenter,
                backColor: AuroraTheme.CardSurfaceAlt);
            headerCard.Controls.Add(header);
            _boardGrid.Controls.Add(headerCard, c, 0);

            for (int r = 0; r < 5; r++)
            {
                BoardTile tile = _session.Columns[c].GetTile(r);
                var btn = new NeonButton
                {
                    Text = $"${tile.PointValue}",
                    Dock = DockStyle.Fill,
                    Margin = new Padding(6),
                    SurfaceBackColor = AuroraTheme.CardSurface,
                    SingleLineFit = true,
                    CornerRadius = 12,
                    Font = AuroraTheme.CreateDisplayFont(18f)
                };
                int colIdx = c;
                int rowIdx = r;
                btn.Click += (_, _) => HandleHumanTileClick(colIdx, rowIdx);
                _tileButtons[c, r] = btn;
                _boardGrid.Controls.Add(btn, c, r + 1);
            }
        }

        boardWrapper.Controls.Add(_boardGrid);
        root.Controls.Add(boardWrapper, 0, 2);

        // === ROW 3: BOTTOM STATUS TOAST ===
        _lblStatusToast = AuroraTheme.CreateLabel(
            $"Mode: {_session.Config.Mode}  •  Select any clue tile ($100 - $500) to begin!",
            AuroraTheme.CreateBodyFont(10.5f, FontStyle.Bold),
            AuroraTheme.TextSecondary,
            ContentAlignment.MiddleCenter);
        root.Controls.Add(_lblStatusToast, 0, 3);

        Controls.Add(root);

        _pauseOverlay = new PauseOverlayControl();
        _pauseOverlay.ResumeRequested += (_, _) => SetPaused(false);
        Controls.Add(_pauseOverlay);
        _pauseOverlay.BringToFront();

        _session.OnBoardUpdated += HandleBoardUpdated;
        _session.OnScoreboardUpdated += HandleScoreboardUpdated;
        _session.OnTurnResolved += HandleTurnResolved;
        _session.OnReattemptStarted += HandleReattemptStarted;
        _session.OnGameFinished += HandleGameFinished;

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.P)
            {
                TogglePause();
                e.Handled = true;
                return;
            }
            if (_isPaused && (e.KeyCode is Keys.Enter or Keys.Space))
            {
                SetPaused(false);
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.F11 || (e.KeyCode == Keys.Escape && _isFullscreen))
            {
                ToggleFullscreenMode();
                e.Handled = true;
            }
        };

        ResizeBegin += (_, _) => SuspendLayout();
        ResizeEnd += (_, _) => ResumeLayout(true);

        Shown += OnBoardShown;
        FormClosing += OnBoardFormClosing;

        RefreshAllUi();
    }

    private void ToggleFullscreenMode()
    {
        AuroraTheme.ToggleFullscreen(this, ref _isFullscreen);
        _btnFullscreen.Text = _isFullscreen ? "EXIT FULLSCREEN (ESC)" : "FULLSCREEN (F11)";
        _btnFullscreen.IsSelected = _isFullscreen;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        AuroraTheme.PaintAuroraBackground(e.Graphics, ClientRectangle);
    }

    private void OnBoardShown(object? sender, EventArgs e)
    {
        if (_session.CurrentPhase == RoundPhase.Reattempt && _session.ActiveReattemptQuestion != null)
        {
            OpenQuestionModal(isReattempt: true);
            return;
        }
        if (_session.CurrentPhase == RoundPhase.Finished)
        {
            ShowPodiumScreen(_session.Scoreboard.GetRankedStandings());
            return;
        }
        TriggerBotTurnIfNeeded();
    }

    private void TogglePause() => SetPaused(!_isPaused);

    private void SetPaused(bool paused)
    {
        if (_exitingToStart || IsDisposed || _isPaused == paused) return;
        _isPaused = paused;
        _btnPause.IsSelected = paused;
        _btnPause.Text = paused ? "RESUME (P)" : "PAUSE (P)";

        if (paused)
        {
            _pauseOverlay.ShowPaused(this, _rootLayout);
        }
        else
        {
            _pauseOverlay.HidePaused();
        }
    }

    private Task DelayWithPauseAsync(int totalMs, CancellationToken ct) =>
        AuroraTheme.DelayWithPauseAsync(totalMs, () => _isPaused, ct);

    private void HandleHumanTileClick(int col, int row)
    {
        if (_exitingToStart || _botBusy || _isPaused) return;
        if (_session.CurrentPhase != RoundPhase.SelectingTile) return;
        if (_session.Scoreboard.CurrentTeam.IsBot) return;

        try
        {
            _session.SelectTile(col, row);
            OpenQuestionModal(isReattempt: false);
        }
        catch (JeopardyException ex)
        {
            _lblStatusToast.Text = ex.Message;
            _lblStatusToast.ForeColor = AuroraTheme.DangerRed;
        }
    }

    private void OpenQuestionModal(bool isReattempt)
    {
        if (_exitingToStart || IsDisposed) return;

        using var modal = new FrmQuestionModal(_session, isReattempt);
        modal.ShowDialog(this);

        if (modal.UserRequestedEndGame)
        {
            HandleEndGameRequest();
            return;
        }

        RefreshAllUi();

        // Xu ly chuyen sang Reattempt hoac Podium SAU KHI modal cau hoi da dong han (tranh long 2 modal)
        if (_pendingReattempt && !_exitingToStart && !IsDisposed)
        {
            _pendingReattempt = false;
            Participant? contender = _pendingReattemptContender;
            _pendingReattemptContender = null;
            if (contender != null)
            {
                MessageBox.Show(
                    this,
                    $"Top 2 teams are within {_session.Balance.ReattemptScoreGapThreshold} points!\n\nREATTEMPT TIE-BREAKER!\n{contender.Name} gets one decisive shot (+300 / -150 pts)!",
                    "TIE-BREAKER REATTEMPT",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                OpenQuestionModal(isReattempt: true);
                return;
            }
        }

        if (_pendingFinishStandings != null && !_exitingToStart && !IsDisposed && !_podiumShown)
        {
            _podiumShown = true;
            var standings = _pendingFinishStandings;
            _pendingFinishStandings = null;
            ShowPodiumScreen(standings);
            return;
        }

        if (!_exitingToStart && _session.CurrentPhase == RoundPhase.SelectingTile)
        {
            TriggerBotTurnIfNeeded();
        }
    }

    // Dieu khien luot AI Bot voi nhip do cham rai: suy nghi 1.4s -> to sang o duoc chon 0.85s -> mo cau hoi
    private async void TriggerBotTurnIfNeeded()
    {
        if (_exitingToStart || _botBusy || IsDisposed) return;
        if (_session.CurrentPhase != RoundPhase.SelectingTile) return;
        if (!_session.Scoreboard.CurrentTeam.IsBot) return;

        _botBusy = true;
        SetBoardInteractivity(false);
        _lblStatusToast.Text = $"{_session.Scoreboard.CurrentTeam.Name} is scanning the board...";
        _lblStatusToast.ForeColor = AuroraTheme.AuroraCyan;

        try
        {
            await DelayWithPauseAsync(1400, _botCts.Token);
            if (_exitingToStart || IsDisposed || _session.CurrentPhase != RoundPhase.SelectingTile)
                return;

            BoardTile chosen = _session.SelectTileForCurrentBot();
            _tileButtons[chosen.ColumnIndex, chosen.RowIndex].IsBotHighlighted = true;
            _lblStatusToast.Text = $"{_session.Scoreboard.CurrentTeam.Name} picked {_session.Columns[chosen.ColumnIndex].CategoryName} for ${chosen.PointValue}!";
            _lblStatusToast.ForeColor = AuroraTheme.GoldAccent;

            await DelayWithPauseAsync(900, _botCts.Token);
            if (_exitingToStart || IsDisposed)
                return;

            _tileButtons[chosen.ColumnIndex, chosen.RowIndex].IsBotHighlighted = false;
            _botBusy = false;

            OpenQuestionModal(isReattempt: false);
        }
        catch (OperationCanceledException)
        {
            _botBusy = false;
        }
        catch (JeopardyException ex)
        {
            _botBusy = false;
            _lblStatusToast.Text = ex.Message;
            _lblStatusToast.ForeColor = AuroraTheme.DangerRed;
        }
    }

    private void HandleBoardUpdated()
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(HandleBoardUpdated); return; }
        RefreshBoardTiles();
    }

    private void HandleScoreboardUpdated()
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(HandleScoreboardUpdated); return; }
        RefreshScoreboardCards();
    }

    private void HandleTurnResolved(TurnResolutionResult res)
    {
        if (IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(() => HandleTurnResolved(res)); return; }

        string skipInfo = res.SkippedTeamsOnAdvance.Count > 0
            ? $"  |  Skipped turn: {string.Join(", ", res.SkippedTeamsOnAdvance)}"
            : string.Empty;

        _lblStatusToast.Text = $"{res.EffectHeadline}: {res.SummaryMessage}{skipInfo}";
        _lblStatusToast.ForeColor = res.IsCorrect ? AuroraTheme.NeonGreen : AuroraTheme.GoldAccent;
    }

    private void HandleReattemptStarted(Question question, Participant contender)
    {
        if (IsDisposed || _exitingToStart) return;
        _pendingReattempt = true;
        _pendingReattemptContender = contender;
    }

    private void HandleGameFinished(IReadOnlyList<Participant> rankedStandings)
    {
        if (IsDisposed || _exitingToStart || _podiumShown) return;
        _pendingFinishStandings = rankedStandings;
    }

    private void ShowPodiumScreen(IReadOnlyList<Participant> rankedStandings)
    {
        if (_exitingToStart || IsDisposed) return;

        try
        {
            _controller.RecordFinalWinnerHighScore();
        }
        catch (JeopardyException ex)
        {
            // Khong de loi ghi file high score lam gian doan man hinh Podium
            System.Diagnostics.Debug.WriteLine($"[HighScore] Khong the ghi diem cao: {ex.Message}");
        }

        IReadOnlyList<HighScoreRecord> topScores;
        try
        {
            topScores = _controller.GetTopHighScores();
        }
        catch (SaveCorruptedException)
        {
            topScores = Array.Empty<HighScoreRecord>();
        }

        using var podium = new FrmPodiumSummary(rankedStandings, topScores);
        podium.ShowDialog(this);

        ReplaySameConfigRequested = podium.PlayAgainRequested;
        _exitingToStart = true;
        Close();
    }

    private void HandleEndGameRequest()
    {
        if (_exitingToStart) return;
        _botCts.Cancel();

        bool shouldSave = ShowSaveOnExitDialog();
        if (shouldSave && _session.CurrentPhase != RoundPhase.Finished)
        {
            try
            {
                _controller.SaveCurrentSession();
            }
            catch (JeopardyException ex)
            {
                MessageBox.Show(this, $"Could not save session: {ex.Message}", "Save Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        _session.EndSessionEarly();
        _exitingToStart = true;
        Close();
    }

    private bool ShowSaveOnExitDialog()
    {
        using var dlg = new Form
        {
            Text = "End Game Session",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            ClientSize = new Size(520, 240),
            BackColor = AuroraTheme.CanvasDark,
            AutoScaleMode = AutoScaleMode.Dpi
        };

        var root = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(22, 16, 22, 18), BackColor = AuroraTheme.CanvasDark };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));

        root.Controls.Add(AuroraTheme.CreateLabel("END CURRENT GAME?", AuroraTheme.CreateDisplayFont(15f), AuroraTheme.NeonGreen, ContentAlignment.MiddleCenter, backColor: AuroraTheme.CanvasDark), 0, 0);
        root.Controls.Add(AuroraTheme.CreateLabel(
            "Do you want to save this session to resume later?\n(Up to 2 slots are stored; oldest slot is overwritten if full.\nAny choice safely returns to the Start screen.)",
            AuroraTheme.CreateBodyFont(10f),
            AuroraTheme.TextPrimary,
            ContentAlignment.MiddleCenter,
            backColor: AuroraTheme.CanvasDark), 0, 1);

        var btns = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = AuroraTheme.CanvasDark };
        btns.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        btns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        btns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        bool saveSelected = false;
        var btnSave = new NeonButton { Text = "SAVE & EXIT", Dock = DockStyle.Fill, Margin = new Padding(6, 2, 6, 2), SurfaceBackColor = AuroraTheme.CanvasDark, SingleLineFit = true, IsPrimary = true, Font = AuroraTheme.CreateDisplayFont(10.5f) };
        btnSave.Click += (_, _) => { saveSelected = true; dlg.Close(); };

        var btnDiscard = new NeonButton { Text = "EXIT WITHOUT SAVING", Dock = DockStyle.Fill, Margin = new Padding(6, 2, 6, 2), SurfaceBackColor = AuroraTheme.CanvasDark, SingleLineFit = true, IsDanger = true, Font = AuroraTheme.CreateDisplayFont(9.5f) };
        btnDiscard.Click += (_, _) => { saveSelected = false; dlg.Close(); };

        btns.Controls.Add(btnSave, 0, 0);
        btns.Controls.Add(btnDiscard, 1, 0);
        root.Controls.Add(btns, 0, 2);
        dlg.Controls.Add(root);
        dlg.ShowDialog(this);

        return saveSelected;
    }

    private void OnBoardFormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!_exitingToStart && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            HandleEndGameRequest();
            return;
        }

        _botCts.Cancel();
        UnsubscribeSessionEvents();
    }

    private void UnsubscribeSessionEvents()
    {
        _session.OnBoardUpdated -= HandleBoardUpdated;
        _session.OnScoreboardUpdated -= HandleScoreboardUpdated;
        _session.OnTurnResolved -= HandleTurnResolved;
        _session.OnReattemptStarted -= HandleReattemptStarted;
        _session.OnGameFinished -= HandleGameFinished;
    }

    private void RefreshAllUi()
    {
        RefreshScoreboardCards();
        RefreshBoardTiles();
    }

    private void RefreshScoreboardCards()
    {
        _scoreboardPanel.SuspendLayout();
        AuroraTheme.ClearAndDispose(_scoreboardPanel.Controls);

        Participant active = _session.Scoreboard.CurrentTeam;
        _lblTurnBanner.Text = _session.CurrentPhase == RoundPhase.Finished
            ? "MATCH COMPLETED"
            : $"CURRENT TURN: {active.Name.ToUpperInvariant()}  ({_session.RemainingTilesCount} CLUES LEFT)";

        var participants = _session.Scoreboard.Participants;
        int topScore = participants.Where(p => !p.IsEliminated).Select(p => p.Score).DefaultIfEmpty(int.MinValue).Max();

        for (int i = 0; i < participants.Count; i++)
        {
            Participant p = participants[i];
            bool isTurn = (i == _session.Scoreboard.CurrentTurnIndex) && !p.IsEliminated;
            bool isLeader = !p.IsEliminated && p.Score > 0 && p.Score == topScore;

            Color cardBg = p.IsEliminated ? AuroraTheme.DangerDark : (isTurn ? Color.FromArgb(24, 52, 40) : AuroraTheme.CardSurface);
            var card = new AuroraCardPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(6, 2, 6, 2),
                Padding = new Padding(10, 8, 10, 8),
                CornerRadius = 12,
                FillColor = cardBg,
                BorderColor = p.IsEliminated ? AuroraTheme.DangerRed : (isTurn ? AuroraTheme.NeonGreen : (isLeader ? AuroraTheme.GoldAccent : AuroraTheme.CardBorder)),
                BorderWidth = isTurn ? 2.4f : 1.4f
            };

            var cardGrid = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = cardBg };
            cardGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            cardGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));
            cardGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            string statusBadge = p.IsEliminated
                ? " [ELIMINATED]"
                : (p.IsSkipNextTurn ? " [SKIP NEXT]" : (isTurn ? " • SELECTING" : (isLeader ? " ★ LEADER" : string.Empty)));
            string botTag = p.IsBot && !p.IsEliminated ? " [BOT]" : string.Empty;

            cardGrid.Controls.Add(AuroraTheme.CreateLabel(
                $"{p.Name}{botTag}{statusBadge}",
                AuroraTheme.CreateBodyFont(9.5f, FontStyle.Bold),
                p.IsEliminated ? AuroraTheme.DangerRed : (isTurn ? AuroraTheme.NeonGreen : (isLeader ? AuroraTheme.GoldAccent : AuroraTheme.TextSecondary)),
                ContentAlignment.MiddleCenter,
                backColor: cardBg), 0, 0);

            cardGrid.Controls.Add(AuroraTheme.CreateLabel(
                $"{p.Score:N0} pts",
                AuroraTheme.CreateDisplayFont(15f),
                p.Score < 0 ? AuroraTheme.DangerRed : AuroraTheme.TextPrimary,
                ContentAlignment.MiddleCenter,
                backColor: cardBg), 0, 1);

            card.Controls.Add(cardGrid);
            _scoreboardPanel.Controls.Add(card, i, 0);
        }

        _scoreboardPanel.ResumeLayout();
    }

    private void RefreshBoardTiles()
    {
        bool canHumanClick = !_botBusy && !_session.Scoreboard.CurrentTeam.IsBot && _session.CurrentPhase == RoundPhase.SelectingTile;
        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 5; r++)
            {
                BoardTile tile = _session.Columns[c].GetTile(r);
                NeonButton btn = _tileButtons[c, r];
                if (tile.IsAnswered)
                {
                    btn.Enabled = false;
                    btn.IsSelected = false;
                    btn.IsBotHighlighted = false;

                    // Hien thi ten doi da tra loi dung/sai ngay tren o giong jeopardyplay.com
                    if (!string.IsNullOrWhiteSpace(tile.AnsweredByTeamName))
                    {
                        string mark = tile.WasAnsweredIncorrectly ? "✗" : "✓";
                        string sign = tile.LastScoreDelta >= 0 ? "+" : "";
                        btn.Text = $"{mark} {tile.AnsweredByTeamName}\n{sign}{tile.LastScoreDelta:N0}";
                        btn.Font = _tileClaimedFont;
                        btn.SingleLineFit = false;
                        btn.ClaimState = tile.WasAnsweredIncorrectly
                            ? TileClaimVisualState.ClaimedWrong
                            : TileClaimVisualState.ClaimedCorrect;
                    }
                    else
                    {
                        btn.Text = "—";
                        btn.ClaimState = TileClaimVisualState.Available;
                    }
                }
                else
                {
                    btn.Enabled = canHumanClick;
                    btn.Text = $"${tile.PointValue}";
                    btn.Font = _tileValueFont;
                    btn.SingleLineFit = true;
                    btn.ClaimState = TileClaimVisualState.Available;
                }
            }
        }
    }

    private void SetBoardInteractivity(bool enabled)
    {
        for (int c = 0; c < 5; c++)
            for (int r = 0; r < 5; r++)
                if (!_session.Columns[c].GetTile(r).IsAnswered)
                    _tileButtons[c, r].Enabled = enabled;
    }

    protected override void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _disposed = true;
            _botCts.Cancel();
            _botCts.Dispose();
            _tileValueFont.Dispose();
            _tileClaimedFont.Dispose();
            UnsubscribeSessionEvents();
        }
        base.Dispose(disposing);
    }
}
