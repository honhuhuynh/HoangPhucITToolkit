# IT Setup Mode Script (MUST run as Administrator on the target PC)
# Allows IT to unlock MCP / Cowork / Extensions temporarily or re-lock policy immediately.

param(
    [switch]$Unlock,
    [switch]$Lock
)

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
    Write-Host "[ERROR] Vui long chay PowerShell bang quyen Run as Administrator!" -ForegroundColor Red
    exit 1
}

function Unlock-ForIT {
    Write-Host ">>> Dang mo khoa tam thoi quyen MCP / Extension / Skill cho IT..." -ForegroundColor Yellow

    Remove-ItemProperty -Path "HKLM:\SOFTWARE\Policies\Microsoft\VSCode" -Name "AllowedExtensions" -ErrorAction SilentlyContinue
    Set-ItemProperty -Path "HKLM:\SOFTWARE\Policies\Claude" -Name "isDesktopExtensionEnabled" -Value 1 -Type DWord -ErrorAction SilentlyContinue
    Set-ItemProperty -Path "HKLM:\SOFTWARE\Policies\Claude" -Name "isDesktopExtensionDirectoryEnabled" -Value 1 -Type DWord -ErrorAction SilentlyContinue
    Set-ItemProperty -Path "HKLM:\SOFTWARE\Policies\Claude" -Name "isLocalDevMcpEnabled" -Value 1 -Type DWord -ErrorAction SilentlyContinue

    $ExcludedFolders = @("Public", "Default", "Default User", "All Users")
    $UserProfiles = Get-ChildItem -Path "C:\Users" -Directory | Where-Object {
        $ExcludedFolders -notcontains $_.Name -and (Test-Path "$($_.FullName)\NTUSER.DAT")
    }

    foreach ($Profile in $UserProfiles) {
        $Root = $Profile.FullName
        $DirsToOpen = @(
            (Join-Path $Root ".gemini\config\skills"),
            (Join-Path $Root ".gemini\config\plugins"),
            (Join-Path $Root ".agents\skills"),
            (Join-Path $Root ".claude\skills"),
            (Join-Path $Root ".claude\plugins"),
            (Join-Path $Root ".claude\commands"),
            (Join-Path $Root ".claude\agents"),
            (Join-Path $Root ".antigravity\extensions"),
            (Join-Path $Root ".antigravity-ide\extensions"),
            (Join-Path $Root ".vscode\extensions")
        )
        foreach ($D in $DirsToOpen) {
            if (Test-Path $D) {
                icacls $D /grant "Users:(OI)(CI)M" /Q | Out-Null
            }
        }
        $McpFile = Join-Path $Root ".gemini\config\mcp_config.json"
        if (Test-Path $McpFile) {
            icacls $McpFile /grant "Users:M" /Q | Out-Null
        }
    }

    Write-Host "[OK] Da mo khoa! IT co the cai dat Extension, Skill, MCP cho user." -ForegroundColor Green
}

function Lock-PolicyNow {
    Write-Host ">>> Dang khoa lai Policy theo cau hinh chuan..." -ForegroundColor Yellow
    $MachineScript = "\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy\Deploy-AIPolicy-Machine.ps1"
    if (-not (Test-Path $MachineScript)) {
        $MachineScript = Join-Path $PSScriptRoot "Deploy-AIPolicy-Machine.ps1"
    }
    if (Test-Path $MachineScript) {
        & $MachineScript
        Write-Host "[OK] Da khoa cung Policy thanh cong!" -ForegroundColor Green
    }
    else {
        Write-Host "[ERROR] Khong tim thay Deploy-AIPolicy-Machine.ps1!" -ForegroundColor Red
    }
}

if ($Unlock) {
    Unlock-ForIT
}
elseif ($Lock) {
    Lock-PolicyNow
}
else {
    Write-Host "=== HOANG PHUC IT - CHE DO CAI DAT EXTENSION / SKILL / MCP ===" -ForegroundColor Cyan
    Write-Host "1. Mo khoa tam thoi (Unlock)"
    Write-Host "2. Khoa lai theo Policy chuan (Lock)"
    $Choice = Read-Host "Chon (1 hoac 2)"
    if ($Choice -eq "1") { Unlock-ForIT }
    elseif ($Choice -eq "2") { Lock-PolicyNow }
}
