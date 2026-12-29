using Jeopardy.Core.AI;
using Jeopardy.Core.Effects;
using Jeopardy.Core.Engine;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Jeopardy.Data.Repositories;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jeopardy.Core.Tests.Integration;

// Tang 2: Integration Tests — Save/Load Round-Trip, Tep hong/thieu truong, Custom Balance JSON, QuestionBank JSON & Top 3 HighScore
[TestClass]
public sealed class PersistenceAndDataIntegrationTests
{
    private string _tempDir = string.Empty;

    [TestInitialize]
    public void Setup()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"JeopardyIntTests_{Guid.NewGuid():N}");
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
    public void IT03_CorruptedSaveFixtures_SyntaxAndMissingFields_ThrowSaveCorruptedException()
    {
        var storage = new JsonSaveStorage(_tempDir, maxSlots: 2);
        string syntaxFixture = Path.Combine(AppContext.BaseDirectory, "TestData", "corrupt_save_syntax.json");
        string missingFixture = Path.Combine(AppContext.BaseDirectory, "TestData", "corrupt_save_missing_fields.json");

        File.Copy(syntaxFixture, Path.Combine(_tempDir, "save_slot_1.json"), overwrite: true);
        File.Copy(missingFixture, Path.Combine(_tempDir, "save_slot_2.json"), overwrite: true);

        Assert.ThrowsException<SaveCorruptedException>(() => storage.LoadSession(1));
        Assert.ThrowsException<SaveCorruptedException>(() => storage.LoadSession(2));

        var slots = storage.ListSlots();
        StringAssert.Contains(slots[0].SummaryText, "Corrupted");
        StringAssert.Contains(slots[1].SummaryText, "Corrupted");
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

        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pack in bank.GetAllCategories())
        {
            foreach (var q in pack.Questions)
            {
                Assert.IsTrue(seenIds.Add(q.Id), $"Duplicate question id '{q.Id}' found.");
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
    public void IT06_SaveLoadRoundTrip_RestoresReattemptPhaseExactly()
    {
        var bank = TestBankBuilder.CreateSampleBank();
        var plainBalance = new BalanceSettings(
            5, 5, new[] { 100, 200, 300, 400, 500 }, false, 100, 300, 200, 2, 3, 3, 50,
            new Dictionary<BotDifficulty, double> { [BotDifficulty.Easy] = 0.6, [BotDifficulty.Medium] = 0.7, [BotDifficulty.Hard] = 0.9 },
            new Dictionary<TileEffectType, int>(),
            new Dictionary<TileEffectType, int>());
        var config = new GameConfig(new[] { "Alpha", "Beta" }, 0, BotDifficulty.Medium, TestBankBuilder.DefaultFiveCategories, 30, GameMode.Chaos);
        var session = new GameSession(config, plainBalance, bank, new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());

        for (int c = 0; c < 5; c++)
            for (int r = 0; r < 5; r++)
            {
                session.SelectTile(c, r);
                bool a = c == 0 && r == 0 && session.Scoreboard.CurrentTeam.Name == "Alpha";
                session.SubmitAnswer(a ? 1 : 0);
            }

        Assert.AreEqual(RoundPhase.Reattempt, session.CurrentPhase);
        var storage = new JsonSaveStorage(_tempDir, maxSlots: 2);
        storage.SaveSession(session.CreateSnapshot(), preferredSlot: 1);

        var loaded = GameSession.RestoreFromSnapshot(storage.LoadSession(1), plainBalance, bank, new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());
        Assert.AreEqual(RoundPhase.Reattempt, loaded.CurrentPhase);
        Assert.AreEqual(session.ActiveReattemptQuestion!.Id, loaded.ActiveReattemptQuestion!.Id);
        Assert.IsTrue(loaded.ReattemptTriggered);
    }

    [TestMethod]
    public void IT07_CustomBalanceFixture_LoadsModifiedParametersWithoutRecompile()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "TestData", "valid_balance_custom.json");
        var balance = new JsonBalanceConfigLoader(path).LoadBalanceSettings();

        Assert.AreEqual(250, balance.MaxBonusOrPenalty);
        Assert.AreEqual(150, balance.ReattemptScoreGapThreshold);
        Assert.AreEqual(0.55, balance.GetBotAccuracy(BotDifficulty.Easy));
        Assert.AreEqual(0.72, balance.GetBotAccuracy(BotDifficulty.Medium));
        Assert.AreEqual(0.88, balance.GetBotAccuracy(BotDifficulty.Hard));
        Assert.AreEqual(4, balance.BgmLoopDelaySeconds);
        Assert.AreEqual(40, balance.DefaultAudioVolume);
    }

    [TestMethod]
    public void IT08_CorruptAndInvalidBalanceFixtures_ThrowInvalidGameConfigException()
    {
        string syntaxPath = Path.Combine(AppContext.BaseDirectory, "TestData", "corrupt_balance_syntax.json");
        string invalidPath = Path.Combine(AppContext.BaseDirectory, "TestData", "invalid_balance_values.json");

        Assert.ThrowsException<InvalidGameConfigException>(() => new JsonBalanceConfigLoader(syntaxPath).LoadBalanceSettings());
        Assert.ThrowsException<InvalidGameConfigException>(() => new JsonBalanceConfigLoader(invalidPath).LoadBalanceSettings());
    }

    [TestMethod]
    public void IT09_InvalidQuestionPackFixture_ThrowsInvalidQuestionBankException()
    {
        string qDir = Path.Combine(_tempDir, "questions_bad");
        Directory.CreateDirectory(qDir);
        string fixture = Path.Combine(AppContext.BaseDirectory, "TestData", "invalid_questions_pack.json");
        for (int i = 1; i <= 5; i++)
            File.Copy(fixture, Path.Combine(qDir, $"bad_{i}.json"));

        Assert.ThrowsException<InvalidQuestionBankException>(() => new JsonQuestionBankLoader(qDir).LoadQuestionBank());
    }

    [TestMethod]
    public void IT10_SaveFileWithNullTilesArray_HandledSafelyByListSlotsWithoutCrash()
    {
        string payload = """
        {
          "SchemaVersion": 1,
          "Mode": "Classic",
          "Participants": [
            { "Id": "1", "Name": "A", "IsBot": false },
            { "Id": "2", "Name": "B", "IsBot": false }
          ],
          "Columns": [
            { "ColumnIndex": 0, "CategoryId": "c1", "Tiles": null },
            { "ColumnIndex": 1, "CategoryId": "c2", "Tiles": null },
            { "ColumnIndex": 2, "CategoryId": "c3", "Tiles": null },
            { "ColumnIndex": 3, "CategoryId": "c4", "Tiles": null },
            { "ColumnIndex": 4, "CategoryId": "c5", "Tiles": null }
          ]
        }
        """;
        File.WriteAllText(Path.Combine(_tempDir, "save_slot_1.json"), payload);

        var storage = new JsonSaveStorage(_tempDir, maxSlots: 2);
        Assert.ThrowsException<SaveCorruptedException>(() => storage.LoadSession(1));
        StringAssert.Contains(storage.ListSlots()[0].SummaryText, "Corrupted");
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
