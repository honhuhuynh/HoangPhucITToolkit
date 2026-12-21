# PowerShell 5.1 Compatible with UTF-8 BOM
param(
    [Parameter(Position = 0)]
    [string]$Target = '',
    [switch]$Silent = $false
)

if ([string]::IsNullOrWhiteSpace($Target)) {
    if ($args.Count -gt 0) {
        $Target = $args[0]
    } else {
        $Target = "$env:USERPROFILE\Downloads"
    }
}

try {
    if (-not (Test-Path -LiteralPath $Target)) {
        if (-not $Silent) {
            Add-Type -AssemblyName System.Windows.Forms -ErrorAction SilentlyContinue
            [System.Windows.Forms.MessageBox]::Show('Duong dan khong ton tai: ' + $Target, 'Hoang Phuc IT', 'OK', 'Warning')
        }
        exit 1
    }

    $isFolder = (Get-Item -LiteralPath $Target) -is [System.IO.DirectoryInfo]

    if ($isFolder) {
        $files = Get-ChildItem -LiteralPath $Target -Recurse -File -ErrorAction SilentlyContinue
        $count = 0
        if ($files) {
            $count = $files.Count
            foreach ($file in $files) {
                Unblock-File -LiteralPath $file.FullName -ErrorAction SilentlyContinue
            }
        }
        if (-not $Silent) {
            Add-Type -AssemblyName System.Windows.Forms -ErrorAction SilentlyContinue
            [System.Windows.Forms.MessageBox]::Show('Da mo khoa xem truoc thanh cong cho ' + $count + ' tep trong thu muc!', 'Hoang Phuc IT - Mo Khoa Xem Truoc', 'OK', 'Information')
        }
    } else {
        Unblock-File -LiteralPath $Target -ErrorAction SilentlyContinue
        if (-not $Silent) {
            Add-Type -AssemblyName System.Windows.Forms -ErrorAction SilentlyContinue
            $fileName = (Get-Item -LiteralPath $Target).Name
            [System.Windows.Forms.MessageBox]::Show('Da mo khoa xem truoc tep thanh cong!' + [Environment]::NewLine + $fileName, 'Hoang Phuc IT - Mo Khoa Xem Truoc', 'OK', 'Information')
        }
    }
} catch {
    if (-not $Silent) {
        Add-Type -AssemblyName System.Windows.Forms -ErrorAction SilentlyContinue
        [System.Windows.Forms.MessageBox]::Show('Loi khi mo khoa: ' + $_.Exception.Message, 'Hoang Phuc IT', 'OK', 'Error')
    }
}
