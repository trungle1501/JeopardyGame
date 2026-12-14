using Jeopardy.Core.AI;
using Jeopardy.Core.Effects;
using Jeopardy.Core.Engine;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Jeopardy.Core.Interfaces;
using Jeopardy.Data.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Jeopardy.Core.Tests;

// Bo Unit Test thuan C# (Headless, 0% WinForms) phu EP, BVA, State Guard, Strategy/OCP va Thuat toan
[TestClass]
public sealed class CoreDomainUnitTests
{
    // === 1. GAME CONFIG INVARIANTS (EP / BVA) ===

    [TestMethod]
    public void TC01_GameConfig_OneHumanWithZeroBots_ThrowsInvalidGameConfigException()
    {
        Assert.ThrowsException<InvalidGameConfigException>(() =>
            new GameConfig(new[] { "Solo Team" }, botCount: 0, BotDifficulty.Medium, TestBankBuilder.DefaultFiveCategories, 30, GameMode.Chaos));
    }

    [TestMethod]
    public void TC02_GameConfig_OneHumanWithOneBot_SucceedsWithTwoParticipants()
    {
        var config = new GameConfig(new[] { "Solo Team" }, botCount: 1, BotDifficulty.Easy, TestBankBuilder.DefaultFiveCategories, 0, GameMode.Classic);

        Assert.AreEqual(2, config.TotalParticipants);
        Assert.AreEqual("Solo Team", config.HumanTeamNames[0]);
        Assert.AreEqual(1, config.BotCount);
    }

    [TestMethod]
    public void TC03_GameConfig_TotalExceedsFourTeams_ThrowsInvalidGameConfigException()
    {
        Assert.ThrowsException<InvalidGameConfigException>(() =>
            new GameConfig(new[] { "T1", "T2", "T3" }, botCount: 2, BotDifficulty.Hard, TestBankBuilder.DefaultFiveCategories, 15, GameMode.Chaos));
    }

    // === 2. SCORE CEILING ARITHMETIC & SPECIAL TILE EFFECTS (BVA + MUTATION KILLER) ===

    [DataTestMethod]
    [DataRow(105, 2, 53)]   // 52.5 -> Ceiling = 53 (khac Floor = 52)
    [DataRow(101, 2, 51)]   // 50.5 -> Ceiling = 51
    [DataRow(-105, 2, -52)] // -52.5 -> Ceiling = -52 (khac Floor = -53)
    [DataRow(200, 2, 100)]  // Chia het = 100
    public void TC04_ScoreCalculator_DivideCeiling_AlwaysRoundsTowardPositiveInfinity(int score, int divisor, int expected)
    {
        int actual = ScoreCalculator.DivideCeiling(score, divisor);

        Assert.AreEqual(expected, actual);
    }

    [TestMethod]
    public void TC05_StandardScoreEffect_WrongAnswer_AllowsNegativeIntegerScore()
    {
        var team = new HumanTeam("t1", "Alpha", initialScore: 100);
        var effect = new StandardScoreEffect();

        effect.Apply(team, basePointValue: 300, isCorrect: false, BalanceSettings.CreateDefault(), new FakeRandomProvider());

        Assert.AreEqual(-200, team.Score);
    }

    [TestMethod]
    public void TC06_DoubleScoreEffect_PositiveScoreCorrect_DoublesTotalScore()
    {
        var team = new HumanTeam("t1", "Alpha", initialScore: 350);
        var effect = new DoubleScoreEffect();

        effect.Apply(team, basePointValue: 200, isCorrect: true, BalanceSettings.CreateDefault(), new FakeRandomProvider());

        Assert.AreEqual(700, team.Score);
    }

    [TestMethod]
    public void TC07_HalveScoreEffect_WrongAnswerOnOddScore_AppliesCeilingHalving()
    {
        var team = new HumanTeam("t1", "Alpha", initialScore: 255);
        var effect = new HalveScoreEffect();

        effect.Apply(team, basePointValue: 200, isCorrect: false, BalanceSettings.CreateDefault(), new FakeRandomProvider());

        // 255 / 2 = 127.5 -> Ceiling = 128
        Assert.AreEqual(128, team.Score);
    }

