using System.Drawing;
using System.Windows.Forms;
using Jeopardy.App.Controls;
using Jeopardy.App.Theme;
using Jeopardy.Core.Entities;

namespace Jeopardy.App.Forms;

// Man hinh tong ket Podium phong cach Kahoot sau khi het tro choi (dung AuroraTableLayoutPanel chong giat)
public sealed class FrmPodiumSummary : Form
{
    private readonly PodiumStageControl _podiumStage;

    public bool PlayAgainRequested { get; private set; }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= 0x02000000;
            return cp;
        }
    }

    public FrmPodiumSummary(IReadOnlyList<Participant> rankedStandings, IReadOnlyList<HighScoreRecord> topHighScores)
    {
        Text = "Jeopardy — Victory Podium";
        FormBorderStyle = FormBorderStyle.Sizable;
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(940, 640);
        ClientSize = new Size(1020, 680);
        BackColor = AuroraTheme.CanvasDark;
        DoubleBuffered = true;
        AutoScaleMode = AutoScaleMode.Dpi;
        AuroraTheme.AttachPopupFadeIn(this);

        var root = new AuroraTableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(26, 16, 26, 20),
            BackColor = Color.Transparent
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 60f));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 40f));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58f));

        root.Controls.Add(
            AuroraTheme.CreateLabel("VICTORY PODIUM!", AuroraTheme.CreateDisplayFont(25f), AuroraTheme.NeonGreen, ContentAlignment.MiddleCenter),
            0, 0);

        Participant champion = rankedStandings[0];
        root.Controls.Add(
            AuroraTheme.CreateLabel($"CHAMPION: {champion.Name.ToUpperInvariant()}  •  {champion.Score:N0} PTS", AuroraTheme.CreateBodyFont(12.5f, FontStyle.Bold), AuroraTheme.GoldAccent, ContentAlignment.MiddleCenter),
            0, 1);

        var podiumCard = new AuroraCardPanel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 6, 0, 10),
            Padding = new Padding(10),
            CornerRadius = 16
        };
        _podiumStage = new PodiumStageControl { Dock = DockStyle.Fill };
        podiumCard.Controls.Add(_podiumStage);
        root.Controls.Add(podiumCard, 0, 2);

        var infoRow = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        infoRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        infoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
        infoRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));

        var summaryCard = new AuroraCardPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 8), Padding = new Padding(16, 10, 16, 10) };
        var summaryGrid = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = AuroraTheme.CardSurface };
        summaryGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        summaryGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        for (int r = 0; r < 4; r++) summaryGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 25f));
        summaryGrid.Controls.Add(AuroraTheme.CreateLabel("FINAL STANDINGS", AuroraTheme.CreateDisplayFont(10.5f), AuroraTheme.NeonGreen, backColor: AuroraTheme.CardSurface), 0, 0);

        for (int i = 0; i < rankedStandings.Count && i < 4; i++)
        {
            var p = rankedStandings[i];
            string status = p.IsEliminated ? " [ELIMINATED]" : string.Empty;
            summaryGrid.Controls.Add(AuroraTheme.CreateLabel(
                $"#{i + 1}  {p.Name}{status}   —   {p.Score:N0} pts   (✓ {p.CorrectAnswers} | ✗ {p.WrongAnswers})",
                AuroraTheme.CreateBodyFont(10f, i == 0 ? FontStyle.Bold : FontStyle.Regular),
                p.IsEliminated ? AuroraTheme.DangerRed : (i == 0 ? AuroraTheme.GoldAccent : AuroraTheme.TextPrimary),
                backColor: AuroraTheme.CardSurface), 0, i + 1);
        }
        summaryCard.Controls.Add(summaryGrid);
        infoRow.Controls.Add(summaryCard, 0, 0);

        var highCard = new AuroraCardPanel { Dock = DockStyle.Fill, Margin = new Padding(8, 0, 0, 8), Padding = new Padding(16, 10, 16, 10) };
        var highGrid = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = AuroraTheme.CardSurface };
        highGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        highGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        for (int r = 0; r < 3; r++) highGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.33f));
        highGrid.Controls.Add(AuroraTheme.CreateLabel("TOP 3 ALL-TIME SCORES", AuroraTheme.CreateDisplayFont(10.5f), AuroraTheme.GoldAccent, backColor: AuroraTheme.CardSurface), 0, 0);

        for (int i = 0; i < topHighScores.Count && i < 3; i++)
        {
            var hs = topHighScores[i];
            highGrid.Controls.Add(AuroraTheme.CreateLabel(
                $"#{i + 1}  {hs.WinnerName}  —  {hs.Score:N0} pts",
                AuroraTheme.CreateBodyFont(10f, i == 0 ? FontStyle.Bold : FontStyle.Regular),
                i == 0 ? AuroraTheme.GoldAccent : AuroraTheme.TextPrimary,
                backColor: AuroraTheme.CardSurface), 0, i + 1);
        }
        highCard.Controls.Add(highGrid);
        infoRow.Controls.Add(highCard, 1, 0);
        root.Controls.Add(infoRow, 0, 3);

        var footer = new AuroraTableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, BackColor = Color.Transparent };
        footer.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 236f));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 236f));

        var btnMenu = new NeonButton { Text = "BACK TO START", Dock = DockStyle.Fill, Margin = new Padding(6, 4, 6, 4), SurfaceBackColor = AuroraTheme.CanvasDark, SingleLineFit = true, Font = AuroraTheme.CreateDisplayFont(11f) };
        btnMenu.Click += (_, _) => { PlayAgainRequested = false; DialogResult = DialogResult.Cancel; Close(); };

        var btnReplay = new NeonButton { Text = "PLAY AGAIN", Dock = DockStyle.Fill, Margin = new Padding(6, 4, 0, 4), SurfaceBackColor = AuroraTheme.CanvasDark, SingleLineFit = true, IsPrimary = true, Font = AuroraTheme.CreateDisplayFont(11.5f) };
        btnReplay.Click += (_, _) => { PlayAgainRequested = true; DialogResult = DialogResult.OK; Close(); };

        footer.Controls.Add(btnMenu, 1, 0);
        footer.Controls.Add(btnReplay, 2, 0);
        root.Controls.Add(footer, 0, 4);

        Controls.Add(root);
        Shown += (_, _) => _podiumStage.SetStandingsAndAnimate(rankedStandings);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        AuroraTheme.PaintAuroraBackground(e.Graphics, ClientRectangle);
    }
}
