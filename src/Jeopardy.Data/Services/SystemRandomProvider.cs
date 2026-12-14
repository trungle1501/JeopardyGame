using System.Security.Cryptography;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.Data.Services;

// Bo sinh so ngau nhien chuan khong thien lech dung RandomNumberGenerator / Random.Shared (DIP)
public sealed class SystemRandomProvider : IRandomProvider
{
    // Sinh so thuc phan bo deu chinh xac trong [0.0, 1.0) su dung 53-bit ngau nhien tu CSPRNG
    public double NextDouble()
    {
        Span<byte> bytes = stackalloc byte[8];
        RandomNumberGenerator.Fill(bytes);
        ulong ul = BitConverter.ToUInt64(bytes) >> 11; // 53 bit mantissa chuan IEEE-754
        return ul / (double)(1UL << 53);
    }

    // Sinh so nguyen phan bo deu trong [minInclusive, maxExclusive) khong bi modulo bias
    public int NextInt(int minInclusive, int maxExclusive)
    {
        if (minInclusive >= maxExclusive)
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be greater than minInclusive.");

        return RandomNumberGenerator.GetInt32(minInclusive, maxExclusive);
    }
}
