# JEOPARDY PLAY! — Aurora Edition (C# WinForms)

> Bài tập lớn Học phần **Lập trình hướng đối tượng (MI4090 – K69, ĐHBK Hà Nội)**  
> Kiến trúc **3 Tầng Clean Architecture** (`Jeopardy.Core` thuần C# 0% WinForms • `Jeopardy.Data` JSON • `Jeopardy.App` WinForms MVC)

---

## 1. Tính năng Nổi bật
- **Giao diện Galaxy Aurora (Đen + Xanh lá neon):** Tối giản, uyển chuyển, sử dụng font hiển thị **Bungee** nhúng cục bộ (`assets/fonts/Bungee-Regular.ttf`), `DoubleBuffered` chống nháy.
- **Đội chơi linh hoạt (2–4 đội) & Tung xúc xắc chọn lượt đầu:** Hỗ trợ **1–4 Human Teams** kết hợp **0–3 AI Bots** (khi chọn 1 Human tự động bắt buộc ≥ 1 Bot). Bắt buộc **Roll Dice** (`FrmPickHostModal`) trước khi bấm `START GAME` để quyết định đội đi trước; ngay khi vào ván sẽ hiện bảng hướng dẫn luật chơi (`FrmRulesOverview`) riêng biệt cho từng chế độ.
- **3 cấp độ thông minh AI Bot (Strategy Pattern + CSPRNG chuẩn):**
  - `Easy`: 60% trả lời đúng, chọn ô ngẫu nhiên.
  - `Medium`: 70% trả lời đúng, ưu tiên nhóm điểm trung bình `200–400`.
  - `Hard`: 90% trả lời đúng, phân tích khoảng cách điểm để săn ô điểm cao hoặc phòng thủ.
- **Kho câu hỏi ngoại tuyến 200 câu (10 chủ đề JSON):** Nguồn từ Open Trivia Database (`data/questions/*.json`), toàn bộ đáp án trình bày theo chuẩn gameshow Jeopardy (`What is...? / Who is...? / Where is...?`), cho phép chọn 5 chủ đề trước khi chơi.
- **2 chế độ chơi & 6 loại hiệu ứng ô (Strategy + Factory Method):**
  - `Standard`, `Double Score (2X)`, `Halve Score (1/2 Ceiling)`, `Lose Next Turn`, `Mystery Bonus/Penalty (±300)`, và **Death Question** (màn hình cảnh báo Đầu lâu — trả lời sai bị loại ngay lập tức).
  - Toàn bộ điểm là số nguyên (có thể âm), làm tròn lên bằng `Math.Ceiling`.
- **Quizizz Q&A + Vòng Reattempt (riêng Chaos Mode) + Kahoot Podium:**
  - Hiển thị câu hỏi 4 đáp án dạng thẻ màu Quizizz, có thanh thời gian (`Off / 15s / 30s / 60s`), phím tắt `A/B/C/D` hoặc `1/2/3/4`.
  - Ở **Chaos Mode**, khi hết 25 ô và hiệu Top 1 − Top 2 ≤ 200 điểm → tự mở **1 câu hỏi Reattempt** từ danh sách câu từng bị trả lời sai (fallback random câu đã xuất hiện nếu không ai sai). **Classic Mode** không có Reattempt hay ô bẫy/loại trực tiếp.
  - Tổng kết bằng bục vinh quang **Podium hoạt ảnh kiểu Kahoot** & lưu **Top 3 điểm thắng cao nhất** (cho phép trùng điểm).
- **Nhạc nền Jeopardy 30s & SFX:** Phát lặp nhạc nền Jeopardy (~30s, nghỉ 3s giữa mỗi lượt) tại màn thiết lập, có thanh chỉnh âm lượng in-app (mặc định 50%), nút `Mute` và 5 hiệu ứng SFX.
- **Save/Load 2 Slot & Thoát an toàn:** Nút `END GAME` và nút `X` cửa sổ đều hỏi lưu phiên rồi quay về màn hình khởi động không crash. Lưu tối đa 2 slot JSON (tự ghi đè slot cũ hơn khi đầy), quản lý & xóa trong `SETTINGS / SCORES`.

---

## 2. Yêu cầu Môi trường & Chạy Clean-Room (≤ 1 phút)
- Hệ điều hành: **Windows 10 / 11**
- SDK: **.NET 8.0 SDK** trở lên (hoặc mở `JeopardyGame.sln` trực tiếp bằng **Visual Studio 2022**)

### Chạy bằng Command Line / Terminal (VS Code hoặc PowerShell)
```powershell
cd JeopardyGame_Nhom12_v2026

# 1. Build toàn bộ solution
dotnet build JeopardyGame.sln

# 2. Chạy toàn bộ bộ kiểm thử tự động (Headless Pure Core + Integration Tests)
dotnet test JeopardyGame.sln

# 3. Chạy trực tiếp ứng dụng game WinForms
dotnet run --project src/Jeopardy.App/Jeopardy.App.csproj
```

---

## 3. Cấu trúc Thư mục Solution
```text
JeopardyGame_Nhom12_v2026/
├── JeopardyGame.sln
├── src/
│   ├── Jeopardy.Core/          # Pure C# (.NET 8) — 0% WinForms (Entities, States, Effects, AI, Engine)
│   ├── Jeopardy.Data/          # JSON Repositories (Questions, Balance, 2 Save Slots, Top 3 HighScore)
│   └── Jeopardy.App/           # WinForms Presentation, MVC Controller, AuroraTheme, AudioService
├── tests/
│   └── Jeopardy.Core.Tests/    # 36 MSTest cases (Unit, Integration & Regression, Fake/Stub DI)
├── data/
│   ├── balance_config.json     # Thông số cân bằng game ngoài (sửa đổi không cần biên dịch lại)
│   ├── questions/              # 10 tệp JSON chủ đề (200 câu hỏi trắc nghiệm)
│   └── saves/                  # save_slot_1.json, save_slot_2.json, highscores.json
├── assets/
│   ├── fonts/Bungee-Regular.ttf
│   └── audio/                  # jeopardy_think_30s.mp3 + 5 SFX WAV
├── docs/                       # GDD, UML 2.5, Test/Playtest/BugLog, Cẩm nang Vấn đáp A↔B
├── .gitignore
└── README.md
```

---

## 4. Phím tắt điều khiển
- Trong màn hình câu hỏi (`FrmQuestionModal`): Phím `1/2/3/4` hoặc `A/B/C/D` để chọn đáp án; `Enter` hoặc `Space` để xác nhận cảnh báo Tử thần / tiếp tục sau kết quả.
- Trong bàn chơi (`FrmGameBoard`): Click ô điểm để mở câu hỏi; bấm `END GAME` hoặc nút `X` cửa sổ để lưu/kết thúc phiên an toàn về màn khởi động.
