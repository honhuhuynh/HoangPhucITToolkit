# HƯỚNG DẪN PHÂN QUYỀN NTFS KHO SKILL 5 BỘ MÔN (`CREATOR OWNER` — ZERO-DENY)

> **Đối tượng thực hiện:** Agent / IT vận hành trên Server hoặc VM có quyền quản trị phân quyền (`Administrators` / `HP-BIMManager`).
> **Mục tiêu:** Phân quyền mô hình 2 vùng cho kho Skill của **5 bộ môn** trong `\\192.168.20.20\BIM-Library\09_Scripts\`:
> - **Vùng chính thức (`.claude\skills` và `.agents\skills`):** Nhân sự bộ môn (kể cả Leader) chỉ được **Đọc/Chạy (`RX`)** skill đã được phê duyệt — **KHÔNG** được tự ý ghi/sửa/xóa. Chỉ `HP-BIMCoordinator` và `HP-BIMManager` có **Full Control** để đưa skill từ vùng đề xuất vào sau khi đăng ký theo `LIB-001-CMD` Mục 4.
> - **Vùng đề xuất (`_de-xuat-skill`):** Nhân sự bộ môn (kể cả Leader) được **tự tạo mới và sửa/xóa bản đề xuất skill do chính họ tạo ra (`CREATOR OWNER`)** — **KHÔNG** có quyền sửa/xóa đề xuất của người khác.

---

## 1. Bảng ánh xạ Thư mục Bộ môn & Nhóm AD
*(Kiểm tra lại đúng tên nhóm AD thực tế trong Active Directory trước khi chạy, đặc biệt cho `04_HPQSBIM` và `05_HPFABIM`)*:

| Thư mục bộ môn (`09_Scripts\...`) | Vùng đề xuất (`CREATOR OWNER`) | Vùng chính thức (`RX` cho bộ môn) | Nhóm AD bộ môn (`$TargetGroup`) |
| :--- | :--- | :--- | :--- |
| `01_HPAABIM` *(Kiến trúc - ARC)* | `01_HPAABIM\_de-xuat-skill` | `01_HPAABIM\.claude\skills`, `.agents\skills` | `HOANGPHUC\HP-BIM-ARC` *(hoặc `HP-BIMModeler-ARC`)* |
| `02_HPESBIM` *(Kết cấu - STR)* | `02_HPESBIM\_de-xuat-skill` | `02_HPESBIM\.claude\skills`, `.agents\skills` | `HOANGPHUC\HP-BIM-STR` |
| `03_HPMEPBIM` *(Cơ điện - MEP)* | `03_HPMEPBIM\_de-xuat-skill` | `03_HPMEPBIM\.claude\skills`, `.agents\skills` | `HOANGPHUC\HP-BIM-MEP` |
| `04_HPQSBIM` *(Dự toán - QS)* | `04_HPQSBIM\_de-xuat-skill` | `04_HPQSBIM\.claude\skills`, `.agents\skills` | `HOANGPHUC\HP-BIM-QS` *(hoặc nhóm QS thực tế)* |
| `05_HPFABIM` *(Dự án / FA)* | `05_HPFABIM\_de-xuat-skill` | `05_HPFABIM\.claude\skills`, `.agents\skills` | `HOANGPHUC\HP-Finance` |

---

## 2. Nguyên tắc bắt buộc trước khi chạy
* **Zero-Deny:** Không sử dụng quyền `Deny`.
* **Backup trước khi sửa:** Luôn chạy `icacls /save` trước khi thay đổi ACL.
* **Áp dụng đúng cấp:** Chỉ cấp `Create + CREATOR OWNER` vào **đúng thư mục `_de-xuat-skill`**. Các thư mục `.claude\skills` và `.agents\skills` chỉ cấp `RX` cho bộ môn. Thư mục cha (`01_HPAABIM`..`05_HPFABIM`) giữ `This folder only` cho nhóm nhân viên để tránh user ghi lung tung ra ngoài.
* **Chuẩn hóa Owner:** Toàn bộ skill chuẩn của công ty đã có sẵn phải có `Owner = Administrators` (hoặc `HP-BIMManager`).

---

## 3. Script thực thi hàng loạt cho cả 5 bộ môn (PowerShell — Run as Administrator)

```powershell
$BaseScripts = "\\192.168.20.20\BIM-Library\09_Scripts"
$BackupDir   = "C:\ACL_Backup"

if (-not (Test-Path $BackupDir)) {
    New-Item -Path $BackupDir -ItemType Directory -Force | Out-Null
}

# Ánh xạ thư mục bộ môn -> Các nhóm AD của bộ môn đó (kể cả nhóm Leader cũng chỉ áp quyền Create + CREATOR OWNER)
$DeptMap = @(
    @{ Folder = "01_HPAABIM";  Groups = @("HOANGPHUC\HP-BIM-ARC", "HOANGPHUC\HP-BIMLeader-ARC") },
    @{ Folder = "02_HPESBIM";  Groups = @("HOANGPHUC\HP-BIM-STR", "HOANGPHUC\HP-BIMLeader-STR") },
    @{ Folder = "03_HPMEPBIM"; Groups = @("HOANGPHUC\HP-BIM-MEP", "HOANGPHUC\HP-BIMLeader-MEP") },
    @{ Folder = "04_HPQSBIM";  Groups = @("HOANGPHUC\HP-BIM-QS",  "HOANGPHUC\HP-BIMLeader-QS")  },
    @{ Folder = "05_HPFABIM";  Groups = @("HOANGPHUC\HP-Finance", "HOANGPHUC\HP-BIMLeader-FA")  }
)

