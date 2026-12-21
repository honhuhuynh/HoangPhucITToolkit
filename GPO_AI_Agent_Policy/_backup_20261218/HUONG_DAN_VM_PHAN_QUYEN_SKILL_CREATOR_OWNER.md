# HƯỚNG DẪN PHÂN QUYỀN NTFS KHO SKILL 5 BỘ MÔN (`CREATOR OWNER` — ZERO-DENY)

> **Đối tượng thực hiện:** Agent / IT vận hành trên Server hoặc VM có quyền quản trị phân quyền (`Administrators` / `HP-BIMManager`).
> **Mục tiêu:** Phân quyền cho kho Skill của **5 bộ môn** trong `\\192.168.20.20\BIM-Library\09_Scripts\`:
> - **Nhân sự bộ môn (kể cả Leader):** Chỉ được **Đọc/Chạy** skill có sẵn của bộ môn mình, **tự tạo mới và sửa/xóa file do chính họ tạo ra** — **KHÔNG** có quyền sửa/xóa file có sẵn của công ty hoặc của người khác.
> - **BIM Coordinator & BIM Manager (`HP-BIMCoordinator`, `HP-BIMManager`):** Có **Full Control** trên toàn bộ cả 5 bộ môn.

---

## 1. Bảng ánh xạ Thư mục Bộ môn & Nhóm AD
*(Kiểm tra lại đúng tên nhóm AD thực tế trong Active Directory trước khi chạy, đặc biệt cho `04_HPQSBIM` và `05_HPFABIM`)*:

| Thư mục bộ môn (`09_Scripts\...`) | Thư mục Skill mục tiêu | Nhóm AD bộ môn (`$TargetGroup`) |
| :--- | :--- | :--- |
| `01_HPAABIM` *(Kiến trúc - ARC)* | `01_HPAABIM\.agents\skills` *(và `.claude\skills`)* | `HOANGPHUC\HP-BIM-ARC` *(hoặc `HP-BIMModeler-ARC`)* |
| `02_HPESBIM` *(Kết cấu - STR)* | `02_HPESBIM\.agents\skills` *(và `.claude\skills`)* | `HOANGPHUC\HP-BIM-STR` |
| `03_HPMEPBIM` *(Cơ điện - MEP)* | `03_HPMEPBIM\.agents\skills` *(và `.claude\skills`)* | `HOANGPHUC\HP-BIM-MEP` |
| `04_HPQSBIM` *(Dự toán - QS)* | `04_HPQSBIM\.agents\skills` *(và `.claude\skills`)* | `HOANGPHUC\HP-BIM-QS` *(hoặc nhóm QS thực tế)* |
| `05_HPFABIM` *(Dự án / FA)* | `05_HPFABIM\.agents\skills` *(và `.claude\skills`)* | `HOANGPHUC\HP-BIM-FA` *(hoặc nhóm FA thực tế)* |

---

## 2. Nguyên tắc bắt buộc trước khi chạy
* **Zero-Deny:** Không sử dụng quyền `Deny`.
* **Backup trước khi sửa:** Luôn chạy `icacls /save` trước khi thay đổi ACL.
* **Áp dụng đúng cấp:** Chỉ cấp `Create + CREATOR OWNER` vào **đúng thư mục `.claude\skills`** (và `.agents\skills` nếu dùng). Thư mục cha (`01_HPAABIM`..`05_HPFABIM`) giữ `This folder only` cho nhóm nhân viên để tránh user ghi lung tung ra ngoài.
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
    @{ Folder = "05_HPFABIM";  Groups = @("HOANGPHUC\HP-BIM-FA",  "HOANGPHUC\HP-BIMLeader-FA")  }
)

$Timestamp = Get-Date -Format "yyyyMMdd_HHmmss"

foreach ($item in $DeptMap) {
    $DeptRoot = Join-Path $BaseScripts $item.Folder
    $SkillTargets = @(
        (Join-Path $DeptRoot ".agents\skills"),
        (Join-Path $DeptRoot ".claude\skills")
    )

    foreach ($SkillsDir in $SkillTargets) {
        if (-not (Test-Path $SkillsDir)) {
            Write-Host "[SKIP] Chua ton tai thu muc: $SkillsDir" -ForegroundColor Yellow
            continue
        }

        Write-Host "`n=== Xu ly: $SkillsDir ===" -ForegroundColor Cyan

        # BƯỚC 1: SAO LƯU ACL HIỆN TẠI
        $SafeTag = ($SkillsDir -replace '[:\\]', '_')
        $BackupFile = Join-Path $BackupDir "acl_${SafeTag}_$Timestamp.txt"
        icacls $SkillsDir /save $BackupFile /T /C | Out-Null
        Write-Host "  [1/4] Backup ACL: $BackupFile"

        # BƯỚC 2: CHUẨN HÓA OWNER CHO SKILL CHUẨN HIỆN CÓ
        icacls $SkillsDir /setowner "Administrators" /T /C /Q | Out-Null
        Write-Host "  [2/4] Owner = Administrators"

        # BƯỚC 3: ĐẶT QUYỀN NTFS ZERO-DENY + CREATOR OWNER
        icacls $SkillsDir /inheritance:r `
            /grant:r "NT AUTHORITY\SYSTEM:(OI)(CI)F" `
            /grant:r "BUILTIN\Administrators:(OI)(CI)F" `
            /grant:r "HOANGPHUC\HP-BIMManager:(OI)(CI)F" `
            /grant:r "HOANGPHUC\HP-BIMCoordinator:(OI)(CI)F" `
            /grant:r "HOANGPHUC\Backup:(OI)(CI)RX" `
            /grant:r "CREATOR OWNER:(OI)(CI)(IO)M"

        foreach ($Group in $item.Groups) {
            try {
                icacls $SkillsDir /grant "${Group}:(OI)(CI)RX" /grant "${Group}:(CI)(WD,AD)" | Out-Null
                Write-Host "        + Da gan quyen Create + RX cho: $Group"
            }
            catch {
                Write-Host "        [!] Bo qua nhom chua ton tai: $Group" -ForegroundColor DarkYellow
            }
        }

        icacls "$SkillsDir\*" /reset /T /C /Q | Out-Null
        Write-Host "  [3/4] Da ap dung CREATOR OWNER thanh cong." -ForegroundColor Green

        # BƯỚC 4: IN RA ACL ĐỂ KIỂM TRA
        Write-Host "  [4/4] Kiem tra ACL:"
        icacls $SkillsDir
    }
}
```

---

## 4. Checklist nghiệm thu & Rollback
* **Nghiệm thu:**
  1. Nhân viên bộ môn tạo mới `test-skill\SKILL.md` trong `.claude\skills` của bộ môn mình → **Thành công**; tự sửa/xóa file của mình → **Thành công**.
  2. Nhân viên (kể cả Leader) thử sửa/xóa skill chuẩn công ty hoặc skill của đồng nghiệp → **Bị chặn (`Access Denied`)**.
  3. **BIM Coordinator (`HP-BIMCoordinator`) & BIM Manager (`HP-BIMManager`)** kiểm tra sửa/xóa/tạo trên cả 5 bộ môn → **Thành công (Full Control)**.
  4. Nhân viên bộ môn này mở thư mục skill của bộ môn khác (nếu không thuộc nhóm AD đó) → **Bị chặn (`Access Denied`)**.
* **Rollback khôi phục:**
  ```powershell
  $ParentDir = Split-Path -Path $SkillsDir -Parent
  icacls $ParentDir /restore "C:\ACL_Backup\<Ten_File_Backup>"
  ```
