using Jeopardy.Core.Exceptions;

namespace Jeopardy.Core.Entities;

// Thuc the cau hoi trac nghiem 4 dap an kem bat bien tinh hop le du lieu
public sealed class Question
{
    public string Id { get; }
    public string CategoryId { get; }
    public string CategoryName { get; }
    public string Prompt { get; }
    public IReadOnlyList<string> Options { get; }
    public int CorrectOptionIndex { get; }
    public int PointValue { get; }
    public string Difficulty { get; }

    public Question(
        string id,
        string categoryId,
        string categoryName,
        string prompt,
        IReadOnlyList<string> options,
        int correctOptionIndex,
        int pointValue,
        string difficulty = "medium")
    {
        if (string.IsNullOrWhiteSpace(id))
            throw new InvalidQuestionBankException("Question id cannot be empty.");
        if (string.IsNullOrWhiteSpace(categoryId))
            throw new InvalidQuestionBankException($"Question '{id}' is missing categoryId.");
        if (string.IsNullOrWhiteSpace(prompt))
            throw new InvalidQuestionBankException($"Question '{id}' has an empty prompt.");
        if (options == null || options.Count != 4 || options.Any(string.IsNullOrWhiteSpace))
            throw new InvalidQuestionBankException($"Question '{id}' must contain exactly 4 non-empty options.");
        if (correctOptionIndex < 0 || correctOptionIndex >= 4)
            throw new InvalidQuestionBankException($"Question '{id}' has invalid correctOptionIndex ({correctOptionIndex}).");
        if (pointValue <= 0 || pointValue % 100 != 0 || pointValue > 500)
            throw new InvalidQuestionBankException($"Question '{id}' has invalid point value ({pointValue}). Expected 100..500.");

        Id = id.Trim();
        CategoryId = categoryId.Trim();
        CategoryName = string.IsNullOrWhiteSpace(categoryName) ? categoryId.Trim() : categoryName.Trim();
        Prompt = prompt.Trim();
        Options = options.Select(o => o.Trim()).ToArray();
        CorrectOptionIndex = correctOptionIndex;
        PointValue = pointValue;
        Difficulty = string.IsNullOrWhiteSpace(difficulty) ? "medium" : difficulty.Trim().ToLowerInvariant();
    }

    // Kiem tra dap an nguoi choi chon co chinh xac hay khong
    public bool IsCorrectOption(int selectedIndex)
    {
        return selectedIndex == CorrectOptionIndex;
    }

    // Tra ve chuoi noi dung dap an dung
    public string GetCorrectAnswerText()
    {
        return Options[CorrectOptionIndex];
    }

    // Tao ban sao cau hoi voi muc diem phu hop hang tren bang 5x5
    public Question WithPointValue(int newPointValue)
    {
        return new Question(Id, CategoryId, CategoryName, Prompt, Options, CorrectOptionIndex, newPointValue, Difficulty);
    }
}
