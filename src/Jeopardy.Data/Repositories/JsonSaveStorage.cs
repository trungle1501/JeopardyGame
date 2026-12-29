using System.Text.Json;
using System.Text.Json.Serialization;
using Jeopardy.Core.Entities;
using Jeopardy.Core.Exceptions;
using Jeopardy.Core.Interfaces;

namespace Jeopardy.Data.Repositories;

// Lop quan ly luu/tai toi da 2 phien choi JSON (save_slot_1.json & save_slot_2.json), tu dong ghi de slot cu hon khi day
public sealed class JsonSaveStorage : ISaveStorage
{
    private readonly string _savesDirectory;
    private readonly int _maxSlots;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonSaveStorage(string savesDirectory, int maxSlots = 2)
    {
        if (string.IsNullOrWhiteSpace(savesDirectory))
            throw new ArgumentException("Saves directory cannot be empty.", nameof(savesDirectory));
        if (maxSlots < 1)
            throw new ArgumentOutOfRangeException(nameof(maxSlots), "Max slots must be at least 1.");

        _savesDirectory = savesDirectory;
        _maxSlots = maxSlots;
        Directory.CreateDirectory(_savesDirectory);
    }

    // Liet ke thong tin tom tat cua tat ca slot (1..MaxSlots)
    public IReadOnlyList<SavedSessionSlotInfo> ListSlots()
    {
        var list = new List<SavedSessionSlotInfo>(_maxSlots);
        for (int slot = 1; slot <= _maxSlots; slot++)
        {
            string path = GetSlotFilePath(slot);
            if (!File.Exists(path))
            {
                list.Add(new SavedSessionSlotInfo(slot, false, null, "Empty Slot", 0));
                continue;
            }

            try
            {
                SessionSnapshot snap = ReadSnapshotStrict(path);
                int remaining = snap.Columns.SelectMany(c => c.Tiles).Count(t => !t.IsAnswered);
                string teamNames = string.Join(" vs ", snap.Participants.Select(p => $"{p.Name} ({p.Score})"));
                string summary = $"{snap.Mode} | {teamNames} | {remaining} clues left";
                list.Add(new SavedSessionSlotInfo(slot, true, snap.SavedAtUtc, summary, remaining));
            }
            catch (SaveCorruptedException)
            {
                list.Add(new SavedSessionSlotInfo(slot, true, null, "Corrupted Save File (Delete recommended)", 0));
            }
        }

        return list.AsReadOnly();
    }

    // Luu phien choi: neu con slot trong thi ghi vao slot trong dau tien; neu da day 2 slot thi tu dong ghi de slot cu nhat
    public void SaveSession(SessionSnapshot snapshot, int? preferredSlot = null)
    {
        if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
        Directory.CreateDirectory(_savesDirectory);

        int targetSlot = preferredSlot.HasValue
            ? ValidateSlotIndex(preferredSlot.Value)
            : ResolveTargetSlotForAutoSave();

        string finalPath = GetSlotFilePath(targetSlot);
        string json = JsonSerializer.Serialize(snapshot, JsonOptions);
        AtomicJsonFileWriter.Write(finalPath, json, $"session slot {targetSlot}");
    }

    // Tai phien choi tu slot chi dinh va nem SaveCorruptedException neu tep hong
    public SessionSnapshot LoadSession(int slotIndex)
    {
        int validSlot = ValidateSlotIndex(slotIndex);
        string path = GetSlotFilePath(validSlot);
        if (!File.Exists(path))
            throw new SaveCorruptedException($"Save slot {validSlot} is empty.");

        return ReadSnapshotStrict(path);
    }

    // Xoa mot slot luu phien choi (goi tu man Settings)
    public void DeleteSlot(int slotIndex)
    {
        int validSlot = ValidateSlotIndex(slotIndex);
        string path = GetSlotFilePath(validSlot);
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    public bool HasAnySavedSession()
    {
        for (int slot = 1; slot <= _maxSlots; slot++)
        {
            if (File.Exists(GetSlotFilePath(slot)))
                return true;
        }
        return false;
    }

    private int ResolveTargetSlotForAutoSave()
    {
        // Uu tien 1: Tim slot trong dau tien
        for (int slot = 1; slot <= _maxSlots; slot++)
        {
            if (!File.Exists(GetSlotFilePath(slot)))
                return slot;
        }

        // Uu tien 2: Da day ca 2 slot -> tim slot co thoi gian luu cu nhat (hoac slot hong) de ghi de
        int oldestSlot = 1;
        DateTime oldestTimestamp = DateTime.MaxValue;
        for (int slot = 1; slot <= _maxSlots; slot++)
        {
            string path = GetSlotFilePath(slot);
            try
            {
                SessionSnapshot snap = ReadSnapshotStrict(path);
                if (snap.SavedAtUtc < oldestTimestamp)
                {
                    oldestTimestamp = snap.SavedAtUtc;
                    oldestSlot = slot;
                }
            }
            catch (SaveCorruptedException)
            {
                // Uu tien ghi de len slot bi hong
                return slot;
            }
        }

        return oldestSlot;
    }

    private static SessionSnapshot ReadSnapshotStrict(string path)
    {
        try
        {
            string json = File.ReadAllText(path);
            var snapshot = JsonSerializer.Deserialize<SessionSnapshot>(json, JsonOptions);
            if (snapshot == null || snapshot.Participants == null || snapshot.Columns == null)
                throw new SaveCorruptedException($"Save file '{Path.GetFileName(path)}' is missing required fields.");

            if (snapshot.Participants.Count < 2 || snapshot.Columns.Count != 5)
                throw new SaveCorruptedException($"Save file '{Path.GetFileName(path)}' failed structural validation.");
            if (snapshot.Participants.Any(p => p == null))
                throw new SaveCorruptedException($"Save file '{Path.GetFileName(path)}' contains a null participant entry.");
            if (snapshot.Columns.Any(c => c == null || c.Tiles == null || c.Tiles.Count != 5 || c.Tiles.Any(t => t == null)))
                throw new SaveCorruptedException($"Save file '{Path.GetFileName(path)}' contains invalid column or tile data.");

            return snapshot;
        }
        catch (SaveCorruptedException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new SaveCorruptedException($"Save file '{Path.GetFileName(path)}' is corrupted: {ex.Message}", ex);
        }
    }

    private int ValidateSlotIndex(int slotIndex)
    {
        if (slotIndex < 1 || slotIndex > _maxSlots)
            throw new ArgumentOutOfRangeException(nameof(slotIndex), $"Slot index must be between 1 and {_maxSlots}.");
        return slotIndex;
    }

    private string GetSlotFilePath(int slotIndex)
    {
        return Path.Combine(_savesDirectory, $"save_slot_{slotIndex}.json");
    }
}
