using Jeopardy.Core.Exceptions;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.Core.Entities;

// Thuc the mo ta mot goi chu de cau hoi (Aggregation trong QuestionBank)
public sealed class CategoryPack
{
    private readonly List<Question> _questions;

    public string CategoryId { get; }
    public string CategoryName { get; }
    public IReadOnlyList<Question> Questions => _questions.AsReadOnly();

    public CategoryPack(string categoryId, string categoryName, IEnumerable<Question> questions)
    {
        if (string.IsNullOrWhiteSpace(categoryId))
            throw new InvalidQuestionBankException("CategoryPack id cannot be empty.");

        var list = questions?.ToList() ?? throw new InvalidQuestionBankException($"Category '{categoryId}' has null questions.");
        if (list.Count < 5)
            throw new InvalidQuestionBankException($"Category '{categoryName}' must have at least 5 questions (found {list.Count}).");
        if (list.Any(q => q == null))
            throw new InvalidQuestionBankException($"Category '{categoryName}' contains a null question entry.");
        int uniqueIdCount = list.Select(q => q.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        if (uniqueIdCount < 5)
            throw new InvalidQuestionBankException($"Category '{categoryName}' must have at least 5 unique question IDs (found {uniqueIdCount}).");

        CategoryId = categoryId.Trim();
        CategoryName = string.IsNullOrWhiteSpace(categoryName) ? CategoryId : categoryName.Trim();
        _questions = list;
    }

    // Chon ngau nhien 5 cau hoi khong trung lap tu goi chu de bang Fisher-Yates, sap xep theo muc diem 100..500
    public IReadOnlyList<Question> DrawFiveOrderedQuestions(IRandomProvider random, IReadOnlyList<int> pointValues)
    {
        if (random == null) throw new ArgumentNullException(nameof(random));
        if (pointValues == null || pointValues.Count != 5)
            throw new InvalidGameConfigException("PointValues must contain 5 tiers.");

        var selected = new List<Question>(5);
        var usedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Uu tien chon cau hoi dung muc diem truoc, sau do moi bu tu pool con lai
        for (int tier = 0; tier < 5; tier++)
        {
            int targetPts = pointValues[tier];
            var candidates = _questions
                .Where(q => q.PointValue == targetPts && !usedIds.Contains(q.Id))
                .ToList();

            if (candidates.Count == 0)
            {
                candidates = _questions
                    .Where(q => !usedIds.Contains(q.Id))
                    .ToList();
            }

            if (candidates.Count == 0)
                throw new InvalidQuestionBankException($"Category '{CategoryName}' does not have 5 unique questions.");

            int pick = random.NextInt(0, candidates.Count);
            Question chosen = candidates[pick].WithPointValue(targetPts);
            usedIds.Add(chosen.Id);
            selected.Add(chosen);
        }

        return selected.AsReadOnly();
    }
}

// Thuc the ngan hang cau hoi (QuestionBank) quan ly tap cac goi chu de (Aggregation)
public sealed class QuestionBank
{
    private readonly Dictionary<string, CategoryPack> _categories;

    public int CategoryCount => _categories.Count;
    public int TotalQuestionCount => _categories.Values.Sum(c => c.Questions.Count);

    public QuestionBank(IEnumerable<CategoryPack> categoryPacks)
    {
        if (categoryPacks == null)
            throw new InvalidQuestionBankException("QuestionBank cannot be initialized with null packs.");

        _categories = new Dictionary<string, CategoryPack>(StringComparer.OrdinalIgnoreCase);
        foreach (var pack in categoryPacks)
        {
            if (pack == null) continue;
            _categories[pack.CategoryId] = pack;
        }

        if (_categories.Count < 5)
            throw new InvalidQuestionBankException($"QuestionBank requires at least 5 distinct categories (found {_categories.Count}).");
    }

    // Tra ve danh sach tat ca goi chu de de nguoi choi lua chon trong man thiet lap
    public IReadOnlyList<CategoryPack> GetAllCategories()
    {
        return _categories.Values.OrderBy(c => c.CategoryName, StringComparer.OrdinalIgnoreCase).ToList().AsReadOnly();
    }

    // Lay mot goi chu de theo ID
    public CategoryPack GetCategory(string categoryId)
    {
        if (string.IsNullOrWhiteSpace(categoryId) || !_categories.TryGetValue(categoryId.Trim(), out var pack))
            throw new InvalidQuestionBankException($"Category '{categoryId}' was not found in QuestionBank.");
        return pack;
    }

    // Chon ngau nhien 5 chu de khac nhau bang thuat toan Fisher-Yates (O(N))
    public IReadOnlyList<string> PickRandomCategoryIds(int count, IRandomProvider random)
    {
        if (count < 1 || count > _categories.Count)
            throw new InvalidGameConfigException($"Cannot pick {count} categories from {_categories.Count} available.");

        var ids = _categories.Keys.ToList();
        for (int i = ids.Count - 1; i > 0; i--)
        {
            int j = random.NextInt(0, i + 1);
            (ids[i], ids[j]) = (ids[j], ids[i]);
        }

        return ids.Take(count).ToList().AsReadOnly();
    }

    // Tim mot cau hoi theo ID (phuc vu khoi phuc phien luu JSON)
    public Question? FindQuestionById(string questionId)
    {
        if (string.IsNullOrWhiteSpace(questionId)) return null;
        foreach (var pack in _categories.Values)
        {
            var found = pack.Questions.FirstOrDefault(q => string.Equals(q.Id, questionId, StringComparison.OrdinalIgnoreCase));
            if (found != null) return found;
        }
        return null;
    }
}
