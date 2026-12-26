@echo off
title Rectify11 Neo — Sync, Export, Compile & Pack Release
cd /d "%~dp0"

:: Auto-elevate as Administrator (needed for Export-FromLivePC.ps1 to read ProgramData\Windhawk)
net session >nul 2>&1
if %errorlevel% neq 0 (
    echo Requesting Administrator privileges...
    powershell -NoProfile -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b 0
)

echo ============================================================
echo   Rectify11 Neo — Full Build ^& Release Pipeline
echo ============================================================
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0src\engine\Sync-Assets.ps1"
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0src\engine\Export-FromLivePC.ps1"
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0src\engine\Build-Neo.ps1"
echo.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0src\engine\Pack-Release.ps1"
echo.
echo ============================================================
echo   DONE! Standalone offline installer ready: release\Rectify11-Neo-Setup.exe
echo ============================================================
pause
exit /b 0
