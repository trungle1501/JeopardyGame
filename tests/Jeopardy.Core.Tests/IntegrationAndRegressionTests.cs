using Jeopardy.Core.AI;
using Jeopardy.Core.Effects;
using Jeopardy.Core.Engine;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Jeopardy.Data.Repositories;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jeopardy.Core.Tests;

// Bo Integration & Regression Tests: Save/Load Round-Trip, File hong, 2 Slot ghi de cu nhat, Top 3 HighScore, Observer & Softlock
[TestClass]
public sealed class IntegrationAndRegressionTests
{
    private string _tempDir = string.Empty;

    [TestInitialize]
    public void Setup()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"JeopardyTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [TestMethod]
    public void IT01_SaveLoadRoundTrip_Restores100PercentBoardScoresFlagsAndTurnOrder()
    {
        var bank = TestBankBuilder.CreateSampleBank();
        var balance = BalanceSettings.CreateDefault();
        var config = new GameConfig(new[] { "Team Nova" }, botCount: 2, BotDifficulty.Hard, TestBankBuilder.DefaultFiveCategories, 30, GameMode.Chaos);
        var session = new GameSession(config, balance, bank, new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());

        session.SelectTile(0, 0);
        session.SubmitAnswer(1);
        session.SelectTileForCurrentBot();
        if (session.CurrentPhase == RoundPhase.DeathWarning) session.AcknowledgeDeathWarning();
        session.SubmitAnswerForCurrentBot();

        int expectedTurn = session.Scoreboard.CurrentTurnIndex;
        int expectedRemaining = session.RemainingTilesCount;
        var expectedScores = session.Scoreboard.Participants.Select(p => (p.Id, p.Score, p.IsEliminated, p.IsSkipNextTurn)).ToList();

        var storage = new JsonSaveStorage(_tempDir, maxSlots: 2);

        storage.SaveSession(session.CreateSnapshot(), preferredSlot: 1);
        SessionSnapshot loadedSnap = storage.LoadSession(1);
        GameSession restored = GameSession.RestoreFromSnapshot(loadedSnap, balance, bank, new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());

        Assert.AreEqual(expectedTurn, restored.Scoreboard.CurrentTurnIndex);
        Assert.AreEqual(expectedRemaining, restored.RemainingTilesCount);
        Assert.AreEqual(session.CurrentPhase, restored.CurrentPhase);
        Assert.AreEqual(session.Config.TimerSeconds, restored.Config.TimerSeconds);
        for (int i = 0; i < expectedScores.Count; i++)
        {
            Assert.AreEqual(expectedScores[i].Id, restored.Scoreboard.Participants[i].Id);
            Assert.AreEqual(expectedScores[i].Score, restored.Scoreboard.Participants[i].Score);
            Assert.AreEqual(expectedScores[i].IsEliminated, restored.Scoreboard.Participants[i].IsEliminated);
            Assert.AreEqual(expectedScores[i].IsSkipNextTurn, restored.Scoreboard.Participants[i].IsSkipNextTurn);
        }
    }

    [TestMethod]
    public void IT02_SaveStorageTwoSlots_WhenFull_OverwritesOlderSlotAutomatically()
    {
        var storage = new JsonSaveStorage(_tempDir, maxSlots: 2);
        var bank = TestBankBuilder.CreateSampleBank();
        var balance = BalanceSettings.CreateDefault();

        SessionSnapshot MakeSnap(string teamName, DateTime utcTime)
        {
            var cfg = new GameConfig(new[] { teamName, "Rival" }, 0, BotDifficulty.Easy, TestBankBuilder.DefaultFiveCategories, 15, GameMode.Classic);
            var s = new GameSession(cfg, balance, bank, new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());
            var raw = s.CreateSnapshot();
            return new SessionSnapshot
            {
                SchemaVersion = raw.SchemaVersion,
                SavedAtUtc = utcTime,
                Mode = raw.Mode,
                BotDifficulty = raw.BotDifficulty,
                TimerSeconds = raw.TimerSeconds,
                CurrentPhase = raw.CurrentPhase,
                CurrentTurnIndex = raw.CurrentTurnIndex,
                Participants = raw.Participants,
                Columns = raw.Columns,
                AnsweredQuestionIds = raw.AnsweredQuestionIds,
                MissedQuestionIds = raw.MissedQuestionIds
            };
        }

        storage.SaveSession(MakeSnap("OldestSession", new DateTime(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc)));
        storage.SaveSession(MakeSnap("NewerSession", new DateTime(2026, 1, 2, 10, 0, 0, DateTimeKind.Utc)));
        storage.SaveSession(MakeSnap("ThirdSession", new DateTime(2026, 1, 3, 10, 0, 0, DateTimeKind.Utc)));

        Assert.AreEqual("ThirdSession", storage.LoadSession(1).Participants[0].Name);
        Assert.AreEqual("NewerSession", storage.LoadSession(2).Participants[0].Name);

        storage.DeleteSlot(1);
        Assert.IsFalse(storage.ListSlots()[0].IsOccupied);
        Assert.IsTrue(storage.ListSlots()[1].IsOccupied);
    }

