using Jeopardy.Core.AI;
using Jeopardy.Core.Engine;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.Core.Entities;

// Lop co so truu tuong cho moi doi choi (HumanTeam va BotTeam) - the hien quan he Inheritance & LSP
public abstract class Participant
{
    private int _score;
    private bool _isEliminated;
    private bool _isSkipNextTurn;
    private int _correctAnswers;
    private int _wrongAnswers;

    public string Id { get; }
    public string Name { get; }
    public int Score => _score; // So nguyen, co the am
    public bool IsEliminated => _isEliminated;
    public bool IsSkipNextTurn => _isSkipNextTurn;
    public int CorrectAnswers => _correctAnswers;
    public int WrongAnswers => _wrongAnswers;

    // Thuoc tinh da hinh phan biet nguoi choi va bot (khong dung ep kieu is/as)
    public abstract bool IsBot { get; }
    public abstract BotDifficulty? BotDifficultyLevel { get; }

    protected Participant(
        string id,
        string name,
        int initialScore = 0,
        bool isEliminated = false,
        bool isSkipNextTurn = false,
        int correctAnswers = 0,
        int wrongAnswers = 0)
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new ArgumentException("Participant id cannot be empty.", nameof(id));

        Id = id.Trim();
        Name = string.IsNullOrWhiteSpace(name) ? id.Trim() : name.Trim();
        _score = initialScore;
        _isEliminated = isEliminated;
        _isSkipNextTurn = isSkipNextTurn;
        _correctAnswers = Math.Max(0, correctAnswers);
        _wrongAnswers = Math.Max(0, wrongAnswers);
    }

    // Cong hoac tru so nguyen diem (bao ve trang thai khi doi da bi loai)
    public void ApplyScoreDelta(int delta)
    {
        if (_isEliminated) return;
        checked
        {
            _score += delta;
        }
    }

    // Nhan diem hien tai voi he so va lam tron len (Ceiling)
    public int MultiplyScoreCeiling(decimal multiplier)
    {
        if (_isEliminated) return _score;
        int newScore = ScoreCalculator.MultiplyCeiling(_score, multiplier);
        int diff = newScore - _score;
        _score = newScore;
        return diff;
    }

    // Chia diem hien tai voi so chia va lam tron len (Ceiling)
    public int DivideScoreCeiling(decimal divisor)
    {
        if (_isEliminated) return _score;
        int newScore = ScoreCalculator.DivideCeiling(_score, divisor);
        int diff = newScore - _score;
        _score = newScore;
        return diff;
    }

    // Ghi nhan thong ke tra loi dung/sai
    public void RecordAnswerOutcome(bool isCorrect)
    {
        if (isCorrect) _correctAnswers++;
        else _wrongAnswers++;
    }

    // Danh dau doi bi mat luot ke tiep (tu hieu ung LoseTurn)
    public void MarkSkipNextTurn()
    {
        if (!_isEliminated)
            _isSkipNextTurn = true;
    }

    // Tieu thu co mat luot khi den luot cua doi
    public bool ConsumeSkipTurnIfSet()
    {
        if (!_isSkipNextTurn) return false;
        _isSkipNextTurn = false;
        return true;
    }

    // Loai doi ngay lap tuc khoi tro choi (khi tra loi sai Cau hoi Tu than)
    public void Eliminate()
    {
        _isEliminated = true;
        _isSkipNextTurn = false;
    }
}

// Doi nguoi choi that (ke thua tu Participant)
public sealed class HumanTeam : Participant
{
    public override bool IsBot => false;
    public override BotDifficulty? BotDifficultyLevel => null;

    public HumanTeam(
        string id,
        string name,
        int initialScore = 0,
        bool isEliminated = false,
        bool isSkipNextTurn = false,
        int correctAnswers = 0,
        int wrongAnswers = 0)
        : base(id, name, initialScore, isEliminated, isSkipNextTurn, correctAnswers, wrongAnswers)
    {
    }
}

// Doi AI Bot (ke thua Participant, so huu chien luoc IBotDecisionStrategy qua Association - Strategy Pattern)
public sealed class BotTeam : Participant
{
    private IBotDecisionStrategy _strategy;

    public override bool IsBot => true;
    public override BotDifficulty? BotDifficultyLevel => _strategy.Difficulty;
    public IBotDecisionStrategy DecisionStrategy => _strategy;

    public BotTeam(
        string id,
        string name,
        IBotDecisionStrategy strategy,
        int initialScore = 0,
        bool isEliminated = false,
        bool isSkipNextTurn = false,
        int correctAnswers = 0,
        int wrongAnswers = 0)
        : base(id, name, initialScore, isEliminated, isSkipNextTurn, correctAnswers, wrongAnswers)
    {
        _strategy = strategy ?? throw new ArgumentNullException(nameof(strategy));
    }

    // Hoan doi chien luoc AI ngay tai Runtime (Strategy Pattern / OCP)
    public void SetStrategy(IBotDecisionStrategy newStrategy)
    {
        _strategy = newStrategy ?? throw new ArgumentNullException(nameof(newStrategy));
    }

    // Uy quyen cho Strategy chon o cau hoi tiep theo tren bang
    public BoardTile ChooseTile(
        IReadOnlyList<CategoryColumn> columns,
        PlayerScoreboard scoreboard,
        IRandomProvider random)
    {
        return _strategy.ChooseTile(this, columns, scoreboard, random);
    }

    // Uy quyen cho Strategy quyet dinh dap an (xac suat 60%/70%/90%)
    public int ChooseAnswerOption(Question question, IRandomProvider random)
    {
        return _strategy.ChooseAnswerIndex(question, random);
    }
}
