using Jeopardy.Core.AI;
using Jeopardy.Core.Effects;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Jeopardy.Core.Interfaces;
using Jeopardy.Core.States;

namespace Jeopardy.Core.Engine;

// Context cua State Pattern & Subject cua Observer Pattern - dieu phoi toan bo Turn Loop thuan C# (0% WinForms)
public sealed class GameSession
{
    private readonly List<CategoryColumn> _columns;
    private readonly List<Question> _answeredQuestions;
    private readonly List<Question> _missedQuestions;
    private readonly IRandomProvider _random;
    private readonly ReattemptSelector _reattemptSelector;

    private GameRoundState _currentState;

    // Cac su kien Observer Pattern de View va Audio lang nghe ma Core khong biet UI ton tai
    public event Action<RoundPhase>? OnStateChanged;
    public event Action? OnBoardUpdated;
    public event Action? OnScoreboardUpdated;
    public event Action<TurnResolutionResult>? OnTurnResolved;
    public event Action<SoundEffectType>? OnSoundRequested;
    public event Action<Question, Participant>? OnReattemptStarted;
    public event Action<IReadOnlyList<Participant>>? OnGameFinished;

    public GameConfig Config { get; }
    public BalanceSettings Balance { get; }
    public PlayerScoreboard Scoreboard { get; }
    public IReadOnlyList<CategoryColumn> Columns => _columns.AsReadOnly();
    public GameRoundState CurrentState => _currentState;
    public RoundPhase CurrentPhase => _currentState.Phase;
    public BoardTile? ActiveTile { get; private set; }
    public Question? ActiveReattemptQuestion { get; private set; }
    public bool ReattemptTriggered { get; private set; }
    public int RemainingTilesCount => _columns.Sum(c => c.RemainingTileCount);
    public IReadOnlyList<Question> AnsweredQuestions => _answeredQuestions.AsReadOnly();
    public IReadOnlyList<Question> MissedQuestions => _missedQuestions.AsReadOnly();

    // Khoi tao phien choi moi hoan toan (Composition 5 CategoryColumn)
    public GameSession(
        GameConfig config,
        BalanceSettings balance,
        QuestionBank questionBank,
        IRandomProvider random,
        ITileEffectFactory effectFactory,
        IBotStrategyFactory botStrategyFactory)
    {
        Config = config ?? throw new ArgumentNullException(nameof(config));
        Balance = balance ?? throw new ArgumentNullException(nameof(balance));
        if (questionBank == null) throw new ArgumentNullException(nameof(questionBank));
        _random = random ?? throw new ArgumentNullException(nameof(random));
        if (effectFactory == null) throw new ArgumentNullException(nameof(effectFactory));
        if (botStrategyFactory == null) throw new ArgumentNullException(nameof(botStrategyFactory));

        var generator = new BoardGenerator(effectFactory);
        _columns = generator.GenerateBoard(questionBank, config.SelectedCategoryIds, config.Mode, balance, random);
        Scoreboard = BuildInitialScoreboard(config, balance, botStrategyFactory);
        _answeredQuestions = new List<Question>(25);
        _missedQuestions = new List<Question>(25);
        _reattemptSelector = new ReattemptSelector();
        _currentState = new SelectingTileState();
    }

    // Constructor noi bo dung de khoi phuc 100% trang thai tu SessionSnapshot JSON
    private GameSession(
        GameConfig config,
        BalanceSettings balance,
        List<CategoryColumn> columns,
        PlayerScoreboard scoreboard,
        List<Question> answeredQuestions,
        List<Question> missedQuestions,
        GameRoundState restoredState,
        BoardTile? activeTile,
        Question? activeReattemptQuestion,
        bool reattemptTriggered,
        IRandomProvider random)
    {
        Config = config;
        Balance = balance;
        _columns = columns;
        Scoreboard = scoreboard;
        _answeredQuestions = answeredQuestions;
        _missedQuestions = missedQuestions;
        _currentState = restoredState;
        ActiveTile = activeTile;
        ActiveReattemptQuestion = activeReattemptQuestion;
        ReattemptTriggered = reattemptTriggered;
        _random = random;
        _reattemptSelector = new ReattemptSelector();
    }

