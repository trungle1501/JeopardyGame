using Jeopardy.Core.Exceptions;

namespace Jeopardy.Core.Entities;

// Thuc the bang diem va dieu phoi luot choi (PlayerScoreboard) - quan ly 2..4 doi (Aggregation)
public sealed class PlayerScoreboard
{
    private readonly List<Participant> _participants;
    private int _currentTurnIndex;

    public IReadOnlyList<Participant> Participants => _participants.AsReadOnly();
    public int CurrentTurnIndex => _currentTurnIndex;
    public Participant CurrentTeam => _participants[_currentTurnIndex];
    public int ActiveTeamCount => _participants.Count(p => !p.IsEliminated);

    public PlayerScoreboard(IEnumerable<Participant> participants, int startingTurnIndex = 0)
    {
        if (participants == null)
            throw new InvalidGameConfigException("Participants list cannot be null.");

        _participants = participants.ToList();
        if (_participants.Count < 2 || _participants.Count > 4)
            throw new InvalidGameConfigException($"Scoreboard requires between 2 and 4 participants (found {_participants.Count}).");

        if (startingTurnIndex < 0 || startingTurnIndex >= _participants.Count)
            throw new ArgumentOutOfRangeException(nameof(startingTurnIndex), "Starting turn index is out of bounds.");

        _currentTurnIndex = startingTurnIndex;

        // Dam bao luot dau tien khong roi vao doi da bi loai
        if (_participants[_currentTurnIndex].IsEliminated && ActiveTeamCount > 0)
        {
            MoveToNextNonEliminatedIndex();
        }
    }

    // Kiem tra chi con toi da 1 doi song sot (khi cac doi khac bi loai boi Cau hoi Tu than)
    public bool HasOneOrFewerSurvivors()
    {
        return ActiveTeamCount <= 1;
    }

    // Chuyen sang luot doi tiep theo, tu dong bo qua doi da bi loai va xu ly co mat luot (chong softlock)
    public IReadOnlyList<string> AdvanceToNextActiveTurn()
    {
        var skippedTurnNames = new List<string>();
        if (ActiveTeamCount == 0)
            return skippedTurnNames.AsReadOnly();

        int maxProbes = _participants.Count * 2;
        for (int probe = 0; probe < maxProbes; probe++)
        {
            _currentTurnIndex = (_currentTurnIndex + 1) % _participants.Count;
            Participant candidate = _participants[_currentTurnIndex];

            if (candidate.IsEliminated)
                continue;

            // Neu doi nay bi danh dau mat luot va van con doi khac dang choi, tieu thu co mat luot
            if (candidate.ConsumeSkipTurnIfSet())
            {
                skippedTurnNames.Add(candidate.Name);
                if (ActiveTeamCount == 1)
                {
                    // Chi con 1 doi duy nhat: giu luot cho doi nay de tranh lap vo han
                    return skippedTurnNames.AsReadOnly();
                }
                continue;
            }

            return skippedTurnNames.AsReadOnly();
        }

        // Guard an toan: neu tat ca doi deu bi danh dau mat luot cung luc, chon doi hoat dong dau tien
        MoveToNextNonEliminatedIndex();
        return skippedTurnNames.AsReadOnly();
    }

    // Dat truc tiep chi so luot (dung cho vong Reattempt hoac khoi phuc phien)
    public void SetCurrentTurnIndex(int index)
    {
        if (index < 0 || index >= _participants.Count)
            throw new ArgumentOutOfRangeException(nameof(index));
        _currentTurnIndex = index;
    }

    // Lay bang xep hang da sap xep: doi chua bi loai xep truoc, diem cao hon xep truoc, sau do theo so cau dung
    public IReadOnlyList<Participant> GetRankedStandings()
    {
        return _participants
            .OrderBy(p => p.IsEliminated ? 1 : 0)
            .ThenByDescending(p => p.Score)
            .ThenByDescending(p => p.CorrectAnswers)
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToList()
            .AsReadOnly();
    }

    // Lay doi dang dan dau (khong bi loai)
    public Participant GetLeader()
    {
        return GetRankedStandings()[0];
    }

    // Kiem tra dieu kien mo vong Reattempt: con >= 2 doi song sot va chenh lech Top 1 - Top 2 <= threshold (200)
    public bool ShouldTriggerReattempt(int scoreGapThreshold)
    {
        var active = _participants
            .Where(p => !p.IsEliminated)
            .OrderByDescending(p => p.Score)
            .ThenByDescending(p => p.CorrectAnswers)
            .ToList();

        if (active.Count < 2)
            return false;

        int gap = active[0].Score - active[1].Score;
        return gap <= scoreGapThreshold;
    }

    // Lay danh sach 2 doi cao diem nhat tranh tai o cau hoi Reattempt
    public IReadOnlyList<Participant> GetTopTwoActiveContenders()
    {
        return _participants
            .Where(p => !p.IsEliminated)
            .OrderByDescending(p => p.Score)
            .ThenByDescending(p => p.CorrectAnswers)
            .Take(2)
            .ToList()
            .AsReadOnly();
    }

    // Tim doi theo ID
    public Participant? FindById(string participantId)
    {
        return _participants.FirstOrDefault(p => string.Equals(p.Id, participantId, StringComparison.OrdinalIgnoreCase));
    }

    private void MoveToNextNonEliminatedIndex()
    {
        for (int i = 0; i < _participants.Count; i++)
        {
            int idx = (_currentTurnIndex + i) % _participants.Count;
            if (!_participants[idx].IsEliminated)
            {
                _currentTurnIndex = idx;
                return;
            }
        }
    }
}
