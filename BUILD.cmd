@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Build.ps1"
set "result=%ERRORLEVEL%"
pause
exit /b %result%
