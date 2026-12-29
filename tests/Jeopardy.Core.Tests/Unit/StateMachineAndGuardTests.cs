using Jeopardy.Core.AI;
using Jeopardy.Core.Effects;
using Jeopardy.Core.Engine;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jeopardy.Core.Tests.Unit;

// Tang 1B: Ma tran kiem thu chuyen trang thai va State Guard cho toan bo 5 lop con GameRoundState
[TestClass]
public sealed class StateMachineAndGuardTests
{
    [TestMethod]
    public void SM01_SelectingTileState_ForbidsAcknowledgeAndSubmit()
    {
        GameSession session = CreateSession(deathTiles: 0);
        Assert.AreEqual(RoundPhase.SelectingTile, session.CurrentPhase);
        Assert.ThrowsException<InvalidGameStateTransitionException>(() => session.AcknowledgeDeathWarning());
        Assert.ThrowsException<InvalidGameStateTransitionException>(() => session.SubmitAnswer(0));
    }

    [TestMethod]
    public void SM02_DeathWarningState_ForbidsSelectTileAndSubmitBeforeAck()
    {
        GameSession session = CreateSession(deathTiles: 25);
        session.SelectTile(0, 0);

        Assert.AreEqual(RoundPhase.DeathWarning, session.CurrentPhase);
        Assert.ThrowsException<InvalidGameStateTransitionException>(() => session.SelectTile(0, 1));
        Assert.ThrowsException<InvalidGameStateTransitionException>(() => session.SubmitAnswer(1));
    }

    [TestMethod]
    public void SM03_AnsweringClueState_ForbidsSelectTileAckAndOutOfRangeOption()
    {
        GameSession session = CreateSession(deathTiles: 0);
        session.SelectTile(0, 0);

        Assert.AreEqual(RoundPhase.AnsweringClue, session.CurrentPhase);
        Assert.ThrowsException<InvalidGameStateTransitionException>(() => session.SelectTile(0, 1));
        Assert.ThrowsException<InvalidGameStateTransitionException>(() => session.AcknowledgeDeathWarning());
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SubmitAnswer(4, isTimedOut: false));
        Assert.ThrowsException<ArgumentOutOfRangeException>(() => session.SubmitAnswer(-1, isTimedOut: false));
    }

    [TestMethod]
    public void SM04_AnsweringClueState_AllowsTimeoutWithNegativeOptionIndex()
    {
        GameSession session = CreateSession(deathTiles: 0);
        session.SelectTile(0, 0);
        TurnResolutionResult res = session.SubmitAnswer(-1, isTimedOut: true);

        Assert.IsFalse(res.IsCorrect);
        Assert.IsTrue(res.IsTimedOut);
        Assert.AreEqual(RoundPhase.SelectingTile, session.CurrentPhase);
    }

    [TestMethod]
    public void SM05_EndSessionEarly_IsAllowedFromAnyPhaseAndIdempotentWhenFinished()
    {
        GameSession s1 = CreateSession(deathTiles: 0);
        s1.EndSessionEarly();
        Assert.AreEqual(RoundPhase.Finished, s1.CurrentPhase);
        s1.EndSessionEarly(); // idempotent
        Assert.AreEqual(RoundPhase.Finished, s1.CurrentPhase);

        GameSession s2 = CreateSession(deathTiles: 25);
        s2.SelectTile(0, 0);
        Assert.AreEqual(RoundPhase.DeathWarning, s2.CurrentPhase);
        s2.EndSessionEarly();
        Assert.AreEqual(RoundPhase.Finished, s2.CurrentPhase);
    }

    [TestMethod]
    public void SM06_FinishedState_ForbidsAllGameplayMutations()
    {
        GameSession session = CreateSession(deathTiles: 0);
        session.EndSessionEarly();

        Assert.ThrowsException<InvalidGameStateTransitionException>(() => session.SelectTile(0, 0));
        Assert.ThrowsException<InvalidGameStateTransitionException>(() => session.AcknowledgeDeathWarning());
        Assert.ThrowsException<InvalidGameStateTransitionException>(() => session.SubmitAnswer(1));
    }

    private static GameSession CreateSession(int deathTiles)
    {
        var chaos = deathTiles > 0
            ? new Dictionary<TileEffectType, int> { [TileEffectType.DeathQuestion] = deathTiles }
            : new Dictionary<TileEffectType, int>();

        var balance = new BalanceSettings(
            5, 5, new[] { 100, 200, 300, 400, 500 }, true, 100, 300, 200, 2, 3, 3, 50,
            new Dictionary<BotDifficulty, double> { [BotDifficulty.Easy] = 0.6, [BotDifficulty.Medium] = 0.7, [BotDifficulty.Hard] = 0.9 },
            chaos,
            new Dictionary<TileEffectType, int>());

        var cfg = new GameConfig(new[] { "Alpha", "Beta" }, 0, BotDifficulty.Medium, TestBankBuilder.DefaultFiveCategories, 30, GameMode.Chaos);
        return new GameSession(cfg, balance, TestBankBuilder.CreateSampleBank(), new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());
    }
}
