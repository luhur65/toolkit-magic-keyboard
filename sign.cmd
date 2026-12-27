@echo off
rem Menandatangani dist\KeyboardMelayang.exe. Jalankan build.cmd lebih dulu. Penjelasan: docs\TANDA-TANGAN.md
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\sign.ps1" %*
set "RESULT=%ERRORLEVEL%"
if not defined CI pause
exit /b %RESULT%