    // Lay mot o tren bang theo toa do (col, row)
    public BoardTile GetTile(int columnIndex, int rowIndex)
    {
        if (columnIndex < 0 || columnIndex >= _columns.Count)
            throw new ArgumentOutOfRangeException(nameof(columnIndex), "Column index must be 0..4.");
        return _columns[columnIndex].GetTile(rowIndex);
    }

    // Hanh dong nguoi choi / bot chon o tren bang (uy quyen cho State hien tai)
    public void SelectTile(int columnIndex, int rowIndex)
    {
        _currentState.SelectTile(this, columnIndex, rowIndex);
    }

    // Xac nhan da doc canh bao Dau lau de buoc vao tra loi Cau hoi Tu than
    public void AcknowledgeDeathWarning()
    {
        _currentState.AcknowledgeDeathWarning(this);
    }

    // Gui dap an tra loi (0..3) hoac het gio (isTimedOut = true)
    public TurnResolutionResult SubmitAnswer(int selectedOptionIndex, bool isTimedOut = false)
    {
        return _currentState.SubmitAnswer(this, selectedOptionIndex, isTimedOut);
    }

    // AI Bot tu dong chon o phu hop theo chien luoc cua no (chi hop le khi den luot Bot)
    public BoardTile SelectTileForCurrentBot()
    {
        if (CurrentPhase != RoundPhase.SelectingTile)
            throw new InvalidGameStateTransitionException("Bot can only select a tile during SelectingTile state.");

        if (Scoreboard.CurrentTeam is not BotTeam bot)
            throw new InvalidGameStateTransitionException("Current team is not a Bot.");

        BoardTile chosen = bot.ChooseTile(_columns, Scoreboard, _random);
        SelectTile(chosen.ColumnIndex, chosen.RowIndex);
        return chosen;
    }

    // AI Bot tu dong quyet dinh dap an (60% / 70% / 90%) cho cau hoi dang mo
    public TurnResolutionResult SubmitAnswerForCurrentBot()
    {
        if (Scoreboard.CurrentTeam is not BotTeam bot)
            throw new InvalidGameStateTransitionException("Current team is not a Bot.");

        Question question = CurrentPhase switch
        {
            RoundPhase.AnsweringClue when ActiveTile != null => ActiveTile.Question,
            RoundPhase.Reattempt when ActiveReattemptQuestion != null => ActiveReattemptQuestion,
            _ => throw new InvalidGameStateTransitionException($"Bot cannot answer during state '{CurrentPhase}'.")
        };

        int choice = bot.ChooseAnswerOption(question, _random);
        return SubmitAnswer(choice, isTimedOut: false);
    }

    // Ket thuc som phien choi (nut End Game / nut X)
    public void EndSessionEarly()
    {
        _currentState.EndSessionEarly(this);
    }

    // Chuyen doi trang thai an toan va phat su kien Observer
    internal void TransitionTo(GameRoundState nextState)
    {
        _currentState = nextState ?? throw new ArgumentNullException(nameof(nextState));
        OnStateChanged?.Invoke(_currentState.Phase);
    }

    internal void SetActiveTile(BoardTile tile)
    {
        ActiveTile = tile;
    }

    internal void NotifySoundRequested(SoundEffectType sound)
    {
        OnSoundRequested?.Invoke(sound);
    }

