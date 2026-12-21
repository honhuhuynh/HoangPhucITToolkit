# GPO Startup Script (chay quyen SYSTEM) — Chan cai dat & mo su dung cac AI Agent / IDE / Web AI khac
# Chi giu duy nhat Claude Desktop (Chat + Code tich hop san).
# Tham khao cau truc tu GPO HP-Chan-UltraViewer & HP-Cam-Truy-Cap-Tu-Xa.
# Ghi log tai: C:\ProgramData\HP-ChanAIAgent\go.log

$ErrorActionPreference = 'Continue'
$LogDir = Join-Path $env:ProgramData 'HP-ChanAIAgent'
New-Item -ItemType Directory -Force -Path $LogDir | Out-Null
$LogFile = Join-Path $LogDir 'go.log'
function Ghi([string]$m) {
    Add-Content -Path $LogFile -Value ((Get-Date).ToString('s') + ' | ' + $m) -Encoding UTF8
}

# 1. KIEM TRA WHITELIST MAY QUAN TRI (IT / BM)
$WhitelistComputers = @('IT-HP01-PC', 'IT-HP01', 'BM-HP', 'BM-HP-01', 'ARC-HP08-PC', 'ARC-HP08')
if ($WhitelistComputers -contains $env:COMPUTERNAME.ToUpper()) {
    Ghi "Bo qua may whitelist: $($env:COMPUTERNAME)"
    exit 0
}
Ghi "Bat dau ap dung chinh sach chan AI Agent khac tren: $($env:COMPUTERNAME)"

# 2. DANH MUC MUC TIEU CHAN (KHONG BAO GOM CLAUDE / ANTHROPIC)
$BlockedExes = @(
    'Antigravity.exe', 'Antigravity IDE.exe', 'agy-desktop-helper.exe', 'agy-desktop-rtc.exe',
    'Cursor.exe', 'Windsurf.exe', 'Trae.exe', 'Kiro.exe', 'Zed.exe', 'Void.exe', 'PearAI.exe', 'Aide.exe',
    'Gemini.exe', 'GeminiAppLauncher.exe',
    'copilotapp.exe', 'copilotapphost.exe', 'CopilotComputerUse.exe',
    'ChatGPT.exe', 'Perplexity.exe', 'Poe.exe', 'DeepSeek.exe', 'Grok.exe', 'Cherry Studio.exe', 'Jan.exe',
    'ollama.exe', 'ollama app.exe', 'LM Studio.exe', 'gpt4all.exe', 'koboldcpp.exe', 'llama-server.exe', 'llama-cli.exe',
    'opencode.exe', 'aider.exe', 'goose.exe', 'amp.exe'
)

$BlockedDisplayPattern = '(?i)^(Antigravity|Cursor|Windsurf|Trae|Kiro|Void|PearAI|Aide|Gemini|Copilot|GitHub Copilot CLI|ChatGPT|Perplexity|Poe|DeepSeek|Grok|Cherry Studio|Jan|Ollama|LM Studio|GPT4All|OpenCode|Aider)\b'
$SafeExcludePattern   = '(?i)claude|anthropic|autodesk|revit|autocad|navisworks|civil ?3d|office|visual studio'

# 3. DUNG TIEN TRINH & TAT DICH VU AI KHAC
$ProcPattern = ($BlockedExes | ForEach-Object { [regex]::Escape($_ -replace '\.exe$', '') }) -join '|'
Get-Process -ErrorAction SilentlyContinue | Where-Object {
    ($_.Name -match "^($ProcPattern)$") -and ($_.Name -notmatch $SafeExcludePattern)
} | ForEach-Object {
    try { Stop-Process -Id $_.Id -Force -ErrorAction Stop; Ghi "Dung tien trinh: $($_.Name)" }
    catch { Ghi "LOI dung tien trinh $($_.Name): $($_.Exception.Message)" }
}

