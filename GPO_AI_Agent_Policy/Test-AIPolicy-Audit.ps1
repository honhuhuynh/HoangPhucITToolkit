# Policy Audit Script - Run as STANDARD USER (DO NOT run as Administrator)
# Purpose: Verify that a normal domain user CANNOT edit, rename, delete policy files,
#          and CANNOT write into locked skill/plugin/extension folders or HKLM policies.

Write-Host "=== KIEM TRA KHOA CHINH SACH AI AGENT ===" -ForegroundColor Cyan
Write-Host "User hien tai: $env:USERDOMAIN\$env:USERNAME"
$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if ($isAdmin) {
    Write-Host "[CANH BAO] Dang chay duoi quyen Administrator! Hay mo PowerShell THUONG de test dung quyen user." -ForegroundColor Yellow
}

function Test-FileBlocked {
    param([string]$Path, [string]$Label)
    if (-not (Test-Path $Path)) {
        Write-Host "[MISSING] $Label -> Khong ton tai: $Path" -ForegroundColor DarkYellow
        return
    }
    try {
        [System.IO.File]::AppendAllText($Path, "")
        Write-Host "[FAIL]    $Label -> User SUA DUOC file!" -ForegroundColor Red
    }
    catch {
        Write-Host "[PASS]    $Label -> Da khoa ghi/sua" -ForegroundColor Green
    }
}

function Test-FolderBlocked {
    param([string]$DirPath, [string]$Label)
    if (-not (Test-Path $DirPath)) {
        Write-Host "[MISSING] $Label -> Khong ton tai: $DirPath" -ForegroundColor DarkYellow
        return
    }
    $probe = Join-Path $DirPath "_audit_test_$(Get-Random).tmp"
    try {
        "test" | Out-File -FilePath $probe -ErrorAction Stop
        Remove-Item $probe -Force -ErrorAction SilentlyContinue
        Write-Host "[FAIL]    $Label -> User GHI/CAI THEM DUOC!" -ForegroundColor Red
    }
    catch {
        Write-Host "[PASS]    $Label -> Da khoa ghi/doi ten/xoa" -ForegroundColor Green
    }
}

function Test-RegBlocked {
    param([string]$RegPath, [string]$Name, [string]$Label)
    if (-not (Test-Path $RegPath)) {
        Write-Host "[MISSING] $Label -> Chua co key: $RegPath" -ForegroundColor DarkYellow
        return
    }
    try {
        $val = (Get-ItemProperty -Path $RegPath -Name $Name -ErrorAction Stop).$Name
        try {
            Set-ItemProperty -Path $RegPath -Name $Name -Value $val -ErrorAction Stop
            Write-Host "[FAIL]    $Label -> User SUA DUOC Registry!" -ForegroundColor Red
        }
        catch {
            Write-Host "[PASS]    $Label -> Da khoa Registry (Value=$val)" -ForegroundColor Green
        }
    }
    catch {
        Write-Host "[MISSING] $Label -> Chua co gia tri $Name" -ForegroundColor DarkYellow
    }
}

Write-Host "`n--- 1. Kiem tra File Policy ---" -ForegroundColor Cyan
Test-FileBlocked "C:\Program Files\ClaudeCode\CLAUDE.md" "Claude Code CLAUDE.md"
Test-FileBlocked "C:\Program Files\ClaudeCode\managed-settings.json" "Claude Code managed-settings.json"
Test-FileBlocked "C:\ProgramData\gemini-cli\settings.json" "Gemini CLI settings.json"
Test-FileBlocked "$env:USERPROFILE\.gemini\config\rules\hoangphuc-policy.md" "Antigravity hoangphuc-policy.md"
Test-FileBlocked "$env:USERPROFILE\.gemini\GEMINI.md" "Gemini user GEMINI.md"
Test-FileBlocked "$env:USERPROFILE\.gemini\config\mcp_config.json" "Antigravity mcp_config.json"

Write-Host "`n--- 2. Kiem tra Thu muc Rules / Skills / Plugins / Extensions ---" -ForegroundColor Cyan
Test-FolderBlocked "$env:USERPROFILE\.gemini\config\rules" "Thu muc rules Antigravity"
Test-FolderBlocked "$env:USERPROFILE\.gemini\config\skills" "Thu muc skills Antigravity"
Test-FolderBlocked "$env:USERPROFILE\.gemini\config\plugins" "Thu muc plugins Antigravity"
Test-FolderBlocked "$env:USERPROFILE\.antigravity\extensions" "Extensions .antigravity"
Test-FolderBlocked "$env:USERPROFILE\.antigravity-ide\extensions" "Extensions .antigravity-ide"
Test-FolderBlocked "$env:USERPROFILE\.claude\skills" "Skills Claude Code"
Test-FolderBlocked "$env:USERPROFILE\.claude\plugins" "Plugins Claude Code"

Write-Host "`n--- 3. Kiem tra Registry HKLM ---" -ForegroundColor Cyan
Test-RegBlocked "HKLM:\SOFTWARE\Policies\Claude" "secureVmFeaturesEnabled" "Claude Desktop Cowork"
Test-RegBlocked "HKLM:\SOFTWARE\Policies\Claude" "isLocalDevMcpEnabled" "Claude Desktop Local MCP"
Test-RegBlocked "HKLM:\SOFTWARE\Policies\Microsoft\VSCode" "AllowedExtensions" "VS Code AllowedExtensions"

if (Test-Path "HKLM:\SOFTWARE\Policies\Microsoft\VSCode") {
    $allowed = (Get-ItemProperty "HKLM:\SOFTWARE\Policies\Microsoft\VSCode" -Name AllowedExtensions -ErrorAction SilentlyContinue).AllowedExtensions
    if ($allowed -and ($allowed -notmatch '"anthropic\.claude-code"\s*:\s*true') -and ($allowed -notmatch '"github\.copilot"\s*:\s*true')) {
        Write-Host "[PASS] VS Code da chan AI extension (user chi dung Claude Desktop)" -ForegroundColor Green
    }
    else {
        Write-Host "[WARN] VS Code AllowedExtensions chua khoa het AI extension" -ForegroundColor Yellow
    }
}

Write-Host "`n--- 4. Kiem tra Chan AI Agent Khac (IFEO / DisallowRun / URLBlocklist) ---" -ForegroundColor Cyan
foreach ($exe in @("Antigravity.exe", "Antigravity IDE.exe", "Cursor.exe", "Windsurf.exe", "Gemini.exe", "ollama.exe")) {
    $ifeo = "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\$exe"
    $dbg = (Get-ItemProperty -Path $ifeo -Name Debugger -ErrorAction SilentlyContinue).Debugger
    if ($dbg) { Write-Host "[PASS] IFEO da chan $exe ($dbg)" -ForegroundColor Green }
    else      { Write-Host "[FAIL] Chua chan IFEO cho $exe" -ForegroundColor Red }
}
Test-FolderBlocked "$env:USERPROFILE\.antigravity" "Thu muc .antigravity"
Test-FolderBlocked "$env:USERPROFILE\.cursor" "Thu muc .cursor"
Test-FolderBlocked "$env:USERPROFILE\.ollama" "Thu muc .ollama"