    // Xu ly luot tra loi o tren bang 5x5: Validate -> Apply ITileEffect -> Resolve Win/Reattempt/NextTurn
    internal TurnResolutionResult ResolveActiveTileAnswer(BoardTile tile, int selectedOptionIndex, bool isTimedOut)
    {
        Participant team = Scoreboard.CurrentTeam;
        int scoreBefore = team.Score;
        bool isCorrect = !isTimedOut && tile.Question.IsCorrectOption(selectedOptionIndex);

        tile.MarkAnswered(isCorrect);
        team.RecordAnswerOutcome(isCorrect);
        _answeredQuestions.Add(tile.Question);
        if (!isCorrect)
        {
            _missedQuestions.Add(tile.Question);
        }

        // Ap dung Strategy ITileEffect da hinh (0 if/switch tren EffectType!)
        TileEffectOutcome outcome = tile.Effect.Apply(team, tile.PointValue, isCorrect, Balance, _random);
        tile.RecordClaimInfo(team.Name, team.Score - scoreBefore);

        NotifySoundRequested(isCorrect ? SoundEffectType.AnswerCorrect : SoundEffectType.AnswerWrong);
        ActiveTile = null;

        // Kiem tra dieu kien ket thuc som (chi con <= 1 doi song sot sau Cau hoi Tu than)
        IReadOnlyList<string> skipped = Array.Empty<string>();
        bool gameEndedNow = false;
        bool startedReattemptNow = false;

        if (Scoreboard.HasOneOrFewerSurvivors())
        {
            gameEndedNow = true;
        }
        else if (RemainingTilesCount == 0)
        {
            // Chi che do Chaos moi co vong Reattempt khi het 25 o va Top 1 - Top 2 <= 200 diem
            if (Config.Mode == GameMode.Chaos && !ReattemptTriggered && Scoreboard.ShouldTriggerReattempt(Balance.ReattemptScoreGapThreshold))
            {
                startedReattemptNow = true;
            }
            else
            {
                gameEndedNow = true;
            }
        }
        else
        {
            skipped = Scoreboard.AdvanceToNextActiveTurn();
        }

        var result = new TurnResolutionResult(
            teamId: team.Id,
            teamName: team.Name,
            isBotTurn: team.IsBot,
            questionId: tile.Question.Id,
            selectedOptionIndex: isTimedOut ? -1 : selectedOptionIndex,
            correctOptionIndex: tile.Question.CorrectOptionIndex,
            isCorrect: isCorrect,
            isTimedOut: isTimedOut,
            appliedEffect: tile.EffectType,
            scoreBefore: scoreBefore,
            scoreAfter: team.Score,
            teamEliminated: outcome.TeamEliminated,
            teamLostNextTurn: outcome.TeamLostNextTurn,
            wasReattemptQuestion: false,
            effectHeadline: isTimedOut ? "TIME'S UP!" : outcome.Headline,
            summaryMessage: isTimedOut ? $"{team.Name} ran out of time! {outcome.Description}" : outcome.Description,
            skippedTeamsOnAdvance: skipped);

        OnBoardUpdated?.Invoke();
        OnScoreboardUpdated?.Invoke();
        OnTurnResolved?.Invoke(result);

        if (gameEndedNow)
        {
            FinishGameAndNotify();
        }
        else if (startedReattemptNow)
        {
            BeginReattemptRound();
        }
        else
        {
            TransitionTo(new SelectingTileState());
        }

        return result;
    }

    // Xu ly cau hoi Reattempt (Tie-breaker) giua 2 doi dan dau
    internal TurnResolutionResult ResolveReattemptAnswer(Question question, int selectedOptionIndex, bool isTimedOut)
    {
        Participant contender = Scoreboard.CurrentTeam;
        int scoreBefore = contender.Score;
        bool isCorrect = !isTimedOut && question.IsCorrectOption(selectedOptionIndex);

        contender.RecordAnswerOutcome(isCorrect);

        // Reattempt tie-breaker: dung +300 diem (du vuot nguong 200 de phan thang bai), sai -150 diem
        int reattemptReward = 300;
        int reattemptPenalty = 150;
        string headline;
        string summary;

        if (isCorrect)
        {
            contender.ApplyScoreDelta(reattemptReward);
            headline = "REATTEMPT VICTORY!";
            summary = $"{contender.Name} nailed the Reattempt question for +{reattemptReward} pts!";
            NotifySoundRequested(SoundEffectType.AnswerCorrect);
        }
        else
        {
            contender.ApplyScoreDelta(-reattemptPenalty);
            headline = isTimedOut ? "REATTEMPT TIME'S UP!" : "REATTEMPT MISSED!";
            summary = $"{contender.Name} missed the Reattempt tie-breaker (-{reattemptPenalty} pts).";
            NotifySoundRequested(SoundEffectType.AnswerWrong);
        }

        ActiveReattemptQuestion = null;

        var result = new TurnResolutionResult(
            teamId: contender.Id,
            teamName: contender.Name,
            isBotTurn: contender.IsBot,
            questionId: question.Id,
            selectedOptionIndex: isTimedOut ? -1 : selectedOptionIndex,
            correctOptionIndex: question.CorrectOptionIndex,
            isCorrect: isCorrect,
            isTimedOut: isTimedOut,
            appliedEffect: TileEffectType.Standard,
            scoreBefore: scoreBefore,
            scoreAfter: contender.Score,
            teamEliminated: false,
            teamLostNextTurn: false,
            wasReattemptQuestion: true,
            effectHeadline: headline,
            summaryMessage: summary);

        OnScoreboardUpdated?.Invoke();
        OnTurnResolved?.Invoke(result);
        FinishGameAndNotify();

        return result;
    }

