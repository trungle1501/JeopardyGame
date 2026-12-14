namespace Jeopardy.Core.Entities;

// Enum dinh nghia cac loai hieu ung o cau hoi tren bang 5x5
public enum TileEffectType
{
    Standard = 0,
    DoubleScore = 1,
    HalveScore = 2,
    LoseTurn = 3,
    BonusOrPenalty = 4,
    DeathQuestion = 5
}

// Enum dinh nghia muc do thong minh cua AI Bot (60% / 70% / 90%)
public enum BotDifficulty
{
    Easy = 0,
    Medium = 1,
    Hard = 2
}

// Enum dinh nghia che do choi (Classic vs Chaos co nhieu o dac biet)
public enum GameMode
{
    Classic = 0,
    Chaos = 1
}

// Enum dinh nghia trang thai vong choi dung cho State Pattern va luu JSON
public enum RoundPhase
{
    SelectingTile = 0,
    DeathWarning = 1,
    AnsweringClue = 2,
    Reattempt = 3,
    Finished = 4
}

// Enum dinh nghia cac hieu ung am thanh trong game
public enum SoundEffectType
{
    TileSelect = 0,
    AnswerCorrect = 1,
    AnswerWrong = 2,
    DeathAlarm = 3,
    PodiumFanfare = 4
}