Get-CimInstance Win32_Service -ErrorAction SilentlyContinue | Where-Object {
    ($_.Name -match '(?i)ollama|lmstudio|copilotapp|antigravity|cursor|windsurf') -and ($_.Name -notmatch $SafeExcludePattern)
} | ForEach-Object {
    try {
        Stop-Service -Name $_.Name -Force -ErrorAction SilentlyContinue
        Set-Service -Name $_.Name -StartupType Disabled -ErrorAction Stop
        Ghi "Tat dich vu: $($_.Name)"
    } catch { Ghi "LOI tat dich vu $($_.Name)" }
}

# 4. GO CAI DAT UNG DUNG AI KHAC BANG UNINSTALLER CHINH THUC (HKLM + HKU)
$UninstallRoots = @(
    'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\*',
    'HKLM:\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*'
)
# Quet them nhanh HKU cho cac app cai per-user (Cursor, Antigravity, Gemini...)
if (Test-Path 'Registry::HKEY_USERS') {
    Get-ChildItem 'Registry::HKEY_USERS' -ErrorAction SilentlyContinue | Where-Object { $_.PSChildName -match '^S-1-5-21-' -and $_.PSChildName -notmatch '_Classes$' } | ForEach-Object {
        $UninstallRoots += "Registry::HKEY_USERS\$($_.PSChildName)\Software\Microsoft\Windows\CurrentVersion\Uninstall\*"
    }
}

$Apps = @(Get-ItemProperty $UninstallRoots -ErrorAction SilentlyContinue | Where-Object {
    $_.DisplayName -match $BlockedDisplayPattern -and
    $_.DisplayName -notmatch $SafeExcludePattern -and
    [string]$_.Publisher -notmatch '(?i)anthropic'
})

foreach ($app in $Apps) {
    $u = [string]$app.UninstallString
    if (-not $u) { continue }
    if ($u -match '(?i)"?([^"]*unins\d+\.exe)"?') {
        $p = Start-Process -FilePath $Matches[1] -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -PassThru -Wait
        Ghi "Go $($app.DisplayName): ma $($p.ExitCode)"
    } elseif ($u -match '(?i)"?([^"]*Uninstall[^"]*\.exe)"?') {
        $p = Start-Process -FilePath $Matches[1] -ArgumentList '/S', '--silent' -PassThru -Wait
        Ghi "Go $($app.DisplayName): ma $($p.ExitCode)"
    } elseif ($u -match '(?i)msiexec.*(\{[0-9A-F-]+\})') {
        $p = Start-Process -FilePath 'msiexec.exe' -ArgumentList '/x', $Matches[1], '/qn', '/norestart' -PassThru -Wait
        Ghi "Go MSI $($app.DisplayName): ma $($p.ExitCode)"
    } else {
        Ghi "Chua go duoc (se chan bang IFEO/SRP): $($app.DisplayName) | $u"
    }
}

# Go CLI AI cai qua npm global (neu co)
$npmCmd = Get-Command npm -ErrorAction SilentlyContinue
if ($npmCmd) {
    foreach ($pkg in @('@google/gemini-cli', '@openai/codex', 'opencode-ai', '@github/copilot')) {
        & npm uninstall -g $pkg 2>$null | Out-Null
    }
    Ghi "Da chay kiem tra go npm global CLI AI"
}

# 5. CHAN CHAY O MUC PROCESS: IFEO + DISALLOWRUN + SRP (SAFER)
$IfeoBase = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options'
foreach ($exe in $BlockedExes) {
    $k = Join-Path $IfeoBase $exe
    if (-not (Test-Path $k)) { New-Item -Path $k -Force | Out-Null }
    Set-ItemProperty -Path $k -Name 'Debugger' -Value 'systray.exe' -Type String
}

