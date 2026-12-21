# KẾ HOẠCH CHẶN CÀI ĐẶT & MỞ SỬ DỤNG CÁC AI AGENT KHÁC (CHỈ GIỮ CLAUDE DESKTOP & CLAUDE CODE)

> **Ngày lập:** 18/12/2026  
> **Dự án:** `HoangPhucITToolkit / GPO_AI_Agent_Policy`  
> **Trạng thái:** Bản kế hoạch đề xuất — Chờ Anh Hồ duyệt trước khi viết script và triển khai.

---

## 1. BẢN PROMPT HOÀN CHỈNH (PROMPT SPECIFICATION)

- **Mục tiêu cốt lõi (Goal):** Chuẩn hóa toàn bộ máy trạm nhân sự/bộ môn thuộc domain `hoangphuc.bd` **chỉ sử dụng duy nhất Claude Desktop** (không dùng VS Code cho AI, không dùng Antigravity IDE hay bất kỳ AI Agent / IDE / CLI nào khác); chặn cài đặt mới, chặn mở sử dụng và gỡ/dọn các AI Agent / IDE AI khác đang có sẵn trên máy.
- **Phạm vi & Ràng buộc (Scope & Constraints):**
  - **Áp dụng:** Toàn bộ máy nhân sự/bộ môn trong domain `hoangphuc.bd`.
  - **Ngoại lệ (Whitelist):** Giữ nguyên quyền dùng đầy đủ cho máy IT & BM (`IT-HP01-PC`, `BM-HP`, `ARC-HP08` / `BM-HP-01`).
  - **Không làm hỏng công cụ đang dùng:** Giữ nguyên **Claude Desktop** (Tab Chat khóa tính năng nguy hiểm, Tab Code áp `managed-settings.json` + `CLAUDE.md` — tích hợp sẵn trong Claude Desktop). Không mở AI trên VS Code hay Antigravity IDE cho user thường.
  - **Ràng buộc an toàn:** Kiểm chứng trên Windows 10 Pro (`10.0.19045`) — không dùng cơ chế chỉ chạy trên Windows Enterprise. Tuyệt đối không dùng lệnh xóa file bừa bãi; ưu tiên trình gỡ cài đặt chính thức của ứng dụng và khóa quyền chạy/cài mới.
- **Đầu vào & Đầu ra mong đợi (Input & Output):**
  - **Đầu vào:** Bộ script GPO hiện có tại `01_Projects/HoangPhucITToolkit/GPO_AI_Agent_Policy/` (`Deploy-AIPolicy-Machine.ps1`, `Test-AIPolicy-Audit.ps1`, `IT-Setup-Mode.ps1`).
  - **Đầu ra:** Bản cập nhật `Deploy-AIPolicy-Machine.ps1` (bổ sung lớp chặn chạy + khóa thư mục cài đặt + khóa VS Code `AllowedExtensions`), quy trình gỡ cài đặt các agent cũ trên máy trạm, và checklist nghiệm thu `Test-AIPolicy-Audit.ps1`.
- **Tiêu chuẩn nghiệm thu (Acceptance Criteria):**
  1. Người dùng thường mở Antigravity / Cursor / Windsurf / Gemini CLI / Codex / Copilot / OpenCode đều **bị chặn**.
  2. Người dùng không cài mới được các IDE/CLI/Extension AI ngoài (kể cả cài vào `%LOCALAPPDATA%` hoặc `npm -g`).
  3. **Claude Desktop** (tab Chat & tab Code) và **Claude Code** hoạt động bình thường, vẫn tuân thủ rule CDE và mô hình 2 vùng Skill (`_de-xuat-skill`).
  4. Máy thuộc danh sách ngoại lệ (`IT-HP01`, `BM-HP`, `ARC-HP08`) không bị ảnh hưởng.

---

## 2. LƯU Ý KỸ THUẬT QUAN TRỌNG (ĐÃ KIỂM TRA THỰC TẾ)

Qua kiểm tra trên máy `Windows 10 Pro` (`10.0.19045`):
- **AppLocker GPO KHÔNG có hiệu lực thi hành trên Windows 10/11 Pro** (Microsoft chỉ hỗ trợ enforce AppLocker GPO trên bản Enterprise / Education / Server; dịch vụ `AppIDSvc` trên bản Pro ở trạng thái `Stopped / Manual` và rule AppLocker qua GPO bị bỏ qua).
- **Giải pháp thay thế chạy ổn định 100% trên Windows 10/11 Pro:** Kết hợp **4 lớp kỹ thuật** dưới đây:

| Lớp | Cơ chế kỹ thuật | Tác dụng |
|---|---|---|
| **Lớp 1: Chặn thực thi ở mức Process** | **Software Restriction Policies (SRP)** (`HKLM\...\Safer\CodeIdentifiers`, giống GPO `HP-Chan-UltraViewer`) + **IFEO / DisallowRun** | Chặn tuyệt đối mở chạy `Antigravity.exe`, `Cursor.exe`, `Windsurf.exe`, `OpenCode.exe`... dù mở từ Explorer, Shortcut hay Terminal |
| **Lớp 2: Chặn cài đặt mới & CLI** | **Khóa NTFS** (`Administrators: F`, `Users: RX`) lên thư mục cài đặt & thư mục cấu hình ở `%LOCALAPPDATA%` / `%USERPROFILE%` + chặn shim CLI (`gemini`, `codex`, `opencode`) | Người dùng không cài đè vào `%LOCALAPPDATA%\Programs\...` và không chạy được CLI AI khác |
| **Lớp 3: Khóa Extension & Web tải** | Bật lại **`AllowedExtensions`** trong `HKLM\SOFTWARE\Policies\Microsoft\VSCode` (chặn toàn bộ AI extension, kể cả `anthropic.claude-code` trên VS Code vì user chỉ dùng Claude Desktop) + **`URLBlocklist`** trên Chrome/Edge/Cốc Cốc (giống GPO `HP-Cam-Truy-Cap-Tu-Xa`) | Chặn lách qua VS Code extension; chặn trang tải IDE/AI ngoài (`cursor.com`, `windsurf.com`...) |
| **Lớp 4: Gỡ cài đặt phần mềm cũ & Ghi log** | Startup Script (theo mẫu `HP_go_UltraViewer.ps1`): dừng tiến trình → chạy **Uninstaller chính thức** (`unins*.exe /VERYSILENT`, `msiexec /x`, `HKCU` + `HKLM` Uninstall, `npm uninstall -g`) → ghi log tại `C:\ProgramData\HP-ChanAIAgent\go.log` | Dọn sạch bản cài sẵn (gồm cả app cài per-user trong `HKCU`) trước khi khóa thư mục; tách ngoại lệ theo nhóm AD (tương tự `HP-May-Giu-UltraViewer`) |

---

## 3. LỘ TRÌNH TRIỂN KHAI 4 PHA

### Pha 1 — Kiểm kê & Gỡ các AI Agent cũ đang có trên máy trạm
1. **Rà soát danh sách máy đang cài sẵn:** Kiểm tra các máy bộ môn xem đang có ứng dụng nào trong danh sách chặn:
   - IDE: `Antigravity`, `Cursor`, `Windsurf` (Codeium).
   - CLI / Tool: `@google/gemini-cli` (`gemini`), `@openai/codex` (`codex`), `opencode`.
   - Extension VS Code: `github.copilot`, `github.copilot-chat`, `google.geminicodeassist`, `google.google-antigravity`, `codeium.codeium`.
2. **Gỡ cài đặt sạch bằng Uninstaller chính thức:**
   - Gỡ ứng dụng desktop qua trình gỡ cài đặt chuẩn của từng app (hoặc qua màn hình `InstalledPrograms` trong `HoangPhucITToolkit`).
   - Gỡ CLI qua `npm uninstall -g @google/gemini-cli @openai/codex ...` và gỡ extension VS Code không thuộc whitelist qua `code --uninstall-extension ...`.
   - Dữ liệu cấu hình còn sót (nếu cần giữ lại để đối chiếu) chuyển vào thư mục lưu trữ quản trị hoặc khóa NTFS `Administrators` only.