    // Xuat anh chup 100% trang thai phien choi de luu xuong JSON
    public SessionSnapshot CreateSnapshot()
    {
        var participants = Scoreboard.Participants.Select(p => new ParticipantSnapshot
        {
            Id = p.Id,
            Name = p.Name,
            IsBot = p.IsBot,
            BotDifficulty = p.BotDifficultyLevel,
            Score = p.Score,
            IsEliminated = p.IsEliminated,
            IsSkipNextTurn = p.IsSkipNextTurn,
            CorrectAnswers = p.CorrectAnswers,
            WrongAnswers = p.WrongAnswers
        }).ToList();

        var columns = _columns.Select(c => new ColumnSnapshot
        {
            ColumnIndex = c.ColumnIndex,
            CategoryId = c.CategoryId,
            CategoryName = c.CategoryName,
            Tiles = c.Tiles.Select(t => new TileSnapshot
            {
                RowIndex = t.RowIndex,
                PointValue = t.PointValue,
                QuestionId = t.Question.Id,
                EffectType = t.EffectType,
                IsAnswered = t.IsAnswered,
                WasAnsweredIncorrectly = t.WasAnsweredIncorrectly,
                AnsweredByTeamName = t.AnsweredByTeamName,
                LastScoreDelta = t.LastScoreDelta
            }).ToList()
        }).ToList();

        // Khi luu giua chung, chuan hoa phase ve SelectingTile (tru khi dang o Reattempt/Finished)
        RoundPhase savedPhase = CurrentPhase is RoundPhase.DeathWarning or RoundPhase.AnsweringClue
            ? RoundPhase.SelectingTile
            : CurrentPhase;

        return new SessionSnapshot
        {
            SchemaVersion = 1,
            SavedAtUtc = DateTime.UtcNow,
            Mode = Config.Mode,
            BotDifficulty = Config.BotDifficulty,
            TimerSeconds = Config.TimerSeconds,
            CurrentPhase = savedPhase,
            CurrentTurnIndex = Scoreboard.CurrentTurnIndex,
            ReattemptTriggered = ReattemptTriggered,
            ActiveReattemptQuestionId = savedPhase == RoundPhase.Reattempt ? ActiveReattemptQuestion?.Id : null,
            Participants = participants,
            Columns = columns,
            AnsweredQuestionIds = _answeredQuestions.Select(q => q.Id).ToList(),
            MissedQuestionIds = _missedQuestions.Select(q => q.Id).ToList()
        };
    }

