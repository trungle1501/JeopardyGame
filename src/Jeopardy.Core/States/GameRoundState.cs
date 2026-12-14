using Jeopardy.Core.Entities;
using Jeopardy.Core.Engine;
using Jeopardy.Core.Exceptions;

namespace Jeopardy.Core.States;

// Lop co so truu tuong cho State Pattern (GameRoundState) - chan moi chuyen trang thai bat hop le bang Guard
public abstract class GameRoundState
{
    public abstract RoundPhase Phase { get; }
    public abstract string StatusBanner { get; }

    public virtual void SelectTile(GameSession context, int columnIndex, int rowIndex)
    {
        throw new InvalidGameStateTransitionException(
            $"Action 'SelectTile' is forbidden in state '{Phase}'.");
    }

    public virtual void AcknowledgeDeathWarning(GameSession context)
    {
        throw new InvalidGameStateTransitionException(
            $"Action 'AcknowledgeDeathWarning' is forbidden in state '{Phase}'.");
    }

    public virtual TurnResolutionResult SubmitAnswer(GameSession context, int selectedOptionIndex, bool isTimedOut = false)
    {
        throw new InvalidGameStateTransitionException(
            $"Action 'SubmitAnswer' is forbidden in state '{Phase}'.");
    }

    // Cho phep ket thuc van choi an toan tu bat ky trang thai nao (End Game / nut X)
    public virtual void EndSessionEarly(GameSession context)
    {
        context.TransitionTo(new RoundFinishedState());
    }
}

// 1. Trang thai cho doi hien tai chon mot o diem tren bang 5x5
public sealed class SelectingTileState : GameRoundState
{
    public override RoundPhase Phase => RoundPhase.SelectingTile;
    public override string StatusBanner => "SELECT A CLUE TILE";

    public override void SelectTile(GameSession context, int columnIndex, int rowIndex)
    {
        BoardTile tile = context.GetTile(columnIndex, rowIndex);
        tile.EnsureAvailable(); // Bao ve bat bien: khong mo lai o da tra loi

        context.SetActiveTile(tile);
        context.NotifySoundRequested(SoundEffectType.TileSelect);

        // Neu la Cau hoi Tu than -> chuyen sang man canh bao dau lau DeathWarningState truoc
        if (tile.RequiresDeathWarning())
        {
            context.NotifySoundRequested(SoundEffectType.DeathAlarm);
            context.TransitionTo(new DeathWarningState());
            return;
        }

        context.TransitionTo(new AnsweringClueState());
    }
}

// 2. Trang thai canh bao Dau lau cho Cau hoi Tu than (Death Question)
public sealed class DeathWarningState : GameRoundState
{
    public override RoundPhase Phase => RoundPhase.DeathWarning;
    public override string StatusBanner => "WARNING: DEATH QUESTION!";

    public override void AcknowledgeDeathWarning(GameSession context)
    {
        if (context.ActiveTile == null)
            throw new InvalidGameStateTransitionException("No active Death Question tile found.");

        context.TransitionTo(new AnsweringClueState());
    }
}

// 3. Trang thai dang hien thi cau hoi 4 dap an kieu Quizizz va xu ly ket qua
public sealed class AnsweringClueState : GameRoundState
{
    public override RoundPhase Phase => RoundPhase.AnsweringClue;
    public override string StatusBanner => "ANSWER THE CLUE";

    public override TurnResolutionResult SubmitAnswer(GameSession context, int selectedOptionIndex, bool isTimedOut = false)
    {
        BoardTile tile = context.ActiveTile
            ?? throw new InvalidGameStateTransitionException("No active tile to answer.");

        if (!isTimedOut && (selectedOptionIndex < 0 || selectedOptionIndex > 3))
            throw new ArgumentOutOfRangeException(nameof(selectedOptionIndex), "Selected option must be 0..3 when not timed out.");

        return context.ResolveActiveTileAnswer(tile, selectedOptionIndex, isTimedOut);
    }
}

// 4. Trang thai cau hoi Reattempt (Tie-breaker) khi 2 doi cao nhat chenh nhau <= 200 diem
public sealed class ReattemptState : GameRoundState
{
    public override RoundPhase Phase => RoundPhase.Reattempt;
    public override string StatusBanner => "TIE-BREAKER REATTEMPT!";

    public override TurnResolutionResult SubmitAnswer(GameSession context, int selectedOptionIndex, bool isTimedOut = false)
    {
        Question reattemptQuestion = context.ActiveReattemptQuestion
            ?? throw new InvalidGameStateTransitionException("No active Reattempt question.");

        if (!isTimedOut && (selectedOptionIndex < 0 || selectedOptionIndex > 3))
            throw new ArgumentOutOfRangeException(nameof(selectedOptionIndex), "Selected option must be 0..3 when not timed out.");

        return context.ResolveReattemptAnswer(reattemptQuestion, selectedOptionIndex, isTimedOut);
    }
}

// 5. Trang thai ket thuc phien choi (hien thi Podium tong ket)
public sealed class RoundFinishedState : GameRoundState
{
    public override RoundPhase Phase => RoundPhase.Finished;
    public override string StatusBanner => "GAME FINISHED";

    public override void EndSessionEarly(GameSession context)
    {
        // Da o trang thai ket thuc, giu nguyen an toan (idempotent)
    }
}