### Pha 2 — Cập nhật bộ script GPO (`GPO_AI_Agent_Policy`)
1. **Cập nhật `Deploy-AIPolicy-Machine.ps1`:**
   - Thêm kiểm tra **Whitelist máy ngoại lệ** ở đầu đoạn chặn (`IT-HP01-PC`, `BM-HP`, `BM-HP-01`, `ARC-HP08-PC`) để các máy quản trị không bị khóa.
   - **Thêm khối chặn IFEO + `DisallowRun`** cho các tệp `.exe` của `Antigravity.exe`, `Cursor.exe`, `Windsurf.exe` (giữ nguyên `Claude.exe` và `claude.exe`).
   - **Khóa NTFS** các thư mục mục tiêu cài đặt tại `%LOCALAPPDATA%\Programs\Antigravity`, `...\Cursor`, `...\Windsurf` và các thư mục config/extensions `.antigravity`, `.antigravity-ide`, `.gemini`, `.codex`, `.copilot`, `.codeium`, `.config\opencode` (`Users: RX` hoặc chỉ `Administrators: F` đối với thư mục app bị cấm).
   - **Bật lại `VSCode\AllowedExtensions`:** Chỉ cho phép `anthropic.claude-code` và nhóm extension kỹ thuật (`ms-vscode.*`, `ms-python.*`, `ms-dotnettools.*`); chặn cài mới Copilot / Gemini / Antigravity extension.
   - **Claude Desktop (`HKLM\SOFTWARE\Policies\Claude`):** Giữ `isClaudeCodeForDesktopEnabled = 1`, `secureVmFeaturesEnabled = 0`, `isLocalDevMcpEnabled = 0`; cân nhắc chuyển `isDesktopExtensionEnabled` và `isDesktopExtensionDirectoryEnabled` về `0` nếu muốn chặn luôn extension ngoài trên Desktop.
2. **Cập nhật `Test-AIPolicy-Audit.ps1`:** Bổ sung bước kiểm tra `IFEO`, `DisallowRun`, `VSCode\AllowedExtensions`, và kiểm chứng mở thử Antigravity/Gemini CLI bị chặn trong khi Claude Desktop mở chạy bình thường.

### Pha 3 — Thí điểm trên 1 máy trạm trước khi đẩy rộng
- Áp dụng trên **1 máy trạm bộ môn** (ví dụ `STR-HP05-PC`).
- Kiểm tra 4 tiêu chí:
  1. Claude Desktop (Chat + Code) mở dùng bình thường, đọc/chạy skill từ `V:\09_Scripts\<BM>\.claude\skills` và lưu đề xuất vào `_de-xuat-skill` bình thường.
  2. Antigravity, Cursor, Windsurf, Gemini CLI, Codex không mở được và không cài lại được.
  3. VS Code không cài được Copilot / Gemini Code Assist.
  4. Không phát sinh lỗi khởi động Windows hay treo logon.

