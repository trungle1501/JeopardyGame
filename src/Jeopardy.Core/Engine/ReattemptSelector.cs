using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.Core.Engine;

// Thuat toan chon cau hoi Reattempt (Tie-breaker) khi 2 doi cao nhat chenh nhau khong qua 200 diem
public sealed class ReattemptSelector
{
    // Uu tien chon ngau nhien 1 cau da xuat hien va tung co doi tra loi sai;
    // neu ca phien khong ai tra loi sai thi chon ngau nhien 1 cau bat ky da xuat hien trong phien (O(N))
    public Question SelectReattemptQuestion(
        IReadOnlyList<Question> missedQuestions,
        IReadOnlyList<Question> allPlayedQuestions,
        IRandomProvider random)
    {
        if (random == null) throw new ArgumentNullException(nameof(random));

        if (missedQuestions != null && missedQuestions.Count > 0)
        {
            int idx = random.NextInt(0, missedQuestions.Count);
            return missedQuestions[idx];
        }

        if (allPlayedQuestions != null && allPlayedQuestions.Count > 0)
        {
            int idx = random.NextInt(0, allPlayedQuestions.Count);
            return allPlayedQuestions[idx];
        }

        throw new InvalidGameStateTransitionException("Cannot select a Reattempt question when no questions have been played.");
    }
}