    [TestMethod]
    public void IT03_CorruptedSaveFile_ThrowsSaveCorruptedExceptionSafely()
    {
        var storage = new JsonSaveStorage(_tempDir, maxSlots: 2);
        string corruptedPath = Path.Combine(_tempDir, "save_slot_1.json");
        File.WriteAllText(corruptedPath, "{ THIS IS NOT VALID JSON ::: !!!");

        Assert.ThrowsException<SaveCorruptedException>(() => storage.LoadSession(1));
        var slots = storage.ListSlots();
        StringAssert.Contains(slots[0].SummaryText, "Corrupted");
    }

    [TestMethod]
    public void IT04_HighScoreRepository_KeepsTop3AndAllowsEqualScores()
    {
        string highPath = Path.Combine(_tempDir, "highscores.json");
        var repo = new JsonHighScoreRepository(highPath, maxEntries: 3);

        repo.RecordWinningScore("Team A", 1200, GameMode.Chaos);
        repo.RecordWinningScore("Team B", 800, GameMode.Classic);
        repo.RecordWinningScore("Team C", 1500, GameMode.Chaos);
        repo.RecordWinningScore("Team D", 1200, GameMode.Chaos);
        repo.RecordWinningScore("Team E", 500, GameMode.Classic);

        var top = repo.GetTopScores();

        Assert.AreEqual(3, top.Count);
        Assert.AreEqual(1500, top[0].Score);
        Assert.AreEqual(1200, top[1].Score);
        Assert.AreEqual(1200, top[2].Score);
    }

    [TestMethod]
    public void IT05_RealExternalJsonFiles_Load10CategoriesAndBalanceConfigCleanly()
    {
        string? repoRoot = FindProjectRoot();
        Assert.IsNotNull(repoRoot);

        var configLoader = new JsonBalanceConfigLoader(Path.Combine(repoRoot!, "data", "balance_config.json"));
        var bankLoader = new JsonQuestionBankLoader(Path.Combine(repoRoot!, "data", "questions"));

        BalanceSettings balance = configLoader.LoadBalanceSettings();
        QuestionBank bank = bankLoader.LoadQuestionBank();

        Assert.AreEqual(10, bank.CategoryCount);
        Assert.IsTrue(bank.TotalQuestionCount >= 180);
        Assert.AreEqual(0.60, balance.GetBotAccuracy(BotDifficulty.Easy));
        Assert.AreEqual(0.70, balance.GetBotAccuracy(BotDifficulty.Medium));
        Assert.AreEqual(0.90, balance.GetBotAccuracy(BotDifficulty.Hard));
        Assert.AreEqual(300, balance.MaxBonusOrPenalty);
        Assert.AreEqual(200, balance.ReattemptScoreGapThreshold);

        // Kiem tra tat ca 200 cau hoi deu co 4 dap an dang Jeopardy ("What is...? / Who is...? / Where is...?")
        foreach (var pack in bank.GetAllCategories())
        {
            foreach (var q in pack.Questions)
            {
                foreach (var opt in q.Options)
                {
                    bool validPrefix = opt.StartsWith("What ", StringComparison.OrdinalIgnoreCase)
                        || opt.StartsWith("Who ", StringComparison.OrdinalIgnoreCase)
                        || opt.StartsWith("Where ", StringComparison.OrdinalIgnoreCase);
                    Assert.IsTrue(validPrefix && opt.EndsWith("?"), $"Option '{opt}' in '{q.Id}' is not in Jeopardy question format.");
                }
            }
        }
    }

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

    private static string? FindProjectRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        for (int i = 0; i < 8 && dir != null; i++)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "data", "questions")))
                return dir.FullName;
            dir = dir.Parent;
        }
        return null;
    }
}
