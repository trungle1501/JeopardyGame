using Jeopardy.Core.Engine;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.Core.Effects;

// Ket qua noi bo cua mot hieu ung o sau khi ap dung len doi choi
public sealed class TileEffectOutcome
{
    public string Headline { get; }
    public string Description { get; }
    public bool TeamEliminated { get; }
    public bool TeamLostNextTurn { get; }

    public TileEffectOutcome(string headline, string description, bool teamEliminated = false, bool teamLostNextTurn = false)
    {
        Headline = headline;
        Description = description;
        TeamEliminated = teamEliminated;
        TeamLostNextTurn = teamLostNextTurn;
    }
}

// Giao dien Strategy Pattern cho hieu ung cua tung o diem (diem neo mo rong Live OCP)
public interface ITileEffect
{
    TileEffectType EffectType { get; }
    string DisplayName { get; }
    string BadgeLabel { get; }

    // Ap dung luat tinh diem / trang thai cho doi choi sau khi tra loi
    TileEffectOutcome Apply(
        Participant team,
        int basePointValue,
        bool isCorrect,
        BalanceSettings balance,
        IRandomProvider random);
}

// 1. Hieu ung o tieu chuan: dung cong diem, sai tru diem (hoac 0 theo balance_config.json)
public sealed class StandardScoreEffect : ITileEffect
{
    public TileEffectType EffectType => TileEffectType.Standard;
    public string DisplayName => "Standard Clue";
    public string BadgeLabel => "STANDARD";

    public TileEffectOutcome Apply(Participant team, int basePointValue, bool isCorrect, BalanceSettings balance, IRandomProvider random)
    {
        if (isCorrect)
        {
            team.ApplyScoreDelta(basePointValue);
            return new TileEffectOutcome("CORRECT!", $"{team.Name} earned +{basePointValue} pts.");
        }

        if (balance.DeductOnWrongAnswer)
        {
            team.ApplyScoreDelta(-basePointValue);
            return new TileEffectOutcome("WRONG ANSWER", $"{team.Name} lost -{basePointValue} pts.");
        }

        return new TileEffectOutcome("WRONG ANSWER", $"{team.Name} gained 0 pts.");
    }
}

// 2. Hieu ung nhan doi diem (Double Score) dung Math.Ceiling
public sealed class DoubleScoreEffect : ITileEffect
{
    public TileEffectType EffectType => TileEffectType.DoubleScore;
    public string DisplayName => "Double Score";
    public string BadgeLabel => "2X SCORE";

    public TileEffectOutcome Apply(Participant team, int basePointValue, bool isCorrect, BalanceSettings balance, IRandomProvider random)
    {
        if (isCorrect)
        {
            if (team.Score > 0)
            {
                int diff = team.MultiplyScoreCeiling(2m);
                return new TileEffectOutcome("DOUBLE SCORE!", $"{team.Name} doubled their score (+{diff} pts)!");
            }

            int doubledClue = ScoreCalculator.MultiplyCeiling(basePointValue, 2m);
            team.ApplyScoreDelta(doubledClue);
            return new TileEffectOutcome("DOUBLE REWARD!", $"{team.Name} earned double clue value (+{doubledClue} pts)!");
        }

        if (balance.DeductOnWrongAnswer)
        {
            team.ApplyScoreDelta(-basePointValue);
            return new TileEffectOutcome("MISSED DOUBLE!", $"{team.Name} missed the Double Score tile (-{basePointValue} pts).");
        }

        return new TileEffectOutcome("MISSED DOUBLE!", $"{team.Name} missed the Double Score tile.");
    }
}

// 3. Hieu ung chia doi diem (Halve Score) dung lam tron len Math.Ceiling (KHONG dung Floor)
public sealed class HalveScoreEffect : ITileEffect
{
    public TileEffectType EffectType => TileEffectType.HalveScore;
    public string DisplayName => "Halve Score Hazard";
    public string BadgeLabel => "1/2 RISK";

