using Jeopardy.Core.Entities;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.Core.Tests;

// Fake bo sinh so ngau nhien xac dinh cho Unit Test (DIP - khong phu thuoc Random he thong)
internal sealed class FakeRandomProvider : IRandomProvider
{
    private readonly Queue<double> _doubles = new();
    private readonly Queue<int> _ints = new();
    private readonly double _defaultDouble;
    private readonly int _defaultInt;

    public FakeRandomProvider(double defaultDouble = 0.0, int defaultInt = 0)
    {
        _defaultDouble = defaultDouble;
        _defaultInt = defaultInt;
    }

    public FakeRandomProvider EnqueueDoubles(params double[] values)
    {
        foreach (double v in values) _doubles.Enqueue(v);
        return this;
    }

    public FakeRandomProvider EnqueueInts(params int[] values)
    {
        foreach (int v in values) _ints.Enqueue(v);
        return this;
    }

    public double NextDouble()
    {
        return _doubles.Count > 0 ? _doubles.Dequeue() : _defaultDouble;
    }

    public int NextInt(int minInclusive, int maxExclusive)
    {
        int raw = _ints.Count > 0 ? _ints.Dequeue() : _defaultInt;
        if (raw < minInclusive) return minInclusive;
        if (raw >= maxExclusive) return maxExclusive - 1;
        return raw;
    }
}

// Helper tao nhanh QuestionBank chuan 5 chu de x 5 cau hoi cho Unit Test
internal static class TestBankBuilder
{
    public static QuestionBank CreateSampleBank(int categoryCount = 5)
    {
        var packs = new List<CategoryPack>();
        int[] points = { 100, 200, 300, 400, 500 };

        for (int c = 1; c <= categoryCount; c++)
        {
            string catId = $"cat_{c}";
            string catName = $"Category {c}";
            var questions = new List<Question>();
            for (int r = 0; r < 5; r++)
            {
                questions.Add(new Question(
                    id: $"{catId}_q{r + 1}",
                    categoryId: catId,
                    categoryName: catName,
                    prompt: $"Sample clue {c}-{r + 1}?",
                    options: new[] { "Option A", "Option B", "Option C", "Option D" },
                    correctOptionIndex: 1,
                    pointValue: points[r]));
            }
            packs.Add(new CategoryPack(catId, catName, questions));
        }

        return new QuestionBank(packs);
    }

    public static IReadOnlyList<string> DefaultFiveCategories => new[] { "cat_1", "cat_2", "cat_3", "cat_4", "cat_5" };
}
