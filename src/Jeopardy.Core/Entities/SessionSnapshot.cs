namespace Jeopardy.Core.Entities;

// Anh chup trang thai toan bo phien choi (SessionSnapshot) dung de luu/khoi phuc 100% trang thai qua JSON
public sealed class SessionSnapshot
{
    public int SchemaVersion { get; init; } = 1;
    public DateTime SavedAtUtc { get; init; } = DateTime.UtcNow;
    public GameMode Mode { get; init; }
    public BotDifficulty BotDifficulty { get; init; }
    public int TimerSeconds { get; init; }
    public RoundPhase CurrentPhase { get; init; }
    public int CurrentTurnIndex { get; init; }
    public bool ReattemptTriggered { get; init; }
    public int? ActiveTileColumn { get; init; }
    public int? ActiveTileRow { get; init; }
    public string? ActiveReattemptQuestionId { get; init; }
    public int? ReattemptSecondContenderIndex { get; init; }
    public List<ParticipantSnapshot> Participants { get; init; } = new();
    public List<ColumnSnapshot> Columns { get; init; } = new();
    public List<string> AnsweredQuestionIds { get; init; } = new();
    public List<string> MissedQuestionIds { get; init; } = new();
}

public sealed class ParticipantSnapshot
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public bool IsBot { get; init; }
    public BotDifficulty? BotDifficulty { get; init; }
    public int Score { get; init; }
    public bool IsEliminated { get; init; }
    public bool IsSkipNextTurn { get; init; }
    public int CorrectAnswers { get; init; }
    public int WrongAnswers { get; init; }
}

public sealed class ColumnSnapshot
{
    public int ColumnIndex { get; init; }
    public string CategoryId { get; init; } = string.Empty;
    public string CategoryName { get; init; } = string.Empty;
    public List<TileSnapshot> Tiles { get; init; } = new();
}

public sealed class TileSnapshot
{
    public int RowIndex { get; init; }
    public int PointValue { get; init; }
    public string QuestionId { get; init; } = string.Empty;
    public TileEffectType EffectType { get; init; }
    public bool IsAnswered { get; init; }
    public bool WasAnsweredIncorrectly { get; init; }
    public string? AnsweredByTeamName { get; init; }
    public int LastScoreDelta { get; init; }
}