    public TileEffectOutcome Apply(Participant team, int basePointValue, bool isCorrect, BalanceSettings balance, IRandomProvider random)
    {
        if (isCorrect)
        {
            team.ApplyScoreDelta(basePointValue);
            return new TileEffectOutcome("HAZARD DODGED!", $"{team.Name} answered right (+{basePointValue} pts) and avoided score halving!");
        }

        if (team.Score != 0)
        {
            int before = team.Score;
            team.DivideScoreCeiling(2m);
            return new TileEffectOutcome("SCORE HALVED!", $"{team.Name}'s score was halved (Ceiling): {before} -> {team.Score} pts!");
        }

        int halfPenalty = ScoreCalculator.DivideCeiling(basePointValue, 2m);
        team.ApplyScoreDelta(-halfPenalty);
        return new TileEffectOutcome("HALVE PENALTY!", $"{team.Name} lost -{halfPenalty} pts.");
    }
}

// 4. Hieu ung mat luot (Lose Turn): tra loi sai se bi mat luot ke tiep
public sealed class LoseTurnEffect : ITileEffect
{
    public TileEffectType EffectType => TileEffectType.LoseTurn;
    public string DisplayName => "Lose Turn Trap";
    public string BadgeLabel => "LOSE TURN";

    public TileEffectOutcome Apply(Participant team, int basePointValue, bool isCorrect, BalanceSettings balance, IRandomProvider random)
    {
        if (isCorrect)
        {
            team.ApplyScoreDelta(basePointValue);
            return new TileEffectOutcome("TRAP AVOIDED!", $"{team.Name} earned +{basePointValue} pts and kept their next turn!");
        }

        int halfClueLoss = ScoreCalculator.DivideCeiling(basePointValue, 2m);
        if (balance.DeductOnWrongAnswer)
        {
            team.ApplyScoreDelta(-halfClueLoss);
        }
        team.MarkSkipNextTurn();
        return new TileEffectOutcome(
            "LOSE NEXT TURN!",
            $"{team.Name} missed the trap (-{(balance.DeductOnWrongAnswer ? halfClueLoss : 0)} pts) and will skip their next turn!",
            teamLostNextTurn: true);
    }
}

// 5. Hieu ung cong diem / tru diem ngau nhien gioi han toi da +-300 diem
public sealed class BonusOrPenaltyEffect : ITileEffect
{
    public TileEffectType EffectType => TileEffectType.BonusOrPenalty;
    public string DisplayName => "Mystery Bonus / Penalty";
    public string BadgeLabel => "+/- 300";

    public TileEffectOutcome Apply(Participant team, int basePointValue, bool isCorrect, BalanceSettings balance, IRandomProvider random)
    {
        int rawMagnitude = random.NextInt(balance.MinBonusOrPenalty, balance.MaxBonusOrPenalty + 1);
        int boundedMagnitude = Math.Abs(ScoreCalculator.ClampBonusOrPenalty(rawMagnitude, balance.MaxBonusOrPenalty));

        if (isCorrect)
        {
            int totalGain = basePointValue + boundedMagnitude;
            team.ApplyScoreDelta(totalGain);
            return new TileEffectOutcome(
                $"MYSTERY BONUS +{boundedMagnitude}!",
                $"{team.Name} earned +{basePointValue} clue pts and +{boundedMagnitude} bonus pts!");
        }

        team.ApplyScoreDelta(-boundedMagnitude);
        return new TileEffectOutcome(
            $"MYSTERY PENALTY -{boundedMagnitude}!",
            $"{team.Name} answered wrongly and took a -{boundedMagnitude} pts penalty!");
    }
}

// 6. Hieu ung Cau hoi Tu than (Death Question): sai bi loai ngay lap tuc khoi tro choi
public sealed class DeathQuestionEffect : ITileEffect
{
    public TileEffectType EffectType => TileEffectType.DeathQuestion;
    public string DisplayName => "Death Question";
    public string BadgeLabel => "DEATH";

    public TileEffectOutcome Apply(Participant team, int basePointValue, bool isCorrect, BalanceSettings balance, IRandomProvider random)
    {
        if (isCorrect)
        {
            int survivalBonus = ScoreCalculator.MultiplyCeiling(basePointValue, 2m);
            team.ApplyScoreDelta(survivalBonus);
            return new TileEffectOutcome(
                "SURVIVED DEATH QUESTION!",
                $"{team.Name} conquered the Death Question and won +{survivalBonus} pts!");
        }

        team.Eliminate();
        return new TileEffectOutcome(
            "TEAM ELIMINATED!",
            $"{team.Name} failed the Death Question and is ELIMINATED from the game!",
            teamEliminated: true);
    }
}
