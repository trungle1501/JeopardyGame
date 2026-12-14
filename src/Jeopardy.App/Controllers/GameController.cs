using Jeopardy.Core.AI;
using Jeopardy.Core.Effects;
using Jeopardy.Core.Engine;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.App.Controllers;

// MVC Controller dieu phoi giua GameSession (Model), cac Repository (Data), AudioService va WinForms Views
public sealed class GameController : IDisposable
{
    private readonly IQuestionBankLoader _questionBankLoader;
    private readonly IBalanceConfigLoader _balanceConfigLoader;
    private readonly ISaveStorage _saveStorage;
    private readonly IHighScoreRepository _highScoreRepository;
    private readonly IRandomProvider _randomProvider;
    private readonly ITileEffectFactory _tileEffectFactory;
    private readonly IBotStrategyFactory _botStrategyFactory;
    private readonly IAudioService _audioService;

    private QuestionBank? _cachedBank;
    private BalanceSettings? _cachedBalance;
    private GameSession? _activeSession;

    public IAudioService Audio => _audioService;
    public IRandomProvider RandomProvider => _randomProvider;
    public GameSession? ActiveSession => _activeSession;

    public GameController(
        IQuestionBankLoader questionBankLoader,
        IBalanceConfigLoader balanceConfigLoader,
        ISaveStorage saveStorage,
        IHighScoreRepository highScoreRepository,
        IRandomProvider randomProvider,
        ITileEffectFactory tileEffectFactory,
        IBotStrategyFactory botStrategyFactory,
        IAudioService audioService)
    {
        _questionBankLoader = questionBankLoader ?? throw new ArgumentNullException(nameof(questionBankLoader));
        _balanceConfigLoader = balanceConfigLoader ?? throw new ArgumentNullException(nameof(balanceConfigLoader));
        _saveStorage = saveStorage ?? throw new ArgumentNullException(nameof(saveStorage));
        _highScoreRepository = highScoreRepository ?? throw new ArgumentNullException(nameof(highScoreRepository));
        _randomProvider = randomProvider ?? throw new ArgumentNullException(nameof(randomProvider));
        _tileEffectFactory = tileEffectFactory ?? throw new ArgumentNullException(nameof(tileEffectFactory));
        _botStrategyFactory = botStrategyFactory ?? throw new ArgumentNullException(nameof(botStrategyFactory));
        _audioService = audioService ?? throw new ArgumentNullException(nameof(audioService));
    }

    // Tai va luu bo nho dem (cache) BalanceSettings tu tep JSON
    public BalanceSettings GetBalanceSettings(bool forceReload = false)
    {
        if (forceReload || _cachedBalance == null)
        {
            _cachedBalance = _balanceConfigLoader.LoadBalanceSettings();
        }
        return _cachedBalance;
    }

    // Tai va cache QuestionBank tu 10 tep JSON chu de
    public QuestionBank GetQuestionBank(bool forceReload = false)
    {
        if (forceReload || _cachedBank == null)
        {
            _cachedBank = _questionBankLoader.LoadQuestionBank();
        }
        return _cachedBank;
    }

    // Chon ngau nhien 5 chu de cho man hinh thiet lap
    public IReadOnlyList<string> PickRandomFiveCategories()
    {
        return GetQuestionBank().PickRandomCategoryIds(5, _randomProvider);
    }

    // Khoi tao phien choi moi hoan toan (don sach phien cu de Replay khong sot rac)
    public GameSession StartNewSession(GameConfig config)
    {
        DetachCurrentSession();
        BalanceSettings balance = GetBalanceSettings(forceReload: true); // Doc lai JSON de ho tro chinh can bang truc tiep
        QuestionBank bank = GetQuestionBank();

        _activeSession = new GameSession(
            config,
            balance,
            bank,
            _randomProvider,
            _tileEffectFactory,
            _botStrategyFactory);

        _activeSession.OnSoundRequested += HandleSessionSoundRequested;
        _audioService.StopBgm();
        return _activeSession;
    }

    // Khoi phuc phien choi tu slot luu (1 hoac 2)
    public GameSession LoadSavedSession(int slotIndex)
    {
        DetachCurrentSession();
        BalanceSettings balance = GetBalanceSettings();
        QuestionBank bank = GetQuestionBank();
        SessionSnapshot snapshot = _saveStorage.LoadSession(slotIndex);

        _activeSession = GameSession.RestoreFromSnapshot(
            snapshot,
            balance,
            bank,
            _randomProvider,
            _tileEffectFactory,
            _botStrategyFactory);

        _activeSession.OnSoundRequested += HandleSessionSoundRequested;
        _audioService.StopBgm();
        return _activeSession;
    }

    // Luu phien dang choi xuong JSON (tu dong ghi de slot cu hon neu da day 2 slot)
    public void SaveCurrentSession()
    {
        if (_activeSession == null) return;
        SessionSnapshot snapshot = _activeSession.CreateSnapshot();
        _saveStorage.SaveSession(snapshot);
    }

    // Ghi nhan diem doi chien thang vao Top 3 High Scores khi ket thuc tran dau
    public void RecordFinalWinnerHighScore()
    {
        if (_activeSession == null) return;
        Participant winner = _activeSession.Scoreboard.GetLeader();
        _highScoreRepository.RecordWinningScore(winner.Name, winner.Score, _activeSession.Config.Mode);
    }

    // Danh sach 2 slot luu phien
    public IReadOnlyList<SavedSessionSlotInfo> GetSaveSlots() => _saveStorage.ListSlots();

    public bool HasAnySavedSession() => _saveStorage.HasAnySavedSession();

    public void DeleteSaveSlot(int slotIndex) => _saveStorage.DeleteSlot(slotIndex);

    // Top 3 diem cao nhat
    public IReadOnlyList<HighScoreRecord> GetTopHighScores() => _highScoreRepository.GetTopScores();

    // Huy dang ky su kien cua phien cu de chong memory leak Observer
    public void DetachCurrentSession()
    {
        if (_activeSession != null)
        {
            _activeSession.OnSoundRequested -= HandleSessionSoundRequested;
            _activeSession = null;
        }
    }

    private void HandleSessionSoundRequested(SoundEffectType sound)
    {
        _audioService.PlaySfx(sound);
    }

    public void Dispose()
    {
        DetachCurrentSession();
        _audioService.Dispose();
    }
}
