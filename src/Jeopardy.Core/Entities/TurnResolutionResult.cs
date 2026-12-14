namespace Jeopardy.Core.Entities;

// Doi tuong gia tri (Value Object) mo ta ket qua xu ly mot luot tra loi de truyen qua Observer cho View
public sealed class TurnResolutionResult
{
    public string TeamId { get; }
    public string TeamName { get; }
    public bool IsBotTurn { get; }
    public string QuestionId { get; }
    public int SelectedOptionIndex { get; } // -1 neu het gio
    public int CorrectOptionIndex { get; }
    public bool IsCorrect { get; }
    public bool IsTimedOut { get; }
    public TileEffectType AppliedEffect { get; }
    public int ScoreBefore { get; }
    public int ScoreAfter { get; }
    public int ScoreDelta => ScoreAfter - ScoreBefore;
    public bool TeamEliminated { get; }
    public bool TeamLostNextTurn { get; }
    public bool WasReattemptQuestion { get; }
    public string EffectHeadline { get; }
    public string SummaryMessage { get; }
    public IReadOnlyList<string> SkippedTeamsOnAdvance { get; }

    public TurnResolutionResult(
        string teamId,
        string teamName,
        bool isBotTurn,
        string questionId,
        int selectedOptionIndex,
        int correctOptionIndex,
        bool isCorrect,
        bool isTimedOut,
        TileEffectType appliedEffect,
        int scoreBefore,
        int scoreAfter,
        bool teamEliminated,
        bool teamLostNextTurn,
        bool wasReattemptQuestion,
        string effectHeadline,
        string summaryMessage,
        IReadOnlyList<string>? skippedTeamsOnAdvance = null)
    {
        TeamId = teamId;
        TeamName = teamName;
        IsBotTurn = isBotTurn;
        QuestionId = questionId;
        SelectedOptionIndex = selectedOptionIndex;
        CorrectOptionIndex = correctOptionIndex;
        IsCorrect = isCorrect;
        IsTimedOut = isTimedOut;
        AppliedEffect = appliedEffect;
        ScoreBefore = scoreBefore;
        ScoreAfter = scoreAfter;
        TeamEliminated = teamEliminated;
        TeamLostNextTurn = teamLostNextTurn;
        WasReattemptQuestion = wasReattemptQuestion;
        EffectHeadline = effectHeadline;
        SummaryMessage = summaryMessage;
        SkippedTeamsOnAdvance = skippedTeamsOnAdvance ?? Array.Empty<string>();
    }
}

// Thong tin tom tat cua mot slot luu phien choi hien thi trong Settings / Continue
public sealed class SavedSessionSlotInfo
{
    public int SlotIndex { get; }
    public bool IsOccupied { get; }
    public DateTime? SavedAtUtc { get; }
    public string SummaryText { get; }
    public int RemainingTiles { get; }

    public SavedSessionSlotInfo(int slotIndex, bool isOccupied, DateTime? savedAtUtc, string summaryText, int remainingTiles)
    {
        SlotIndex = slotIndex;
        IsOccupied = isOccupied;
        SavedAtUtc = savedAtUtc;
        SummaryText = summaryText;
        RemainingTiles = remainingTiles;
    }
}

// Ban ghi diem cao cua doi chien thang (luu Top 3, cho phep trung diem)
public sealed class HighScoreRecord
{
    public string WinnerName { get; }
    public int Score { get; }
    public GameMode Mode { get; }
    public DateTime AchievedAtUtc { get; }

    public HighScoreRecord(string winnerName, int score, GameMode mode, DateTime achievedAtUtc)
    {
        WinnerName = string.IsNullOrWhiteSpace(winnerName) ? "Unknown Team" : winnerName.Trim();
        Score = score;
        Mode = mode;
        AchievedAtUtc = achievedAtUtc;
    }
}
