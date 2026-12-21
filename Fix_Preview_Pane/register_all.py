import winreg
import sys

helper = r'powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "C:\Users\HP\Desktop\TEST antigravity\HoangPhucITToolkit\Fix_Preview_Pane\Unblock-Helper.ps1"'

targets = [
    (r'Software\Classes\Directory\shell\UnblockPreview', '%1'),
    (r'Software\Classes\Directory\Background\shell\UnblockPreview', '%V'),
    (r'Software\Classes\Drive\shell\UnblockPreview', '%1'),
    (r'Software\Classes\*\shell\UnblockPreview', '%1'),
]

title = 'Mở khóa xem trước (Unblock Preview)'
icon = 'imageres.dll,102'

for subkey_path, arg in targets:
    try:
        key = winreg.CreateKey(winreg.HKEY_CURRENT_USER, subkey_path)
        winreg.SetValueEx(key, '', 0, winreg.REG_SZ, title)
        winreg.SetValueEx(key, 'Icon', 0, winreg.REG_SZ, icon)
        
        cmd_key = winreg.CreateKey(key, 'command')
        cmd_val = f'{helper} "{arg}"'
        winreg.SetValueEx(cmd_key, '', 0, winreg.REG_SZ, cmd_val)
        print(f'Registered: {subkey_path}')
    except Exception as e:
        print(f'Error registering {subkey_path}: {e}')

# Attachment Manager Policy: SaveZoneInformation = 1
try:
    pol_key = winreg.CreateKey(winreg.HKEY_CURRENT_USER, r'Software\Microsoft\Windows\CurrentVersion\Policies\Attachments')
    winreg.SetValueEx(pol_key, 'SaveZoneInformation', 0, winreg.REG_DWORD, 1)
    print('Policy SaveZoneInformation set to 1 successfully!')
except Exception as e:
    print(f'Note on Policy: {e}')

print('DONE_ALL')