    // Khoi phuc 100% phien choi tu SessionSnapshot JSON (kiểm tra day du tinh toan ven du lieu)
    public static GameSession RestoreFromSnapshot(
        SessionSnapshot snapshot,
        BalanceSettings balance,
        QuestionBank questionBank,
        IRandomProvider random,
        ITileEffectFactory effectFactory,
        IBotStrategyFactory botStrategyFactory)
    {
        if (snapshot == null)
            throw new SaveCorruptedException("Save snapshot is null.");
        if (snapshot.Participants == null || snapshot.Participants.Count < 2 || snapshot.Participants.Count > 4)
            throw new SaveCorruptedException("Save file has invalid participant count (must be 2..4).");
        if (snapshot.Participants.Any(p => p == null))
            throw new SaveCorruptedException("Save file contains a null participant entry.");
        if (snapshot.Columns == null || snapshot.Columns.Count != 5)
            throw new SaveCorruptedException("Save file must contain exactly 5 category columns.");
        if (snapshot.Columns.Any(c => c == null))
            throw new SaveCorruptedException("Save file contains a null column entry.");

        var humanNames = snapshot.Participants.Where(p => !p.IsBot).Select(p => p.Name).ToList();
        int botCount = snapshot.Participants.Count(p => p.IsBot);
        if (humanNames.Count < 1)
            throw new SaveCorruptedException("Save file must contain at least 1 human team.");

        var botDiffs = snapshot.Participants
            .Where(p => p.IsBot)
            .Select(p => p.BotDifficulty ?? snapshot.BotDifficulty)
            .ToList();
        var categoryIds = snapshot.Columns.OrderBy(c => c.ColumnIndex).Select(c => c.CategoryId).ToList();
        var config = new GameConfig(humanNames, botCount, snapshot.BotDifficulty, categoryIds, snapshot.TimerSeconds, snapshot.Mode, botDifficulties: botDiffs);

        // Khoi phuc danh sach doi choi
        var restoredParticipants = new List<Participant>(snapshot.Participants.Count);
        foreach (var ps in snapshot.Participants)
        {
            if (ps.IsBot)
            {
                BotDifficulty diff = ps.BotDifficulty ?? snapshot.BotDifficulty;
                IBotDecisionStrategy strategy = botStrategyFactory.Create(diff, balance);
                restoredParticipants.Add(new BotTeam(ps.Id, ps.Name, strategy, ps.Score, ps.IsEliminated, ps.IsSkipNextTurn, ps.CorrectAnswers, ps.WrongAnswers));
            }
            else
            {
                restoredParticipants.Add(new HumanTeam(ps.Id, ps.Name, ps.Score, ps.IsEliminated, ps.IsSkipNextTurn, ps.CorrectAnswers, ps.WrongAnswers));
            }
        }

        if (snapshot.CurrentTurnIndex < 0 || snapshot.CurrentTurnIndex >= restoredParticipants.Count)
            throw new SaveCorruptedException("Save file has out-of-range CurrentTurnIndex.");

        var scoreboard = new PlayerScoreboard(restoredParticipants, snapshot.CurrentTurnIndex);

        // Khoi phuc 5 cot x 5 o
        var restoredColumns = new List<CategoryColumn>(5);
        foreach (var cs in snapshot.Columns.OrderBy(c => c.ColumnIndex))
        {
            if (cs.Tiles == null || cs.Tiles.Count != 5)
                throw new SaveCorruptedException($"Column '{cs.CategoryName}' in save file does not have 5 tiles.");

            var orderedTiles = cs.Tiles.OrderBy(t => t.RowIndex).ToList();
            var questions = new List<Question>(5);
            var effects = new List<ITileEffect>(5);
            var points = new List<int>(5);
            var answeredFlags = new List<bool>(5);
            var missedFlags = new List<bool>(5);
            var answeredByNames = new List<string?>(5);
            var lastDeltas = new List<int>(5);

            foreach (var ts in orderedTiles)
            {
                if (ts == null)
                    throw new SaveCorruptedException($"Column '{cs.CategoryName}' in save file contains a null tile entry.");
                if (ts.PointValue < 100 || ts.PointValue > 500 || ts.PointValue % 100 != 0)
                    throw new SaveCorruptedException($"Tile in column '{cs.CategoryName}' has invalid point value ({ts.PointValue}).");

                Question q = questionBank.FindQuestionById(ts.QuestionId)
                    ?? throw new SaveCorruptedException($"Question '{ts.QuestionId}' referenced in save file was not found in QuestionBank.");

                questions.Add(q);
                effects.Add(effectFactory.Create(ts.EffectType));
                points.Add(ts.PointValue);
                answeredFlags.Add(ts.IsAnswered);
                missedFlags.Add(ts.WasAnsweredIncorrectly);
                answeredByNames.Add(ts.AnsweredByTeamName);
                lastDeltas.Add(ts.LastScoreDelta);
            }

            restoredColumns.Add(new CategoryColumn(
                cs.ColumnIndex, cs.CategoryId, cs.CategoryName, questions, effects, points, answeredFlags, missedFlags, answeredByNames, lastDeltas));
        }

        var answeredList = new List<Question>();
        foreach (string qid in snapshot.AnsweredQuestionIds ?? Enumerable.Empty<string>())
        {
            var found = questionBank.FindQuestionById(qid);
            if (found != null) answeredList.Add(found);
        }

        var missedList = new List<Question>();
        foreach (string qid in snapshot.MissedQuestionIds ?? Enumerable.Empty<string>())
        {
            var found = questionBank.FindQuestionById(qid);
            if (found != null) missedList.Add(found);
        }

        Question? activeReattempt = null;
        GameRoundState state;
        int remainingCount = restoredColumns.Sum(c => c.RemainingTileCount);
        if (snapshot.CurrentPhase == RoundPhase.Reattempt)
        {
            if (string.IsNullOrWhiteSpace(snapshot.ActiveReattemptQuestionId))
                throw new SaveCorruptedException("Reattempt save state is missing ActiveReattemptQuestionId.");
            activeReattempt = questionBank.FindQuestionById(snapshot.ActiveReattemptQuestionId)
                ?? throw new SaveCorruptedException("Reattempt question in save file was not found.");
            state = new ReattemptState();
        }
        else if (snapshot.CurrentPhase == RoundPhase.Finished)
        {
            state = new RoundFinishedState();
        }
        else
        {
            if (remainingCount == 0)
                throw new SaveCorruptedException("Save file is in SelectingTile phase but has 0 remaining clues.");
            state = new SelectingTileState();
        }

        return new GameSession(
            config,
            balance,
            restoredColumns,
            scoreboard,
            answeredList,
            missedList,
            state,
            activeTile: null,
            activeReattemptQuestion: activeReattempt,
            reattemptTriggered: snapshot.ReattemptTriggered,
            random: random);
    }

