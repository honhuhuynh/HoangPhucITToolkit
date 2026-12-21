# GPO Computer Startup Script (runs as SYSTEM)
# Target: Windows 10 / Windows 11 in domain hoangphuc.bd
# Policy: Lock rule/policy files, lock local Skills folders (server-only via _de-xuat-skill), & Claude Desktop Cowork/MCP guardrails, while ALLOWING Extensions.

$SourceDir = "\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy"
$PolicyFile = "$SourceDir\hoangphuc-policy.md"

if (-not (Test-Path $SourceDir) -or -not (Test-Path $PolicyFile)) {
    exit 1
}

function Set-LockedRuleDirectory {
    param(
        [string]$DirPath,
        [string]$FileName
    )
    if (-not (Test-Path $DirPath)) {
        New-Item -Path $DirPath -ItemType Directory -Force | Out-Null
    }
    icacls $DirPath /grant "SYSTEM:(OI)(CI)F" /Q | Out-Null

    $TargetFile = Join-Path $DirPath $FileName
    if (Test-Path $TargetFile) {
        attrib -R -H -S $TargetFile
    }
    Copy-Item -Path $PolicyFile -Destination $TargetFile -Force

    icacls $DirPath /setowner "Administrators" /T /Q | Out-Null
    icacls $DirPath /inheritance:r /grant:r "SYSTEM:(OI)(CI)F" "Administrators:(OI)(CI)F" "Users:(OI)(CI)RX" /Q | Out-Null
}

function Set-LockedRuleFileOnly {
    param(
        [string]$FilePath
    )
    $ParentDir = Split-Path -Path $FilePath -Parent
    if (-not (Test-Path $ParentDir)) {
        New-Item -Path $ParentDir -ItemType Directory -Force | Out-Null
    }
    if (Test-Path $FilePath) {
        icacls $FilePath /grant "SYSTEM:F" /Q | Out-Null
        attrib -R -H -S $FilePath
    }
    Copy-Item -Path $PolicyFile -Destination $FilePath -Force

    icacls $FilePath /setowner "Administrators" /Q | Out-Null
    icacls $FilePath /inheritance:r /grant:r "SYSTEM:F" "Administrators:F" "Users:RX" /Q | Out-Null
}

function Set-WritableUserFolder {
    param(
        [string]$DirPath
    )
    if (Test-Path $DirPath) {
        # Grant Users Modify on the folder (without slow /T over huge extension trees unless needed)
        icacls $DirPath /grant "Users:(OI)(CI)M" /Q | Out-Null
    }
}

# 1. CLAUDE CODE (CLI, VS Code Extension & Claude Desktop Code tab): C:\Program Files\ClaudeCode\
$ClaudeDir = "C:\Program Files\ClaudeCode"
Set-LockedRuleDirectory -DirPath $ClaudeDir -FileName "CLAUDE.md"
icacls $ClaudeDir /grant "SYSTEM:(OI)(CI)F" /Q | Out-Null
Copy-Item "$SourceDir\managed-settings.json" "$ClaudeDir\managed-settings.json" -Force
icacls $ClaudeDir /setowner "Administrators" /T /Q | Out-Null
icacls $ClaudeDir /inheritance:r /grant:r "SYSTEM:(OI)(CI)F" "Administrators:(OI)(CI)F" "Users:(OI)(CI)RX" /Q | Out-Null

# 2. GEMINI CLI (System-wide): C:\ProgramData\gemini-cli\
$GeminiDir = "C:\ProgramData\gemini-cli"
if (-not (Test-Path $GeminiDir)) {
    New-Item -Path $GeminiDir -ItemType Directory -Force | Out-Null
}
icacls $GeminiDir /grant "SYSTEM:(OI)(CI)F" /Q | Out-Null
if (Test-Path "$SourceDir\gemini-settings.json") {
    Copy-Item "$SourceDir\gemini-settings.json" "$GeminiDir\settings.json" -Force
}
icacls $GeminiDir /setowner "Administrators" /T /Q | Out-Null
icacls $GeminiDir /inheritance:r /grant:r "SYSTEM:(OI)(CI)F" "Administrators:(OI)(CI)F" "Users:(OI)(CI)RX" /Q | Out-Null

# 3. ALL USER PROFILES
$ExcludedFolders = @("Public", "Default", "Default User", "All Users")
$UserProfiles = Get-ChildItem -Path "C:\Users" -Directory | Where-Object {
    $ExcludedFolders -notcontains $_.Name -and (Test-Path "$($_.FullName)\NTUSER.DAT")
}

