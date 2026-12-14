using System.Text.Json;
using System.Text.Json.Serialization;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.Data.Repositories;

// Lop nap thong so can bang tu tep data/balance_config.json (duong dan tuong doi, khong hard-code)
public sealed class JsonBalanceConfigLoader : IBalanceConfigLoader
{
    private readonly string _configPath;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonBalanceConfigLoader(string configPath)
    {
        if (string.IsNullOrWhiteSpace(configPath))
            throw new ArgumentException("Config path cannot be empty.", nameof(configPath));
        _configPath = configPath;
    }

    public BalanceSettings LoadBalanceSettings()
    {
        if (!File.Exists(_configPath))
            throw new InvalidGameConfigException($"Balance config file not found at relative path: {_configPath}");

        try
        {
            string json = File.ReadAllText(_configPath);
            var dto = JsonSerializer.Deserialize<BalanceConfigDto>(json, JsonOptions)
                ?? throw new InvalidGameConfigException("Balance config JSON deserialized to null.");

            var botAccuracies = new Dictionary<BotDifficulty, double>();
            if (dto.BotAccuracy != null)
            {
                foreach (var kvp in dto.BotAccuracy)
                {
                    if (Enum.TryParse<BotDifficulty>(kvp.Key, ignoreCase: true, out var diff))
                        botAccuracies[diff] = kvp.Value;
                }
            }

            var chaosCounts = ParseEffectCounts(dto.ChaosModeSpecialTileCounts);
            var classicCounts = ParseEffectCounts(dto.ClassicModeSpecialTileCounts);

            return new BalanceSettings(
                boardColumns: dto.BoardColumns,
                boardRows: dto.BoardRows,
                pointValues: dto.PointValues ?? new List<int> { 100, 200, 300, 400, 500 },
                deductOnWrongAnswer: dto.DeductOnWrongAnswer,
                minBonusOrPenalty: dto.MinBonusOrPenalty,
                maxBonusOrPenalty: dto.MaxBonusOrPenalty,
                reattemptScoreGapThreshold: dto.ReattemptScoreGapThreshold,
                maxSaveSlots: dto.MaxSaveSlots,
                maxHighScores: dto.MaxHighScores,
                bgmLoopDelaySeconds: dto.BgmLoopDelaySeconds,
                defaultAudioVolume: dto.DefaultAudioVolume,
                botAccuracies: botAccuracies,
                chaosSpecialTileCounts: chaosCounts,
                classicSpecialTileCounts: classicCounts);
        }
        catch (JeopardyException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new InvalidGameConfigException($"Failed to parse balance config '{_configPath}': {ex.Message}");
        }
    }

    private static Dictionary<TileEffectType, int> ParseEffectCounts(Dictionary<string, int>? raw)
    {
        var map = new Dictionary<TileEffectType, int>();
        if (raw == null) return map;

        foreach (var kvp in raw)
        {
            if (Enum.TryParse<TileEffectType>(kvp.Key, ignoreCase: true, out var effectType))
                map[effectType] = Math.Max(0, kvp.Value);
        }
        return map;
    }

    private sealed class BalanceConfigDto
    {
        public int BoardColumns { get; set; } = 5;
        public int BoardRows { get; set; } = 5;
        public List<int>? PointValues { get; set; }
        public bool DeductOnWrongAnswer { get; set; } = true;
        public int MinBonusOrPenalty { get; set; } = 100;
        public int MaxBonusOrPenalty { get; set; } = 300;
        public int ReattemptScoreGapThreshold { get; set; } = 200;
        public int MaxSaveSlots { get; set; } = 2;
        public int MaxHighScores { get; set; } = 3;
        public int BgmLoopDelaySeconds { get; set; } = 3;
        public int DefaultAudioVolume { get; set; } = 50;
        public Dictionary<string, double>? BotAccuracy { get; set; }
        public Dictionary<string, int>? ChaosModeSpecialTileCounts { get; set; }
        public Dictionary<string, int>? ClassicModeSpecialTileCounts { get; set; }
    }
}
