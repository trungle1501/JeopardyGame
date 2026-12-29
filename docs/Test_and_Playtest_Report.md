# Báo cáo Kiểm thử 4 Tầng, Dữ liệu Test, Playtest, Bug Log & Benchmark

> Kết quả đo thực tế trên cấu hình **Release / .NET 8.0**: **66 / 66 PASS** (`Failed: 0`, `Skipped: 0`, `Total time: 11.7414 s`), biên dịch Release `0 Warning, 0 Error` (`4.23 s`).

---

## 1. Cấu trúc Kiểm thử 4 Tầng & Bộ Dữ liệu `TestData/`

| Tầng | Thư mục / Tệp | Mục tiêu kiểm chứng |
| :--- | :--- | :--- |
| **Tầng 0: Fixtures** | `tests/Jeopardy.Core.Tests/TestData/*.json` | 7 tệp JSON ngoài: `valid_balance_custom.json`, `corrupt_balance_syntax.json`, `invalid_balance_values.json`, `corrupt_save_syntax.json`, `corrupt_save_missing_fields.json`, `invalid_questions_pack.json`, `benchmark_scenarios.json`. |
| **Tầng 1: Unit & State** | `Unit/CoreDomainUnitTests.cs`, `Unit/StateMachineAndGuardTests.cs` | EP/BVA cho `GameConfig` (kể cả độ khó riêng từng Bot `TC28`), `ScoreCalculator`, 6 `ITileEffect`, `Participant`, AI heuristics, Live OCP, eager unique-ID check và ma trận Guard của 5 lớp `GameRoundState` (`TC01–TC28`, `SM01–SM06`). |
| **Tầng 2: Integration** | `Integration/PersistenceAndDataIntegrationTests.cs` | Save/Load round-trip (cả pha `Reattempt`), 2-slot auto-overwrite, JSON hỏng/thiếu trường/mảng `Tiles: null`, cấu hình cân bằng tùy chỉnh, gói câu hỏi lỗi, Top 3 HighScore, kiểm định đủ 200 câu hỏi thật (`IT01–IT10`). |
| **Tầng 3: Regression** | `Regression/RegressionAndMutationTests.cs` | Chống vòng lặp vô hạn `SkipNextTurn`, hủy Observer an toàn, đổi cấp độ Bot runtime, cô lập phiên khi Replay, chặn khôi phục `SelectingTile` rỗng (`REG01–REG05`). |
| **Tầng 4: Benchmark** | `Benchmarks/StatisticalAndPerformanceBenchmarks.cs` | Kiểm định thống kê $\chi^2$ cho CSPRNG & Fisher-Yates, hội tụ Monte Carlo AI Bot, thông lượng 1.000 ván headless, độ trễ Save/Load (`BM01–BM05`). |

---

## 2. Kết quả Benchmark Thực nghiệm (`docs/benchmark_results.json`)

| Mã | Nội dung đo đạc | Cấu hình | Kết quả thực đo | Ngưỡng kiểm định | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `BM01` | Độ đồng đều CSPRNG `NextInt(0, 25)` | 100.000 mẫu, 25 ô | $\chi^2 = 22.5790$, biên `[3876, 4153]`, `16 ms` | $\chi^2 < 51.18$ ($\alpha = 0.001$) | PASS |
| `BM02` | Phân bố không gian Fisher-Yates (`DeathQuestion`) | 10.000 bảng Chaos | $\chi^2 = 33.9700$, biên `[350, 450]`, `804 ms` | Đủ 10/25 ô đặc biệt; $\chi^2 < 51.18$ | PASS |
| `BM03` | Hội tụ xác suất AI Bot (`Easy / Medium / Hard`) | 30.000 lượt / cấp | `0.6023` / `0.6965` / `0.8992` ($\Delta \le 0.0035$) | $\|\Delta\| \le 0.015$ | PASS |
| `BM04` | Thông lượng mô phỏng headless trọn ván | 1.000 ván (500 Chaos + 500 Classic) | `23.764` lượt, `47` Reattempt, `276 ms` (`0.2763 ms/ván`, `3.618,9 ván/s`) | `< 20.0 ms/ván`, `0` softlock | PASS |
| `BM05` | Độ trễ tuần tự hóa Save/Load JSON | 500 vòng lặp | `9.974 bytes`; Save `1.8107 ms`, Load+Restore `14.9094 ms` (tổng `16.7200 ms`) | `< 25.0 ms/vòng` | PASS |

---

## 3. Nhật ký Lỗi (Bug Log — 10 Lỗi thực tế phát hiện qua Kiểm thử & Rà soát mã nguồn)