    [TestMethod]
    public void TC08_LoseTurnEffect_WrongAnswer_MarksSkipNextTurnAndSkipsOnAdvance()
    {
        var t1 = new HumanTeam("t1", "Alpha", initialScore: 200);
        var t2 = new HumanTeam("t2", "Beta", initialScore: 200);
        var scoreboard = new PlayerScoreboard(new Participant[] { t1, t2 }, startingTurnIndex: 0);
        var effect = new LoseTurnEffect();

        var outcome = effect.Apply(t1, basePointValue: 200, isCorrect: false, BalanceSettings.CreateDefault(), new FakeRandomProvider());
        scoreboard.AdvanceToNextActiveTurn(); // -> Beta
        var skipped = scoreboard.AdvanceToNextActiveTurn(); // Alpha bi bo luot -> quay lai Beta

        Assert.IsTrue(outcome.TeamLostNextTurn);
        CollectionAssert.Contains(skipped.ToList(), "Alpha");
        Assert.AreEqual("Beta", scoreboard.CurrentTeam.Name);
        Assert.IsFalse(t1.IsSkipNextTurn);
    }

    [TestMethod]
    public void TC09_BonusOrPenaltyEffect_AlwaysClampsDeltaWithinMax300()
    {
        var team = new HumanTeam("t1", "Alpha", initialScore: 0);
        var effect = new BonusOrPenaltyEffect();
        var rng = new FakeRandomProvider(defaultInt: 999);

        effect.Apply(team, basePointValue: 100, isCorrect: false, BalanceSettings.CreateDefault(), rng);

        Assert.IsTrue(team.Score >= -300 && team.Score <= -100, $"Expected score in [-300, -100], got {team.Score}");
    }

    [TestMethod]
    public void TC10_DeathQuestionEffect_WrongAnswer_EliminatesTeamImmediately()
    {
        var team = new HumanTeam("t1", "Alpha", initialScore: 500);
        var effect = new DeathQuestionEffect();

        var outcome = effect.Apply(team, basePointValue: 500, isCorrect: false, BalanceSettings.CreateDefault(), new FakeRandomProvider());

        Assert.IsTrue(outcome.TeamEliminated);
        Assert.IsTrue(team.IsEliminated);
    }

    // === 3. BOT AI PROBABILITY CALIBRATION & STRATEGY (BVA + STATISTICAL) ===

    [DataTestMethod]
    [DataRow(BotDifficulty.Easy, 0.599, true)]
    [DataRow(BotDifficulty.Easy, 0.600, false)]
    [DataRow(BotDifficulty.Medium, 0.699, true)]
    [DataRow(BotDifficulty.Medium, 0.700, false)]
    [DataRow(BotDifficulty.Hard, 0.899, true)]
    [DataRow(BotDifficulty.Hard, 0.900, false)]
    public void TC11_BotStrategies_ExactProbabilityBoundary_Matches60_70_90Percent(
        BotDifficulty difficulty, double roll, bool expectedCorrect)
    {
        var factory = new BotStrategyFactory();
        var strategy = factory.Create(difficulty, BalanceSettings.CreateDefault());
        var q = new Question("q1", "c1", "Cat", "Prompt?", new[] { "A", "B", "C", "D" }, correctOptionIndex: 2, pointValue: 200);
        var rng = new FakeRandomProvider(defaultDouble: roll, defaultInt: 0);

        int chosen = strategy.ChooseAnswerIndex(q, rng);

        Assert.AreEqual(expectedCorrect, q.IsCorrectOption(chosen));
    }

    [TestMethod]
    public void TC12_SystemRandomProvider_LargeSampleBotAccuracy_ConvergesTo60_70_90()
    {
        var rng = new SystemRandomProvider();
        var factory = new BotStrategyFactory();
        var balance = BalanceSettings.CreateDefault();
        var q = new Question("q1", "c1", "Cat", "Prompt?", new[] { "A", "B", "C", "D" }, correctOptionIndex: 0, pointValue: 100);
        const int trials = 6000;

        foreach (var (diff, expectedRate) in new[] { (BotDifficulty.Easy, 0.60), (BotDifficulty.Medium, 0.70), (BotDifficulty.Hard, 0.90) })
        {
            var strat = factory.Create(diff, balance);
            int hits = 0;
            for (int i = 0; i < trials; i++)
            {
                if (q.IsCorrectOption(strat.ChooseAnswerIndex(q, rng)))
                    hits++;
            }
            double empirical = hits / (double)trials;
            Assert.IsTrue(
                empirical >= expectedRate - 0.03 && empirical <= expectedRate + 0.03,
                $"Expected {diff} empirical accuracy near {expectedRate:P0}, got {empirical:P2}");
        }
    }