foreach ($Profile in $UserProfiles) {
    $Root = $Profile.FullName

    # Lock Rules folders (Users cannot edit/rename/delete company policy)
    Set-LockedRuleDirectory -DirPath (Join-Path $Root ".gemini\config\rules") -FileName "hoangphuc-policy.md"
    Set-LockedRuleDirectory -DirPath (Join-Path $Root "Documents\Cline\Rules") -FileName "hoangphuc-policy.md"
    Set-LockedRuleDirectory -DirPath (Join-Path $Root ".cline\rules") -FileName "hoangphuc-policy.md"
    Set-LockedRuleDirectory -DirPath (Join-Path $Root ".continue\rules") -FileName "hoangphuc-policy.md"
    Set-LockedRuleDirectory -DirPath (Join-Path $Root ".copilot\instructions") -FileName "hoangphuc-policy.instructions.md"

    # Lock individual rule files in shared config folders
    Set-LockedRuleFileOnly -FilePath (Join-Path $Root ".gemini\GEMINI.md")
    Set-LockedRuleFileOnly -FilePath (Join-Path $Root ".codex\AGENTS.md")
    Set-LockedRuleFileOnly -FilePath (Join-Path $Root ".codex\AGENTS.override.md")
    Set-LockedRuleFileOnly -FilePath (Join-Path $Root ".copilot\copilot-instructions.md")
    Set-LockedRuleFileOnly -FilePath (Join-Path $Root ".codeium\windsurf\memories\global_rules.md")
    Set-LockedRuleFileOnly -FilePath (Join-Path $Root ".config\opencode\AGENTS.md")

    # LOCK local Skills folders (users must save proposed skills on server 09_Scripts\<Dept>\_de-xuat-skill, not local PC)
    foreach ($skillDir in @((Join-Path $Root ".gemini\config\skills"), (Join-Path $Root ".agents\skills"), (Join-Path $Root ".claude\skills"))) {
        if (-not (Test-Path $skillDir)) { New-Item -Path $skillDir -ItemType Directory -Force | Out-Null }
        icacls $skillDir /setowner "Administrators" /T /Q | Out-Null
        icacls $skillDir /inheritance:r /grant:r "SYSTEM:(OI)(CI)F" "Administrators:(OI)(CI)F" "Users:(OI)(CI)RX" /Q | Out-Null
    }

    # OPEN Extensions folders so users can install extensions
    Set-WritableUserFolder -DirPath (Join-Path $Root ".antigravity\extensions")
    Set-WritableUserFolder -DirPath (Join-Path $Root ".antigravity-ide\extensions")
    Set-WritableUserFolder -DirPath (Join-Path $Root ".vscode\extensions")

    # Lock Antigravity user mcp_config.json (sync central mcp_config.json if provided on DC, else create empty)
    $McpConfigPath = Join-Path $Root ".gemini\config\mcp_config.json"
    $CentralMcp = "$SourceDir\mcp_config.json"
    if (Test-Path $CentralMcp) {
        if (Test-Path $McpConfigPath) {
            icacls $McpConfigPath /grant "SYSTEM:F" /Q | Out-Null
            attrib -R -H -S $McpConfigPath
        }
        Copy-Item -Path $CentralMcp -Destination $McpConfigPath -Force
    }
    elseif (-not (Test-Path $McpConfigPath)) {
        '{"mcpServers":{}}' | Set-Content -Path $McpConfigPath -Encoding UTF8
    }
    icacls $McpConfigPath /setowner "Administrators" /Q | Out-Null
    icacls $McpConfigPath /inheritance:r /grant:r "SYSTEM:F" "Administrators:F" "Users:RX" /Q | Out-Null
}

# 4. CLAUDE DESKTOP APP POLICY (HKLM\SOFTWARE\Policies\Claude)
# - Enable Claude Code tab (which enforces C:\Program Files\ClaudeCode\CLAUDE.md + managed-settings.json)
# - Enable Desktop Extensions (per user request to allow extensions)
# - Keep Cowork disabled (secureVmFeaturesEnabled = 0) because Cowork VM ignores local CLAUDE.md
# - Keep local dev MCP disabled unless IT unlocks
$ClaudeDesktopPolicyKey = "HKLM:\SOFTWARE\Policies\Claude"
if (-not (Test-Path $ClaudeDesktopPolicyKey)) {
    New-Item -Path $ClaudeDesktopPolicyKey -Force | Out-Null
}
Set-ItemProperty -Path $ClaudeDesktopPolicyKey -Name "isClaudeCodeForDesktopEnabled" -Value 1 -Type DWord
Set-ItemProperty -Path $ClaudeDesktopPolicyKey -Name "isDesktopExtensionEnabled" -Value 1 -Type DWord
Set-ItemProperty -Path $ClaudeDesktopPolicyKey -Name "isDesktopExtensionDirectoryEnabled" -Value 1 -Type DWord
Set-ItemProperty -Path $ClaudeDesktopPolicyKey -Name "secureVmFeaturesEnabled" -Value 0 -Type DWord
Set-ItemProperty -Path $ClaudeDesktopPolicyKey -Name "isLocalDevMcpEnabled" -Value 0 -Type DWord

# 5. VS CODE EXTENSION POLICY: Remove AllowedExtensions lock so users can install extensions freely
$VSCodePolicyKey = "HKLM:\SOFTWARE\Policies\Microsoft\VSCode"
if (Test-Path $VSCodePolicyKey) {
    Remove-ItemProperty -Path $VSCodePolicyKey -Name "AllowedExtensions" -ErrorAction SilentlyContinue
}
