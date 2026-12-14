# Game Design Document (GDD), Phân tích Hệ thống & Thuật toán — Gameshow Jeopardy (Nhóm 12)

> Học phần: **Lập trình hướng đối tượng (MI4090 – K69, ĐHBK Hà Nội)**  
> Phân nhánh đề tài: **Nhánh 4 — Gameshow / Jeopardy WinForms (Nhóm 01 người)**

---

## 1. Khảo sát 4W + 1H

| Câu hỏi | Nội dung khảo sát | Ánh xạ sang Mã nguồn (A ↔ B) |
| :--- | :--- | :--- |
| **WHO** | 1–4 đội người chơi (`HumanTeam`) và 0–3 đội AI (`BotTeam`) với tổng 2–4 đội (chọn 1 Human bắt buộc ≥ 1 Bot). | `Participant`, `HumanTeam`, `BotTeam`, `PlayerScoreboard` |
| **WHAT** | Bảng 5×5 (5 chủ đề × 5 mức điểm `100..500`), trắc nghiệm 4 đáp án dạng `What is...? / Who is...? / Where is...?`, 6 cơ chế ô (`Standard`, `DoubleScore`, `HalveScore`, `LoseTurn`, `BonusOrPenalty ±300`, `DeathQuestion`), làm tròn điểm `Math.Ceiling`, tung xúc xắc chọn lượt đầu, vòng `Reattempt` (chỉ áp dụng ở **Chaos Mode** khi hiệu Top 1–2 ≤ 200), thắng theo điểm cao nhất hoặc sống sót duy nhất. | `GameSession`, `ITileEffect`, `ScoreCalculator`, `ReattemptSelector`, `GameRoundState` |
| **WHERE** | Các màn hình WinForms phong cách Galaxy Aurora (Đen + Xanh lá neon): `FrmStartSetup`, `FrmCategoryPicker`, `FrmPickHostModal`, `FrmRulesOverview`, `FrmGameBoard`, `FrmQuestionModal`, `FrmPodiumSummary`, `FrmSettings`. | `src/Jeopardy.App/Forms/*`, `AuroraTheme` |
| **WHEN** | Theo vòng lặp lượt (`Turn Loop: Validate → Apply → Resolve`), bộ đếm ngược tùy chọn (`Off / 15s / 30s / 60s`), nhạc nền 30s lặp với delay 3s khi ở màn thiết lập. | `GameSession`, `GameRoundState`, `WinFormsAudioService` |
| **HOW** | Chuột & phím tắt (`1–4` / `A–D` / `Enter`), lưu tối đa 2 slot JSON (tự ghi đè slot cũ nhất), Top 3 High Scores JSON, đọc 10 gói câu hỏi & `balance_config.json` ngoài. | `JsonSaveStorage`, `JsonHighScoreRepository`, `JsonQuestionBankLoader`, `JsonBalanceConfigLoader` |

---

## 2. Cây Chức năng, Quy mô PCU (≥5) & Ánh xạ Use Case (7 UC)

- **PCU (Playable Content Units):** **10 gói chủ đề JSON độc lập** (`data/questions/*.json`, tổng 200 câu hỏi), **2 chế độ chơi** (`Chaos Special Tiles` & `Classic Jeopardy`), **3 mức AI Bot** (`Easy 60%`, `Medium 70%`, `Hard 90%`), **6 loại hiệu ứng ô** khác biệt cơ chế thực sự, **1 vòng Tie-breaker Reattempt**.

