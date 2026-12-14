using Jeopardy.Core.Effects;
using Jeopardy.Core.Exceptions;

namespace Jeopardy.Core.Entities;

// Thuc the cot chu de tren bang Jeopardy, so huu chat che (Composition) 5 BoardTile tu 100 den 500 diem
public sealed class CategoryColumn
{
    private readonly List<BoardTile> _tiles;

    public int ColumnIndex { get; }
    public string CategoryId { get; }
    public string CategoryName { get; }
    public IReadOnlyList<BoardTile> Tiles => _tiles.AsReadOnly();
    public int RemainingTileCount => _tiles.Count(t => !t.IsAnswered);
    public bool HasAvailableTiles => _tiles.Any(t => !t.IsAnswered);

    // Khoi tao Composition: CategoryColumn tu tao 5 BoardTile noi bo tu danh sach cau hoi & hieu ung
    public CategoryColumn(
        int columnIndex,
        string categoryId,
        string categoryName,
        IReadOnlyList<Question> orderedQuestions,
        IReadOnlyList<ITileEffect> orderedEffects,
        IReadOnlyList<int> pointValues,
        IReadOnlyList<bool>? answeredFlags = null,
        IReadOnlyList<bool>? missedFlags = null,
        IReadOnlyList<string?>? answeredByNames = null,
        IReadOnlyList<int>? lastDeltas = null)
    {
        if (columnIndex < 0 || columnIndex >= 5)
            throw new ArgumentOutOfRangeException(nameof(columnIndex), "Column index must be in 0..4.");
        if (string.IsNullOrWhiteSpace(categoryId))
            throw new InvalidQuestionBankException("CategoryColumn requires a valid categoryId.");
        if (orderedQuestions == null || orderedQuestions.Count != 5)
            throw new InvalidQuestionBankException($"Category '{categoryName}' must have exactly 5 questions to form a column.");
        if (orderedEffects == null || orderedEffects.Count != 5)
            throw new InvalidGameConfigException("CategoryColumn requires exactly 5 tile effects.");
        if (pointValues == null || pointValues.Count != 5)
            throw new InvalidGameConfigException("CategoryColumn requires exactly 5 point tiers.");

        ColumnIndex = columnIndex;
        CategoryId = categoryId.Trim();
        CategoryName = string.IsNullOrWhiteSpace(categoryName) ? categoryId.Trim() : categoryName.Trim();

        _tiles = new List<BoardTile>(5);
        for (int row = 0; row < 5; row++)
        {
            int pts = pointValues[row];
            Question normalizedQuestion = orderedQuestions[row].WithPointValue(pts);
            bool isAns = answeredFlags != null && row < answeredFlags.Count && answeredFlags[row];
            bool wasMissed = missedFlags != null && row < missedFlags.Count && missedFlags[row];
            string? byTeam = answeredByNames != null && row < answeredByNames.Count ? answeredByNames[row] : null;
            int delta = lastDeltas != null && row < lastDeltas.Count ? lastDeltas[row] : 0;
            _tiles.Add(new BoardTile(columnIndex, row, pts, normalizedQuestion, orderedEffects[row], isAns, wasMissed, byTeam, delta));
        }
    }

    // Truy cap an toan mot o theo chi so hang (0..4)
    public BoardTile GetTile(int rowIndex)
    {
        if (rowIndex < 0 || rowIndex >= _tiles.Count)
            throw new ArgumentOutOfRangeException(nameof(rowIndex), "Row index must be in 0..4.");
        return _tiles[rowIndex];
    }

    // Lay danh sach cac o chua duoc mo trong cot
    public IReadOnlyList<BoardTile> GetAvailableTiles()
    {
        return _tiles.Where(t => !t.IsAnswered).ToList().AsReadOnly();
    }
}
