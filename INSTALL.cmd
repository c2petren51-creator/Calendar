@echo off
setlocal
cd /d "%~dp0"
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0Install.ps1"
set "result=%ERRORLEVEL%"
if not "%result%"=="0" echo Installation failed. See the error above.
pause
exit /b %result%