| Mã UC | Tên Use Case | Màn hình / Form | Lớp điều phối & Lõi đối ứng |
| :--- | :--- | :--- | :--- |
| **UC01** | Thiết lập, Roll Dice chọn lượt đầu & Bắt đầu ván mới (Team/Bot/AI/Timer/Mode/5 Chủ đề) | `FrmStartSetup`, `FrmCategoryPicker`, `FrmPickHostModal`, `FrmRulesOverview` | `GameController.StartNewSession`, `GameConfig`, `QuestionBank` |
| **UC02** | Chọn ô điểm & Điều phối lượt (Human + AI Bot Async) | `FrmGameBoard` | `GameSession.SelectTile`, `SelectingTileState`, `BotTeam.ChooseTile` |
| **UC03** | Trả lời câu hỏi Quizizz, Đếm ngược & Cảnh báo Tử thần | `FrmQuestionModal` | `DeathWarningState`, `AnsweringClueState`, `ITileEffect.Apply` |
| **UC04** | Chơi vòng Tie-Breaker Reattempt (chỉ Chaos Mode, khi Top 1 − Top 2 ≤ 200) | `FrmQuestionModal` | `ReattemptState`, `ReattemptSelector`, `GameSession.ResolveReattemptAnswer` |
| **UC05** | Kết thúc sớm (`End Game` / nút `X`), Lưu & Tải phiên (2 Slot) | `FrmGameBoard`, `FrmSettings` | `GameSession.CreateSnapshot/RestoreFromSnapshot`, `JsonSaveStorage` |
| **UC06** | Xem Podium tổng kết kiểu Kahoot & Replay sạch trạng thái | `FrmPodiumSummary` | `PodiumStageControl`, `PlayerScoreboard.GetRankedStandings` |
| **UC07** | Cài đặt Âm thanh (BGM 30s delay 3s, Volume, Mute) & Top 3 High Score | `FrmStartSetup`, `FrmSettings` | `WinFormsAudioService`, `JsonHighScoreRepository` |

---

## 3. Bảng Thông số Cân bằng (Balancing Table — khớp 1-1 `data/balance_config.json`)

| Nhóm thông số | Tham số trong `balance_config.json` | Giá trị | Ý nghĩa cân bằng |
| :--- | :--- | :--- | :--- |
| **Bảng chơi** | `boardColumns`, `boardRows`, `pointValues` | `5`, `5`, `[100..500]` | Lưới chuẩn 25 câu hỏi tăng dần độ khó theo mức điểm |
| **Sai câu thường** | `deductOnWrongAnswer` | `true` | Trừ điểm đúng giá trị ô (điểm số nguyên có thể âm) |
| **Thưởng/Phạt** | `minBonusOrPenalty`, `maxBonusOrPenalty` | `100`, `300` | Ràng buộc chặt `±[100..300]` không làm vỡ chênh lệch ván |
| **Tie-breaker** | `reattemptScoreGapThreshold` | `200` | Hiệu Top 1 − Top 2 ≤ 200 mở vòng Reattempt (+300 / −150) |
| **Độ thông minh AI** | `botAccuracy` (`Easy / Medium / Hard`) | `0.60 / 0.70 / 0.90` | Phân tầng rõ giữa giải trí (60%), cân bằng (70%) và thử thách (90%) |
| **Chế độ Chaos** | `chaosModeSpecialTileCounts` | `2x Double, 2x Halve, 2x LoseTurn, 3x ±300, 1x Death` | 10/25 ô đặc biệt (40%) tạo kịch tính nhưng vẫn đảm bảo khả thắng 100% |
| **Chế độ Classic** | `classicModeSpecialTileCounts` | `1x Double` | Trải nghiệm Jeopardy cổ điển thuần túy |
| **Lưu trữ & Âm thanh** | `maxSaveSlots`, `maxHighScores`, `bgmLoopDelaySeconds`, `defaultAudioVolume` | `2`, `3`, `3s`, `50%` | Đáp ứng đúng yêu cầu bài toán |

---

## 4. Đặc tả 3 Thuật toán Cốt lõi (Giả mã, Độ phức tạp O(·) & Ca biên)

