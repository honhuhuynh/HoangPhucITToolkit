# Hoang Phuc IT Toolkit - WinPE

This folder contains a separate WinPE boot component. It does not replace the existing WPF desktop application.

## Current scope

- Builds one AMD64 WinPE ISO using the installed Windows ADK and matching WinPE add-on.
- Replaces the default command prompt with a self-authored graphical HTA shell.
- Lists disks and volumes using read-only `diskpart` commands.
- Opens a command prompt and offers confirmed restart/shutdown actions.
- Does not format disks, reset passwords, extract credentials, or bundle third-party tools.

The Anhdv Boot 26.5 ISO inspected for comparison contains one `WIM\w11pe64.wim` image. Its graphical boot menu groups WinPE, DOS, antivirus, Linux, and boot-from-disk options; it does not offer separate Win8/Win10/Win11 PE images. The first Hoang Phuc image therefore targets one modern x64 WinPE rather than advertising unsupported legacy environments.

## Prerequisites

- Windows ADK Deployment Tools and the matching Windows PE add-on.
- An elevated Command Prompt.

## Build

From an elevated Command Prompt at the repository root, run:

```powershell
.\WinPE\Build-WinPE.cmd
```

The script writes the ISO to `WinPE\artifacts\HoangPhucITToolkit_WinPE.iso` and keeps its working image in `WinPE\artifacts\work-amd64`. The ISO is built first; USB writing is intentionally not part of this script.

The image includes the WinPE-Scripting and WinPE-HTA optional components so the graphical shell can run. Additional tools must be independently implemented or included only after compatibility and redistribution rights are verified.

## Update an existing WinPE USB without formatting

After building the image, run the updater with the drive letter of the existing WinPE boot partition:

```cmd
.\WinPE\Update-WinPEBoot.cmd G: /YES
```

The updater verifies that the target is an active FAT32 `WINPE` partition on a non-system USB disk, then copies the new boot files over it. It does not format the volume, change the partition table, or rewrite the boot sector. Files not present in the new image are left in place. This updater is for USBs already prepared as a standard WinPE boot drive; it is not an installer for an Anhdv/GRUB boot partition.
