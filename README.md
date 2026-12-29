# JEOPARDY PLAY! — Aurora Edition (C# WinForms, .NET 8)

> **Báo cáo cuối kỳ Học phần Lập trình hướng đối tượng (MI4090 — K69, Đại học Bách khoa Hà Nội)**  
> **Sinh viên thực hiện:** Lê Thành Trung (MSSV: `202419004`) — **Nhóm 12** — **Mã lớp:** `174374`  
> **Giảng viên hướng dẫn:** TS. Trần Ngọc Thăng  
> **Kiến trúc:** Clean Architecture 3 tầng (`Jeopardy.Core` thuần C# • `Jeopardy.Data` JSON • `Jeopardy.App` WinForms MVC)

---

## 1. Giới thiệu tổng quan

**JEOPARDY PLAY! — Aurora Edition** là ứng dụng trò chơi hỏi đáp ngoại tuyến (offline desktop) lấy cảm hứng từ gameshow truyền hình *Jeopardy!*, kết hợp trải nghiệm mở màn và tung xúc xắc từ *jeopardyplay.com*, bố cục trả lời trắc nghiệm 4 thẻ màu theo hướng *Quizizz*, và bục vinh danh tổng kết *Podium* kiểu *Kahoot!*.

Giao diện tuân theo bảng màu **Galaxy Aurora** (nền đen thẫm phối xanh lá neon dịu mắt, tránh ngả tím), sử dụng font **Bungee** nhúng cục bộ (`assets/fonts/Bungee-Regular.ttf`), tối ưu chống nháy khi thay đổi kích thước cửa sổ và phóng toàn màn hình (`F11`) bằng `DoubleBuffered` và `WS_EX_COMPOSITED`.

---

## 2. Tính năng & Luật chơi

### 2.1. Đội hình & Chuẩn bị ván chơi
- Hỗ trợ từ **1 đến 4 đội người chơi (`HumanTeam`)** kết hợp **0 đến 3 đội AI (`BotTeam`)** sao cho tổng số đội luôn nằm trong khoảng **2 đến 4 đội**. Nếu chọn **1 Human**, hệ thống tự động bắt buộc có ít nhất **1 AI Bot**.
- **Bắt buộc tung xúc xắc (`FrmPickHostModal`)** trước khi nhấn `START GAME` để chọn đội có quyền mở ô đầu tiên. Nếu thay đổi cấp độ AI Bot sau khi đã tung xúc xắc, nhãn hiển thị đội đi trước tự động đồng bộ lại theo cấp độ mới.
- Bảng chọn **5 trên 10 chủ đề** ngoại tuyến (`data/questions/*.json`, tổng cộng **200 câu hỏi** tuyển chọn từ *Open Trivia Database*). Toàn bộ đáp án tuân theo định dạng câu hỏi ngược kiểu *Jeopardy!* (`What is...?`, `Who is...?`, `Where is...?`).
- Nhạc nền *Jeopardy* (~30 giây) phát lặp khi ở màn thiết lập với khoảng nghỉ **3 giây** giữa mỗi lượt (chạy qua Windows MCI trên UI thread để bảo đảm ổn định), có thanh kéo chỉnh âm lượng trong ứng dụng (mặc định 50%), hỗ trợ cuộn chuột và nút `MUTE / UNMUTE`.
- Hai màn hình **How to Play (`FrmRulesOverview`)** riêng biệt tương ứng với **Classic Mode** và **Chaos Mode**.

### 2.2. Hai chế độ chơi & Cơ chế điểm số
| Thành phần | Classic Mode | Chaos Mode |
| :--- | :--- | :--- |
| Lưới câu hỏi | 5 chủ đề × 5 mức (`$100`–`$500`) | 5 chủ đề × 5 mức (`$100`–`$500`) |
| Ô đặc biệt (từ `balance_config.json`) | 1 `DoubleScore` | 2 `DoubleScore`, 2 `HalveScore`, 2 `LoseTurn`, 3 `BonusOrPenalty (±300)`, 1 `DeathQuestion` |
| Loại trực tiếp (Death Warning) | Không | Có (cảnh báo đầu lâu; sai bị loại khỏi ván) |
| Vòng Reattempt Tie-Breaker | Không | Có (khi hết 25 ô và chênh lệch Top 1–2 ≤ 200 điểm) |
| Quy tắc điểm số | Số nguyên (có thể âm), trừ điểm khi sai/hết giờ | Số nguyên (có thể âm), làm tròn lên bằng `Math.Ceiling` trên `decimal` |

Ví dụ minh họa phép làm tròn lên `Math.Ceiling`: `105 / 2 = 53` và `-105 / 2 = -52` (thay vì phép chia nguyên cắt về `0` hoặc `Math.Floor`).

### 2.3. AI Bot 3 cấp độ & Tạm dừng chống nhìn trộm
- **AI Bot (`IBotDecisionStrategy` + `BotStrategyFactory`):**
  - Hỗ trợ **chọn độ khó riêng cho từng Bot** (`GameConfig.BotDifficulties`) khi chơi nhiều Bot (hiển thị các nút chọn `Bot 1..3` ngay tại khung `BOT INTELLIGENCE` trên `FrmStartSetup`).
  - `Easy` (60% đúng): chọn ngẫu nhiên trong các ô còn mở.
  - `Medium` (70% đúng): ưu tiên vùng điểm trung bình `200–400`.
  - `Hard` (90% đúng): tính chênh lệch điểm với đội dẫn đầu để săn ô `400–500` khi bị dẫn/hòa hoặc giữ nhịp an toàn `300–400` khi dẫn trước.
  - Trên giao diện thiết lập chỉ hiển thị tên cấp độ (`Easy / Medium / Hard`), ẩn con số phần trăm.
  - Bộ sinh số ngẫu nhiên dùng `RandomNumberGenerator` (CSPRNG 53-bit mantissa IEEE-754) để tránh trùng seed đồng hồ và loại bỏ *modulo bias*.
- **Pause / Resume kính mờ (`PauseOverlayControl`):** Nhấn `PAUSE (P)` bất cứ lúc nào để chụp và làm mờ nền (hạ độ phân giải `1/14` + 2 lượt Box Blur `3×3`), che kín nội dung câu hỏi/bảng chơi kèm dòng chữ `"Game Paused!"` và đóng băng đồng hồ đếm ngược cũng như độ trễ của Bot.
- **Họa tiết chìm theo chủ đề (`CategoryDoodleRenderer`):** Màn hình câu hỏi hiển thị họa tiết vector nét mảnh xoay nghiêng dịu mắt khớp với từng chủ đề trong 10 chủ đề JSON.

### 2.4. Lưu trữ bền vững & Thoát an toàn
- **Save/Load tối đa 2 phiên (`JsonSaveStorage`):** Ghi nguyên tử qua tệp `.tmp` + `File.Move(overwrite: true)`. Khi đã đầy 2 slot, hệ thống tự động ghi đè lên slot cũ hơn (hoặc slot hỏng). Quản lý/xóa slot trong `SETTINGS / SCORES`.
- **Top 3 điểm cao nhất (`JsonHighScoreRepository`):** Lưu 3 mức điểm thắng cao nhất (cho phép bằng điểm).
- **Thoát an toàn:** Cả nút `END GAME` và nút `X` cửa sổ đều mở hộp thoại xác nhận lưu/bỏ lưu phiên rồi quay về màn hình khởi động không gây crash.

---

## 3. Ảnh chụp giao diện thực tế

| Màn hình khởi động (khóa nút Start) | Sau khi tung xúc xắc & đồng bộ Bot |
| :---: | :---: |
| ![Start Locked](docs/images/01_start_locked.png) | ![Start Ready](docs/images/02_start_ready_synced.png) |

| Tung xúc xắc chọn lượt đầu | Bàn chơi chính 5×5 Galaxy Aurora |
| :---: | :---: |
| ![Dice Roll](docs/images/04_dice_roll_modal.png) | ![Game Board](docs/images/07_board_active.png) |

| Câu hỏi Quizizz & doodle chủ đề Animals | Cảnh báo câu hỏi Tử thần |
| :---: | :---: |
| ![Question Animals](docs/images/08_question_animals.png) | ![Death Warning](docs/images/12_death_warning.png) |

| Chế độ Pause kính mờ chống nhìn trộm | Bục tổng kết Podium kiểu Kahoot |
| :---: | :---: |
| ![Pause Blur](docs/images/14_pause_question_blur.png) | ![Podium](docs/images/18_podium_victory.png) |

---

## 4. Kiến trúc & Cấu trúc thư mục

```text
JeopardyGame_Nhom12_v2026/
├── JeopardyGame.sln
├── src/
│   ├── Jeopardy.Core/                  # Class Library thuần .NET 8 (0% WinForms, 0% System.IO)
│   │   ├── Entities/                   # Participant, HumanTeam, BotTeam, Question, QuestionBank,
│   │   │                               # CategoryColumn, BoardTile, PlayerScoreboard, GameConfig,
│   │   │                               # BalanceSettings, SessionSnapshot, TurnResolutionResult
│   │   ├── States/                     # GameRoundState + 5 concrete states (State Pattern)
│   │   ├── Effects/                    # ITileEffect + 6 effects + TileEffectFactory (Strategy + Factory)
│   │   ├── AI/                         # IBotDecisionStrategy + 3 strategies + BotStrategyFactory
│   │   ├── Engine/                     # GameSession (Context/Subject), BoardGenerator, ScoreCalculator,
│   │   │                               # ReattemptSelector
│   │   ├── Interfaces/                 # IRandomProvider, ISaveStorage, IHighScoreRepository, IAudioService...
│   │   └── Exceptions/                 # JeopardyException hierarchy (5 custom exceptions)
│   ├── Jeopardy.Data/                  # Repositories JSON (AtomicJsonFileWriter) & SystemRandomProvider
│   └── Jeopardy.App/                   # WinForms UI, GameController (MVC), AuroraTheme, CategoryDoodleRenderer,
│                                       # PauseOverlayControl, WinFormsAudioService
├── tests/
│   └── Jeopardy.Core.Tests/            # 66 ca kiểm thử MSTest theo kiến trúc 4 tầng
│       ├── TestData/                   # 7 tệp dữ liệu JSON (hợp lệ, lỗi cú pháp, thiếu trường, benchmark)
│       ├── Unit/                       # CoreDomainUnitTests.cs, StateMachineAndGuardTests.cs
│       ├── Integration/                # PersistenceAndDataIntegrationTests.cs (IT01–IT10)
│       ├── Regression/                 # RegressionAndMutationTests.cs (REG01–REG05)
│       └── Benchmarks/                 # StatisticalAndPerformanceBenchmarks.cs (BM01–BM05)
├── data/
│   ├── balance_config.json             # Tham số cân bằng ngoài (sửa đổi không cần biên dịch lại)
│   ├── questions/                      # 10 tệp JSON chủ đề (200 câu hỏi)
│   └── saves/                          # Thư mục lưu runtime (đã loại trừ khỏi Git)
├── assets/
│   ├── fonts/Bungee-Regular.ttf
│   └── audio/                          # jeopardy_think_30s.mp3 + 5 SFX WAV
├── docs/                               # GDD, UML 2.5, Test/Benchmark Report, Viva Guide, images/
├── .gitignore
└── README.md
```

---

## 5. Phím tắt điều khiển

| Ngữ cảnh | Phím / Thao tác | Chức năng |
| :--- | :--- | :--- |
| Màn khởi động / Bàn chơi | `F11` | Bật / tắt toàn màn hình (Fullscreen) |
| Bàn chơi / Câu hỏi | `P` | Tạm dừng (`Game Paused!`) / Tiếp tục |
| Hộp thoại tung xúc xắc | `R` | Tung lại xúc xắc (Re-roll) |
| Hộp thoại tung xúc xắc | `Enter` / `Space` | Xác nhận (khi nút `DONE` đang focus) |
| Màn câu hỏi | `1`–`4` hoặc `A`–`D` | Chọn nhanh đáp án tương ứng |
| Cảnh báo Tử thần / Kết quả | `Enter` / `Space` | Xác nhận tiếp tục |
| Bàn chơi / Câu hỏi | `END GAME` hoặc `X` | Hỏi lưu phiên và quay về màn khởi động |

---

## 6. Hướng dẫn Build, Chạy & Kiểm thử Clean-Room

**Yêu cầu:** Windows 10/11, **.NET 8.0 SDK** (hoặc Visual Studio 2022).

```powershell
# 1. Build Release (thời gian đo thực tế: ~4.23s, 0 Warning, 0 Error)
dotnet build JeopardyGame.sln --configuration Release

# 2. Chạy toàn bộ 66 kiểm thử 4 tầng + Benchmark thống kê & hiệu năng (~11.74s)
dotnet test JeopardyGame.sln --configuration Release --logger "console;verbosity=normal"

# 3. Chạy chỉ nhóm Benchmark với log chi tiết từng chỉ số
dotnet test JeopardyGame.sln --configuration Release --filter "FullyQualifiedName~Benchmarks" --logger "console;verbosity=detailed"

# 4. Chạy ứng dụng WinForms trực tiếp
dotnet run --project src/Jeopardy.App/Jeopardy.App.csproj
```

---

## 7. Tóm tắt kết quả Kiểm thử & Benchmark thực nghiệm (.NET 8 Release)

- **Tổng số ca kiểm thử:** **66/66 PASS** (`Failed: 0`, `Skipped: 0`, tổng thời gian `11.7414 s`).
- **Kết quả đo thực nghiệm (`docs/benchmark_results.json`):**
  - `BM01` (CSPRNG `NextInt(0, 25)` — `100,000` mẫu): `χ² = 22.5790` (ngưỡng tới hạn `α = 0.001`: `51.18`), biên `[3876, 4153]`, `16 ms`.
  - `BM02` (Fisher-Yates — `10,000` bảng Chaos): đủ `10/25` ô đặc biệt mọi bảng, `DeathQuestion` phân bố `χ² = 33.9700` (ngưỡng `51.18`), biên `[350, 450]`, `804 ms`.
  - `BM03` (Bot Monte Carlo — `30,000` lượt/cấp): `Easy = 0.6023` (`Δ = +0.0023`), `Medium = 0.6965` (`Δ = -0.0035`), `Hard = 0.8992` (`Δ = -0.0008`).
  - `BM04` (Mô phỏng không giao diện — `1,000` ván trọn vẹn, `500` Chaos + `500` Classic): `23,764` lượt, `47` vòng Reattempt, `0` lỗi / `0` softlock, trung bình `0.2763 ms/ván` (`3,618.9 ván/giây`).
  - `BM05` (Save/Load JSON — `500` vòng lặp): kích thước `9,974 bytes`, trung bình `Save = 1.8107 ms`, `Load + Restore = 14.9094 ms` (`Tổng = 16.7200 ms`).

---

## 8. Tài liệu thiết kế đính kèm
- [GDD, Phân tích 4W+1H, Balancing & Giả mã thuật toán](docs/GDD_and_Analysis.md)
- [Sơ đồ UML 2.5 (Class, State, Sequence, Package, Use Case)](docs/UML_Diagrams.md)
- [Báo cáo Kiểm thử 4 tầng, Playtest, Bug Log & Benchmark](docs/Test_and_Playtest_Report.md)
- [Dữ liệu đo đạc Benchmark dạng JSON](docs/benchmark_results.json)
- [Tài liệu chuẩn bị vấn đáp A ↔ B](docs/Viva_Defense_Guide.md)
