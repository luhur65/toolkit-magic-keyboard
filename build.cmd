@echo off
rem Menguji, lalu membuat dist\KeyboardMelayang.exe dengan compiler bawaan Windows. Tidak perlu memasang apa pun.
rem Kalau ada tes yang gagal, .exe tidak dibuat dan .exe lama tidak disentuh.
setlocal
cd /d "%~dp0"
call tools\compiler.cmd || goto :failed
if not exist dist mkdir dist

echo [1/2] Menjalankan tes ...
"%CSC%" /nologo /target:exe /nowarn:649 /main:KeyboardMelayang.Tests.TestRunner /out:dist\tests.exe %REFERENCES% %DATA% /recurse:src\*.cs /recurse:tests\*.cs
if errorlevel 1 goto :failed
dist\tests.exe
if errorlevel 1 goto :failed
del dist\tests.exe

echo.
echo [2/2] Membuat dist\KeyboardMelayang.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /nowarn:649 /out:dist\KeyboardMelayang.exe %REFERENCES% %DATA% /recurse:src\*.cs
if errorlevel 1 goto :locked
echo Selesai: dist\KeyboardMelayang.exe
if not defined CI pause
exit /b 0

:locked
echo.
echo Kalau Keyboard Melayang dari folder dist sedang terbuka, tutup dulu lalu coba lagi.

:failed
echo.
echo GAGAL. KeyboardMelayang.exe tidak dibuat.
if not defined CI pause
exit /b 1
