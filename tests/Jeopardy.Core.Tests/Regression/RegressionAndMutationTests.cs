using Jeopardy.Core.AI;
using Jeopardy.Core.Effects;
using Jeopardy.Core.Engine;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jeopardy.Core.Tests.Regression;

// Tang 3: Regression Tests khoa chat cac loi thuc te (Bug Log) va Mutation-Killing checks
[TestClass]
public sealed class RegressionAndMutationTests
{
    [TestMethod]
    public void REG01_AllActiveTeamsMarkedSkipTurn_NeverInfiniteLoopsInAdvanceTurn()
    {
        var t1 = new HumanTeam("t1", "Alpha");
        var t2 = new HumanTeam("t2", "Beta");
        t1.MarkSkipNextTurn();
        t2.MarkSkipNextTurn();
        var board = new PlayerScoreboard(new Participant[] { t1, t2 }, startingTurnIndex: 0);

        var skipped = board.AdvanceToNextActiveTurn();

        Assert.IsNotNull(board.CurrentTeam);
        Assert.IsFalse(board.CurrentTeam.IsEliminated);
        Assert.IsTrue(skipped.Count >= 1);
    }

    [TestMethod]
    public void REG02_ObserverUnsubscribe_DoesNotTriggerDisposedSubscriberOrNullRef()
    {
        var bank = TestBankBuilder.CreateSampleBank();
        var cfg = new GameConfig(new[] { "Alpha", "Beta" }, 0, BotDifficulty.Easy, TestBankBuilder.DefaultFiveCategories, 0, GameMode.Classic);
        var session = new GameSession(cfg, BalanceSettings.CreateDefault(), bank, new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());

        int callCount = 0;
        Action handler = () => callCount++;
        session.OnBoardUpdated += handler;

        session.SelectTile(0, 0);
        session.SubmitAnswer(1);
        Assert.AreEqual(1, callCount);

        session.OnBoardUpdated -= handler;
        session.SelectTile(0, 1);
        session.SubmitAnswer(1);
        Assert.AreEqual(1, callCount);
    }

    [TestMethod]
    public void REG03_BotDifficultySwapAtRuntime_UpdatesAccuracyImmediately()
    {
        var balance = BalanceSettings.CreateDefault();
        var factory = new BotStrategyFactory();
        var bot = new BotTeam("b1", "Bot 1", factory.Create(BotDifficulty.Medium, balance));
        var q = new Question("q1", "c1", "Cat", "Prompt?", new[] { "A", "B", "C", "D" }, correctOptionIndex: 0, pointValue: 100);

        // Medium (0.70): roll 0.65 -> dung
        Assert.IsTrue(q.IsCorrectOption(bot.ChooseAnswerOption(q, new FakeRandomProvider(defaultDouble: 0.65))));

        // Doi sang Easy (0.60): roll 0.65 -> sai ngay lap tuc
        bot.SetStrategy(factory.Create(BotDifficulty.Easy, balance));
        Assert.IsFalse(q.IsCorrectOption(bot.ChooseAnswerOption(q, new FakeRandomProvider(defaultDouble: 0.65))));
    }

    [TestMethod]
    public void REG04_ReplayNewSession_HasZeroStateLeakageFromPreviousMatch()
    {
        var bank = TestBankBuilder.CreateSampleBank();
        var balance = BalanceSettings.CreateDefault();
        var cfg = new GameConfig(new[] { "Alpha", "Beta" }, 0, BotDifficulty.Medium, TestBankBuilder.DefaultFiveCategories, 30, GameMode.Chaos);

        var first = new GameSession(cfg, balance, bank, new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());
        first.SelectTile(0, 0);
        first.SubmitAnswer(1);
        first.EndSessionEarly();

        var second = new GameSession(cfg, balance, bank, new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());
        Assert.AreEqual(25, second.RemainingTilesCount);
        Assert.AreEqual(0, second.Scoreboard.Participants[0].Score);
        Assert.AreEqual(0, second.Scoreboard.Participants[1].Score);
        Assert.AreEqual(RoundPhase.SelectingTile, second.CurrentPhase);
        Assert.AreEqual(0, second.AnsweredQuestions.Count);
        Assert.AreEqual(0, second.MissedQuestions.Count);
    }

    [TestMethod]
    public void REG05_RestoreFromSnapshot_ZeroRemainingTilesInSelectingTile_ThrowsSaveCorruptedException()
    {
        var bank = TestBankBuilder.CreateSampleBank();
        var balance = BalanceSettings.CreateDefault();
        var cfg = new GameConfig(new[] { "Alpha", "Beta" }, 0, BotDifficulty.Easy, TestBankBuilder.DefaultFiveCategories, 30, GameMode.Classic);
        var session = new GameSession(cfg, balance, bank, new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());
        var raw = session.CreateSnapshot();

        var brokenCols = raw.Columns.Select(c => new ColumnSnapshot
        {
            ColumnIndex = c.ColumnIndex,
            CategoryId = c.CategoryId,
            CategoryName = c.CategoryName,
            Tiles = c.Tiles.Select(t => new TileSnapshot
            {
                RowIndex = t.RowIndex,
                PointValue = t.PointValue,
                QuestionId = t.QuestionId,
                EffectType = t.EffectType,
                IsAnswered = true
            }).ToList()
        }).ToList();

        var corrupted = new SessionSnapshot
        {
            SchemaVersion = raw.SchemaVersion,
            Mode = GameMode.Classic,
            BotDifficulty = BotDifficulty.Easy,
            CurrentPhase = RoundPhase.SelectingTile,
            CurrentTurnIndex = 0,
            Participants = raw.Participants,
            Columns = brokenCols
        };

        Assert.ThrowsException<SaveCorruptedException>(() =>
            GameSession.RestoreFromSnapshot(corrupted, balance, bank, new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory()));
    }
}
