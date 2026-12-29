# Cẩm nang Bảo vệ Vấn đáp A ↔ B (MI4090 — Nhóm 12: Jeopardy WinForms)

Tài liệu này giúp bạn trả lời sắc bén toàn bộ **4 bước chấm vấn đáp 10–15 phút** (Live Demo, Breakpoint/Debug, Live OCP tắt AI, Live Fault-Injection & Phản biện Đánh đổi W).

---

## 1. Kiến trúc & Kiến thức Tách Lõi (Tiêu chí 4.3 & Phản biện W)
- **Mở `src/Jeopardy.Core/Engine/GameSession.cs`:** Chỉ rõ khối `using` đầu file — **0% `System.Windows.Forms`**, **0% `System.Drawing`**, **0% `System.IO`**.
- **Nếu giảng viên hỏi (W): "Nếu viết thẳng luật chơi vào `FrmGameBoard.cs` thì dòng nào không thể Unit Test?"**
  - Trả lời: Nếu nhúng logic tính điểm/lượt vào `btnTile_Click` hay `MessageBox.Show`, ta không thể chạy Headless Unit Test trên CI/CLI vì dính message pump WinForms, UI thread, handle cửa sổ và hộp thoại modal chặn thực thi.
- **Nếu hỏi (Δ): "Muốn đổi lưu JSON sang SQLite hoặc đổi Random sang Seed cố định thì sửa ở đâu?"**
  - Trả lời: Chỉ đổi đúng **1 dòng duy nhất tại Composition Root** (`src/Jeopardy.App/Program.cs`), **0 dòng sửa trong `Jeopardy.Core`**, nhờ Dependency Inversion (`ISaveStorage`, `IRandomProvider`, `IHighScoreRepository`).

---

## 2. Sẵn sàng Live OCP Extension (2–3 phút, TẮT AI, 0 sửa Core Engine!)
Nếu giảng viên yêu cầu **thêm 1 hiệu ứng ô mới** (ví dụ `StealPointsEffect` hoặc `TripleScoreEffect`) hoặc **1 cấp AI mới**:
1. Tạo 1 lớp mới cài đặt `ITileEffect` (chỉ 15 dòng code):
   ```csharp
   public sealed class TripleScoreEffect : ITileEffect
   {
       public TileEffectType EffectType => TileEffectType.DoubleScore; // hoac them 1 enum value
       public string DisplayName => "Triple Score";
       public string BadgeLabel => "3X SCORE";
       public TileEffectOutcome Apply(Participant team, int basePointValue, bool isCorrect, BalanceSettings balance, IRandomProvider random)
       {
           int delta = isCorrect ? ScoreCalculator.MultiplyCeiling(basePointValue, 3m) : -basePointValue;
           team.ApplyScoreDelta(delta);
           return new TileEffectOutcome(isCorrect ? "TRIPLE!" : "MISSED!", $"{team.Name}: {delta:+#;-#;0} pts");
       }
   }
   ```
2. Đăng ký đúng **1 dòng** tại `Program.cs` (Composition Root):
   ```csharp
   tileEffectFactory.RegisterEffect(TileEffectType.DoubleScore, () => new TripleScoreEffect());
   ```
3. **0 dòng sửa đổi** trong `GameSession`, `BoardTile`, `CategoryColumn`, hay `FrmGameBoard`!

---

## 3. Đặt Breakpoint Kiểm chứng Call Stack & State Guard (Tiêu chí 4.2)
- **Breakpoint 1 (Sequence Diagram):** Đặt tại `GameSession.ResolveActiveTileAnswer(...)` dòng `tile.Effect.Apply(...)`.
  - Khi chơi thật trên WinForms, Call Stack sẽ khớp 100% Sequence Diagram: `FrmQuestionModal.HandleHumanOptionSelected` → `GameSession.SubmitAnswer` → `AnsweringClueState.SubmitAnswer` → `GameSession.ResolveActiveTileAnswer` → `ITileEffect.Apply`.
- **Breakpoint 2 (State Guard):** Đặt tại `GameRoundState.SubmitAnswer(...)` (lớp base) và chạy test `TC13` hoặc `TC15` để chứng minh chuyển trạng thái cấm bị chặn ngay bằng `InvalidGameStateTransitionException`.

---

## 4. Phản biện Đánh đổi Design Patterns (Câu hỏi W — Bắt buộc nêu ≥2 nhược điểm thực tế)
1. **State Pattern (`GameRoundState`):**
   - *Lợi ích:* Loại bỏ chuỗi `if/switch (phase)` rải rác, đảm bảo mỗi trạng thái chỉ cho phép đúng hành động hợp lệ (Guard).
   - *Nhược điểm thực tế:* Tăng thêm 6 file/lớp nhỏ (`GameRoundState` + 5 Concrete States); khi Save/Load JSON phải ánh xạ ngược qua enum `RoundPhase` để khôi phục đúng đối tượng State.
2. **Observer Pattern (Events trên `GameSession`):**
   - *Lợi ích:* Core hoàn toàn không biết WinForms hay `AudioService` tồn tại.
   - *Nhược điểm thực tế:* **Rủi ro Memory Leak** nếu `FrmGameBoard` đóng mà quên hủy đăng ký (`-=`) — đã khắc phục chủ động trong `UnsubscribeSessionEvents()` và `GameController.DetachCurrentSession()`; đồng thời luồng gọi gián tiếp khó truy vết hơn gọi hàm trực tiếp khi debug.
3. **Strategy + Factory Method (`ITileEffect`, `IBotDecisionStrategy`):**
   - *Lợi ích:* Đổi thuật toán AI / hiệu ứng ô ngay Runtime và đạt Live OCP dễ dàng.
   - *Nhược điểm thực tế:* Tăng số lớp nhỏ và tạo thêm một tầng ủy quyền (`Factory` + `Interface`), không nên lạm dụng cho các hằng số tĩnh đơn giản (các hằng số tĩnh đã đưa ra `balance_config.json`).

---

## 5. Kịch bản Live Fault-Injection (Mutation Check 30 giây — Bộ 66/66 PASS)
Thử tiêm 1 trong 3 lỗi sau rồi chạy `dotnet test JeopardyGame.sln -c Release`:
1. Đổi `Math.Ceiling` thành `Math.Floor` trong `ScoreCalculator.DivideCeiling` → **`TC04` và `TC07` FAIL đỏ ngay lập tức!**
2. Đổi `gap <= scoreGapThreshold` thành `gap < scoreGapThreshold` trong `PlayerScoreboard.ShouldTriggerReattempt` → **`TC16` (biên 200) FAIL đỏ ngay lập tức!**
3. Đổi `roll < AccuracyRate` thành `roll <= AccuracyRate` trong `BotDecisionStrategyBase.ChooseAnswerIndex` → **`TC11` (biên 0.60/0.70/0.90) FAIL đỏ ngay lập tức!**

Ngoài ra, bộ `Benchmarks/StatisticalAndPerformanceBenchmarks.cs` (`BM01–BM05`, xem `docs/benchmark_results.json`) kiểm chứng thực nghiệm CSPRNG (`χ² = 22.5790`), Fisher-Yates (`χ² = 33.9700`), độ hội tụ AI Bot (30.000 lượt/cấp), 1.000 ván headless (`0.2763 ms/ván`, `3.618,9 ván/s`) và độ trễ Save/Load (`Save = 1.8107 ms`, `Load = 14.9094 ms`).
