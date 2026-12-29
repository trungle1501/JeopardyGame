using System.Drawing;
using System.Windows.Forms;
using Jeopardy.App.Controllers;
using Jeopardy.App.Controls;
using Jeopardy.App.Theme;
using Jeopardy.Core.Engine;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;

namespace Jeopardy.App.Forms;

// Man hinh khoi dong & thiet lap tro choi: dung AuroraTableLayoutPanel chong giat nhay & can giua chuan
public sealed class FrmStartSetup : Form
{
    private readonly GameController _controller;

    private int _humanCount = 2;
    private int _botCount = 0;
    private BotDifficulty _selectedBotDifficulty = BotDifficulty.Medium;
    private readonly BotDifficulty[] _perBotDifficulties = { BotDifficulty.Medium, BotDifficulty.Hard, BotDifficulty.Easy };
    private int _activeBotSlot = 0;
    private int _selectedTimerSeconds = 30;
    private GameMode _selectedMode = GameMode.Chaos;
    private List<string> _selectedCategoryIds = new();
    private bool _hasRolledFirstTurn = false;
    private int _startingTurnIndex = 0;
    private bool _isFullscreen;

    private readonly Label _lblHumanCount;
    private readonly Label _lblBotCount;
    private readonly Label _lblTotalRuleHint;
    private readonly NeonButton _btnPickHost;
    private readonly NeonButton _btnStart;
    private readonly TextBox[] _teamNameBoxes = new TextBox[4];
    private readonly AuroraCardPanel[] _teamBoxFrames = new AuroraCardPanel[4];
    private readonly NeonButton[] _botDiffButtons = new NeonButton[3];
    private readonly NeonButton[] _botSlotButtons = new NeonButton[3];
    private readonly NeonButton[] _timerButtons = new NeonButton[4];
    private readonly NeonButton _btnModeChaos;
    private readonly NeonButton _btnModeClassic;
    private readonly Label _lblCategoriesPreview;
    private readonly AuroraSlider _sliderVolume;
    private readonly Label _lblVolumePct;
    private readonly NeonButton _btnMute;
    private readonly NeonButton _btnContinue;
    private readonly NeonButton _btnFullscreen;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED: ve dong bo chong nhap nhay duong ke khi phong to/thu nho
            return cp;
        }
    }

    public FrmStartSetup(GameController controller)
    {
        _controller = controller ?? throw new ArgumentNullException(nameof(controller));

        Text = "JEOPARDY PLAY! — Aurora Edition";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1060, 720);
        ClientSize = new Size(1280, 800);
        BackColor = AuroraTheme.CanvasDark;
        DoubleBuffered = true;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.Dpi;

        _selectedCategoryIds = _controller.PickRandomFiveCategories().ToList();
        var bank = _controller.GetQuestionBank();

        var rootLayout = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(28, 12, 28, 22),
            BackColor = Color.Transparent
        };
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44f));  // Top bar
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 76f));  // Title
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));  // Subtitle
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));  // 2 Columns

        // === ROW 0: TOP BAR ===
        var topBar = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        _btnFullscreen = new NeonButton
        {
            Text = "FULLSCREEN (F11)",
            Size = new Size(256, 38),
            Dock = DockStyle.Right,
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(9.5f)
        };
        _btnFullscreen.Click += (_, _) => ToggleFullscreenMode();
        topBar.Controls.Add(_btnFullscreen);
        rootLayout.Controls.Add(topBar, 0, 0);

        // === ROW 1 & 2: TITLE + SUBTITLE ===
        rootLayout.Controls.Add(
            AuroraTheme.CreateLabel("JEOPARDY PLAY!", AuroraTheme.CreateDisplayFont(32f), AuroraTheme.NeonGreen, ContentAlignment.MiddleCenter),
            0, 1);

        rootLayout.Controls.Add(
            AuroraTheme.CreateLabel($"POWERED BY A CURATED BANK OF {bank.TotalQuestionCount}+ QUESTIONS ACROSS {bank.CategoryCount} CATEGORIES", AuroraTheme.CreateDisplayFont(10.5f), AuroraTheme.TextSecondary, ContentAlignment.MiddleCenter),
            0, 2);

        // === ROW 3: MAIN 2-COLUMN GRID ===
        var columnsLayout = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(8, 10, 8, 4),
            BackColor = Color.Transparent
        };
        columnsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        columnsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        columnsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // LEFT COLUMN
        var leftStack = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0, 0, 12, 0),
            BackColor = Color.Transparent
        };
        leftStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        leftStack.RowStyles.Add(new RowStyle(SizeType.Percent, 52f));
        leftStack.RowStyles.Add(new RowStyle(SizeType.Percent, 24f));
        leftStack.RowStyles.Add(new RowStyle(SizeType.Percent, 24f));

        // --- CARD 1: TEAMS & BOTS ---
        var teamsCard = new AuroraCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12), Padding = new Padding(18, 12, 18, 12) };
        var teamsGrid = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = AuroraTheme.CardSurface
        };
        teamsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        teamsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
        teamsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));
        teamsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        teamsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
        teamsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));

        teamsGrid.Controls.Add(
            AuroraTheme.CreateLabel("TEAMS & BOTS", AuroraTheme.CreateDisplayFont(13f), AuroraTheme.NeonGreen, backColor: AuroraTheme.CardSurface),
            0, 0);

        var stepperRow = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 8,
            RowCount = 1,
            BackColor = AuroraTheme.CardSurface
        };
        stepperRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        stepperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92f));
        stepperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42f));
        stepperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42f));
        stepperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42f));
        stepperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        stepperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86f));
        stepperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42f));
        stepperRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84f));

        stepperRow.Controls.Add(AuroraTheme.CreateLabel("Humans:", AuroraTheme.CreateBodyFont(10.5f, FontStyle.Bold), AuroraTheme.TextSecondary, backColor: AuroraTheme.CardSurface), 0, 0);
        var btnHMinus = CreateStepButton("−");
        _lblHumanCount = AuroraTheme.CreateLabel("2", AuroraTheme.CreateDisplayFont(14f), AuroraTheme.TextPrimary, ContentAlignment.MiddleCenter, backColor: AuroraTheme.CardSurface);
        var btnHPlus = CreateStepButton("+");
        btnHMinus.Click += (_, _) => AdjustParticipantCounts(_humanCount - 1, _botCount);
        btnHPlus.Click += (_, _) => AdjustParticipantCounts(_humanCount + 1, _botCount);
        stepperRow.Controls.Add(btnHMinus, 1, 0);
        stepperRow.Controls.Add(_lblHumanCount, 2, 0);
        stepperRow.Controls.Add(btnHPlus, 3, 0);

        stepperRow.Controls.Add(AuroraTheme.CreateLabel("AI Bots:", AuroraTheme.CreateBodyFont(10.5f, FontStyle.Bold), AuroraTheme.TextSecondary, backColor: AuroraTheme.CardSurface), 5, 0);
        var btnBMinus = CreateStepButton("−");
        btnBMinus.Click += (_, _) => AdjustParticipantCounts(_humanCount, _botCount - 1);
        stepperRow.Controls.Add(btnBMinus, 6, 0);

        var botRightPair = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = AuroraTheme.CardSurface, Margin = new Padding(0) };
        botRightPair.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        botRightPair.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        botRightPair.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        _lblBotCount = AuroraTheme.CreateLabel("0", AuroraTheme.CreateDisplayFont(14f), AuroraTheme.NeonGreen, ContentAlignment.MiddleCenter, backColor: AuroraTheme.CardSurface);
        var btnBPlus = CreateStepButton("+");
        btnBPlus.Click += (_, _) => AdjustParticipantCounts(_humanCount, _botCount + 1);
        botRightPair.Controls.Add(_lblBotCount, 0, 0);
        botRightPair.Controls.Add(btnBPlus, 1, 0);
        stepperRow.Controls.Add(botRightPair, 7, 0);
        teamsGrid.Controls.Add(stepperRow, 0, 1);

        // 2x2 O nhap ten doi (co khung bo goc dep va can giua)
        var namesGrid = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            Padding = new Padding(0, 6, 0, 4),
            BackColor = AuroraTheme.CardSurface
        };
        namesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        namesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        namesGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
        namesGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

        for (int i = 0; i < 4; i++)
        {
            var frame = new AuroraCardPanel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(5, 6, 5, 6),
                Padding = new Padding(12, 8, 12, 6),
                CornerRadius = 10,
                BackColor = AuroraTheme.CardSurface,
                FillColor = AuroraTheme.CardSurfaceAlt
            };
            var tb = new TextBox
            {
                Text = $"Team {i + 1}",
                Font = AuroraTheme.CreateBodyFont(11f, FontStyle.Bold),
                BackColor = AuroraTheme.CardSurfaceAlt,
                ForeColor = AuroraTheme.TextPrimary,
                BorderStyle = BorderStyle.None,
                Dock = DockStyle.Fill,
                TextAlign = HorizontalAlignment.Center,
                MaxLength = 18
            };
            frame.Controls.Add(tb);
            _teamBoxFrames[i] = frame;
            _teamNameBoxes[i] = tb;
            namesGrid.Controls.Add(frame, i % 2, i / 2);
        }
        teamsGrid.Controls.Add(namesGrid, 0, 2);

        _btnPickHost = new NeonButton
        {
            Text = "PICK A HOST",
            Dock = DockStyle.Fill,
            Margin = new Padding(4, 4, 4, 4),
            SurfaceBackColor = AuroraTheme.CardSurface,
            ShowDiceIcon = true,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(10.5f)
        };
        _btnPickHost.Click += (_, _) => OpenPickHostDiceModal();
        teamsGrid.Controls.Add(_btnPickHost, 0, 3);

        _lblTotalRuleHint = AuroraTheme.CreateLabel(
            "Total: 2 / 4 teams (Selecting 1 human team requires at least 1 AI Bot)",
            AuroraTheme.CreateBodyFont(9.5f, FontStyle.Italic),
            AuroraTheme.TextSecondary,
            backColor: AuroraTheme.CardSurface);
        teamsGrid.Controls.Add(_lblTotalRuleHint, 0, 4);
        teamsCard.Controls.Add(teamsGrid);
        leftStack.Controls.Add(teamsCard, 0, 0);

        // --- CARD 2: BOT INTELLIGENCE ---
        var botCard = new AuroraCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12), Padding = new Padding(18, 12, 18, 14) };
        var botGrid = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = AuroraTheme.CardSurface };
        botGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        botGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
        botGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var botHeaderRow = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, BackColor = AuroraTheme.CardSurface, Margin = new Padding(0) };
        botHeaderRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        botHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        botHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 114f));
        botHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 114f));
        botHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 114f));
        botHeaderRow.Controls.Add(AuroraTheme.CreateLabel("BOT INTELLIGENCE", AuroraTheme.CreateDisplayFont(12f), AuroraTheme.NeonGreen, backColor: AuroraTheme.CardSurface), 0, 0);

        for (int i = 0; i < 3; i++)
        {
            var slotBtn = new NeonButton
            {
                Text = $"Bot {i + 1}: {_perBotDifficulties[i]}",
                Dock = DockStyle.Fill,
                Margin = new Padding(2, 2, 2, 2),
                SurfaceBackColor = AuroraTheme.CardSurface,
                SingleLineFit = true,
                CornerRadius = 8,
                Font = AuroraTheme.CreateBodyFont(8.2f, FontStyle.Bold),
                Visible = false
            };
            int capturedSlot = i;
            slotBtn.Click += (_, _) =>
            {
                _activeBotSlot = capturedSlot;
                RefreshSetupControls();
            };
            _botSlotButtons[i] = slotBtn;
            botHeaderRow.Controls.Add(slotBtn, i + 1, 0);
        }
        botGrid.Controls.Add(botHeaderRow, 0, 0);

        var botBtnRow = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Padding = new Padding(0, 6, 0, 0), BackColor = AuroraTheme.CardSurface };
        botBtnRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        for (int i = 0; i < 3; i++) botBtnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));

        (string Label, BotDifficulty Diff)[] diffs = { ("Easy", BotDifficulty.Easy), ("Medium", BotDifficulty.Medium), ("Hard", BotDifficulty.Hard) };
        for (int i = 0; i < 3; i++)
        {
            var btn = new NeonButton
            {
                Text = diffs[i].Label,
                Dock = DockStyle.Fill,
                Margin = new Padding(4),
                SurfaceBackColor = AuroraTheme.CardSurface,
                SingleLineFit = true,
                Font = AuroraTheme.CreateBodyFont(10.5f, FontStyle.Bold),
                IsSelected = diffs[i].Diff == _selectedBotDifficulty
            };
            BotDifficulty captured = diffs[i].Diff;
            btn.Click += (_, _) => SelectBotDifficulty(captured);
            _botDiffButtons[i] = btn;
            botBtnRow.Controls.Add(btn, i, 0);
        }
        botGrid.Controls.Add(botBtnRow, 0, 1);
        botCard.Controls.Add(botGrid);
        leftStack.Controls.Add(botCard, 0, 1);

        // --- CARD 3: QUESTION TIMER ---
        var timerCard = new AuroraCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0), Padding = new Padding(18, 12, 18, 14) };
        var timerGrid = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = AuroraTheme.CardSurface };
        timerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        timerGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
        timerGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        timerGrid.Controls.Add(AuroraTheme.CreateLabel("QUESTION TIMER", AuroraTheme.CreateDisplayFont(12.5f), AuroraTheme.NeonGreen, backColor: AuroraTheme.CardSurface), 0, 0);

        var timerBtnRow = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4, RowCount = 1, Padding = new Padding(0, 6, 0, 0), BackColor = AuroraTheme.CardSurface };
        timerBtnRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        for (int i = 0; i < 4; i++) timerBtnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

        (string Label, int Sec)[] timers = { ("Off", 0), ("15 sec", 15), ("30 sec", 30), ("60 sec", 60) };
        for (int i = 0; i < 4; i++)
        {
            var btn = new NeonButton
            {
                Text = timers[i].Label,
                Dock = DockStyle.Fill,
                Margin = new Padding(4),
                SurfaceBackColor = AuroraTheme.CardSurface,
                SingleLineFit = true,
                Font = AuroraTheme.CreateBodyFont(10.5f, FontStyle.Bold),
                IsSelected = timers[i].Sec == _selectedTimerSeconds
            };
            int capturedSec = timers[i].Sec;
            btn.Click += (_, _) => SelectTimer(capturedSec);
            _timerButtons[i] = btn;
            timerBtnRow.Controls.Add(btn, i, 0);
        }
        timerGrid.Controls.Add(timerBtnRow, 0, 1);
        timerCard.Controls.Add(timerGrid);
        leftStack.Controls.Add(timerCard, 0, 2);

        columnsLayout.Controls.Add(leftStack, 0, 0);

        // RIGHT COLUMN
        var rightStack = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Margin = new Padding(12, 0, 0, 0),
            BackColor = Color.Transparent
        };
        rightStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 26f));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 30f));
        rightStack.RowStyles.Add(new RowStyle(SizeType.Percent, 19f));

        // --- CARD 4: GAME MODE ---
        var modeCard = new AuroraCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12), Padding = new Padding(18, 12, 18, 12) };
        var modeGrid = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = AuroraTheme.CardSurface };
        modeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        modeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
        modeGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        modeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 26f));

        modeGrid.Controls.Add(AuroraTheme.CreateLabel("GAME MODE", AuroraTheme.CreateDisplayFont(12.5f), AuroraTheme.NeonGreen, backColor: AuroraTheme.CardSurface), 0, 0);

        var modeBtns = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 4, 0, 4), BackColor = AuroraTheme.CardSurface };
        modeBtns.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        modeBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        modeBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        _btnModeChaos = new NeonButton
        {
            Text = "Chaos (Special Tiles)",
            Dock = DockStyle.Fill,
            Margin = new Padding(4),
            SurfaceBackColor = AuroraTheme.CardSurface,
            SingleLineFit = true,
            Font = AuroraTheme.CreateBodyFont(10.5f, FontStyle.Bold),
            IsSelected = true
        };
        _btnModeClassic = new NeonButton
        {
            Text = "Classic Jeopardy",
            Dock = DockStyle.Fill,
            Margin = new Padding(4),
            SurfaceBackColor = AuroraTheme.CardSurface,
            SingleLineFit = true,
            Font = AuroraTheme.CreateBodyFont(10.5f, FontStyle.Bold),
            IsSelected = false
        };
        _btnModeChaos.Click += (_, _) => SetGameMode(GameMode.Chaos);
        _btnModeClassic.Click += (_, _) => SetGameMode(GameMode.Classic);
        modeBtns.Controls.Add(_btnModeChaos, 0, 0);
        modeBtns.Controls.Add(_btnModeClassic, 1, 0);
        modeGrid.Controls.Add(modeBtns, 0, 1);

        modeGrid.Controls.Add(
            AuroraTheme.CreateLabel("Chaos includes 2X, 1/2 Ceiling, Lose Turn, ±300 Mystery & Skull Death Question.", AuroraTheme.CreateBodyFont(9f), AuroraTheme.TextSecondary, backColor: AuroraTheme.CardSurface),
            0, 2);
        modeCard.Controls.Add(modeGrid);
        rightStack.Controls.Add(modeCard, 0, 0);

        // --- CARD 5: CATEGORIES ---
        var catCard = new AuroraCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12), Padding = new Padding(18, 12, 18, 12) };
        var catGrid = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = AuroraTheme.CardSurface };
        catGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        catGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
        catGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var catHeaderRow = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = AuroraTheme.CardSurface };
        catHeaderRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        catHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        catHeaderRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 162f));
        catHeaderRow.Controls.Add(AuroraTheme.CreateLabel("CATEGORIES (5 SELECTED)", AuroraTheme.CreateDisplayFont(12f), AuroraTheme.NeonGreen, backColor: AuroraTheme.CardSurface), 0, 0);

        var btnCustomizeCat = new NeonButton
        {
            Text = "CUSTOMIZE",
            Dock = DockStyle.Fill,
            Margin = new Padding(2),
            SurfaceBackColor = AuroraTheme.CardSurface,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(9.5f)
        };
        btnCustomizeCat.Click += (_, _) => OpenCategoryPicker();
        catHeaderRow.Controls.Add(btnCustomizeCat, 1, 0);
        catGrid.Controls.Add(catHeaderRow, 0, 0);

        _lblCategoriesPreview = AuroraTheme.CreateLabel(string.Empty, AuroraTheme.CreateBodyFont(10f, FontStyle.Bold), AuroraTheme.TextPrimary, ContentAlignment.MiddleLeft, backColor: AuroraTheme.CardSurface);
        catGrid.Controls.Add(_lblCategoriesPreview, 0, 1);
        catCard.Controls.Add(catGrid);
        rightStack.Controls.Add(catCard, 0, 1);

        // --- CARD 6: SETUP MUSIC & SESSIONS ---
        var audioCard = new AuroraCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 12), Padding = new Padding(18, 12, 18, 12) };
        var audioGrid = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = AuroraTheme.CardSurface };
        audioGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        audioGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
        audioGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
        audioGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        audioGrid.Controls.Add(AuroraTheme.CreateLabel("SETUP MUSIC & SESSIONS (DRAG OR SCROLL)", AuroraTheme.CreateDisplayFont(11f), AuroraTheme.NeonGreen, backColor: AuroraTheme.CardSurface), 0, 0);

        var volRow = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = AuroraTheme.CardSurface };
        volRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        volRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        volRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 62f));
        volRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 124f));

        _sliderVolume = new AuroraSlider
        {
            Minimum = 0,
            Maximum = 100,
            Value = _controller.Audio.VolumePercent,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 8, 4),
            BackColor = AuroraTheme.CardSurface
        };
        _lblVolumePct = AuroraTheme.CreateLabel($"{_controller.Audio.VolumePercent}%", AuroraTheme.CreateBodyFont(10.5f, FontStyle.Bold), AuroraTheme.TextPrimary, ContentAlignment.MiddleCenter, backColor: AuroraTheme.CardSurface);
        _btnMute = new NeonButton
        {
            Text = _controller.Audio.IsMuted ? "UNMUTE" : "MUTE",
            Dock = DockStyle.Fill,
            Margin = new Padding(2),
            SurfaceBackColor = AuroraTheme.CardSurface,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(9.5f),
            IsSelected = _controller.Audio.IsMuted
        };

        _sliderVolume.ValueChanged += (_, _) =>
        {
            _controller.Audio.SetVolume(_sliderVolume.Value);
            _lblVolumePct.Text = $"{_sliderVolume.Value}%";
        };
        _btnMute.Click += (_, _) =>
        {
            bool next = !_controller.Audio.IsMuted;
            _controller.Audio.SetMuted(next);
            _btnMute.Text = next ? "UNMUTE" : "MUTE";
            _btnMute.IsSelected = next;
        };

        volRow.Controls.Add(_sliderVolume, 0, 0);
        volRow.Controls.Add(_lblVolumePct, 1, 0);
        volRow.Controls.Add(_btnMute, 2, 0);
        audioGrid.Controls.Add(volRow, 0, 1);

        var sessionBtnRow = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(0, 6, 0, 0), BackColor = AuroraTheme.CardSurface };
        sessionBtnRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        sessionBtnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
        sessionBtnRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));

        _btnContinue = new NeonButton
        {
            Text = "CONTINUE SAVED",
            Dock = DockStyle.Fill,
            Margin = new Padding(4),
            SurfaceBackColor = AuroraTheme.CardSurface,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(9.5f)
        };
        _btnContinue.Click += (_, _) => OpenSettingsAndArchive();

        var btnSettings = new NeonButton
        {
            Text = "SETTINGS / SCORES",
            Dock = DockStyle.Fill,
            Margin = new Padding(4),
            SurfaceBackColor = AuroraTheme.CardSurface,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(9.5f)
        };
        btnSettings.Click += (_, _) => OpenSettingsAndArchive();

        sessionBtnRow.Controls.Add(_btnContinue, 0, 0);
        sessionBtnRow.Controls.Add(btnSettings, 1, 0);
        audioGrid.Controls.Add(sessionBtnRow, 0, 2);
        audioCard.Controls.Add(audioGrid);
        rightStack.Controls.Add(audioCard, 0, 2);

        // --- ROW 3: PRIMARY START GAME BUTTON (Chi mo khi da tung xuc sac chon nguoi di truoc) ---
        _btnStart = new NeonButton
        {
            Text = "ROLL DICE FIRST TO START",
            Dock = DockStyle.Fill,
            Margin = new Padding(0),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            IsPrimary = true,
            Enabled = false,
            CornerRadius = 16,
            Font = AuroraTheme.CreateDisplayFont(17f)
        };
        _btnStart.Click += (_, _) => LaunchNewGame();
        rightStack.Controls.Add(_btnStart, 0, 3);

        columnsLayout.Controls.Add(rightStack, 1, 0);
        rootLayout.Controls.Add(columnsLayout, 0, 3);
        Controls.Add(rootLayout);

        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.F11 || (e.KeyCode == Keys.Escape && _isFullscreen))
            {
                ToggleFullscreenMode();
                e.Handled = true;
            }
        };

        ResizeBegin += (_, _) => SuspendLayout();
        ResizeEnd += (_, _) => ResumeLayout(true);

        Shown += (_, _) =>
        {
            RefreshSetupControls();
            _controller.Audio.StartSetupBgmLoop();
        };
        FormClosing += (_, _) => _controller.Audio.StopBgm();

        RefreshSetupControls();
    }

    private static NeonButton CreateStepButton(string text)
    {
        return new NeonButton
        {
            Text = text,
            Dock = DockStyle.Fill,
            Margin = new Padding(2, 4, 2, 4),
            SurfaceBackColor = AuroraTheme.CardSurface,
            CornerRadius = 14,
            Font = AuroraTheme.CreateBodyFont(13f, FontStyle.Bold)
        };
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

    private void AdjustParticipantCounts(int newHumans, int newBots)
    {
        newHumans = Math.Clamp(newHumans, 1, 4);
        newBots = Math.Clamp(newBots, 0, 3);

        if (newHumans + newBots > 4)
        {
            if (newHumans != _humanCount)
                newBots = Math.Max(0, 4 - newHumans);
            else
                newHumans = Math.Max(1, 4 - newBots);
        }

        if (newHumans == 1 && newBots < 1)
            newBots = 1;

        if (newHumans + newBots < 2)
            newBots = 2 - newHumans;

        _humanCount = newHumans;
        _botCount = newBots;
        _activeBotSlot = _botCount > 0 ? Math.Clamp(_activeBotSlot, 0, _botCount - 1) : 0;
        _hasRolledFirstTurn = false;
        _startingTurnIndex = 0;
        RefreshSetupControls();
    }

    private string GetCurrentParticipantDisplayName(int index)
    {
        if (index >= 0 && index < _humanCount)
        {
            string raw = _teamNameBoxes[index].Text;
            return string.IsNullOrWhiteSpace(raw) ? $"Team {index + 1}" : raw.Trim();
        }
        int botIdx = Math.Clamp(index - _humanCount, 0, _perBotDifficulties.Length - 1);
        return $"Bot {botIdx + 1} ({_perBotDifficulties[botIdx]})";
    }

    private void OpenPickHostDiceModal()
    {
        int total = _humanCount + _botCount;
        var participants = new List<string>(total);
        for (int i = 0; i < total; i++)
            participants.Add(GetCurrentParticipantDisplayName(i));

        using var modal = new FrmPickHostModal(participants, _controller.RandomProvider, _controller.Audio);
        if (modal.ShowDialog(this) == DialogResult.OK)
        {
            _hasRolledFirstTurn = true;
            _startingTurnIndex = modal.SelectedParticipantIndex;
            RefreshSetupControls();
        }
    }

    private void SelectBotDifficulty(BotDifficulty diff)
    {
        int targetSlot = _botCount >= 2 ? Math.Clamp(_activeBotSlot, 0, _botCount - 1) : 0;
        _perBotDifficulties[targetSlot] = diff;
        _selectedBotDifficulty = _perBotDifficulties[0];

        // Dong bo lai ten Bot o ket qua Roll Dice neu nguoi choi doi cap do sau khi tung xuc xac
        RefreshSetupControls();
    }

    private void SelectTimer(int seconds)
    {
        _selectedTimerSeconds = seconds;
        int[] values = { 0, 15, 30, 60 };
        for (int i = 0; i < 4; i++)
            _timerButtons[i].IsSelected = values[i] == seconds;
    }

    private void SetGameMode(GameMode mode)
    {
        _selectedMode = mode;
        _btnModeChaos.IsSelected = mode == GameMode.Chaos;
        _btnModeClassic.IsSelected = mode == GameMode.Classic;
    }

    private void OpenCategoryPicker()
    {
        var bank = _controller.GetQuestionBank();
        using var picker = new FrmCategoryPicker(bank.GetAllCategories(), _selectedCategoryIds);
        if (picker.ShowDialog(this) == DialogResult.OK)
        {
            _selectedCategoryIds = picker.SelectedCategoryIds.ToList();
            RefreshSetupControls();
        }
    }

    private void OpenSettingsAndArchive()
    {
        using var settings = new FrmSettings(_controller);
        var dr = settings.ShowDialog(this);

        _sliderVolume.Value = _controller.Audio.VolumePercent;
        _lblVolumePct.Text = $"{_controller.Audio.VolumePercent}%";
        _btnMute.Text = _controller.Audio.IsMuted ? "UNMUTE" : "MUTE";
        _btnMute.IsSelected = _controller.Audio.IsMuted;
        RefreshSetupControls();

        if (dr == DialogResult.OK && settings.RequestedLoadSlot.HasValue)
        {
            LaunchSavedGame(settings.RequestedLoadSlot.Value);
        }
    }

    private void LaunchNewGame()
    {
        // Bao ve chong bypass: bat buoc phai tung xuc sac chon nguoi di truoc moi duoc vao game
        if (!_hasRolledFirstTurn)
        {
            MessageBox.Show(this, "Please roll the dice first to determine who picks the first clue!", "Roll Dice Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var names = new List<string>(_humanCount);
            for (int i = 0; i < _humanCount; i++)
                names.Add(_teamNameBoxes[i].Text);

            var config = new GameConfig(
                humanTeamNames: names,
                botCount: _botCount,
                botDifficulty: _selectedBotDifficulty,
                selectedCategoryIds: _selectedCategoryIds,
                timerSeconds: _selectedTimerSeconds,
                mode: _selectedMode,
                startingTurnIndex: _startingTurnIndex,
                botDifficulties: _perBotDifficulties.Take(_botCount).ToList());

            // Hien thi man hinh tom tat luat choi (Classic / Chaos Mode) giong HOW TO PLAY tren jeopardyplay.com
            using var rulesModal = new FrmRulesOverview(config, _controller.GetBalanceSettings());
            if (rulesModal.ShowDialog(this) != DialogResult.OK)
                return;

            RunBoardSessionLoop(() => _controller.StartNewSession(config));
        }
        catch (JeopardyException ex)
        {
            MessageBox.Show(this, ex.Message, "Invalid Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void LaunchSavedGame(int slotIndex)
    {
        try
        {
            GameSession restored = _controller.LoadSavedSession(slotIndex);
            GameConfig replayConfig = restored.Config;
            bool firstRun = true;

            RunBoardSessionLoop(() =>
            {
                if (firstRun)
                {
                    firstRun = false;
                    return restored;
                }
                return _controller.StartNewSession(replayConfig);
            });
        }
        catch (JeopardyException ex)
        {
            MessageBox.Show(this, $"Could not load saved session:\n{ex.Message}", "Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RunBoardSessionLoop(Func<GameSession> sessionFactory)
    {
        Hide();
        try
        {
            bool keepReplaying;
            do
            {
                GameSession session = sessionFactory();
                using var board = new FrmGameBoard(_controller, session, startInFullscreen: _isFullscreen);
                board.ShowDialog();
                _isFullscreen = board.IsFullscreen;
                keepReplaying = board.ReplaySameConfigRequested;
                _controller.DetachCurrentSession();
            } while (keepReplaying);
        }
        finally
        {
            if (!IsDisposed)
            {
                AuroraTheme.ApplyFullscreenState(this, _isFullscreen);
                _btnFullscreen.Text = _isFullscreen ? "EXIT FULLSCREEN (ESC)" : "FULLSCREEN (F11)";
                _btnFullscreen.IsSelected = _isFullscreen;
                RefreshSetupControls();
                Show();
                Activate();
                _controller.Audio.StartSetupBgmLoop();
            }
        }
    }

    private void RefreshSetupControls()
    {
        _lblHumanCount.Text = _humanCount.ToString();
        _lblBotCount.Text = _botCount.ToString();

        for (int i = 0; i < 4; i++)
        {
            _teamBoxFrames[i].Visible = i < _humanCount;
            _teamNameBoxes[i].Enabled = i < _humanCount;
        }

        int activeDiffSlot = _botCount >= 2 ? Math.Clamp(_activeBotSlot, 0, _botCount - 1) : 0;
        _activeBotSlot = activeDiffSlot;
        BotDifficulty activeDiff = _perBotDifficulties[activeDiffSlot];
        _botDiffButtons[0].IsSelected = activeDiff == BotDifficulty.Easy;
        _botDiffButtons[1].IsSelected = activeDiff == BotDifficulty.Medium;
        _botDiffButtons[2].IsSelected = activeDiff == BotDifficulty.Hard;
        for (int i = 0; i < 3; i++)
        {
            bool showSlot = _botCount >= 2 && i < _botCount;
            _botSlotButtons[i].Visible = showSlot;
            if (showSlot)
            {
                _botSlotButtons[i].Text = $"Bot {i + 1}: {_perBotDifficulties[i]}";
                _botSlotButtons[i].IsSelected = i == _activeBotSlot;
            }
        }

        int total = _humanCount + _botCount;
        _lblTotalRuleHint.Text = _humanCount == 1
            ? $"Total: {total} / 4 teams (1 Human team + {_botCount} AI Bot — min 1 Bot enforced)"
            : $"Total: {total} / 4 teams ({_humanCount} Human + {_botCount} AI Bot)";

        var bank = _controller.GetQuestionBank();
        var catNames = _selectedCategoryIds.Select(id => bank.GetCategory(id).CategoryName);
        _lblCategoriesPreview.Text = string.Join("  •  ", catNames);

        _btnContinue.Enabled = _controller.HasAnySavedSession();

        // Dong bo lai nut Mute va thanh am luong moi khi quay ve tu man hinh ban choi
        _sliderVolume.Value = _controller.Audio.VolumePercent;
        _lblVolumePct.Text = $"{_controller.Audio.VolumePercent}%";
        _btnMute.Text = _controller.Audio.IsMuted ? "UNMUTE" : "MUTE";
        _btnMute.IsSelected = _controller.Audio.IsMuted;

        _btnStart.Enabled = _hasRolledFirstTurn;
        if (_hasRolledFirstTurn && _startingTurnIndex >= 0 && _startingTurnIndex < total)
        {
            // Luon tinh lai ten hien thi tu thiet lap hien tai (ten doi / cap do bot) de tranh lech du lieu
            string rolledHostName = GetCurrentParticipantDisplayName(_startingTurnIndex);
            _btnPickHost.Text = $"FIRST TURN: {rolledHostName.ToUpperInvariant()} (RE-ROLL)";
            _btnPickHost.IsSelected = true;
            _btnStart.Text = "▶   START GAME";
            _btnStart.Font = AuroraTheme.CreateDisplayFont(20f);
        }
        else
        {
            _btnPickHost.Text = "ROLL DICE FOR FIRST TURN";
            _btnPickHost.IsSelected = false;
            _btnStart.Text = "ROLL DICE FIRST TO START";
            _btnStart.Font = AuroraTheme.CreateDisplayFont(15.5f);
        }
    }
}
