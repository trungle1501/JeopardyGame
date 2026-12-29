using System.Drawing;
using System.Windows.Forms;
using Jeopardy.App.Controls;
using Jeopardy.App.Theme;
using Jeopardy.Core.Engine;
using Jeopardy.Core.Entities;

namespace Jeopardy.App.Forms;

// Man hinh hien thi cau hoi kieu Quizizz + hieu ung splash o dac biet + phan hoi THE ANSWER IS giong jeopardyplay.com
public sealed class FrmQuestionModal : Form
{
    private readonly GameSession _session;
    private readonly bool _isReattempt;
    private readonly CancellationTokenSource _cts = new();

    private readonly Panel _deathWarningOverlay;
    private readonly Panel _specialSplashOverlay;
    private readonly Label _lblSplashTitle;
    private readonly Label _lblSplashSub;
    private readonly AuroraTableLayoutPanel _quizContainer;
    private readonly Label _lblMeta;
    private readonly Label _lblEffectBadge;
    private readonly Label _lblTimer;
    private readonly NeonButton _btnPause;
    private readonly Panel _timerBarTrack;
    private readonly Panel _timerBarFill;
    private readonly Label _lblQuestionPrompt;
    private readonly QuizizzOptionButton[] _optionButtons = new QuizizzOptionButton[4];
    private readonly Label _lblResultBanner;
    private readonly NeonButton _btnContinue;
    private readonly PauseOverlayControl _pauseOverlay;
    private readonly string _currentCategoryId;
    private readonly string _currentCategoryName;

    private readonly System.Windows.Forms.Timer _countdownTimer;
    private int _remainingMs;
    private int _totalTimerMs;
    private bool _answered;
    private bool _isPaused;
    private bool _allowDirectClose;
    private bool _disposed;

