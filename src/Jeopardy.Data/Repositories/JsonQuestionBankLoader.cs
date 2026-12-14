using System.Text.Json;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.Data.Repositories;

// Lop nap kho cau hoi tu cac tep JSON trong thu muc data/questions/ (duong dan tuong doi)
public sealed class JsonQuestionBankLoader : IQuestionBankLoader
{
    private readonly string _questionsDirectory;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public JsonQuestionBankLoader(string questionsDirectory)
    {
        if (string.IsNullOrWhiteSpace(questionsDirectory))
            throw new ArgumentException("Questions directory cannot be empty.", nameof(questionsDirectory));
        _questionsDirectory = questionsDirectory;
    }

    public QuestionBank LoadQuestionBank()
    {
        if (!Directory.Exists(_questionsDirectory))
            throw new InvalidQuestionBankException($"Questions directory does not exist: {_questionsDirectory}");

        string[] files = Directory.GetFiles(_questionsDirectory, "*.json", SearchOption.TopDirectoryOnly);
        if (files.Length < 5)
            throw new InvalidQuestionBankException($"At least 5 category JSON files are required (found {files.Length}).");

        var packs = new List<CategoryPack>(files.Length);
        foreach (string file in files.OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                string json = File.ReadAllText(file);
                var dto = JsonSerializer.Deserialize<CategoryFileDto>(json, JsonOptions)
                    ?? throw new InvalidQuestionBankException($"Category file '{Path.GetFileName(file)}' is empty or invalid.");

                if (dto.Questions == null || dto.Questions.Count < 5)
                    throw new InvalidQuestionBankException($"Category file '{Path.GetFileName(file)}' contains fewer than 5 questions.");

                var questions = new List<Question>(dto.Questions.Count);
                foreach (var q in dto.Questions)
                {
                    questions.Add(new Question(
                        id: q.Id ?? string.Empty,
                        categoryId: dto.CategoryId ?? Path.GetFileNameWithoutExtension(file),
                        categoryName: dto.CategoryName ?? Path.GetFileNameWithoutExtension(file),
                        prompt: q.Prompt ?? string.Empty,
                        options: q.Options ?? new List<string>(),
                        correctOptionIndex: q.CorrectOptionIndex,
                        pointValue: q.PointValue,
                        difficulty: q.Difficulty ?? "medium"));
                }

                packs.Add(new CategoryPack(
                    dto.CategoryId ?? Path.GetFileNameWithoutExtension(file),
                    dto.CategoryName ?? Path.GetFileNameWithoutExtension(file),
                    questions));
            }
            catch (JeopardyException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new InvalidQuestionBankException($"Corrupted question file '{Path.GetFileName(file)}': {ex.Message}", ex);
            }
        }

        return new QuestionBank(packs);
    }

    private sealed class CategoryFileDto
    {
        public string? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public List<QuestionItemDto>? Questions { get; set; }
    }

    private sealed class QuestionItemDto
    {
        public string? Id { get; set; }
        public string? Prompt { get; set; }
        public List<string>? Options { get; set; }
        public int CorrectOptionIndex { get; set; }
        public int PointValue { get; set; }
        public string? Difficulty { get; set; }
    }
}