| Bug-ID | Mô tả / Bước tái hiện | Nguyên nhân gốc (Root Cause) | Vị trí sửa | Kiểm chứng | Trạng thái |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `BUG-01` | Cả 2 đội cùng dính `LoseTurn` trước khi xoay lượt | Vòng lặp tìm đội kế tiếp thiếu giới hạn `maxProbes` | `PlayerScoreboard.AdvanceToNextActiveTurn` | `REG01` | PASS |
| `BUG-02` | Đóng `FrmGameBoard` rồi mở ván mới khiến handler cũ vẫn bắn | Thiếu gỡ đăng ký sự kiện Observer khi đóng Form | `FrmGameBoard.UnsubscribeSessionEvents` | `REG02` | PASS |
| `BUG-03` | Bấm `End Game` đúng lúc Bot đang `Task.Delay(850)` | Bot vẫn gọi mở modal trên Form đã đóng | `FrmGameBoard._botCts.Cancel()` + `_exitingToStart` | `PT06` | PASS |
| `BUG-04` | Chia đôi số lẻ âm/dương bằng phép `/` nguyên C# | Phép `/` cắt về `0`, không hướng $+\infty$ (`Math.Ceiling`) | `ScoreCalculator.DivideCeiling` trên `decimal` | `TC04`, `TC07` | PASS |
| `BUG-05` | Mở modal Podium/Reattempt ngay trong khi `FrmQuestionModal` chưa đóng | Gọi `BeginInvoke` trong sự kiện `OnReattemptStarted`/`OnGameFinished` | Hoãn chuyển màn tới sau `modal.ShowDialog(this)` trong `FrmGameBoard` | Kiểm tra build & luồng | Đã sửa |
| `BUG-06` | Nhạc nền MCI 30s không tự lặp với khoảng nghỉ 3s | `System.Threading.Timer` gọi `mciSendString` từ ThreadPool khác thread mở alias | Chuyển sang `System.Windows.Forms.Timer` chạy trên UI thread | Kiểm tra build & luồng | Đã sửa |
| `BUG-07` | Rò rỉ GDI+ `Font`/control khi `RefreshBoardTiles()` & `Controls.Clear()` | Cấp phát 25 `Font` mới mỗi lượt, không dispose control con khi `Clear()` | Cache `_tileValueFont`/`_tileClaimedFont`, thêm `AuroraTheme.ClearAndDispose` | Kiểm tra build & rà soát | Đã sửa |
| `BUG-08` | JSON save có `"Tiles": null` gây `ArgumentNullException` ở `FrmSettings.ListSlots` | `ReadSnapshotStrict` chỉ kiểm `Columns.Count == 5`, chưa kiểm `c.Tiles != null` | Bổ sung kiểm tra lồng nhau trong `ReadSnapshotStrict` & `RestoreFromSnapshot` | `IT10`, `REG05` | PASS |
| `BUG-09` | Nút `Mute`/âm lượng ở `FrmStartSetup` lệch trạng thái sau khi quay về từ bàn chơi | `RefreshSetupControls()` chưa đồng bộ lại từ `_controller.Audio` | Đồng bộ lại `_sliderVolume`, `_lblVolumePct`, `_btnMute` | Kiểm tra build & rà soát | Đã sửa |
| `BUG-10` | `CategoryPack` chỉ phát hiện trùng ID khi bắt đầu ván thay vì lúc nạp kho | Thiếu kiểm tra số ID phân biệt trong constructor `CategoryPack` | Kiểm tra `Distinct().Count() >= 5` ngay tại constructor | `TC27` | PASS |

---

## 4. Bảng Kịch bản Chơi thử (Playtest Matrix — 8 Kịch bản)

| ID | Nhóm | Kịch bản kiểm thử thực tế | Kết quả mong đợi | Kết quả |
| :--- | :--- | :--- | :--- | :--- |
| `PT01` | Chuẩn | Chọn 1 Human + giảm Bot về 0, thử bấm `START GAME` trước/sau `Roll Dice` | Tự giữ ≥ 1 Bot; khóa `START GAME` tới khi hoàn tất `FrmPickHostModal` | Đạt |
| `PT02` | Chuẩn | Kiểm tra nhạc nền 30s, kéo thanh âm lượng, `Mute`, vào game | Nhạc nghỉ 3s trước khi lặp, chỉnh âm lượng mượt, dừng BGM khi vào bàn | Đạt |
| `PT03` | Chuẩn | Chọn 5/10 chủ đề, chơi đủ 25 ô ở cả Chaos Mode và Classic Mode | Bot chạy async mượt; `FrmRulesOverview` đúng luật từng chế độ | Đạt |
| `PT04` | Biên | Mở Câu hỏi Tử thần → xác nhận màn Đầu lâu → trả lời sai | Đội bị `[ELIMINATED]`; còn 1 đội chuyển Podium | Đạt |
| `PT05` | Biên | Kết thúc 25 ô với hiệu Top 1–2 ≤ 200 ở Chaos vs Classic | Chaos mở `REATTEMPT TIE-BREAKER!`; Classic kết thúc thẳng | Đạt |
| `PT06` | Biên | Bấm `END GAME` / nút `X` → `SAVE & EXIT` → mở lại → `Continue` | Thoát an toàn; nạp lại khôi phục đầy đủ điểm, ô, lượt | Đạt |
| `PT07` | Lỗi | Lưu 3 phiên liên tiếp khi tối đa 2 slot → xóa Slot 1 | Phiên 3 đè slot cũ nhất; xóa Slot 1 cập nhật UI ngay | Đạt |
| `PT08` | Lỗi | Sửa hỏng `save_slot_1.json` rồi mở `Settings` / `Load` | Cảnh báo `Corrupted Save File`, không văng ứng dụng | Đạt |
