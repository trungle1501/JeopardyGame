namespace Jeopardy.Core.Engine;

// Bo tinh toan diem so nguyen (co the am), luon lam tron len bang Math.Ceiling theo yeu cau
public static class ScoreCalculator
{
    // Nhan diem voi mot he so (vi du x2) va lam tron len thanh so nguyen
    public static int MultiplyCeiling(int currentScore, decimal multiplier)
    {
        return (int)Math.Ceiling(currentScore * multiplier);
    }

    // Chia diem cho mot so (vi du /2) va lam tron len (Ceiling, KHONG phai Floor)
    public static int DivideCeiling(int currentScore, decimal divisor)
    {
        if (divisor == 0m)
            throw new DivideByZeroException("Divisor cannot be zero in ScoreCalculator.");
        return (int)Math.Ceiling(currentScore / divisor);
    }

    // Gioi han gia tri cong/tru diem thuong phat trong bien [-maxBound, +maxBound] (toi da 300)
    public static int ClampBonusOrPenalty(int delta, int maxAbsoluteBound)
    {
        int bound = Math.Abs(maxAbsoluteBound);
        return Math.Clamp(delta, -bound, bound);
    }
}