    public bool UserRequestedEndGame { get; private set; }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x02000000;
            return cp;
        }
    }

    public FrmQuestionModal(GameSession session, bool isReattempt)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _isReattempt = isReattempt;

        Question activeQ = isReattempt
            ? _session.ActiveReattemptQuestion!
            : _session.ActiveTile!.Question;
        _currentCategoryId = activeQ.CategoryId;
        _currentCategoryName = activeQ.CategoryName;

        Text = isReattempt ? "REATTEMPT TIE-BREAKER!" : "JEOPARDY CLUE";
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(940, 640);
        ClientSize = new Size(1020, 680);
        BackColor = AuroraTheme.CanvasDark;
        DoubleBuffered = true;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        AuroraTheme.AttachPopupFadeIn(this);

        _countdownTimer = new System.Windows.Forms.Timer { Interval = 100 };
        _countdownTimer.Tick += OnCountdownTick;

        _quizContainer = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(28, 18, 28, 20),
            BackColor = Color.Transparent
        };
        _quizContainer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        _quizContainer.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
        _quizContainer.RowStyles.Add(new RowStyle(SizeType.Absolute, 16f));
        _quizContainer.RowStyles.Add(new RowStyle(SizeType.Percent, 38f));
        _quizContainer.RowStyles.Add(new RowStyle(SizeType.Percent, 48f));
        _quizContainer.RowStyles.Add(new RowStyle(SizeType.Absolute, 72f));

        // Row 0: Meta + Special Effect Badge + Timer + Pause
        var headerRow = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = Color.Transparent };
        headerRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48f));
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26f));
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 14f));
        headerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 142f));

        _lblMeta = AuroraTheme.CreateLabel(string.Empty, AuroraTheme.CreateDisplayFont(11f), AuroraTheme.NeonGreen, ContentAlignment.MiddleLeft);
        _lblEffectBadge = AuroraTheme.CreateLabel(string.Empty, AuroraTheme.CreateDisplayFont(10f), AuroraTheme.GoldAccent, ContentAlignment.MiddleRight);
        _lblTimer = AuroraTheme.CreateLabel(string.Empty, AuroraTheme.CreateDisplayFont(12f), AuroraTheme.TextPrimary, ContentAlignment.MiddleRight);
        _btnPause = new NeonButton
        {
            Text = "PAUSE (P)",
            Dock = DockStyle.Fill,
            Margin = new Padding(12, 4, 0, 4),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(9.5f)
        };
        _btnPause.Click += (_, _) => TogglePause();
        headerRow.Controls.Add(_lblMeta, 0, 0);
        headerRow.Controls.Add(_lblEffectBadge, 1, 0);
        headerRow.Controls.Add(_lblTimer, 2, 0);
        headerRow.Controls.Add(_btnPause, 3, 0);
        _quizContainer.Controls.Add(headerRow, 0, 0);

        // Row 1: Progress Bar
        _timerBarTrack = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 3, 0, 3),
            BackColor = AuroraTheme.CardSurfaceAlt
        };
        _timerBarFill = new Panel
        {
            Dock = DockStyle.Left,
            Width = 940,
            BackColor = AuroraTheme.NeonGreen
        };
        _timerBarTrack.Controls.Add(_timerBarFill);
        _quizContainer.Controls.Add(_timerBarTrack, 0, 1);

        // Row 2: Prompt Card
        var promptCard = new AuroraCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 8, 0, 10),
            Padding = new Padding(26, 16, 26, 16),
            CornerRadius = 18
        };
        _lblQuestionPrompt = AuroraTheme.CreateLabel(
            string.Empty,
            AuroraTheme.CreateBodyFont(16.5f, FontStyle.Bold),
            AuroraTheme.TextPrimary,
            ContentAlignment.MiddleCenter,
            backColor: AuroraTheme.CardSurface);
        promptCard.Controls.Add(_lblQuestionPrompt);
        _quizContainer.Controls.Add(promptCard, 0, 2);

        // Row 3: 2x2 Quizizz Options Grid (What is ...? / Who is ...?)
        var optionsGrid = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Margin = new Padding(0, 4, 0, 8),
            BackColor = Color.Transparent
        };
        optionsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        optionsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        optionsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        optionsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

        string[] keys = { "A", "B", "C", "D" };
        for (int i = 0; i < 4; i++)
        {
            var optBtn = new QuizizzOptionButton
            {
                OptionIndex = i,
                OptionKey = keys[i],
                BaseColor = AuroraTheme.QuizOptionColors[i],
                Dock = DockStyle.Fill,
                Margin = new Padding(8)
            };
            int capturedIndex = i;
            optBtn.Click += (_, _) => HandleHumanOptionSelected(capturedIndex);
            _optionButtons[i] = optBtn;
            optionsGrid.Controls.Add(optBtn, i % 2, i / 2);
        }
        _quizContainer.Controls.Add(optionsGrid, 0, 3);

        // Row 4: Result Banner + Continue
        var footerRow = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        footerRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        footerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        footerRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 206f));

        _lblResultBanner = AuroraTheme.CreateLabel(string.Empty, AuroraTheme.CreateBodyFont(11f, FontStyle.Bold), AuroraTheme.NeonGreen);
        footerRow.Controls.Add(_lblResultBanner, 0, 0);

        _btnContinue = new NeonButton
        {
            Text = "CONTINUE",
            Dock = DockStyle.Fill,
            Margin = new Padding(8, 8, 0, 8),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            IsPrimary = true,
            Font = AuroraTheme.CreateDisplayFont(12f),
            Visible = false
        };
        _btnContinue.Click += (_, _) => { _allowDirectClose = true; DialogResult = DialogResult.OK; Close(); };
        footerRow.Controls.Add(_btnContinue, 1, 0);
        _quizContainer.Controls.Add(footerRow, 0, 4);

        Controls.Add(_quizContainer);

        // === SPECIAL TILE SPLASH OVERLAY (giong man DOUBLE POINTS splash tren jeopardyplay.com) ===
        (_specialSplashOverlay, _lblSplashTitle, _lblSplashSub) = BuildSpecialSplashOverlay();
        _specialSplashOverlay.Visible = false;
        Controls.Add(_specialSplashOverlay);
        _specialSplashOverlay.BringToFront();

        // === MAN CANH BAO DAU LAU CHO CAU HOI TU THAN ===
        _deathWarningOverlay = BuildDeathWarningOverlay();
        _deathWarningOverlay.Visible = false;
        Controls.Add(_deathWarningOverlay);
        _deathWarningOverlay.BringToFront();

        // === LOP PHU KINH MO KHI PAUSE (chong nhin trom cau hoi) ===
        _pauseOverlay = new PauseOverlayControl();
        _pauseOverlay.ResumeRequested += (_, _) => SetPaused(false);
        Controls.Add(_pauseOverlay);
        _pauseOverlay.BringToFront();

        KeyDown += OnModalKeyDown;
        Load += OnModalLoad;
        FormClosing += OnModalClosing;
    }

    private (Panel Overlay, Label Title, Label Sub) BuildSpecialSplashOverlay()
    {
        var overlay = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(60, 80, 60, 80),
            BackColor = AuroraTheme.CanvasDark
        };
        overlay.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        overlay.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));
        overlay.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        overlay.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));

        var card = new AuroraCardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(32, 24, 32, 24),
            CornerRadius = 22,
            FillColor = Color.FromArgb(24, 42, 34),
            BorderColor = AuroraTheme.GoldAccent,
            BorderWidth = 2.6f
        };
        var inner = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.FromArgb(24, 42, 34)
        };
        inner.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        inner.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 55f));
        inner.RowStyles.Add(new RowStyle(SizeType.Percent, 45f));

        inner.Controls.Add(
            AuroraTheme.CreateLabel("SPECIAL TILE REVEALED!", AuroraTheme.CreateDisplayFont(11f), AuroraTheme.NeonGreen, ContentAlignment.MiddleCenter, backColor: Color.FromArgb(24, 42, 34)),
            0, 0);

        var lblTitle = AuroraTheme.CreateLabel(string.Empty, AuroraTheme.CreateDisplayFont(24f), AuroraTheme.GoldAccent, ContentAlignment.MiddleCenter, backColor: Color.FromArgb(24, 42, 34));
        var lblSub = AuroraTheme.CreateLabel(string.Empty, AuroraTheme.CreateBodyFont(12.5f, FontStyle.Bold), AuroraTheme.TextPrimary, ContentAlignment.MiddleCenter, backColor: Color.FromArgb(24, 42, 34));

        inner.Controls.Add(lblTitle, 0, 1);
        inner.Controls.Add(lblSub, 0, 2);
        card.Controls.Add(inner);
        overlay.Controls.Add(card, 0, 1);

        return (overlay, lblTitle, lblSub);
    }

    private Panel BuildDeathWarningOverlay()
    {
        var overlay = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(48, 44, 48, 44),
            BackColor = AuroraTheme.DangerDark
        };
        overlay.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        overlay.RowStyles.Add(new RowStyle(SizeType.Percent, 36f));
        overlay.RowStyles.Add(new RowStyle(SizeType.Absolute, 64f));
        overlay.RowStyles.Add(new RowStyle(SizeType.Percent, 36f));
        overlay.RowStyles.Add(new RowStyle(SizeType.Absolute, 76f));

        var skullHost = new Panel { Dock = DockStyle.Fill, BackColor = AuroraTheme.DangerDark };
        var skull = new SkullIconControl { Size = new Size(150, 150) };
        skullHost.Resize += (_, _) => skull.Location = new Point((skullHost.Width - skull.Width) / 2, (skullHost.Height - skull.Height) / 2);
        skullHost.Controls.Add(skull);
        overlay.Controls.Add(skullHost, 0, 0);

        overlay.Controls.Add(
            AuroraTheme.CreateLabel("DEATH QUESTION WARNING!", AuroraTheme.CreateDisplayFont(24f), AuroraTheme.DangerRed, ContentAlignment.MiddleCenter, backColor: AuroraTheme.DangerDark),
            0, 1);

        overlay.Controls.Add(
            AuroraTheme.CreateLabel(
                "You have unlocked a lethal clue!\nAnswer CORRECTLY to earn 2X clue points.\nAnswer WRONGLY (or run out of time) and your team is ELIMINATED IMMEDIATELY!",
                AuroraTheme.CreateBodyFont(13.5f, FontStyle.Bold),
                AuroraTheme.TextPrimary,
                ContentAlignment.MiddleCenter,
                backColor: AuroraTheme.DangerDark),
            0, 2);

        var btnHost = new Panel { Dock = DockStyle.Fill, BackColor = AuroraTheme.DangerDark };
        var btnProceed = new NeonButton
        {
            Text = "FACE THE DEATH QUESTION",
            Size = new Size(380, 56),
            SurfaceBackColor = AuroraTheme.DangerDark,
            SingleLineFit = true,
            IsDanger = true,
            Font = AuroraTheme.CreateDisplayFont(13f)
        };
        btnHost.Resize += (_, _) => btnProceed.Location = new Point((btnHost.Width - btnProceed.Width) / 2, (btnHost.Height - btnProceed.Height) / 2);
        btnProceed.Click += (_, _) => ProceedPastDeathWarning();
        btnHost.Controls.Add(btnProceed);
        overlay.Controls.Add(btnHost, 0, 3);

        return overlay;
    }

    private async void OnModalLoad(object? sender, EventArgs e)
    {
        if (_session.CurrentPhase == RoundPhase.DeathWarning)
        {
            _deathWarningOverlay.Visible = true;
            _quizContainer.Visible = false;

            if (_session.Scoreboard.CurrentTeam.IsBot)
            {
                try
                {
                    await DelayWithPauseAsync(2100, _cts.Token);
                    if (!IsDisposed && _session.CurrentPhase == RoundPhase.DeathWarning)
                        ProceedPastDeathWarning();
                }
                catch (OperationCanceledException)
                {
                    // Nguoi choi da dong hop thoai khi Bot dang cho xac nhan Tu than
                    return;
                }
            }
            return;
        }

        // Neu la o dac biet (khong phai DeathQuestion / Reattempt), chay Splash Reveal nhe nhang 1.2s giong jeopardyplay.com
        if (!_isReattempt && _session.ActiveTile != null && _session.ActiveTile.EffectType != TileEffectType.Standard)
        {
            await ShowSpecialTileSplashAsync(_session.ActiveTile.EffectType);
            if (IsDisposed || _cts.IsCancellationRequested) return;
        }

        ShowQuestionAndStartRound();
    }

    private async Task ShowSpecialTileSplashAsync(TileEffectType effectType)
    {
        (_lblSplashTitle.Text, _lblSplashSub.Text, _lblSplashTitle.ForeColor) = effectType switch
        {
            TileEffectType.DoubleScore => ("★ DOUBLE SCORE! ★", "Answer right to DOUBLE your current score (or 2× clue value)!", AuroraTheme.GoldAccent),
            TileEffectType.HalveScore => ("✂ HALVE SCORE HAZARD! ✂", "Watch out! Answering wrongly halves your score (Ceiling rounding)!", AuroraTheme.GoldAccent),
            TileEffectType.LoseTurn => ("⊘ LOSE NEXT TURN TRAP! ⊘", "Miss this clue and your team skips its next turn!", AuroraTheme.GoldAccent),
            TileEffectType.BonusOrPenalty => ("⚡ MYSTERY ±300 CLUE! ⚡", "Random bonus or penalty (100–300 pts) awaits!", AuroraTheme.AuroraCyan),
            _ => ("SPECIAL CLUE!", "Bonus modifier active!", AuroraTheme.NeonGreen)
        };

        _quizContainer.Visible = false;
        _specialSplashOverlay.Visible = true;

        try
        {
            await DelayWithPauseAsync(1250, _cts.Token);
        }
        catch (OperationCanceledException)
        {
            // Huy splash an toan khi form dang dong hoac nguoi choi thoat tran
            return;
        }

        if (!IsDisposed)
        {
            _specialSplashOverlay.Visible = false;
            _quizContainer.Visible = true;
        }
    }

    private void ProceedPastDeathWarning()
    {
        if (_session.CurrentPhase == RoundPhase.DeathWarning)
            _session.AcknowledgeDeathWarning();
        _deathWarningOverlay.Visible = false;
        _quizContainer.Visible = true;
        ShowQuestionAndStartRound();
    }

    private async void ShowQuestionAndStartRound()
    {
        Question question = _isReattempt
            ? _session.ActiveReattemptQuestion!
            : _session.ActiveTile!.Question;

        Participant team = _session.Scoreboard.CurrentTeam;
        string ptsLabel = _isReattempt ? "REATTEMPT (+300 / -150)" : $"${_session.ActiveTile!.PointValue}";
        _lblMeta.Text = $"{team.Name.ToUpperInvariant()}  •  {question.CategoryName.ToUpperInvariant()}  •  {ptsLabel}";

        if (_isReattempt)
        {
            _lblEffectBadge.Text = "TIE-BREAKER!";
            _lblEffectBadge.ForeColor = AuroraTheme.GoldAccent;
        }
        else
        {
            var eff = _session.ActiveTile!.Effect;
            _lblEffectBadge.Text = eff.EffectType == TileEffectType.Standard ? string.Empty : $"SPECIAL: {eff.BadgeLabel}";
            _lblEffectBadge.ForeColor = eff.EffectType == TileEffectType.DeathQuestion ? AuroraTheme.DangerRed : AuroraTheme.GoldAccent;
        }

        _lblQuestionPrompt.Text = question.Prompt;
        for (int i = 0; i < 4; i++)
        {
            _optionButtons[i].OptionText = question.Options[i];
            _optionButtons[i].SetVisualState(0);
            _optionButtons[i].Enabled = !team.IsBot;
        }

        int timerSec = _session.Config.TimerSeconds;
        if (timerSec > 0)
        {
            _totalTimerMs = timerSec * 1000;
            _remainingMs = _totalTimerMs;
            _lblTimer.Text = $"{timerSec}s";
            _timerBarTrack.Visible = true;
            _timerBarFill.Width = _timerBarTrack.Width;
            _timerBarFill.BackColor = AuroraTheme.NeonGreen;
            _countdownTimer.Start();
        }
        else
        {
            _lblTimer.Text = "NO TIMER";
            _timerBarTrack.Visible = false;
        }

        if (team.IsBot)
        {
            _lblResultBanner.Text = $"{team.Name} is reading the clue and thinking...";
            _lblResultBanner.ForeColor = AuroraTheme.AuroraCyan;
            _lblResultBanner.Visible = true;

            try
            {
                await DelayWithPauseAsync(2200, _cts.Token);
                if (!IsDisposed && !_answered)
                {
                    _countdownTimer.Stop();
                    TurnResolutionResult res = _session.SubmitAnswerForCurrentBot();
                    ShowResolutionFeedback(res, question.Options[res.CorrectOptionIndex]);

                    await DelayWithPauseAsync(2600, _cts.Token);
                    if (!IsDisposed)
                    {
                        _allowDirectClose = true;
                        DialogResult = DialogResult.OK;
                        Close();
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Huy tac vu tra loi cua Bot khi nguoi choi ket thuc tran som
                _countdownTimer.Stop();
            }
        }
        else
        {
            _lblResultBanner.Visible = false;
        }
    }

    private void TogglePause() => SetPaused(!_isPaused);

    private void SetPaused(bool paused)
    {
        if (IsDisposed || _isPaused == paused) return;
        _isPaused = paused;
        _btnPause.IsSelected = paused;
        _btnPause.Text = paused ? "RESUME" : "PAUSE (P)";

        if (paused)
        {
            _countdownTimer.Stop();
            Control activeView = _deathWarningOverlay.Visible
                ? _deathWarningOverlay
                : (_specialSplashOverlay.Visible ? _specialSplashOverlay : _quizContainer);
            _pauseOverlay.ShowPaused(this, activeView);
        }
        else
        {
            _pauseOverlay.HidePaused();
            if (!_answered && _session.Config.TimerSeconds > 0 && !_deathWarningOverlay.Visible && !_specialSplashOverlay.Visible)
                _countdownTimer.Start();
        }
    }

    private Question GetCurrentQuestion() =>
        _isReattempt ? _session.ActiveReattemptQuestion! : _session.ActiveTile!.Question;

    private Task DelayWithPauseAsync(int totalMs, CancellationToken ct) =>
        AuroraTheme.DelayWithPauseAsync(totalMs, () => _isPaused, ct);

    private void HandleHumanOptionSelected(int optionIndex)
    {
        if (_answered || _isPaused || _session.Scoreboard.CurrentTeam.IsBot)
            return;

        _countdownTimer.Stop();
        Question current = GetCurrentQuestion();
        string correctText = current.Options[current.CorrectOptionIndex];
        TurnResolutionResult res = _session.SubmitAnswer(optionIndex, isTimedOut: false);
        ShowResolutionFeedback(res, correctText);
    }

    private void OnCountdownTick(object? sender, EventArgs e)
    {
        if (_answered || _isPaused)
        {
            _countdownTimer.Stop();
            return;
        }

        _remainingMs -= _countdownTimer.Interval;
        if (_remainingMs <= 0)
        {
            _remainingMs = 0;
            _countdownTimer.Stop();
            _lblTimer.Text = "0s";
            _timerBarFill.Width = 0;

            Question current = GetCurrentQuestion();
            string correctText = current.Options[current.CorrectOptionIndex];
            TurnResolutionResult res = _session.SubmitAnswer(-1, isTimedOut: true);
            ShowResolutionFeedback(res, correctText);
            return;
        }

        int secLeft = (int)Math.Ceiling(_remainingMs / 1000.0);
        _lblTimer.Text = $"{secLeft}s";
        double ratio = _remainingMs / (double)_totalTimerMs;
        _timerBarFill.Width = Math.Max(0, (int)(_timerBarTrack.Width * ratio));
        _timerBarFill.BackColor = ratio < 0.25 ? AuroraTheme.DangerRed : (ratio < 0.5 ? AuroraTheme.GoldAccent : AuroraTheme.NeonGreen);
    }

    private void ShowResolutionFeedback(TurnResolutionResult result, string correctAnswerText)
    {
        _answered = true;
        for (int i = 0; i < 4; i++)
        {
            _optionButtons[i].Enabled = false;
            if (i == result.CorrectOptionIndex)
                _optionButtons[i].SetVisualState(1);
            else if (i == result.SelectedOptionIndex && !result.IsCorrect)
                _optionButtons[i].SetVisualState(2);
            else
                _optionButtons[i].SetVisualState(3);
        }

        string statusPrefix = result.IsCorrect ? "✓ CORRECT!" : "✗ WRONG!";
        string chosenTag = result.SelectedOptionIndex >= 0
            ? $"Picked {new[] { "A", "B", "C", "D" }[result.SelectedOptionIndex]} • "
            : string.Empty;

        _lblQuestionPrompt.Text = $"THE ANSWER IS:  {correctAnswerText}";
        _lblQuestionPrompt.ForeColor = result.IsCorrect ? AuroraTheme.NeonGreen : AuroraTheme.GoldAccent;

        _lblResultBanner.Text = $"{statusPrefix}  {chosenTag}{result.EffectHeadline} — {result.SummaryMessage}";
        _lblResultBanner.ForeColor = result.TeamEliminated || !result.IsCorrect
            ? AuroraTheme.DangerRed
            : AuroraTheme.NeonGreen;
        _lblResultBanner.Visible = true;
        _btnContinue.Visible = true;
        _btnContinue.Focus();
    }

    private void OnModalKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.P)
        {
            TogglePause();
            e.Handled = true;
            return;
        }

        if (_isPaused)
        {
            if (e.KeyCode is Keys.Enter or Keys.Space)
            {
                SetPaused(false);
                e.Handled = true;
            }
            return;
        }

        if (_deathWarningOverlay.Visible)
        {
            if (e.KeyCode is Keys.Enter or Keys.Space)
                ProceedPastDeathWarning();
            return;
        }

        if (_specialSplashOverlay.Visible)
            return;

        if (_answered)
        {
            if (e.KeyCode is Keys.Enter or Keys.Space)
            {
                _allowDirectClose = true;
                DialogResult = DialogResult.OK;
                Close();
            }
            return;
        }

        if (_session.Scoreboard.CurrentTeam.IsBot) return;

        int? idx = e.KeyCode switch
        {
            Keys.D1 or Keys.A => 0,
            Keys.D2 or Keys.B => 1,
            Keys.D3 or Keys.C => 2,
            Keys.D4 or Keys.D => 3,
            _ => null
        };

        if (idx.HasValue)
            HandleHumanOptionSelected(idx.Value);
    }

    private void OnModalClosing(object? sender, FormClosingEventArgs e)
    {
        _cts.Cancel();
        _countdownTimer.Stop();

        if (!_allowDirectClose && !_answered && e.CloseReason == CloseReason.UserClosing)
        {
            UserRequestedEndGame = true;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        AuroraTheme.PaintAuroraBackground(e.Graphics, ClientRectangle);
        // Ve hoa tiet nen chim kieu Office theo dung chu de cau hoi hien tai
        CategoryDoodleRenderer.PaintCategoryWatermark(e.Graphics, ClientRectangle, _currentCategoryId, _currentCategoryName, alphaBoost: 18);
    }

    protected override void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _disposed = true;
            _cts.Cancel();
            _cts.Dispose();
            _countdownTimer.Stop();
            _countdownTimer.Tick -= OnCountdownTick;
            _countdownTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
