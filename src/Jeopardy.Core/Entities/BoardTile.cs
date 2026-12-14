using Jeopardy.Core.Effects;
using Jeopardy.Core.Exceptions;

namespace Jeopardy.Core.Entities;

// Thuc the o diem tren bang 5x5, chua Question va chien luoc hieu ung ITileEffect (Association)
public sealed class BoardTile
{
    private readonly ITileEffect _effect;

    public int ColumnIndex { get; }
    public int RowIndex { get; }
    public int PointValue { get; }
    public Question Question { get; }
    public TileEffectType EffectType => _effect.EffectType;
    public ITileEffect Effect => _effect;
    public bool IsAnswered { get; private set; }
    public bool WasAnsweredIncorrectly { get; private set; }
    public string? AnsweredByTeamName { get; private set; }
    public int LastScoreDelta { get; private set; }

    public BoardTile(
        int columnIndex,
        int rowIndex,
        int pointValue,
        Question question,
        ITileEffect effect,
        bool isAnswered = false,
        bool wasAnsweredIncorrectly = false,
        string? answeredByTeamName = null,
        int lastScoreDelta = 0)
    {
        if (columnIndex < 0 || columnIndex >= 5)
            throw new ArgumentOutOfRangeException(nameof(columnIndex), "Column index must be in 0..4.");
        if (rowIndex < 0 || rowIndex >= 5)
            throw new ArgumentOutOfRangeException(nameof(rowIndex), "Row index must be in 0..4.");
        if (pointValue < 100 || pointValue > 500 || pointValue % 100 != 0)
            throw new ArgumentOutOfRangeException(nameof(pointValue), "Point value must be 100..500.");

        ColumnIndex = columnIndex;
        RowIndex = rowIndex;
        PointValue = pointValue;
        Question = question ?? throw new ArgumentNullException(nameof(question));
        _effect = effect ?? throw new ArgumentNullException(nameof(effect));
        IsAnswered = isAnswered;
        WasAnsweredIncorrectly = wasAnsweredIncorrectly;
        AnsweredByTeamName = answeredByTeamName;
        LastScoreDelta = lastScoreDelta;
    }

    // Kiem tra xem o nay co phai la Cau hoi Tu than hay khong
    public bool RequiresDeathWarning()
    {
        return _effect.EffectType == TileEffectType.DeathQuestion;
    }

    // Bao ve bat bien: khong duoc phep mo lai o da tra loi
    public void EnsureAvailable()
    {
        if (IsAnswered)
            throw new TileAlreadyAnsweredException($"Tile at column {ColumnIndex}, row {RowIndex} ({PointValue} pts) has already been answered.");
    }

    // Danh dau o da duoc tra loi va ghi nhan neu co nguoi tra loi sai (phuc vu vong Reattempt)
    public void MarkAnswered(bool wasCorrect)
    {
        EnsureAvailable();
        IsAnswered = true;
        WasAnsweredIncorrectly = !wasCorrect;
    }

    // Luu ten doi va bien dong diem de hien thi lich su tren o bang 5x5
    public void RecordClaimInfo(string teamName, int scoreDelta)
    {
        AnsweredByTeamName = teamName;
        LastScoreDelta = scoreDelta;
    }
}