    private void BeginReattemptRound()
    {
        ReattemptTriggered = true;
        ActiveReattemptQuestion = _reattemptSelector.SelectReattemptQuestion(_missedQuestions, _answeredQuestions, _random);

        // Cho doi xep thu 2 trong Top 2 (doi bam duoi trong pham vi <= 200 diem) quyen tra loi Reattempt lat keo
        var topTwo = Scoreboard.GetTopTwoActiveContenders();
        Participant challenger = topTwo.Count >= 2 ? topTwo[1] : topTwo[0];
        int challengerIndex = -1;
        for (int i = 0; i < Scoreboard.Participants.Count; i++)
        {
            if (Scoreboard.Participants[i].Id == challenger.Id)
            {
                challengerIndex = i;
                break;
            }
        }
        if (challengerIndex >= 0)
        {
            Scoreboard.SetCurrentTurnIndex(challengerIndex);
        }

        TransitionTo(new ReattemptState());
        OnScoreboardUpdated?.Invoke();
        OnReattemptStarted?.Invoke(ActiveReattemptQuestion, Scoreboard.CurrentTeam);
    }

    private void FinishGameAndNotify()
    {
        TransitionTo(new RoundFinishedState());
        NotifySoundRequested(SoundEffectType.PodiumFanfare);
        OnGameFinished?.Invoke(Scoreboard.GetRankedStandings());
    }

    private static PlayerScoreboard BuildInitialScoreboard(
        GameConfig config,
        BalanceSettings balance,
        IBotStrategyFactory botStrategyFactory)
    {
        var participants = new List<Participant>(config.TotalParticipants);
        for (int i = 0; i < config.HumanTeamNames.Count; i++)
        {
            participants.Add(new HumanTeam($"team_{i + 1}", config.HumanTeamNames[i]));
        }

        for (int b = 0; b < config.BotCount; b++)
        {
            BotDifficulty diff = config.BotDifficulties[b];
            IBotDecisionStrategy strategy = botStrategyFactory.Create(diff, balance);
            participants.Add(new BotTeam($"bot_{b + 1}", $"Bot {b + 1} ({diff})", strategy));
        }

        return new PlayerScoreboard(participants, startingTurnIndex: config.StartingTurnIndex);
    }
}
