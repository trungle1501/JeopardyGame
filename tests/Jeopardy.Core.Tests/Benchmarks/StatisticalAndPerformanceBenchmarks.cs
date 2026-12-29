using System.Diagnostics;
using System.Text.Json;
using Jeopardy.Core.AI;
using Jeopardy.Core.Effects;
using Jeopardy.Core.Engine;
using Jeopardy.Core.Entities;
using Jeopardy.Data.Repositories;
using Jeopardy.Data.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jeopardy.Core.Tests.Benchmarks;

// Tang 4: Statistical & Performance Benchmarks (do dac thuc nghiem CSPRNG, Fisher-Yates, Monte Carlo Bot, Throughput, Save/Load)
[TestClass]
public sealed class StatisticalAndPerformanceBenchmarks
{
    private static BenchmarkConfig LoadConfig()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "TestData", "benchmark_scenarios.json");
        string json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<BenchmarkConfig>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Failed to deserialize benchmark_scenarios.json");
    }

    [TestMethod]
    public void BM01_CSPRNG_UniformityChiSquare_MeetsStatisticalThreshold()
    {
        var cfg = LoadConfig();
        var rng = new SystemRandomProvider();
        int[] counts = new int[cfg.CsprngBins];

        var sw = Stopwatch.StartNew();
        for (int i = 0; i < cfg.CsprngSampleCount; i++)
        {
            counts[rng.NextInt(0, cfg.CsprngBins)]++;
        }
        sw.Stop();

        double expected = cfg.CsprngSampleCount / (double)cfg.CsprngBins;
        double chiSquare = counts.Sum(obs => Math.Pow(obs - expected, 2) / expected);

        Console.WriteLine($"[BM01] Samples={cfg.CsprngSampleCount}, Bins={cfg.CsprngBins}, Expected={expected:F1}, ChiSquare={chiSquare:F4} (crit alpha=0.001: {cfg.CsprngChiSquareCriticalAlpha001}), Min={counts.Min()}, Max={counts.Max()}, ElapsedMs={sw.ElapsedMilliseconds}");
        Assert.IsTrue(chiSquare < cfg.CsprngChiSquareCriticalAlpha001, $"Chi-square {chiSquare:F4} exceeded threshold {cfg.CsprngChiSquareCriticalAlpha001}.");
    }

    [TestMethod]
    public void BM02_FisherYates_BoardSpatialFairness_MeetsQuotaAndUniformity()
    {
        var cfg = LoadConfig();
        var rng = new SystemRandomProvider();
        var balance = BalanceSettings.CreateDefault();
        var bank = TestBankBuilder.CreateSampleBank();
        var generator = new BoardGenerator(new TileEffectFactory());
        int[] deathCounts = new int[25];

        var sw = Stopwatch.StartNew();
        for (int b = 0; b < cfg.FisherYatesBoardCount; b++)
        {
            var cols = generator.GenerateBoard(bank, TestBankBuilder.DefaultFiveCategories, GameMode.Chaos, balance, rng);
            int specialTotal = 0;
            for (int c = 0; c < 5; c++)
            {
                for (int r = 0; r < 5; r++)
                {
                    var tile = cols[c].GetTile(r);
                    if (tile.EffectType != TileEffectType.Standard)
                        specialTotal++;
                    if (tile.EffectType == TileEffectType.DeathQuestion)
                        deathCounts[c * 5 + r]++;
                }
            }
            Assert.AreEqual(10, specialTotal, "Every Chaos board must contain exactly 10 special tiles.");
        }
        sw.Stop();

        double expected = cfg.FisherYatesBoardCount / 25.0;
        double chiSquare = deathCounts.Sum(obs => Math.Pow(obs - expected, 2) / expected);

        Console.WriteLine($"[BM02] ChaosBoards={cfg.FisherYatesBoardCount}, DeathExpectedPerCell={expected:F1}, DeathChiSquare={chiSquare:F4} (crit={cfg.FisherYatesChiSquareCriticalAlpha001}), MinCell={deathCounts.Min()}, MaxCell={deathCounts.Max()}, ElapsedMs={sw.ElapsedMilliseconds}");
        Assert.IsTrue(chiSquare < cfg.FisherYatesChiSquareCriticalAlpha001, $"DeathQuestion spatial chi-square {chiSquare:F4} exceeded threshold.");
    }

    [TestMethod]
    public void BM03_BotAccuracy_MonteCarloConvergence_WithinTolerance()
    {
        var cfg = LoadConfig();
        var rng = new SystemRandomProvider();
        var factory = new BotStrategyFactory();
        var balance = BalanceSettings.CreateDefault();
        var q = new Question("q1", "c1", "Cat", "Prompt?", new[] { "A", "B", "C", "D" }, correctOptionIndex: 0, pointValue: 100);

        foreach (var (diff, target) in new[] { (BotDifficulty.Easy, 0.60), (BotDifficulty.Medium, 0.70), (BotDifficulty.Hard, 0.90) })
        {
            var strat = factory.Create(diff, balance);
            int hits = 0;
            var sw = Stopwatch.StartNew();
            for (int i = 0; i < cfg.BotMonteCarloTrialsPerDifficulty; i++)
            {
                if (q.IsCorrectOption(strat.ChooseAnswerIndex(q, rng)))
                    hits++;
            }
            sw.Stop();
            double empirical = hits / (double)cfg.BotMonteCarloTrialsPerDifficulty;
            double delta = empirical - target;

            Console.WriteLine($"[BM03] Bot={diff}, Trials={cfg.BotMonteCarloTrialsPerDifficulty}, Target={target:F4}, Empirical={empirical:F4}, Delta={delta:+0.0000;-0.0000}, ElapsedMs={sw.ElapsedMilliseconds}");
            Assert.IsTrue(Math.Abs(delta) <= cfg.BotAccuracyTolerance, $"Bot {diff} empirical {empirical:F4} drifted beyond tolerance {cfg.BotAccuracyTolerance}.");
        }
    }

    [TestMethod]
    public void BM04_HeadlessThroughput_1000FullGames_ZeroErrorsOrSoftlocks()
    {
        var cfg = LoadConfig();
        var rng = new SystemRandomProvider();
        var balance = BalanceSettings.CreateDefault();
        var bank = TestBankBuilder.CreateSampleBank();
        var effectFactory = new TileEffectFactory();
        var botFactory = new BotStrategyFactory();

        int chaosCount = 0;
        int classicCount = 0;
        int reattemptCount = 0;
        int totalTurns = 0;

        var sw = Stopwatch.StartNew();
        for (int g = 0; g < cfg.HeadlessGameCount; g++)
        {
            GameMode mode = (g % 2 == 0) ? GameMode.Chaos : GameMode.Classic;
            if (mode == GameMode.Chaos) chaosCount++; else classicCount++;

            int botCount = 1 + (g % 3); // 1..3 bots -> 2..4 total teams
            BotDifficulty diff = (BotDifficulty)(g % 3);
            var gameCfg = new GameConfig(new[] { "HumanSim" }, botCount, diff, TestBankBuilder.DefaultFiveCategories, 0, mode);
            var session = new GameSession(gameCfg, balance, bank, rng, effectFactory, botFactory);

            int safety = 0;
            while (session.CurrentPhase != RoundPhase.Finished)
            {
                safety++;
                Assert.IsTrue(safety <= 60, $"Possible softlock detected in game {g} ({mode}).");
                if (session.CurrentPhase == RoundPhase.SelectingTile)
                {
                    if (session.Scoreboard.CurrentTeam.IsBot)
                        session.SelectTileForCurrentBot();
                    else
                    {
                        var open = session.Columns.SelectMany(c => c.Tiles).First(t => !t.IsAnswered);
                        session.SelectTile(open.ColumnIndex, open.RowIndex);
                    }
                }
                else if (session.CurrentPhase == RoundPhase.DeathWarning)
                {
                    session.AcknowledgeDeathWarning();
                }
                else if (session.CurrentPhase == RoundPhase.AnsweringClue || session.CurrentPhase == RoundPhase.Reattempt)
                {
                    if (session.Scoreboard.CurrentTeam.IsBot)
                        session.SubmitAnswerForCurrentBot();
                    else
                        session.SubmitAnswer(rng.NextInt(0, 4));
                    totalTurns++;
                }
            }

            if (session.ReattemptTriggered)
                reattemptCount++;
        }
        sw.Stop();

        double avgMs = sw.Elapsed.TotalMilliseconds / cfg.HeadlessGameCount;
        double gamesPerSec = cfg.HeadlessGameCount / sw.Elapsed.TotalSeconds;
        Console.WriteLine($"[BM04] FullGames={cfg.HeadlessGameCount} (Chaos={chaosCount}, Classic={classicCount}), TotalTurns={totalTurns}, Reattempts={reattemptCount}, TotalMs={sw.ElapsedMilliseconds}, AvgMsPerGame={avgMs:F4}, GamesPerSec={gamesPerSec:F1}");
        Assert.IsTrue(avgMs < cfg.MaxAvgGameDurationMs, $"Avg game duration {avgMs:F3} ms exceeded ceiling {cfg.MaxAvgGameDurationMs} ms.");
    }

    [TestMethod]
    public void BM05_SaveLoad_SerializationLatency_WithinThreshold()
    {
        var cfg = LoadConfig();
        string tempDir = Path.Combine(Path.GetTempPath(), $"JeopardyBench_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var rng = new SystemRandomProvider();
            var balance = BalanceSettings.CreateDefault();
            var bank = TestBankBuilder.CreateSampleBank();
            var effectFactory = new TileEffectFactory();
            var botFactory = new BotStrategyFactory();
            var gameCfg = new GameConfig(new[] { "Alpha", "Beta" }, 2, BotDifficulty.Hard, TestBankBuilder.DefaultFiveCategories, 30, GameMode.Chaos);
            var session = new GameSession(gameCfg, balance, bank, rng, effectFactory, botFactory);

            for (int i = 0; i < 8; i++)
            {
                if (session.CurrentPhase == RoundPhase.SelectingTile)
                {
                    var open = session.Columns.SelectMany(c => c.Tiles).First(t => !t.IsAnswered);
                    session.SelectTile(open.ColumnIndex, open.RowIndex);
                }
                if (session.CurrentPhase == RoundPhase.DeathWarning) session.AcknowledgeDeathWarning();
                if (session.CurrentPhase == RoundPhase.AnsweringClue) session.SubmitAnswer(rng.NextInt(0, 4));
            }

            var storage = new JsonSaveStorage(tempDir, maxSlots: 2);
            var snap = session.CreateSnapshot();

            // Warm-up
            storage.SaveSession(snap, preferredSlot: 1);
            _ = GameSession.RestoreFromSnapshot(storage.LoadSession(1), balance, bank, rng, effectFactory, botFactory);

            var swSave = new Stopwatch();
            var swLoad = new Stopwatch();
            for (int i = 0; i < cfg.SaveLoadRoundTripCount; i++)
            {
                swSave.Start();
                storage.SaveSession(snap, preferredSlot: 1);
                swSave.Stop();

                swLoad.Start();
                var loaded = storage.LoadSession(1);
                _ = GameSession.RestoreFromSnapshot(loaded, balance, bank, rng, effectFactory, botFactory);
                swLoad.Stop();
            }

            long payloadBytes = new FileInfo(Path.Combine(tempDir, "save_slot_1.json")).Length;
            double avgSaveMs = swSave.Elapsed.TotalMilliseconds / cfg.SaveLoadRoundTripCount;
            double avgLoadMs = swLoad.Elapsed.TotalMilliseconds / cfg.SaveLoadRoundTripCount;
            Console.WriteLine($"[BM05] RoundTrips={cfg.SaveLoadRoundTripCount}, PayloadBytes={payloadBytes}, AvgSaveMs={avgSaveMs:F4}, AvgLoadMs={avgLoadMs:F4}, AvgTotalMs={avgSaveMs + avgLoadMs:F4}");
            Assert.IsTrue((avgSaveMs + avgLoadMs) < cfg.MaxAvgSaveLoadMs, $"Avg round-trip {avgSaveMs + avgLoadMs:F3} ms exceeded {cfg.MaxAvgSaveLoadMs} ms.");
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    private sealed class BenchmarkConfig
    {
        public int CsprngSampleCount { get; set; } = 100000;
        public int CsprngBins { get; set; } = 25;
        public double CsprngChiSquareCriticalAlpha001 { get; set; } = 51.18;
        public int FisherYatesBoardCount { get; set; } = 10000;
        public double FisherYatesChiSquareCriticalAlpha001 { get; set; } = 51.18;
        public int BotMonteCarloTrialsPerDifficulty { get; set; } = 30000;
        public double BotAccuracyTolerance { get; set; } = 0.015;
        public int HeadlessGameCount { get; set; } = 1000;
        public int SaveLoadRoundTripCount { get; set; } = 500;
        public double MaxAvgGameDurationMs { get; set; } = 20.0;
        public double MaxAvgSaveLoadMs { get; set; } = 25.0;
    }
}