$ExpPol = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer'
if (-not (Test-Path $ExpPol)) { New-Item -Path $ExpPol -Force | Out-Null }
Set-ItemProperty -Path $ExpPol -Name 'DisallowRun' -Value 1 -Type DWord
$DisallowKey = Join-Path $ExpPol 'DisallowRun'
if (-not (Test-Path $DisallowKey)) { New-Item -Path $DisallowKey -Force | Out-Null }
$existingDisallow = @()
(Get-Item $DisallowKey -ErrorAction SilentlyContinue).Property | ForEach-Object {
    $existingDisallow += [string](Get-ItemPropertyValue -Path $DisallowKey -Name $_ -ErrorAction SilentlyContinue)
}
$idx = 1
while (Get-ItemProperty -Path $DisallowKey -Name "$idx" -ErrorAction SilentlyContinue) { $idx++ }
foreach ($exe in $BlockedExes) {
    if ($existingDisallow -notcontains $exe) {
        Set-ItemProperty -Path $DisallowKey -Name "$idx" -Value $exe -Type String
        $idx++
    }
}

# Software Restriction Policies (SRP) — noi tiep vao Safer\CodeIdentifiers\0\Paths (khong ghi de GPO UltraViewer)
$SrpRoot = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Safer\CodeIdentifiers'
if (-not (Test-Path $SrpRoot)) { New-Item -Path $SrpRoot -Force | Out-Null }
if ($null -eq (Get-ItemProperty -Path $SrpRoot -Name 'DefaultLevel' -ErrorAction SilentlyContinue).DefaultLevel) {
    Set-ItemProperty -Path $SrpRoot -Name 'DefaultLevel' -Value 262144 -Type DWord
}
Set-ItemProperty -Path $SrpRoot -Name 'TransparentEnabled' -Value 1 -Type DWord
$SrpPaths = Join-Path $SrpRoot '0\Paths'
if (-not (Test-Path $SrpPaths)) { New-Item -Path $SrpPaths -Force | Out-Null }
$SrpTargets = @(
    '%LOCALAPPDATA%\Programs\antigravity\*',
    '%LOCALAPPDATA%\Programs\Antigravity IDE\*',
    '%LOCALAPPDATA%\Programs\cursor\*',
    '%LOCALAPPDATA%\Programs\Windsurf\*',
    '%LOCALAPPDATA%\Programs\Trae\*',
    '%LOCALAPPDATA%\Programs\Kiro\*',
    '%LOCALAPPDATA%\Programs\Ollama\*',
    '%LOCALAPPDATA%\Programs\LM Studio\*',
    '%LOCALAPPDATA%\Google\Gemini\*'
)
$existingSrp = @()
Get-ChildItem $SrpPaths -ErrorAction SilentlyContinue | ForEach-Object {
    $existingSrp += [string](Get-ItemPropertyValue -Path $_.PSPath -Name 'ItemData' -ErrorAction SilentlyContinue)
}
foreach ($tp in $SrpTargets) {
    if ($existingSrp -notcontains $tp) {
        $guid = "{$([guid]::NewGuid().ToString().ToUpper())}"
        $rk = Join-Path $SrpPaths $guid
        New-Item -Path $rk -Force | Out-Null
        Set-ItemProperty -Path $rk -Name 'ItemData' -Value $tp -Type String
        Set-ItemProperty -Path $rk -Name 'SaferFlags' -Value 0 -Type DWord
        Set-ItemProperty -Path $rk -Name 'Description' -Value 'HP-Chan-AI-Agent-Khac' -Type String
    }
}
Ghi "Da ap dung IFEO, DisallowRun va SRP"

