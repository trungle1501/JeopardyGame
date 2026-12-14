using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.Core.AI;

// Giao dien Strategy Pattern cho AI Bot tu chon o va tu tra loi (diem neo mo rong Live OCP)
public interface IBotDecisionStrategy
{
    BotDifficulty Difficulty { get; }
    double AccuracyRate { get; }
    string DisplayName { get; }

    // Thuat toan chon o cau hoi tiep theo tren bang 5x5
    BoardTile ChooseTile(
        BotTeam self,
        IReadOnlyList<CategoryColumn> columns,
        PlayerScoreboard scoreboard,
        IRandomProvider random);

    // Thuat toan quyet dinh dap an voi xac suat chuan theo muc do thong minh
    int ChooseAnswerIndex(Question question, IRandomProvider random);
}

// Lop co so truu tuong chua thuat toan quyet dinh dap an xac suat chuan (tranh trung lap code - DRY)
public abstract class BotDecisionStrategyBase : IBotDecisionStrategy
{
    public abstract BotDifficulty Difficulty { get; }
    public double AccuracyRate { get; }
    public abstract string DisplayName { get; }

    protected BotDecisionStrategyBase(double accuracyRate)
    {
        if (accuracyRate < 0.0 || accuracyRate > 1.0)
            throw new InvalidGameConfigException($"Bot accuracy rate must be in [0, 1], got {accuracyRate}.");
        AccuracyRate = accuracyRate;
    }

    public abstract BoardTile ChooseTile(
        BotTeam self,
        IReadOnlyList<CategoryColumn> columns,
        PlayerScoreboard scoreboard,
        IRandomProvider random);

    // Thuat toan tra loi xac suat chuan: roll U ~ Uniform(0,1); neu U < AccuracyRate -> chon dung, nguoc lai chon ngau nhien 1 trong 3 dap an sai
    public int ChooseAnswerIndex(Question question, IRandomProvider random)
    {
        if (question == null) throw new ArgumentNullException(nameof(question));
        if (random == null) throw new ArgumentNullException(nameof(random));

        double roll = random.NextDouble();
        if (roll < AccuracyRate)
            return question.CorrectOptionIndex;

        // Lay danh sach 3 dap an sai con lai va chon deu trong 3 dap an do
        var wrongIndices = new List<int>(3);
        for (int i = 0; i < question.Options.Count; i++)
        {
            if (i != question.CorrectOptionIndex)
                wrongIndices.Add(i);
        }

        int pick = random.NextInt(0, wrongIndices.Count);
        return wrongIndices[pick];
    }

    // Thu thap tat ca cac o chua duoc mo tren toan bo bang (O(C * R))
    protected static List<BoardTile> CollectAvailableTiles(IReadOnlyList<CategoryColumn> columns)
    {
        var available = new List<BoardTile>(25);
        for (int c = 0; c < columns.Count; c++)
        {
            var colTiles = columns[c].Tiles;
            for (int r = 0; r < colTiles.Count; r++)
            {
                if (!colTiles[r].IsAnswered)
                    available.Add(colTiles[r]);
            }
        }

        if (available.Count == 0)
            throw new InvalidGameStateTransitionException("No available tiles remain on the board for bot selection.");

        return available;
    }
}

// 1. Chien luoc AI De (60% dung): chon ngau nhien hoan toan tren cac o con lai
public sealed class EasyBotStrategy : BotDecisionStrategyBase
{
    public override BotDifficulty Difficulty => BotDifficulty.Easy;
    public override string DisplayName => "Easy Bot (60%)";

    public EasyBotStrategy(double accuracyRate = 0.60) : base(accuracyRate) { }

    public override BoardTile ChooseTile(
        BotTeam self,
        IReadOnlyList<CategoryColumn> columns,
        PlayerScoreboard scoreboard,
        IRandomProvider random)
    {
        var available = CollectAvailableTiles(columns);
        return available[random.NextInt(0, available.Count)];
    }
}

// 2. Chien luoc AI Trung binh (70% dung): uu tien cac o muc diem trung binh (200..400) truoc de can bang rui ro
public sealed class MediumBotStrategy : BotDecisionStrategyBase
{
    public override BotDifficulty Difficulty => BotDifficulty.Medium;
    public override string DisplayName => "Medium Bot (70%)";

    public MediumBotStrategy(double accuracyRate = 0.70) : base(accuracyRate) { }

    public override BoardTile ChooseTile(
        BotTeam self,
        IReadOnlyList<CategoryColumn> columns,
        PlayerScoreboard scoreboard,
        IRandomProvider random)
    {
        var available = CollectAvailableTiles(columns);
        var midTier = available.Where(t => t.PointValue is >= 200 and <= 400).ToList();
        var pool = midTier.Count > 0 ? midTier : available;
        return pool[random.NextInt(0, pool.Count)];
    }
}

// 3. Chien luoc AI Kho (90% dung): phan tich chenh lech diem so voi doi dan dau de chon chien thuat tan cong hay phong thu
public sealed class HardBotStrategy : BotDecisionStrategyBase
{
    public override BotDifficulty Difficulty => BotDifficulty.Hard;
    public override string DisplayName => "Hard Bot (90%)";

    public HardBotStrategy(double accuracyRate = 0.90) : base(accuracyRate) { }

    public override BoardTile ChooseTile(
        BotTeam self,
        IReadOnlyList<CategoryColumn> columns,
        PlayerScoreboard scoreboard,
        IRandomProvider random)
    {
        var available = CollectAvailableTiles(columns);
        Participant leader = scoreboard.GetLeader();
        int scoreGap = leader.Score - self.Score;

        // Neu dang bi dan truoc hoac bang diem: san cac o diem cao nhat (400-500) de vuot len
        if (scoreGap >= 0)
        {
            int maxPoints = available.Max(t => t.PointValue);
            var highTiles = available.Where(t => t.PointValue >= maxPoints - 100).ToList();
            return highTiles[random.NextInt(0, highTiles.Count)];
        }

        // Neu dang dan truoc kha xa (>300 diem): uu tien o 300-400 de khoa chien thang an toan
        var solidTiles = available.Where(t => t.PointValue is >= 300 and <= 400).ToList();
        var pool = solidTiles.Count > 0 ? solidTiles : available;
        return pool[random.NextInt(0, pool.Count)];
    }
}
