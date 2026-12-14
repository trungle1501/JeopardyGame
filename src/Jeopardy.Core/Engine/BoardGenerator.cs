using Jeopardy.Core.Effects;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.Core.Engine;

// Thuat toan sinh bang 5x5 va phan bo o dac biet can bang bang Fisher-Yates (O(C * R))
public sealed class BoardGenerator
{
    private readonly ITileEffectFactory _effectFactory;

    public BoardGenerator(ITileEffectFactory effectFactory)
    {
        _effectFactory = effectFactory ?? throw new ArgumentNullException(nameof(effectFactory));
    }

    // Tao 5 cot CategoryColumn (25 o) va phan bo o dac biet theo thong so balance_config.json
    public List<CategoryColumn> GenerateBoard(
        QuestionBank questionBank,
        IReadOnlyList<string> selectedCategoryIds,
        GameMode mode,
        BalanceSettings balance,
        IRandomProvider random)
    {
        if (questionBank == null) throw new ArgumentNullException(nameof(questionBank));
        if (selectedCategoryIds == null || selectedCategoryIds.Count != 5)
            throw new InvalidGameConfigException("BoardGenerator requires exactly 5 category IDs.");
        if (balance == null) throw new ArgumentNullException(nameof(balance));
        if (random == null) throw new ArgumentNullException(nameof(random));

        // Buoc 1: Tao mang 25 hieu ung mac dinh (Standard) va gan so luong o dac biet theo cau hinh
        TileEffectType[] effectGrid = BuildBalancedEffectGrid(mode, balance, random);

        // Buoc 2: Sinh 5 cot chu de, moi cot 5 cau hoi tu 100..500 khong trung lap
        var columns = new List<CategoryColumn>(5);
        for (int col = 0; col < 5; col++)
        {
            CategoryPack pack = questionBank.GetCategory(selectedCategoryIds[col]);
            IReadOnlyList<Question> fiveQuestions = pack.DrawFiveOrderedQuestions(random, balance.PointValues);

            var columnEffects = new List<ITileEffect>(5);
            for (int row = 0; row < 5; row++)
            {
                TileEffectType type = effectGrid[col * 5 + row];
                columnEffects.Add(_effectFactory.Create(type));
            }

            columns.Add(new CategoryColumn(
                columnIndex: col,
                categoryId: pack.CategoryId,
                categoryName: pack.CategoryName,
                orderedQuestions: fiveQuestions,
                orderedEffects: columnEffects,
                pointValues: balance.PointValues));
        }

        return columns;
    }

    // Phan bo ngau nhien cac o dac biet bang Fisher-Yates (O(25)) va dam bao khong vuot qua 25 o
    private static TileEffectType[] BuildBalancedEffectGrid(
        GameMode mode,
        BalanceSettings balance,
        IRandomProvider random)
    {
        const int totalTiles = 25;
        var effects = new TileEffectType[totalTiles];
        Array.Fill(effects, TileEffectType.Standard);

        var counts = balance.GetSpecialTileCounts(mode);
        int cursor = 0;
        foreach (var kvp in counts)
        {
            if (kvp.Key == TileEffectType.Standard || kvp.Value <= 0)
                continue;

            for (int i = 0; i < kvp.Value && cursor < totalTiles; i++)
            {
                effects[cursor++] = kvp.Key;
            }
        }

        // Tron deu bang Fisher-Yates Shuffle (do phuc tap O(N), khong thien lech)
        for (int i = totalTiles - 1; i > 0; i--)
        {
            int j = random.NextInt(0, i + 1);
            (effects[i], effects[j]) = (effects[j], effects[i]);
        }

        return effects;
    }
}
