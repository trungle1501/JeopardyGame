namespace Jeopardy.Core.Exceptions;

// Lop ngoai le goc cua he thong tro choi Jeopardy
public abstract class JeopardyException : Exception
{
    protected JeopardyException(string message) : base(message)
    {
    }

    protected JeopardyException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

// Ngoai le khi tep luu phien choi (JSON) bi hong, thieu truong hoac sai dinh dang
public sealed class SaveCorruptedException : JeopardyException
{
    public SaveCorruptedException(string message) : base(message) { }
    public SaveCorruptedException(string message, Exception inner) : base(message, inner) { }
}

// Ngoai le khi kho cau hoi thieu chu de hoac khong du 5 cau hoi cho moi cot
public sealed class InvalidQuestionBankException : JeopardyException
{
    public InvalidQuestionBankException(string message) : base(message) { }
    public InvalidQuestionBankException(string message, Exception inner) : base(message, inner) { }
}

// Ngoai le khi cau hinh ban choi khong hop le (vi du: 1 team nhung 0 bot, hoac tong > 4)
public sealed class InvalidGameConfigException : JeopardyException
{
    public InvalidGameConfigException(string message) : base(message) { }
}

// Ngoai le khi co gang chuyen trang thai game khong hop le (vi pham Guard cua State Pattern)
public sealed class InvalidGameStateTransitionException : JeopardyException
{
    public InvalidGameStateTransitionException(string message) : base(message) { }
}

// Ngoai le khi nguoi choi chon vao o cau hoi da duoc mo truoc do
public sealed class TileAlreadyAnsweredException : JeopardyException
{
    public TileAlreadyAnsweredException(string message) : base(message) { }
}