# 6. KHOA NTFS CAC THU MUC CAI DAT / CAU HINH AI KHAC CUA USER
$BlockedUserDirs = @(
    '.gemini', '.codex', '.copilot', '.codeium', '.antigravity', '.antigravity-ide',
    '.cursor', '.windsurf', '.trae', '.kiro', '.config\opencode', '.aider', '.ollama', '.lmstudio',
    'AppData\Local\Programs\antigravity', 'AppData\Local\Programs\Antigravity IDE',
    'AppData\Local\Programs\cursor', 'AppData\Local\Programs\Windsurf', 'AppData\Local\Google\Gemini'
)
$Profiles = Get-CimInstance Win32_UserProfile | Where-Object { -not $_.Special -and $_.LocalPath -like 'C:\Users\*' }
foreach ($prof in $Profiles) {
    foreach ($rel in $BlockedUserDirs) {
        $full = Join-Path $prof.LocalPath $rel
        if (-not (Test-Path $full)) { New-Item -Path $full -ItemType Directory -Force -ErrorAction SilentlyContinue | Out-Null }
        if (Test-Path $full) {
            icacls $full /setowner 'Administrators' /T /Q 2>$null | Out-Null
            icacls $full /inheritance:r /grant:r 'SYSTEM:(OI)(CI)F' 'Administrators:(OI)(CI)F' 'Users:(OI)(CI)RX' /Q 2>$null | Out-Null
        }
    }
}
Ghi "Da khoa NTFS thu muc cau hinh/cai dat AI khac"

# 7. KHOA TOAN BO AI EXTENSION TREN VS CODE (USER CHI DUNG CLAUDE DESKTOP)
$VSCodePol = 'HKLM:\SOFTWARE\Policies\Microsoft\VSCode'
if (-not (Test-Path $VSCodePol)) { New-Item -Path $VSCodePol -Force | Out-Null }
$AllowedExtJson = '{"*":false,"ms-vscode.*":true,"ms-python.*":true,"ms-dotnettools.*":true}'
Set-ItemProperty -Path $VSCodePol -Name 'AllowedExtensions' -Value $AllowedExtJson -Type String
Ghi "Da khoa VS Code AllowedExtensions (chan toan bo AI extension)"

# 8. CHAN WEB AI NGOAI (URLBLOCKLIST NHOM A + B) TREN CHROME / EDGE / COC COC (GIU CLAUDE.AI)
$BlockedUrls = @(
    # Nhom A: Trang tai IDE / Agent / Local LLM
    'cursor.com', 'windsurf.com', 'codeium.com', 'trae.ai', 'kiro.dev',
    'antigravity.google', 'opencode.ai', 'aider.chat', 'ollama.com', 'lmstudio.ai',
    'jan.ai', 'cline.bot', 'roocode.com', 'continue.dev',
    # Nhom B: Web Chat / Mo hinh AI ngoai (tru claude.ai & anthropic.com)
    'chatgpt.com', 'chat.openai.com', 'gemini.google.com', 'aistudio.google.com',
    'notebooklm.google.com', 'copilot.microsoft.com', 'chat.deepseek.com',
    'grok.com', 'x.ai', 'perplexity.ai', 'poe.com', 'chat.qwen.ai',
    'kimi.ai', 'kimi.moonshot.cn', 'chat.mistral.ai', 'huggingface.co/chat', 'character.ai'
)
$BrowserRoots = @(
    'HKLM:\SOFTWARE\Policies\Google\Chrome\URLBlocklist',
    'HKLM:\SOFTWARE\Policies\Microsoft\Edge\URLBlocklist',
    'HKLM:\SOFTWARE\Policies\CocCoc\Browser\URLBlocklist'
)
foreach ($br in $BrowserRoots) {
    if (-not (Test-Path $br)) { New-Item -Path $br -Force | Out-Null }
    $existingUrls = @()
    (Get-Item $br -ErrorAction SilentlyContinue).Property | ForEach-Object {
        $existingUrls += [string](Get-ItemPropertyValue -Path $br -Name $_ -ErrorAction SilentlyContinue)
    }
    $uIdx = 1
    while (Get-ItemProperty -Path $br -Name "$uIdx" -ErrorAction SilentlyContinue) { $uIdx++ }
    foreach ($u in $BlockedUrls) {
        if ($existingUrls -notcontains $u) {
            Set-ItemProperty -Path $br -Name "$uIdx" -Value $u -Type String
            $uIdx++
        }
    }
}
Ghi "Hoan tat URLBlocklist va chinh sach chan AI Agent khac"
