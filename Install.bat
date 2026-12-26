@echo off
title Rectify11 Neo Setup
cd /d "%~dp0"

if exist "%~dp0Rectify11-Neo.exe" (
    start "" "%~dp0Rectify11-Neo.exe"
    exit /b 0
)

echo Launching Rectify11 Neo PowerShell installer as Administrator...
powershell -NoProfile -Command "Start-Process powershell -Verb RunAs -ArgumentList '-NoProfile -ExecutionPolicy Bypass -File \"%~dp0src\engine\Install-Rectify11Neo.ps1\" -InstallAll'"
exit /b 0