    // === 4. STATE MACHINE GUARDS, DEATH WARNING & REATTEMPT TIE-BREAKER ===

    [TestMethod]
    public void TC13_StateMachineGuard_SubmitAnswerDuringSelectingTile_ThrowsForbiddenTransition()
    {
        var session = CreateClassicSession(new[] { "Alpha", "Beta" }, botCount: 0);

        Assert.AreEqual(RoundPhase.SelectingTile, session.CurrentPhase);
        Assert.ThrowsException<InvalidGameStateTransitionException>(() => session.SubmitAnswer(0));
    }

    [TestMethod]
    public void TC14_BoardTileInvariant_SelectingAlreadyAnsweredTile_ThrowsTileAlreadyAnsweredException()
    {
        var session = CreateClassicSession(new[] { "Alpha", "Beta" }, botCount: 0);
        session.SelectTile(0, 0);
        session.SubmitAnswer(1);

        Assert.ThrowsException<TileAlreadyAnsweredException>(() => session.SelectTile(0, 0));
    }

    [TestMethod]
    public void TC15_DeathQuestionFlow_RequiresWarningAcknowledge_AndEliminationEndsTwoTeamGame()
    {
        var customBalance = new BalanceSettings(
            5, 5, new[] { 100, 200, 300, 400, 500 }, true, 100, 300, 200, 2, 3, 3, 50,
            new Dictionary<BotDifficulty, double> { [BotDifficulty.Easy] = 0.6, [BotDifficulty.Medium] = 0.7, [BotDifficulty.Hard] = 0.9 },
            new Dictionary<TileEffectType, int> { [TileEffectType.DeathQuestion] = 25 },
            new Dictionary<TileEffectType, int>());

        var config = new GameConfig(new[] { "Alpha", "Beta" }, 0, BotDifficulty.Medium, TestBankBuilder.DefaultFiveCategories, 0, GameMode.Chaos);
        var session = new GameSession(config, customBalance, TestBankBuilder.CreateSampleBank(), new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());

        session.SelectTile(0, 0);
        Assert.AreEqual(RoundPhase.DeathWarning, session.CurrentPhase);
        Assert.ThrowsException<InvalidGameStateTransitionException>(() => session.SubmitAnswer(0));

        session.AcknowledgeDeathWarning();
        Assert.AreEqual(RoundPhase.AnsweringClue, session.CurrentPhase);

        var result = session.SubmitAnswer(selectedOptionIndex: 0);

        Assert.IsTrue(result.TeamEliminated);
        Assert.AreEqual(RoundPhase.Finished, session.CurrentPhase);
        Assert.AreEqual("Beta", session.Scoreboard.GetLeader().Name);
    }

