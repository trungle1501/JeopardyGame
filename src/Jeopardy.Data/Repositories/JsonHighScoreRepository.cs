using System.Text.Json;
using System.Text.Json.Serialization;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.Data.Repositories;

// Lop luu tru Top 3 diem cao nhat cua doi thang cuoc (cho phep cac diem bang nhau)
public sealed class JsonHighScoreRepository : IHighScoreRepository
{
    private readonly string _filePath;
    private readonly int _maxEntries;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonHighScoreRepository(string filePath, int maxEntries = 3)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("High score file path cannot be empty.", nameof(filePath));
        if (maxEntries < 1)
            throw new ArgumentOutOfRangeException(nameof(maxEntries));

        _filePath = filePath;
        _maxEntries = maxEntries;
        string? dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }
    }

    public IReadOnlyList<HighScoreRecord> GetTopScores()
    {
        if (!File.Exists(_filePath))
            return Array.Empty<HighScoreRecord>();

        try
        {
            string json = File.ReadAllText(_filePath);
            var dtos = JsonSerializer.Deserialize<List<HighScoreDto>>(json, JsonOptions);
            if (dtos == null)
                throw new SaveCorruptedException("High score file is null or invalid.");

            return dtos
                .Select(d => new HighScoreRecord(d.WinnerName, d.Score, d.Mode, d.AchievedAtUtc))
                .OrderByDescending(r => r.Score)
                .ThenByDescending(r => r.AchievedAtUtc)
                .Take(_maxEntries)
                .ToList()
                .AsReadOnly();
        }
        catch (SaveCorruptedException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new SaveCorruptedException($"High score file is corrupted: {ex.Message}", ex);
        }
    }

    // Ghi nhan diem chien thang moi va giu lai Top 3 cao nhat (cho phep trung diem)
    public void RecordWinningScore(string winnerName, int score, GameMode mode)
    {
        List<HighScoreRecord> current;
        try
        {
            current = GetTopScores().ToList();
        }
        catch (SaveCorruptedException)
        {
            // Neu tep diem cao cu bi hong, khoi tao lai danh sach sach de khong lam crash game
            current = new List<HighScoreRecord>();
        }

        current.Add(new HighScoreRecord(winnerName, score, mode, DateTime.UtcNow));

        var topRecords = current
            .OrderByDescending(r => r.Score)
            .ThenByDescending(r => r.AchievedAtUtc)
            .Take(_maxEntries)
            .Select(r => new HighScoreDto
            {
                WinnerName = r.WinnerName,
                Score = r.Score,
                Mode = r.Mode,
                AchievedAtUtc = r.AchievedAtUtc
            })
            .ToList();

        string tempPath = _filePath + ".tmp";
        string json = JsonSerializer.Serialize(topRecords, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, _filePath, overwrite: true);
    }

    public void ClearAll()
    {
        if (File.Exists(_filePath))
        {
            File.Delete(_filePath);
        }
    }

    private sealed class HighScoreDto
    {
        public string WinnerName { get; set; } = string.Empty;
        public int Score { get; set; }
        public GameMode Mode { get; set; }
        public DateTime AchievedAtUtc { get; set; }
    }
}