### Thuật toán 1: Ra quyết định AI Bot chiến thuật & Xác suất chuẩn (`BotDecisionStrategyBase`, `HardBotStrategy`)
```text
FUNCTION ChooseTile(self, columns, scoreboard, random):
    available ← CollectAllUnansweredTiles(columns)       // O(C * R) = O(25)
    IF available.Count == 0 THEN THROW InvalidGameStateTransitionException
    IF Difficulty == Hard THEN
        gap ← scoreboard.GetLeader().Score - self.Score
        IF gap >= 0 THEN                                 // Dang bi dan hoac bang diem
            maxPts ← MAX(t.PointValue for t in available)
            pool ← {t in available : t.PointValue >= maxPts - 100}
        ELSE                                             // Dang dan truoc
            pool ← {t in available : 300 <= t.PointValue <= 400} or available
        RETURN pool[random.NextInt(0, pool.Count)]
    ...

FUNCTION ChooseAnswerIndex(question, random):
    u ← random.NextDouble()                              // 53-bit CSPRNG trong [0.0, 1.0)
    IF u < AccuracyRate THEN                             // Easy: 0.60 | Medium: 0.70 | Hard: 0.90
        RETURN question.CorrectOptionIndex
    wrongIndices ← {i in 0..3 : i != question.CorrectOptionIndex}
    RETURN wrongIndices[random.NextInt(0, 3)]
```
- **Độ phức tạp:** `ChooseTile` = $O(C \times R) = O(N)$ với $N \le 25$; `ChooseAnswerIndex` = $O(1)$.
- **Ca biên:** Chỉ còn 1 ô trên bảng; điểm âm khi tính `scoreGap`; ngưỡng xác suất chính xác `u = 0.600` (trả về sai vì dùng `<`, kiểm chứng bằng BVA test `TC11`).

### Thuật toán 2: Sinh bảng 5×5 cân bằng Fisher-Yates & Chọn câu Reattempt (`BoardGenerator`, `ReattemptSelector`)
```text
FUNCTION BuildBalancedEffectGrid(mode, balance, random):
    effects[0..24] ← Standard
    cursor ← 0
    FOR EACH (effectType, count) IN balance.GetSpecialTileCounts(mode):
        REPEAT count TIMES WHILE cursor < 25:
            effects[cursor++] ← effectType
    FOR i FROM 24 DOWNTO 1:                              // Fisher-Yates Shuffle O(N)
        j ← random.NextInt(0, i + 1)
        SWAP(effects[i], effects[j])
    RETURN effects

FUNCTION SelectReattemptQuestion(missedQuestions, allPlayedQuestions, random):
    IF missedQuestions.Count > 0 THEN
        RETURN missedQuestions[random.NextInt(0, missedQuestions.Count)]
    IF allPlayedQuestions.Count > 0 THEN
        RETURN allPlayedQuestions[random.NextInt(0, allPlayedQuestions.Count)]
    THROW InvalidGameStateTransitionException
```
- **Độ phức tạp:** $O(N)$ với $N = 25$ (không thiên lệch hoán vị).
- **Ca biên:** Tổng số ô đặc biệt cấu hình vượt 25 (bị chặn bởi `cursor < 25`); không có ai trả lời sai cả 25 câu (fallback sang `allPlayedQuestions`); điểm âm nhưng hiệu Top 1 − Top 2 ≤ 200 (vẫn mở Reattempt).

### Thuật toán 3: Số học Làm tròn lên (`Math.Ceiling`) & Xoay vòng lượt chống Softlock (`ScoreCalculator`, `PlayerScoreboard`)
```text
FUNCTION DivideCeiling(currentScore, divisor):
    IF divisor == 0 THEN THROW DivideByZeroException
    RETURN (int)Math.Ceiling((decimal)currentScore / divisor)

FUNCTION AdvanceToNextActiveTurn():
    IF ActiveTeamCount == 0 THEN RETURN []
    FOR probe FROM 0 TO (Participants.Count * 2 - 1):    // Guard chong lap vo han
        currentTurnIndex ← (currentTurnIndex + 1) MOD Participants.Count
        candidate ← Participants[currentTurnIndex]
        IF candidate.IsEliminated THEN CONTINUE
        IF candidate.ConsumeSkipTurnIfSet() THEN
            skipped.Add(candidate.Name)
            IF ActiveTeamCount == 1 THEN RETURN skipped  // Chi con 1 doi: giu luot
            CONTINUE
        RETURN skipped
    MoveToNextNonEliminatedIndex()
    RETURN skipped
```
- **Độ phức tạp:** $O(T)$ với $T \in [2..4]$.
- **Ca biên:** Chia số lẻ dương (`105/2 = 53`), chia số lẻ âm (`-105/2 = -52`), mọi đội cùng bị đánh dấu `SkipNextTurn` (Guard `maxProbes = 2T` chặn tuyệt đối vòng lặp vô hạn — kiểm chứng bởi `REG01`).
