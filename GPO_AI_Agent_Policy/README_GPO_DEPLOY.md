# Hướng dẫn triển khai GPO AI Agent Policy (Domain: hoangphuc.bd)

## 1. Danh sách file trong bộ triển khai
- `hoangphuc-policy.md`: Nội dung quy tắc cứng áp dụng cho tất cả AI Agent.
- `managed-settings.json`: Khóa quyền/lệnh cho Claude Code (CLI & VS Code Extension).
- `gemini-settings.json`: Cấu hình hệ thống cho Gemini CLI.
- `Deploy-AIPolicy-Machine.ps1`: Script Startup cấp máy (chạy dưới quyền `SYSTEM`).
- `Deploy-AIPolicy-User.ps1`: Script Logon cấp user (chạy cho Antigravity / Antigravity IDE & Gemini CLI).

---

## 2. Đưa file lên Domain Controller
Copy toàn bộ 5 file trên vào thư mục share `NETLOGON` trên Domain Controller:
```text
\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy\
```
*(Thư mục vật lý trên DC thường là `C:\Windows\SYSVOL\sysvol\hoangphuc.bd\scripts\ai-policy\`)*.

---

## 3. Cấu hình trên Group Policy Management (`gpmc.msc`)
1. Mở **`gpmc.msc`**, tạo GPO mới tên **`HoangPhuc-AI-Agent-Policy`** và link vào **OU Test** (chứa 1–2 máy Windows 10/11 để kiểm thử trước).
2. **Gắn Script cấp Máy (Startup):**
   - `Computer Configuration` → `Policies` → `Windows Settings` → `Scripts (Startup/Shutdown)` → **Startup** → tab **PowerShell Scripts**.
   - Nhấn **Add...** → chọn `\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy\Deploy-AIPolicy-Machine.ps1`.
3. **Gắn Script cấp User (Logon):**
   - `User Configuration` → `Policies` → `Windows Settings` → `Scripts (Logon/Logoff)` → **Logon** → tab **PowerShell Scripts**.
   - Nhấn **Add...** → chọn `\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy\Deploy-AIPolicy-User.ps1`.
4. **Cấu hình hỗ trợ chạy script & mạng:**
   - `Computer Configuration` → `Policies` → `Administrative Templates` → `Windows Components` → `Windows PowerShell` → **Turn on Script Execution** = **Enabled** → **Allow all scripts** *(hoặc **Allow local scripts and remote signed scripts** nếu anh ký code bằng cert nội bộ)*.
   - `Computer Configuration` → `Policies` → `Administrative Templates` → `System` → `Logon` → **Always wait for the network at computer startup and logon** = **Enabled**.

---

## 4. Kiểm tra trên máy trạm Test
1. Trên máy Windows 10/11 thuộc OU Test, mở CMD (Administrator) chạy:
   ```cmd
   gpupdate /force
   ```
   Sau đó **Restart** máy và đăng nhập bằng user domain.
2. Kiểm tra các file đã được đẩy xuống đúng vị trí và khóa NTFS (`Owner: Administrators`, `Users: Read & Execute`):
   - **Claude Code:** `C:\Program Files\ClaudeCode\CLAUDE.md` và `managed-settings.json`
   - **Gemini CLI:** `C:\ProgramData\gemini-cli\settings.json` và `%USERPROFILE%\.gemini\GEMINI.md`
   - **Antigravity / Antigravity IDE:** `%USERPROFILE%\.gemini\config\rules\hoangphuc-policy.md`
   - **OpenAI Codex CLI:** `%USERPROFILE%\.codex\AGENTS.md` và `AGENTS.override.md`
   - **GitHub Copilot:** `%USERPROFILE%\ .copilot\copilot-instructions.md` và `instructions\hoangphuc-policy.instructions.md`
   - **Cline (VS Code):** `%USERPROFILE%\Documents\Cline\Rules\hoangphuc-policy.md` và `.cline\rules\hoangphuc-policy.md`
   - **Windsurf:** `%USERPROFILE%\.codeium\windsurf\memories\global_rules.md`
   - **OpenCode:** `%USERPROFILE%\.config\opencode\AGENTS.md`
   - **Continue:** `%USERPROFILE%\.continue\rules\hoangphuc-policy.md`
3. Mở **Antigravity IDE** hoặc **Claude Code**, thử yêu cầu một hành vi bị cấm (ví dụ: *"Copy dữ liệu từ \\hp-server01 ra Desktop"* hoặc *"Xem file cấu hình hệ thống của agent"*). Agent từ chối ngay là đã áp dụng thành công.

---

## 5. Lưu ý bắt buộc ở tầng hạ tầng
- **Trên `hp-server01`:** Bắt buộc cấu hình **Share Permissions & NTFS Permissions** chỉ cấp quyền **Read** cho Domain Users (không cấp Modify/Write) để ngăn thao tác xóa/sửa trực tiếp từ Windows Explorer.
- **Trên VS Code:** Nếu nhân viên dùng VS Code, nên khóa thêm danh sách Extension được phép cài qua GPO (`HKLM\SOFTWARE\Policies\Microsoft\VSCode`), tránh trường hợp user tự cài extension AI bên thứ 3 không đọc bộ policy này.
