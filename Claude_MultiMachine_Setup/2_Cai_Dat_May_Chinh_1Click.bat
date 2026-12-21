@echo off
chcp 65001 >nul
title [HOANG PHUC] Cai dat May Chinh (Coordinator) - Claude Multi-Machine 1-Click
pushd "%~dp0"
set "PS_FILE=%~dp0Setup-Coordinator.ps1"

net session >nul 2>&1
if %errorlevel% neq 0 (
    powershell -NoProfile -Command "Start-Process powershell.exe -Verb RunAs -ArgumentList @('-NoExit','-NoProfile','-ExecutionPolicy','Bypass','-Command', ('chcp 65001 | Out-Null; [Console]::InputEncoding=[Text.Encoding]::UTF8; [Console]::OutputEncoding=[Text.Encoding]::UTF8; $env:PS_FILE=''' + $env:PS_FILE + '''; Invoke-Expression ([IO.File]::ReadAllText(''' + $env:PS_FILE + ''', [Text.Encoding]::UTF8))'))"
    if errorlevel 1 pause
    exit /b
)

powershell -NoExit -NoProfile -ExecutionPolicy Bypass -Command "chcp 65001 | Out-Null; [Console]::InputEncoding=[Text.Encoding]::UTF8; [Console]::OutputEncoding=[Text.Encoding]::UTF8; Invoke-Expression ([IO.File]::ReadAllText($env:PS_FILE, [Text.Encoding]::UTF8))"
pause
