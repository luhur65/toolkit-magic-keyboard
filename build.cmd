@echo off
rem Membuat dist\KeyboardMelayang.exe dengan compiler bawaan Windows. Tidak perlu memasang apa pun.
setlocal
cd /d "%~dp0"
call tools\compiler.cmd || goto :failed
if not exist dist mkdir dist
echo Membuat dist\KeyboardMelayang.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /nowarn:649 /out:dist\KeyboardMelayang.exe %REFERENCES% %DATA% /recurse:src\*.cs
if errorlevel 1 goto :failed
echo Selesai.
exit /b 0

:failed
echo.
echo Gagal. Kalau Keyboard Melayang dari folder dist sedang terbuka, tutup dulu lalu coba lagi.
if not defined CI pause
exit /b 1
