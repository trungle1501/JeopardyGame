# Báo cáo Kiểm thử, Ma trận Truy vết (EP/BVA/State), Playtest & Bug Log

## 1. Ma trận Truy vết Luật chơi ↔ Ca kiểm thử ↔ Mã nguồn (36 Test Cases thực thi)

| TC-ID | Luật chơi / Bất biến | Kỹ thuật | Lớp/Hàm đối ứng | Trạng thái |
| :--- | :--- | :--- | :--- | :--- |
| `TC01` | 1 Human + 0 Bot bị chặn (`InvalidGameConfigException`) | BVA | `GameConfig..ctor` | PASS |
| `TC02` | 1 Human + 1 Bot hợp lệ (`Total == 2`) | BVA | `GameConfig..ctor` | PASS |
| `TC03` | Tổng > 4 đội bị chặn (`InvalidGameConfigException`) | BVA | `GameConfig..ctor` | PASS |
| `TC04` | Làm tròn lên `Math.Ceiling` trên số lẻ dương (`105/2=53`) & lẻ âm (`-105/2=-52`) | BVA / Mutation | `ScoreCalculator.DivideCeiling` | PASS |
| `TC05` | Sai câu thường cho phép điểm số nguyên âm (`100 - 300 = -200`) | EP | `StandardScoreEffect.Apply` | PASS |
| `TC06` | `DoubleScoreEffect` nhân đôi điểm dương (`350 -> 700`) | EP | `DoubleScoreEffect.Apply` | PASS |
| `TC07` | `HalveScoreEffect` chia đôi làm tròn Ceiling (`255 -> 128`) | BVA | `HalveScoreEffect.Apply` | PASS |
| `TC08` | `LoseTurnEffect` gắn cờ và bỏ đúng 1 lượt kế tiếp của đội | State | `LoseTurnEffect`, `PlayerScoreboard` | PASS |
| `TC09` | `BonusOrPenaltyEffect` chặn chặt trong biên `[-300, +300]` | BVA | `BonusOrPenaltyEffect.Apply` | PASS |
| `TC10` | `DeathQuestionEffect` trả lời sai loại đội ngay lập tức | State | `DeathQuestionEffect.Apply` | PASS |
| `TC11` | Biên xác suất Bot `Easy (0.60)`, `Medium (0.70)`, `Hard (0.90)` | BVA / Mutation | `BotDecisionStrategyBase.ChooseAnswerIndex` | PASS |
| `TC12` | Hội tụ thống kê 6.000 mẫu/cấp với `SystemRandomProvider` (CSPRNG) | Statistical | `SystemRandomProvider`, `BotStrategyFactory` | PASS |
| `TC13` | Guard cấm gọi `SubmitAnswer` khi đang ở `SelectingTileState` | State Guard | `SelectingTileState.SubmitAnswer` | PASS |
| `TC14` | Cấm mở lại ô đã trả lời (`TileAlreadyAnsweredException`) | Invariant | `BoardTile.EnsureAvailable` | PASS |
| `TC15` | Luồng `DeathWarning` chặn trả lời trước xác nhận; loại đội cuối thắng ngay | State Guard | `DeathWarningState`, `GameSession` | PASS |
| `TC16` | Hết 25 ô ở **Chaos Mode**, hiệu Top 1–2 = `200` → mở `Reattempt` chọn từ `MissedQuestions` | BVA | `GameSession`, `ReattemptSelector` | PASS |
| `TC17` | Ở **Chaos Mode**, 0 câu sai + hiệu ≤ 200 → `Reattempt` fallback sang `AnsweredQuestions` | Edge Case | `ReattemptSelector.SelectReattemptQuestion` | PASS |
| `TC18` | Hiệu Top 1–2 > 200 → không mở `Reattempt`, vào thẳng `Finished` | BVA | `PlayerScoreboard.ShouldTriggerReattempt` | PASS |
| `TC19` | **Live OCP:** Đăng ký `ITileEffect` mới vào Factory chạy thật, 0 sửa Core | OCP | `TileEffectFactory.RegisterEffect` | PASS |
| `TC20` | `StartingTurnIndex` gán từ kết quả tung xúc xắc đặt đúng đội đi đầu tiên | EP / State | `GameConfig.StartingTurnIndex`, `PlayerScoreboard` | PASS |
| `TC21` | **Classic Mode** không bao giờ kích hoạt `Reattempt` dù hiệu Top 1–2 ≤ 200 | Mode Rule | `GameSession.ResolveTileOutcome` | PASS |
| `IT01` | Save/Load JSON Round-Trip khôi phục 100% điểm, ô, cờ, lượt | Integration | `JsonSaveStorage`, `GameSession.RestoreFromSnapshot` | PASS |
| `IT02` | Đủ 2 Slot Save → lưu lần 3 tự động ghi đè Slot cũ hơn + Xóa Slot | Integration | `JsonSaveStorage.SaveSession/DeleteSlot` | PASS |
| `IT03` | Tệp Save hỏng cú pháp → ném `SaveCorruptedException` an toàn | Fault/Error | `JsonSaveStorage.LoadSession` | PASS |
| `IT04` | Top 3 High Scores lưu bền vững và cho phép các điểm bằng nhau | Integration | `JsonHighScoreRepository.RecordWinningScore` | PASS |
| `IT05` | Đọc thật 10 tệp JSON câu hỏi (200 câu) & `balance_config.json` | Integration | `JsonQuestionBankLoader`, `JsonBalanceConfigLoader` | PASS |
| `REG01` | Mọi đội cùng dính `SkipNextTurn` không gây vòng lặp vô hạn | Regression | `PlayerScoreboard.AdvanceToNextActiveTurn` | PASS |
| `REG02` | Hủy đăng ký Observer không gây NullRef hay gọi callback thừa | Regression | `GameSession.OnBoardUpdated` | PASS |

