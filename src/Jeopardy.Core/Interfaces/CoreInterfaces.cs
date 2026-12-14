using Jeopardy.Core.Entities;

namespace Jeopardy.Core.Interfaces;

// Giao dien sinh so ngau nhien chuan (DIP) giup tach phu thuoc va viet Unit Test xac dinh
public interface IRandomProvider
{
    // Tra ve so thuc trong doan [0.0, 1.0)
    double NextDouble();

    // Tra ve so nguyen trong doan [minInclusive, maxExclusive)
    int NextInt(int minInclusive, int maxExclusive);
}

// Giao dien tai kho cau hoi tu tep JSON ben ngoai
public interface IQuestionBankLoader
{
    QuestionBank LoadQuestionBank();
}

// Giao dien tai thong so can bang game tu tep balance_config.json
public interface IBalanceConfigLoader
{
    BalanceSettings LoadBalanceSettings();
}

// Giao dien luu/tai toi da 2 phien choi JSON (DIP)
public interface ISaveStorage
{
    IReadOnlyList<SavedSessionSlotInfo> ListSlots();
    void SaveSession(SessionSnapshot snapshot, int? preferredSlot = null);
    SessionSnapshot LoadSession(int slotIndex);
    void DeleteSlot(int slotIndex);
    bool HasAnySavedSession();
}

// Giao dien quan ly bang diem cao Top 3 (cho phep trung diem)
public interface IHighScoreRepository
{
    IReadOnlyList<HighScoreRecord> GetTopScores();
    void RecordWinningScore(string winnerName, int score, GameMode mode);
    void ClearAll();
}

// Giao dien quan ly am thanh BGM (nhac nen 30s delay 3s) va SFX
public interface IAudioService : IDisposable
{
    int VolumePercent { get; }
    bool IsMuted { get; }
    void SetVolume(int volumePercent);
    void SetMuted(bool muted);
    void StartSetupBgmLoop();
    void StopBgm();
    void PlaySfx(SoundEffectType effect);
}