### Pha 4 — Đẩy `NETLOGON` & Triển khai toàn domain
- Sau khi máy thí điểm PASS 100%, sao lưu bản cũ, đẩy `Deploy-AIPolicy-Machine.ps1` + `hoangphuc-policy.md` + `managed-settings.json` lên `\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy\`.
- Thông báo các bộ môn khởi động lại máy để nhận GPO mới, chạy `Test-AIPolicy-Audit.ps1` kiểm tra ngẫu nhiên theo bộ môn.

---

## 4. ĐÁNH GIÁ QUYẾT ĐỊNH GO / NO-GO

- **GO với phương án kỹ thuật:** Dùng **IFEO + DisallowRun + Khóa NTFS + VS Code `AllowedExtensions` + Uninstaller chính thức** (không dùng AppLocker GPO vì máy trạm dùng Windows 10/11 Pro).
- **NO-GO (chưa được đẩy rộng toàn công ty ngay) khi chưa hoàn thành 2 điều kiện:**
  1. Chưa test thực tế trên 1 máy trạm Windows 10 Pro (đặc biệt để chắc chắn việc khóa không chặn nhầm Node.js / Python dùng cho MCP BIM hay Revit/AutoCAD).
  2. Chưa thống nhất danh sách chính xác tên `.exe` cần đưa vào IFEO (ví dụ kiểm tra tên thực thi chính xác của Antigravity là `Antigravity.exe` hay tên khác trên máy trạm đang cài).

---

## 5. DANH MỤC ĐẦY ĐỦ CÁC MÔ HÌNH & CÔNG CỤ AI KHÁC ĐƯA VÀO DANH SÁCH KHÓA

*(Nguyên tắc: Chỉ giữ **Claude Desktop** và **Claude Code**; có bộ lọc loại trừ để không chạm nhầm `Claude`, `Autodesk`, `Revit`, `AutoCAD`, `Navisworks`, `Civil 3D`, `Microsoft Office`.)*

### 5.1. AI IDE & Desktop App (Chặn bằng SRP + IFEO + DisallowRun + Gỡ Uninstaller)
- **Đã xác minh tên thực tế trên máy IT:**
  - Google Antigravity: `Antigravity.exe`, `Antigravity IDE.exe`, `agy-desktop-helper.exe` (`Antigravity`, `Antigravity IDE (User)`).
  - Google Gemini Desktop: `Gemini.exe`, `GeminiAppLauncher.exe`.
  - Microsoft Copilot App: `copilotapp.exe`, `copilotapphost.exe`, `CopilotComputerUse.exe` (`Copilot`).
- **Các AI IDE / Desktop App khác:**
  - Cursor (`Cursor.exe`), Windsurf (`Windsurf.exe`), Trae (`Trae.exe`), Kiro (`Kiro.exe`), Zed AI (`Zed.exe`), Void (`Void.exe`), PearAI (`PearAI.exe`), Aide (`Aide.exe`), Cline Desktop.
  - ChatGPT Desktop (`ChatGPT.exe`), Perplexity (`Perplexity.exe`), Poe (`Poe.exe`), DeepSeek Desktop (`DeepSeek.exe`), Grok Desktop (`Grok.exe`), Cherry Studio (`Cherry Studio.exe`), Jan (`Jan.exe`).

### 5.2. Mô hình AI chạy Local (Local LLM Runners — Tránh chạy model ngoài kiểm soát)
- Ollama (`ollama.exe`, `ollama app.exe`), LM Studio (`LM Studio.exe`), GPT4All (`gpt4all.exe`), KoboldCpp (`koboldcpp.exe`), llama.cpp (`llama-server.exe`, `llama-cli.exe`), vLLM, Text Generation WebUI.

### 5.3. AI CLI / Terminal Agent (Chặn shim `.cmd`/`.exe`, gỡ qua `npm uninstall -g` / `pip uninstall`, khóa thư mục config)
- **Đã xác minh trên máy IT:** `GitHub Copilot CLI` (`gh copilot`, `copilot`).
- **Các AI CLI khác:**
  - `@google/gemini-cli` (`gemini`, `gemini.cmd`), `@openai/codex` (`codex`, `codex.cmd`), `opencode` (`opencode`, `opencode.exe`), `aider` (`aider.exe`), `cline` CLI, `goose` (`goose.exe`), `amp` (`amp.exe`), `amazon-q` (`q.exe`), `kimi` (`kimi.exe`), `qwen` (`qwen.exe`), `plandex`, `continue` CLI.
- **Thư mục cấu hình bị khóa NTFS:** `.gemini`, `.codex`, `.copilot`, `.codeium`, `.antigravity`, `.antigravity-ide`, `.cursor`, `.windsurf`, `.trae`, `.kiro`, `.config\opencode`, `.aider`, `.ollama`, `.lmstudio`.

### 5.4. Extension AI trên VS Code / IDE (`AllowedExtensions` — Chặn toàn bộ AI extension)
- User không dùng VS Code cho AI nên chặn toàn bộ AI extension trên VS Code (kể cả `anthropic.claude-code`, chỉ giữ extension kỹ thuật thuần nếu cần): `anthropic.claude-code`, `github.copilot`, `github.copilot-chat`, `google.geminicodeassist`, `google.google-antigravity`, `codeium.codeium`, `codeium.windsurf`, `saoudrizwan.claude-dev` (Cline), `rooveterinaryinc.roo-cline` (Roo Code), `kilocode.kilo-code`, `continue.continue`, `sourcegraph.cody-ai`, `tabnine.tabnine-vscode`, `amazonwebservices.amazon-q-vscode`, `supermaven.supermaven`, `blackboxapp.blackbox`, `augment.vscode-augment`.

### 5.5. Danh sách Web / URL (`URLBlocklist` trên Chrome / Edge / Cốc Cốc — Giữ `claude.ai`, `anthropic.com`)
- **Nhóm A — Trang tải AI IDE / Agent / Local LLM (khuyến nghị chặn 100%):**
  `cursor.com`, `windsurf.com`, `codeium.com`, `trae.ai`, `kiro.dev`, `antigravity.google`, `opencode.ai`, `aider.chat`, `ollama.com`, `lmstudio.ai`, `jan.ai`, `cherry-ai.com`, `cline.bot`, `roocode.com`, `continue.dev`.
- **Nhóm B — Web Chat / Mô hình AI ngoài (tùy Anh quyết định giữ ChatGPT Cấp 1 theo MAT-006 hay chặn hết):**
  `chatgpt.com`, `chat.openai.com`, `gemini.google.com`, `aistudio.google.com`, `notebooklm.google.com`, `copilot.microsoft.com`, `chat.deepseek.com`, `grok.com`, `x.ai`, `perplexity.ai`, `poe.com`, `chat.qwen.ai`, `kimi.ai`, `kimi.moonshot.cn`, `chat.mistral.ai`, `huggingface.co/chat`, `character.ai`.

