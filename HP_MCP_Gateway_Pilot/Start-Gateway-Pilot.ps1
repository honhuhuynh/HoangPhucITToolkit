<#
.SYNOPSIS
    Khoi tao va chay thu nghiem HP-MCP-Gateway Pilot tren VM 192.168.20.30.
    Chay bang PowerShell (Run as Administrator) tren VM 192.168.20.30.
#>
param(
    [string]$AllowedClientCIDR = "192.168.10.0/24",
    [int]$Port = 8765,
    [switch]$SetupOnly
)

$ErrorActionPreference = "Stop"
$BaseDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $BaseDir

Write-Host "=== [1/4] Kiem tra Python & VirtualEnv ===" -ForegroundColor Cyan
$VenvDir = Join-Path $BaseDir ".venv"
$VenvPy = Join-Path $VenvDir "Scripts\python.exe"

if (-not (Test-Path $VenvPy)) {
    python -m venv $VenvDir
}
& $VenvPy -m pip install --upgrade pip -q
& $VenvPy -m pip install -r (Join-Path $BaseDir "requirements.txt") -q

Write-Host "=== [2/4] Khoi tao config.json & Token ngau nhien (neu chua co) ===" -ForegroundColor Cyan
$ConfigPath = Join-Path $BaseDir "config.json"
$ExamplePath = Join-Path $BaseDir "config.example.json"

if (-not (Test-Path $ConfigPath)) {
    $bytes = New-Object byte[] 32
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    $token = ([BitConverter]::ToString($bytes) -replace "-", "").ToLower()

    $cfgContent = (Get-Content $ExamplePath -Raw -Encoding UTF8).Replace(
        "CHANGE_ME_TO_RANDOM_LONG_TOKEN_FOR_IT_PILOT",
        $token
    )
    $cfgObj = $cfgContent | ConvertFrom-Json
    $cfgObj.python_bin = $VenvPy
    $cfgObj.port = $Port
    $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($ConfigPath, ($cfgObj | ConvertTo-Json -Depth 5), $utf8NoBom)

    # Khoa NTFS file config.json (chi SYSTEM + Administrators doc duoc token)
    icacls $ConfigPath /inheritance:r /grant:r "SYSTEM:F" "Administrators:F" | Out-Null

    Write-Host "`n[TOKEN PILOT DA DUOC TAO - COPY SANG MAY IT]:" -ForegroundColor Yellow
    Write-Host "  $token`n" -ForegroundColor Green

    $itCfg = @{
        mcpServers = @{
            "hp-bim-manager" = @{
                url = "http://192.168.20.30:$Port/mcp/bim-manager"
                headers = @{
                    Authorization = "Bearer $token"
                }
            }
        }
    } | ConvertTo-Json -Depth 4
    $itOutPath = Join-Path $BaseDir "it_mcp_config.generated.json"
    [System.IO.File]::WriteAllText($itOutPath, $itCfg, $utf8NoBom)
    Write-Host "Da xuat mau cau hinh cho may IT tai: $itOutPath" -ForegroundColor Gray
}
else {
    Write-Host "Da co san config.json, giu nguyen Token hien tai." -ForegroundColor Gray
}

Write-Host "=== [3/4] Mo Windows Firewall cho duy nhat port $Port (tu $AllowedClientCIDR) ===" -ForegroundColor Cyan
$RuleName = "Allow-HP-MCP-Gateway-$Port"
netsh advfirewall firewall delete rule name="$RuleName" 2>$null | Out-Null
netsh advfirewall firewall add rule `
    name="$RuleName" `
    dir=in `
    action=allow `
    protocol=TCP `
    localport=$Port `
    remoteip="$AllowedClientCIDR,192.168.20.0/24" `
    profile=any | Out-Null

if ($SetupOnly) {
    Write-Host "Hoan tat cai dat (-SetupOnly)." -ForegroundColor Green
    exit 0
}

Write-Host "=== [4/4] Khoi chay HP-MCP-Gateway tren port $Port ===" -ForegroundColor Cyan
Write-Host "Healthcheck: http://192.168.20.30:$Port/healthz" -ForegroundColor Gray
Write-Host "MCP Endpoint: http://192.168.20.30:$Port/mcp/bim-manager" -ForegroundColor Gray
& $VenvPy (Join-Path $BaseDir "server.py")
