using Jeopardy.Core.Exceptions;

namespace Jeopardy.Core.Entities;

// Thuc the luu tru thong so can bang game duoc nap tu tep balance_config.json ben ngoai
public sealed class BalanceSettings
{
    public int BoardColumns { get; }
    public int BoardRows { get; }
    public IReadOnlyList<int> PointValues { get; }
    public bool DeductOnWrongAnswer { get; }
    public int MinBonusOrPenalty { get; }
    public int MaxBonusOrPenalty { get; }
    public int ReattemptScoreGapThreshold { get; }
    public int MaxSaveSlots { get; }
    public int MaxHighScores { get; }
    public int BgmLoopDelaySeconds { get; }
    public int DefaultAudioVolume { get; }
    public IReadOnlyDictionary<BotDifficulty, double> BotAccuracies { get; }
    public IReadOnlyDictionary<TileEffectType, int> ChaosSpecialTileCounts { get; }
    public IReadOnlyDictionary<TileEffectType, int> ClassicSpecialTileCounts { get; }

    public BalanceSettings(
        int boardColumns,
        int boardRows,
        IReadOnlyList<int> pointValues,
        bool deductOnWrongAnswer,
        int minBonusOrPenalty,
        int maxBonusOrPenalty,
        int reattemptScoreGapThreshold,
        int maxSaveSlots,
        int maxHighScores,
        int bgmLoopDelaySeconds,
        int defaultAudioVolume,
        IReadOnlyDictionary<BotDifficulty, double> botAccuracies,
        IReadOnlyDictionary<TileEffectType, int> chaosSpecialTileCounts,
        IReadOnlyDictionary<TileEffectType, int> classicSpecialTileCounts)
    {
        if (boardColumns != 5 || boardRows != 5)
            throw new InvalidGameConfigException("Jeopardy board must be 5 columns x 5 rows.");
        if (pointValues == null || pointValues.Count != 5)
            throw new InvalidGameConfigException("Point values must contain exactly 5 tiers (100..500).");
        if (pointValues.Any(p => p < 100 || p > 500 || p % 100 != 0))
            throw new InvalidGameConfigException("Each point tier must be a multiple of 100 within [100..500].");
        if (maxBonusOrPenalty <= 0 || maxBonusOrPenalty > 300 || minBonusOrPenalty <= 0 || minBonusOrPenalty > maxBonusOrPenalty)
            throw new InvalidGameConfigException("Bonus/Penalty bounds must satisfy 0 < min <= max <= 300.");
        if (reattemptScoreGapThreshold < 0)
            throw new InvalidGameConfigException("Reattempt threshold cannot be negative.");
        if (maxSaveSlots < 1 || maxHighScores < 1)
            throw new InvalidGameConfigException("Save slots and high score limits must be positive.");

        BoardColumns = boardColumns;
        BoardRows = boardRows;
        PointValues = pointValues.ToArray();
        DeductOnWrongAnswer = deductOnWrongAnswer;
        MinBonusOrPenalty = minBonusOrPenalty;
        MaxBonusOrPenalty = maxBonusOrPenalty;
        ReattemptScoreGapThreshold = reattemptScoreGapThreshold;
        MaxSaveSlots = maxSaveSlots;
        MaxHighScores = maxHighScores;
        BgmLoopDelaySeconds = Math.Max(0, bgmLoopDelaySeconds);
        DefaultAudioVolume = Math.Clamp(defaultAudioVolume, 0, 100);
        BotAccuracies = new Dictionary<BotDifficulty, double>(botAccuracies);
        ChaosSpecialTileCounts = new Dictionary<TileEffectType, int>(chaosSpecialTileCounts);
        ClassicSpecialTileCounts = new Dictionary<TileEffectType, int>(classicSpecialTileCounts);
    }

    // Lay xac suat tra loi dung cua bot theo muc do kho
    public double GetBotAccuracy(BotDifficulty difficulty)
    {
        if (BotAccuracies.TryGetValue(difficulty, out double rate))
            return Math.Clamp(rate, 0.0, 1.0);

        return difficulty switch
        {
            BotDifficulty.Easy => 0.60,
            BotDifficulty.Medium => 0.70,
            BotDifficulty.Hard => 0.90,
            _ => 0.70
        };
    }

    // Lay cau hinh so luong o dac biet theo che do choi
    public IReadOnlyDictionary<TileEffectType, int> GetSpecialTileCounts(GameMode mode)
    {
        return mode == GameMode.Chaos ? ChaosSpecialTileCounts : ClassicSpecialTileCounts;
    }

    // Tao cau hinh mac dinh an toan khi dung trong Unit Test hoac fallback
    public static BalanceSettings CreateDefault()
    {
        return new BalanceSettings(
            boardColumns: 5,
            boardRows: 5,
            pointValues: new[] { 100, 200, 300, 400, 500 },
            deductOnWrongAnswer: true,
            minBonusOrPenalty: 100,
            maxBonusOrPenalty: 300,
            reattemptScoreGapThreshold: 200,
            maxSaveSlots: 2,
            maxHighScores: 3,
            bgmLoopDelaySeconds: 3,
            defaultAudioVolume: 50,
            botAccuracies: new Dictionary<BotDifficulty, double>
            {
                [BotDifficulty.Easy] = 0.60,
                [BotDifficulty.Medium] = 0.70,
                [BotDifficulty.Hard] = 0.90
            },
            chaosSpecialTileCounts: new Dictionary<TileEffectType, int>
            {
                [TileEffectType.DoubleScore] = 2,
                [TileEffectType.HalveScore] = 2,
                [TileEffectType.LoseTurn] = 2,
                [TileEffectType.BonusOrPenalty] = 3,
                [TileEffectType.DeathQuestion] = 1
            },
            classicSpecialTileCounts: new Dictionary<TileEffectType, int>
            {
                [TileEffectType.DoubleScore] = 1
            });
    }
}
