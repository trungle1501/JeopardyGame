using Jeopardy.Core.Exceptions;

namespace Jeopardy.Core.Entities;

// Thuc the luu cau hinh mot phien choi va kiem tra bat bien so luong team/bot/chu de
public sealed class GameConfig
{
    public IReadOnlyList<string> HumanTeamNames { get; }
    public int BotCount { get; }
    public BotDifficulty BotDifficulty { get; }
    public IReadOnlyList<BotDifficulty> BotDifficulties { get; }
    public IReadOnlyList<string> SelectedCategoryIds { get; }
    public int TimerSeconds { get; } // 0 = Khong gioi han thoi gian
    public GameMode Mode { get; }
    public int StartingTurnIndex { get; }

    public int TotalParticipants => HumanTeamNames.Count + BotCount;

    public GameConfig(
        IReadOnlyList<string> humanTeamNames,
        int botCount,
        BotDifficulty botDifficulty,
        IReadOnlyList<string> selectedCategoryIds,
        int timerSeconds,
        GameMode mode,
        int startingTurnIndex = 0,
        IReadOnlyList<BotDifficulty>? botDifficulties = null)
    {
        if (humanTeamNames == null || humanTeamNames.Count < 1 || humanTeamNames.Count > 4)
            throw new InvalidGameConfigException("Number of human teams must be between 1 and 4.");

        if (botCount < 0 || botCount > 3)
            throw new InvalidGameConfigException("Number of bots must be between 0 and 3.");

        int total = humanTeamNames.Count + botCount;
        if (total < 2 || total > 4)
            throw new InvalidGameConfigException("Total teams (Human + Bot) must be between 2 and 4. Selecting 1 human team requires at least 1 bot.");

        if (selectedCategoryIds == null || selectedCategoryIds.Count != 5)
            throw new InvalidGameConfigException("Exactly 5 categories must be selected.");

        if (selectedCategoryIds.Distinct(StringComparer.OrdinalIgnoreCase).Count() != 5)
            throw new InvalidGameConfigException("Selected 5 categories must be distinct.");

        if (timerSeconds < 0 || timerSeconds > 300)
            throw new InvalidGameConfigException("Timer seconds must be between 0 (disabled) and 300.");

        if (startingTurnIndex < 0 || startingTurnIndex >= total)
            throw new InvalidGameConfigException($"StartingTurnIndex ({startingTurnIndex}) must be between 0 and {total - 1}.");

        BotDifficulty[] resolvedBotDiffs;
        if (botDifficulties == null)
        {
            resolvedBotDiffs = new BotDifficulty[botCount];
            Array.Fill(resolvedBotDiffs, botDifficulty);
        }
        else
        {
            if (botDifficulties.Count != botCount)
                throw new InvalidGameConfigException($"BotDifficulties count ({botDifficulties.Count}) must match BotCount ({botCount}).");
            resolvedBotDiffs = botDifficulties.ToArray();
        }

        var normalizedNames = new List<string>(humanTeamNames.Count);
        for (int i = 0; i < humanTeamNames.Count; i++)
        {
            string clean = string.IsNullOrWhiteSpace(humanTeamNames[i])
                ? $"Team {i + 1}"
                : humanTeamNames[i].Trim();
            normalizedNames.Add(clean);
        }

        HumanTeamNames = normalizedNames.AsReadOnly();
        BotCount = botCount;
        BotDifficulties = Array.AsReadOnly(resolvedBotDiffs);
        BotDifficulty = botCount > 0 ? resolvedBotDiffs[0] : botDifficulty;
        SelectedCategoryIds = selectedCategoryIds.ToArray();
        TimerSeconds = timerSeconds;
        Mode = mode;
        StartingTurnIndex = startingTurnIndex;
    }
}