$Timestamp = Get-Date -Format "yyyyMMdd_HHmmss"

foreach ($item in $DeptMap) {
    $DeptRoot = Join-Path $BaseScripts $item.Folder
    $OfficialTargets = @(
        (Join-Path $DeptRoot ".agents\skills"),
        (Join-Path $DeptRoot ".claude\skills")
    )
    $ProposalDir = Join-Path $DeptRoot "_de-xuat-skill"
    if (-not (Test-Path $ProposalDir)) { New-Item -Path $ProposalDir -ItemType Directory -Force | Out-Null }

    # A. VÙNG CHÍNH THỨC: Bộ môn chỉ Đọc/Chạy (RX); Coordinator/Manager Full Control
    foreach ($SkillsDir in $OfficialTargets) {
        if (-not (Test-Path $SkillsDir)) {
            Write-Host "[SKIP] Chua ton tai thu muc: $SkillsDir" -ForegroundColor Yellow
            continue
        }
        Write-Host "`n=== Vung chinh thuc (RX): $SkillsDir ===" -ForegroundColor Cyan
        $SafeTag = ($SkillsDir -replace '[:\\]', '_')
        $BackupFile = Join-Path $BackupDir "acl_${SafeTag}_$Timestamp.txt"
        icacls $SkillsDir /save $BackupFile /T /C | Out-Null
        icacls $SkillsDir /setowner "Administrators" /T /C /Q | Out-Null
        icacls $SkillsDir /inheritance:r `
            /grant:r "NT AUTHORITY\SYSTEM:(OI)(CI)F" `
            /grant:r "BUILTIN\Administrators:(OI)(CI)F" `
            /grant:r "HOANGPHUC\HP-BIMManager:(OI)(CI)F" `
            /grant:r "HOANGPHUC\HP-BIMCoordinator:(OI)(CI)F" `
            /grant:r "HOANGPHUC\Backup:(OI)(CI)RX"
        foreach ($Group in $item.Groups) {
            try { icacls $SkillsDir /grant "${Group}:(OI)(CI)RX" | Out-Null }
            catch { Write-Host "        [!] Bo qua nhom chua ton tai: $Group" -ForegroundColor DarkYellow }
        }
        icacls "$SkillsDir\*" /reset /T /C /Q | Out-Null
    }

    # B. VÙNG ĐỀ XUẤT (_de-xuat-skill): CREATOR OWNER cho nhân sự bộ môn
    Write-Host "`n=== Vung de xuat (CREATOR OWNER): $ProposalDir ===" -ForegroundColor Cyan
    $SafeTagP = ($ProposalDir -replace '[:\\]', '_')
    $BackupFileP = Join-Path $BackupDir "acl_${SafeTagP}_$Timestamp.txt"
    icacls $ProposalDir /save $BackupFileP /T /C | Out-Null
    icacls $ProposalDir /setowner "Administrators" /T /C /Q | Out-Null
    icacls $ProposalDir /inheritance:r `
        /grant:r "NT AUTHORITY\SYSTEM:(OI)(CI)F" `
        /grant:r "BUILTIN\Administrators:(OI)(CI)F" `
        /grant:r "HOANGPHUC\HP-BIMManager:(OI)(CI)F" `
        /grant:r "HOANGPHUC\HP-BIMCoordinator:(OI)(CI)F" `
        /grant:r "HOANGPHUC\Backup:(OI)(CI)RX" `
        /grant:r "CREATOR OWNER:(OI)(CI)(IO)M"
    foreach ($Group in $item.Groups) {
        try {
            icacls $ProposalDir /grant "${Group}:(OI)(CI)RX" /grant "${Group}:(CI)(WD,AD)" | Out-Null
            Write-Host "        + Da gan quyen Create + RX cho: $Group"
        }
        catch {
            Write-Host "        [!] Bo qua nhom chua ton tai: $Group" -ForegroundColor DarkYellow
        }
    }
    icacls "$ProposalDir\*" /reset /T /C /Q | Out-Null
    icacls $ProposalDir
}
```

---

## 4. Checklist nghiệm thu & Rollback
* **Nghiệm thu:**
  1. Nhân viên bộ môn tạo mới `test-skill\SKILL.md` trong `_de-xuat-skill` của bộ môn mình → **Thành công**; tự sửa/xóa file của mình → **Thành công**.
  2. Nhân viên (kể cả Leader) thử ghi/sửa/xóa trực tiếp trong `.claude\skills` / `.agents\skills` chính thức hoặc sửa/xóa đề xuất của đồng nghiệp → **Bị chặn (`Access Denied`)**.
  3. **BIM Coordinator (`HP-BIMCoordinator`) & BIM Manager (`HP-BIMManager`)** kiểm tra sửa/xóa/tạo trên cả 5 bộ môn → **Thành công (Full Control)**.
  4. Nhân viên bộ môn này mở thư mục skill của bộ môn khác (nếu không thuộc nhóm AD đó) → **Bị chặn (`Access Denied`)**.
* **Rollback khôi phục:**
  ```powershell
  $ParentDir = Split-Path -Path $SkillsDir -Parent
  icacls $ParentDir /restore "C:\ACL_Backup\<Ten_File_Backup>"
  ```
