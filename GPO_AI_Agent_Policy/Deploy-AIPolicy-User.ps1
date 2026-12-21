# GPO User Logon Script (runs in User context)
# Ensures brand-new user profiles get policies for all AI agents immediately on first logon.
# If already NTFS-locked by Deploy-AIPolicy-Machine.ps1 (SYSTEM), silently skip without errors.

$SourceDir = "\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy"
$PolicyFile = "$SourceDir\hoangphuc-policy.md"

if (-not (Test-Path $PolicyFile)) {
    exit 0
}

$Targets = @(
    "$env:USERPROFILE\.gemini\config\rules\hoangphuc-policy.md",
    "$env:USERPROFILE\.gemini\GEMINI.md",
    "$env:USERPROFILE\.codex\AGENTS.md",
    "$env:USERPROFILE\.codex\AGENTS.override.md",
    "$env:USERPROFILE\.copilot\copilot-instructions.md",
    "$env:USERPROFILE\.copilot\instructions\hoangphuc-policy.instructions.md",
    "$env:USERPROFILE\Documents\Cline\Rules\hoangphuc-policy.md",
    "$env:USERPROFILE\.cline\rules\hoangphuc-policy.md",
    "$env:USERPROFILE\.codeium\windsurf\memories\global_rules.md",
    "$env:USERPROFILE\.config\opencode\AGENTS.md",
    "$env:USERPROFILE\.continue\rules\hoangphuc-policy.md"
)

foreach ($Target in $Targets) {
    try {
        $ParentDir = Split-Path -Path $Target -Parent
        if (-not (Test-Path $ParentDir)) {
            New-Item -Path $ParentDir -ItemType Directory -Force -ErrorAction Stop | Out-Null
        }

        if (Test-Path $Target) {
            attrib -R $Target 2>$null
        }
        Copy-Item -Path $PolicyFile -Destination $Target -Force -ErrorAction Stop
        attrib +R $Target
    }
    catch {
        # Already locked by Administrators/SYSTEM (Access Denied for User) -> expected behavior
    }
}
