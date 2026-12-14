using System.Drawing;
using System.Windows.Forms;
using Jeopardy.App.Controls;
using Jeopardy.App.Theme;
using Jeopardy.Core.Entities;

namespace Jeopardy.App.Forms;

// Man hinh pop-up gioi thieu luat choi sau khi bam START GAME: 2 bang luat tach biet cho Classic Mode vs Chaos Mode
public sealed class FrmRulesOverview : Form
{
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x02000000;
            return cp;
        }
    }

    public FrmRulesOverview(GameConfig config, BalanceSettings balance)
    {
        if (config == null) throw new ArgumentNullException(nameof(config));
        if (balance == null) throw new ArgumentNullException(nameof(balance));

        bool isChaos = config.Mode == GameMode.Chaos;
        Text = $"How to Play — {config.Mode} Mode";
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(940, 640);
        ClientSize = new Size(980, 680);
        BackColor = AuroraTheme.CanvasDark;
        DoubleBuffered = true;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        AuroraTheme.AttachPopupFadeIn(this);

        var root = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(30, 18, 30, 20),
            BackColor = Color.Transparent
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 56f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 44f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62f));

        root.Controls.Add(
            AuroraTheme.CreateLabel(
                isChaos ? "HOW TO PLAY — CHAOS EDITION" : "HOW TO PLAY — CLASSIC EDITION",
                AuroraTheme.CreateDisplayFont(22f),
                isChaos ? AuroraTheme.GoldAccent : AuroraTheme.NeonGreen,
                ContentAlignment.MiddleCenter),
            0, 0);

        string timerText = config.TimerSeconds > 0 ? $"{config.TimerSeconds}s Timer" : "No Timer";
        root.Controls.Add(
            AuroraTheme.CreateLabel(
                $"{config.Mode.ToString().ToUpperInvariant()} MODE  •  {config.TotalParticipants} TEAMS  •  {timerText}  •  25 CLUES",
                AuroraTheme.CreateDisplayFont(10.5f),
                isChaos ? AuroraTheme.NeonGreen : AuroraTheme.AuroraCyan,
                ContentAlignment.MiddleCenter),
            0, 1);

        // === CORE RULES CARD (Khac nhau hoan toan giua Classic va Chaos) ===
        var rulesCard = new AuroraCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 8, 0, 10),
            Padding = new Padding(18, 12, 18, 12)
        };
        var rulesGrid = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = AuroraTheme.CardSurface
        };
        rulesGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        for (int r = 0; r < 5; r++)
            rulesGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 20f));

        (string Badge, string Text, Color BadgeColor)[] coreRules = isChaos
            ? new (string, string, Color)[]
            {
                ("1. FIRST TURN", "The Dice Roll winner picks the opening tile ($100 – $500). Teams and AI Bots then alternate turns.", AuroraTheme.NeonGreen),
                ("2. QUESTION FORM", "Read each clue and choose the right Jeopardy-style answer (\"What is...?\" / \"Who is...?\") before time expires.", AuroraTheme.AuroraCyan),
                ("3. CEILING SCORING", "Correct answers add points; wrong answers deduct clue points. Multipliers & halving always round UP via Math.Ceiling.", AuroraTheme.NeonGreen),
                ("4. REATTEMPT", $"Exclusive to Chaos! After 25 clues, if Top 1 vs Top 2 differ by ≤ {balance.ReattemptScoreGapThreshold} pts, a Tie-Breaker clue settles the match!", AuroraTheme.GoldAccent),
                ("5. SURVIVAL & WIN", "Highest score on the Podium wins — or claim instant victory as the last survivor if rivals fail a Death Question!", AuroraTheme.GoldAccent)
            }
            : new (string, string, Color)[]
            {
                ("1. FIRST TURN", "The Dice Roll winner chooses the very first $100 – $500 tile. Teams and AI Bots alternate cleanly.", AuroraTheme.NeonGreen),
                ("2. QUESTION FORM", "Read each clue and select the correct Jeopardy-style question answer (\"What is...?\" / \"Who is...?\") out of 4 options.", AuroraTheme.AuroraCyan),
                ("3. CLASSIC SCORING", "Answer right to earn the tile's value; miss or time out and lose the clue value (scores are integers and may go negative).", AuroraTheme.NeonGreen),
                ("4. PURE 25 CLUES", "No traps, no skip-turn penalties, no elimination, and no Reattempt round — the match ends right after all 25 tiles.", AuroraTheme.AuroraCyan),
                ("5. PODIUM VICTORY", "The team with the highest total score after the 25th clue claims 1st place on the Victory Podium!", AuroraTheme.GoldAccent)
            };

        for (int i = 0; i < coreRules.Length; i++)
        {
            var row = new AuroraTableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 2, 0, 2),
                BackColor = AuroraTheme.CardSurface
            };
            row.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 196f));
            row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            var badgeLabel = AuroraTheme.CreateLabel(
                coreRules[i].Badge,
                AuroraTheme.CreateDisplayFont(9.5f),
                coreRules[i].BadgeColor,
                ContentAlignment.MiddleLeft,
                backColor: AuroraTheme.CardSurface);
            var descLabel = AuroraTheme.CreateLabel(
                coreRules[i].Text,
                AuroraTheme.CreateBodyFont(9.7f, FontStyle.Regular),
                AuroraTheme.TextPrimary,
                ContentAlignment.MiddleLeft,
                backColor: AuroraTheme.CardSurface);

            row.Controls.Add(badgeLabel, 0, 0);
            row.Controls.Add(descLabel, 1, 0);
            rulesGrid.Controls.Add(row, 0, i);
        }
        rulesCard.Controls.Add(rulesGrid);
        root.Controls.Add(rulesCard, 0, 2);

        // === MODE-SPECIFIC CALLOUT CARD ===
        Color calloutBg = isChaos ? Color.FromArgb(26, 36, 28) : Color.FromArgb(20, 36, 31);
        Color calloutBorder = isChaos ? AuroraTheme.GoldAccent : AuroraTheme.NeonGreen;

        var modeCard = new AuroraCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, 10),
            Padding = new Padding(18, 12, 18, 12),
            FillColor = calloutBg,
            BorderColor = calloutBorder,
            BorderWidth = 2.0f
        };

        var modeGrid = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = isChaos ? 6 : 3,
            BackColor = calloutBg
        };
        modeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

        if (isChaos)
        {
            modeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
            for (int r = 0; r < 5; r++)
                modeGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 20f));

            modeGrid.Controls.Add(
                AuroraTheme.CreateLabel("CHAOS MODE — HIDDEN SPECIAL TILES ON THE BOARD", AuroraTheme.CreateDisplayFont(11.5f), AuroraTheme.GoldAccent, ContentAlignment.MiddleLeft, backColor: calloutBg),
                0, 0);

            (string Tag, string Desc, Color Color)[] chaosItems =
            {
                ("★ 2X DOUBLE SCORE", "Answer right to double your current score (or 2× clue value if ≤ 0).", AuroraTheme.NeonGreen),
                ("✂ 1/2 HALVE HAZARD", "Answer wrong and your score is halved (rounded UP with Ceiling).", AuroraTheme.GoldAccent),
                ("⊘ LOSE NEXT TURN", "Miss this clue and your team skips its next turn.", AuroraTheme.GoldAccent),
                ("⚡ MYSTERY ±300", $"Randomly adds or deducts {balance.MinBonusOrPenalty}–{balance.MaxBonusOrPenalty} pts depending on your answer.", AuroraTheme.AuroraCyan),
                ("☠ DEATH QUESTION", "Shows a Skull Warning! Correct = 2× pts, Wrong = ELIMINATED immediately!", AuroraTheme.DangerRed)
            };

            for (int i = 0; i < chaosItems.Length; i++)
            {
                var itemRow = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = calloutBg };
                itemRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
                itemRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 202f));
                itemRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

                itemRow.Controls.Add(AuroraTheme.CreateLabel(chaosItems[i].Tag, AuroraTheme.CreateDisplayFont(9f), chaosItems[i].Color, ContentAlignment.MiddleLeft, backColor: calloutBg), 0, 0);
                itemRow.Controls.Add(AuroraTheme.CreateLabel(chaosItems[i].Desc, AuroraTheme.CreateBodyFont(9.5f), AuroraTheme.TextPrimary, ContentAlignment.MiddleLeft, backColor: calloutBg), 1, 0);
                modeGrid.Controls.Add(itemRow, 0, i + 1);
            }
        }
        else
        {
            modeGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            modeGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
            modeGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

            modeGrid.Controls.Add(
                AuroraTheme.CreateLabel("CLASSIC MODE — HIDDEN BONUS FEATURE", AuroraTheme.CreateDisplayFont(12f), AuroraTheme.NeonGreen, ContentAlignment.MiddleLeft, backColor: calloutBg),
                0, 0);
            modeGrid.Controls.Add(
                AuroraTheme.CreateLabel("• Pure trivia skill across 5 categories × 5 point tiers ($100 to $500) — steady, fair, and strategic.", AuroraTheme.CreateBodyFont(10.3f, FontStyle.Bold), AuroraTheme.TextPrimary, ContentAlignment.MiddleLeft, backColor: calloutBg),
                0, 1);
            modeGrid.Controls.Add(
                AuroraTheme.CreateLabel("• ★ DOUBLE POINTS! 1 hidden Double Score tile awaits on the board for a classic Jeopardy comeback!", AuroraTheme.CreateBodyFont(10.3f, FontStyle.Bold), AuroraTheme.GoldAccent, ContentAlignment.MiddleLeft, backColor: calloutBg),
                0, 2);
        }

        modeCard.Controls.Add(modeGrid);
        root.Controls.Add(modeCard, 0, 3);

        // === FOOTER BUTTONS ===
        var footer = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 196f));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260f));

        var btnBack = new NeonButton
        {
            Text = "BACK TO SETUP",
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 4, 8, 4),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            Font = AuroraTheme.CreateDisplayFont(10.5f)
        };
        btnBack.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        var btnPlay = new NeonButton
        {
            Text = "▶   LET'S PLAY!",
            Dock = DockStyle.Fill,
            Margin = new Padding(8, 4, 0, 4),
            SurfaceBackColor = AuroraTheme.CanvasDark,
            SingleLineFit = true,
            IsPrimary = true,
            CornerRadius = 14,
            Font = AuroraTheme.CreateDisplayFont(14f)
        };
        btnPlay.Click += (_, _) => { DialogResult = DialogResult.OK; Close(); };

        footer.Controls.Add(btnBack, 0, 0);
        footer.Controls.Add(btnPlay, 2, 0);
        root.Controls.Add(footer, 0, 4);

        Controls.Add(root);

        KeyDown += (_, e) =>
        {
            if (e.KeyCode is Keys.Enter or Keys.Space)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                DialogResult = DialogResult.Cancel;
                Close();
            }
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        AuroraTheme.PaintAuroraBackground(e.Graphics, ClientRectangle);
    }
}