    [TestMethod]
    public void TC16_ReattemptTieBreaker_TopTwoGapAtExact200_TriggersReattemptUsingMissedQuestion()
    {
        var plainBalance = CreatePlainBalance(deductOnWrong: false);
        var config = new GameConfig(new[] { "Alpha", "Beta" }, 0, BotDifficulty.Medium, TestBankBuilder.DefaultFiveCategories, 0, GameMode.Chaos);
        var session = new GameSession(config, plainBalance, TestBankBuilder.CreateSampleBank(), new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());

        // Alpha = 400 (o (0,0)=100 va (0,2)=300 deu roi vao luot chan cua Alpha); Beta = 200 (o (0,1)=200 roi vao luot le cua Beta) -> gap = 200
        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 5; r++)
            {
                session.SelectTile(c, r);
                bool alphaScores = c == 0 && (r == 0 || r == 2) && session.Scoreboard.CurrentTeam.Name == "Alpha";
                bool betaScores = c == 0 && r == 1 && session.Scoreboard.CurrentTeam.Name == "Beta";
                session.SubmitAnswer(alphaScores || betaScores ? 1 : 0);
            }
        }

        Assert.AreEqual(400, session.Scoreboard.Participants[0].Score);
        Assert.AreEqual(200, session.Scoreboard.Participants[1].Score);
        Assert.AreEqual(RoundPhase.Reattempt, session.CurrentPhase);
        Assert.IsNotNull(session.ActiveReattemptQuestion);
        Assert.IsTrue(session.MissedQuestions.Contains(session.ActiveReattemptQuestion!));

        var reattemptRes = session.SubmitAnswer(session.ActiveReattemptQuestion!.CorrectOptionIndex);
        Assert.IsTrue(reattemptRes.WasReattemptQuestion);
        Assert.AreEqual(RoundPhase.Finished, session.CurrentPhase);
        Assert.AreEqual("Beta", session.Scoreboard.GetLeader().Name);
    }

    [TestMethod]
    public void TC17_ReattemptTieBreaker_NoMissedQuestionsAndGapWithin200_FallsBackToPlayedQuestions()
    {
        var plainBalance = CreatePlainBalance(deductOnWrong: false);
        var config = new GameConfig(new[] { "Alpha", "Beta" }, 0, BotDifficulty.Medium, TestBankBuilder.DefaultFiveCategories, 0, GameMode.Chaos);
        var session = new GameSession(config, plainBalance, TestBankBuilder.CreateSampleBank(), new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());

        // Thu tu chon 25 o dung 100% sao cho Alpha = 3800, Beta = 3700 (hieu = 100 <= 200)
        var order = new List<(int c, int r)>();
        for (int c = 0; c < 5; c++) order.Add((c, 4)); // A:+1500, B:+1000
        for (int c = 0; c < 5; c++) order.Add((c, 3)); // A:+800,  B:+1200 -> 2300 vs 2200
        order.Add((0, 1));                             // A:+200 -> 2500
        order.Add((0, 2));                             // B:+300 -> 2500
        for (int c = 1; c < 5; c++) order.Add((c, 2)); // A:+600,  B:+600  -> 3100 vs 3100
        for (int c = 1; c < 5; c++) order.Add((c, 1)); // A:+400,  B:+400  -> 3500 vs 3500
        for (int c = 0; c < 5; c++) order.Add((c, 0)); // A:+300,  B:+200  -> 3800 vs 3700 (gap = 100!)

        foreach (var (c, r) in order)
        {
            session.SelectTile(c, r);
            session.SubmitAnswer(1);
        }

        Assert.AreEqual(0, session.MissedQuestions.Count);
        Assert.AreEqual(3800, session.Scoreboard.Participants[0].Score);
        Assert.AreEqual(3700, session.Scoreboard.Participants[1].Score);
        Assert.AreEqual(RoundPhase.Reattempt, session.CurrentPhase);
        Assert.IsNotNull(session.ActiveReattemptQuestion);
        Assert.IsTrue(session.AnsweredQuestions.Contains(session.ActiveReattemptQuestion!));
    }

    [TestMethod]
    public void TC18_ReattemptTieBreaker_TopTwoGapIs201OrMore_DoesNotTriggerReattempt()
    {
        var plainBalance = CreatePlainBalance(deductOnWrong: false);
        var config = new GameConfig(new[] { "Alpha", "Beta" }, 0, BotDifficulty.Medium, TestBankBuilder.DefaultFiveCategories, 0, GameMode.Classic);
        var session = new GameSession(config, plainBalance, TestBankBuilder.CreateSampleBank(), new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());

        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 5; r++)
            {
                session.SelectTile(c, r);
                int answer = (c == 0 && r == 4 && session.Scoreboard.CurrentTeam.Name == "Alpha") ? 1
                    : (c == 0 && r == 1 && session.Scoreboard.CurrentTeam.Name == "Beta") ? 1
                    : 0;
                session.SubmitAnswer(answer);
            }
        }

        Assert.IsFalse(session.ReattemptTriggered);
        Assert.AreEqual(RoundPhase.Finished, session.CurrentPhase);
    }

    // === 5. LIVE OCP EXTENSION VERIFICATION (0 EDITS TO CORE ENGINE) ===

    [TestMethod]
    public void TC19_LiveOcpExtension_RegisteringCustomTileEffect_WorksWithoutModifyingGameSession()
    {
        var factory = new TileEffectFactory();
        factory.RegisterEffect(TileEffectType.DoubleScore, () => new FlatShieldBonusEffect());

        var balance = new BalanceSettings(
            5, 5, new[] { 100, 200, 300, 400, 500 }, true, 100, 300, 200, 2, 3, 3, 50,
            new Dictionary<BotDifficulty, double> { [BotDifficulty.Easy] = 0.6, [BotDifficulty.Medium] = 0.7, [BotDifficulty.Hard] = 0.9 },
            new Dictionary<TileEffectType, int> { [TileEffectType.DoubleScore] = 25 },
            new Dictionary<TileEffectType, int>());

        var config = new GameConfig(new[] { "Alpha", "Beta" }, 0, BotDifficulty.Easy, TestBankBuilder.DefaultFiveCategories, 0, GameMode.Chaos);
        var session = new GameSession(config, balance, TestBankBuilder.CreateSampleBank(), new FakeRandomProvider(), factory, new BotStrategyFactory());

        session.SelectTile(0, 0);
        var res = session.SubmitAnswer(1);

        Assert.AreEqual(777, res.ScoreAfter);
        Assert.AreEqual("SHIELD BONUS!", res.EffectHeadline);
    }

    [TestMethod]
    public void TC20_GameConfig_StartingTurnIndex_SetsFirstActiveTeamFromDiceRoll()
    {
        var config = new GameConfig(
            new[] { "Alpha", "Beta" },
            botCount: 1,
            BotDifficulty.Medium,
            TestBankBuilder.DefaultFiveCategories,
            30,
            GameMode.Classic,
            startingTurnIndex: 1);

        var session = new GameSession(
            config,
            CreatePlainBalance(deductOnWrong: true),
            TestBankBuilder.CreateSampleBank(),
            new FakeRandomProvider(),
            new TileEffectFactory(),
            new BotStrategyFactory());

        Assert.AreEqual(1, session.Scoreboard.CurrentTurnIndex);
        Assert.AreEqual("Beta", session.Scoreboard.CurrentTeam.Name);
    }

    [TestMethod]
    public void TC21_ClassicMode_NeverTriggersReattemptEvenWhenTopTwoGapWithin200()
    {
        var plainBalance = CreatePlainBalance(deductOnWrong: false);
        var config = new GameConfig(new[] { "Alpha", "Beta" }, 0, BotDifficulty.Medium, TestBankBuilder.DefaultFiveCategories, 0, GameMode.Classic);
        var session = new GameSession(config, plainBalance, TestBankBuilder.CreateSampleBank(), new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());

        // Choi het 25 o voi hieu diem = 100 <= 200 trong Classic Mode -> KHONG duoc mo Reattempt
        for (int c = 0; c < 5; c++)
        {
            for (int r = 0; r < 5; r++)
            {
                session.SelectTile(c, r);
                bool alphaScores = c == 0 && r == 0 && session.Scoreboard.CurrentTeam.Name == "Alpha"; // +100
                session.SubmitAnswer(alphaScores ? 1 : 0);
            }
        }

        Assert.IsFalse(session.ReattemptTriggered);
        Assert.AreEqual(RoundPhase.Finished, session.CurrentPhase);
    }

    private sealed class FlatShieldBonusEffect : ITileEffect
    {
        public TileEffectType EffectType => TileEffectType.DoubleScore;
        public string DisplayName => "Shield Bonus";
        public string BadgeLabel => "+777";

        public TileEffectOutcome Apply(Participant team, int basePointValue, bool isCorrect, BalanceSettings balance, IRandomProvider random)
        {
            team.ApplyScoreDelta(777);
            return new TileEffectOutcome("SHIELD BONUS!", "Custom OCP effect granted +777 pts.");
        }
    }

    private static GameSession CreateClassicSession(string[] humans, int botCount)
    {
        var config = new GameConfig(humans, botCount, BotDifficulty.Medium, TestBankBuilder.DefaultFiveCategories, 30, GameMode.Classic);
        return new GameSession(config, CreatePlainBalance(deductOnWrong: true), TestBankBuilder.CreateSampleBank(), new FakeRandomProvider(), new TileEffectFactory(), new BotStrategyFactory());
    }

    private static BalanceSettings CreatePlainBalance(bool deductOnWrong)
    {
        return new BalanceSettings(
            5, 5, new[] { 100, 200, 300, 400, 500 }, deductOnWrong, 100, 300, 200, 2, 3, 3, 50,
            new Dictionary<BotDifficulty, double> { [BotDifficulty.Easy] = 0.6, [BotDifficulty.Medium] = 0.7, [BotDifficulty.Hard] = 0.9 },
            new Dictionary<TileEffectType, int>(),
            new Dictionary<TileEffectType, int>());
    }
}
