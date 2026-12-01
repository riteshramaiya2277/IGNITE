@echo off
setlocal
echo Launching IGNITE Database Setup...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Setup-Database.ps1"
if %ERRORLEVEL% neq 0 (
    echo.
    echo Setup encountered an error.
    pause
)