---

## 2. Bảng Kịch bản Chơi thử (Playtest Matrix — 8 Kịch bản Chuẩn / Biên / Lỗi)

| ID | Nhóm | Kịch bản kiểm thử thực tế | Kết quả mong đợi | Kết quả thực tế |
| :--- | :--- | :--- | :--- | :--- |
| `PT01` | Chuẩn | Chọn 1 Human + giảm Bot về 0, thử bấm `START GAME` trước & sau khi `Roll Dice` trên `FrmStartSetup` | Tự giữ tối thiểu 1 Bot; khóa nút `START GAME` cho đến khi hoàn tất `FrmPickHostModal` | Đạt |
| `PT02` | Chuẩn | Nghe nhạc nền 30s tại `FrmStartSetup`, kéo slider âm lượng, bấm `Mute`, bấm `Start Game` | Nhạc lặp sau 3s nghỉ, chỉnh volume mượt, vào màn `FrmRulesOverview` đúng chế độ rồi tắt BGM khi vào bàn chơi | Đạt |
| `PT03` | Chuẩn | Chọn Customize 5/10 chủ đề JSON, chơi đủ 25 ô ở cả Chaos Mode và Classic Mode với Bot (1H+1B) | Bot tự chọn ô & trả lời async mượt không treo UI; 2 bảng How-to-Play đúng luật từng chế độ | Đạt |
| `PT04` | Biên | Mở ô Câu hỏi Tử thần → hiện màn hình Đầu lâu → trả lời sai | Đội bị đánh dấu `[ELIMINATED]`; nếu còn 1 đội thì vào thẳng Podium | Đạt |
| `PT05` | Biên | Kết thúc 25 ô với hiệu điểm Top 1–2 ≤ 200 ở Chaos Mode vs Classic Mode | Chaos Mode tự động bật `REATTEMPT TIE-BREAKER!`; Classic Mode kết thúc thẳng về Podium | Đạt |
| `PT06` | Biên | Bấm `END GAME` và bấm nút `X` cửa sổ giữa trận → chọn `SAVE & EXIT` → tắt mở lại app → `Continue` | Quay về Start an toàn 0 crash; Load khôi phục 100% bàn cờ & điểm | Đạt |
| `PT07` | Lỗi | Lưu 3 phiên liên tiếp khi chỉ có tối đa 2 slot, sau đó vào `Settings` xóa Slot 1 | Phiên 3 tự ghi đè slot cũ nhất; xóa Slot 1 cập nhật UI ngay | Đạt |
| `PT08` | Lỗi | Cố ý sửa hỏng `save_slot_1.json` rồi bấm `Settings` / `Load` | Hiện cảnh báo lịch sự `Corrupted Save File`, 0 crash app | Đạt |

---

## 3. Nhật ký Lỗi (Bug Log — 4 Lỗi thực tế & Kiểm chứng Regression)

| Bug-ID | Bước tái hiện | Nguyên nhân gốc (Root Cause) | Commit / Vị trí sửa | Regression Test | Kết quả |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `BUG-01` | Cả 2 đội cùng dính `LoseTurn` trước khi xoay lượt | Vòng lặp tìm đội kế tiếp không có giới hạn `maxProbes` | `PlayerScoreboard.AdvanceToNextActiveTurn` (thêm guard `maxProbes = count * 2`) | `REG01` | Đã sửa & PASS |
| `BUG-02` | Đóng `FrmGameBoard` rồi mở ván mới khiến handler cũ vẫn nhận sự kiện | Chưa gỡ đăng ký event Observer trong `FormClosing`/`Dispose` | `FrmGameBoard.UnsubscribeSessionEvents`, `GameController.DetachCurrentSession` | `REG02` | Đã sửa & PASS |
| `BUG-03` | Người chơi bấm `End Game` đúng lúc Bot đang `Task.Delay(850)` | Bot tiếp tục gọi `OpenQuestionModal` trên Form đã đóng | `FrmGameBoard._botCts.Cancel()` + kiểm tra `_exitingToStart` | `PT06` | Đã sửa & PASS |
| `BUG-04` | Chia đôi điểm số nguyên lẻ âm (`-105 / 2`) bằng phép chia nguyên C# | Phép `/` kiểu `int` cắt về 0 (`-52`), nhưng với dương `105/2 = 52` (sai yêu cầu Ceiling `53`) | `ScoreCalculator.DivideCeiling` dùng `(int)Math.Ceiling(score / divisor)` trên `decimal` | `TC04`, `TC07` | Đã sửa & PASS |
