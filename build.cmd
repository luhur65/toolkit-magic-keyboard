@echo off
rem Menguji, membuat, lalu menandatangani dist\KeyboardMelayang.exe. Semuanya memakai alat bawaan Windows.
rem Kalau ada tes yang gagal, .exe tidak dibuat dan .exe lama tidak disentuh.
rem Memakai sertifikat lain: build.cmd -Thumbprint SIDIK_JARI. Penjelasan: docs\TANDA-TANGAN.md
setlocal
cd /d "%~dp0"
call tools\compiler.cmd || goto :failed
if not exist dist mkdir dist

echo [1/3] Menjalankan tes ...
"%CSC%" /nologo /target:exe /nowarn:649 /main:KeyboardMelayang.Tests.TestRunner /out:dist\tests.exe %REFERENCES% %DATA% /recurse:src\*.cs /recurse:tests\*.cs
if errorlevel 1 goto :failed
dist\tests.exe
if errorlevel 1 goto :failed
del dist\tests.exe

echo.
echo [2/3] Membuat dist\KeyboardMelayang.exe ...
"%CSC%" /nologo /target:winexe /optimize+ /nowarn:649 /out:dist\KeyboardMelayang.exe %REFERENCES% %DATA% /recurse:src\*.cs
if errorlevel 1 goto :locked

rem Di GitHub Actions (CI) dilewati, karena sertifikatnya hanya ada di komputer sendiri. SIGN=1 memaksanya untuk pengujian.
if defined CI if not defined SIGN goto :done
echo.
echo [3/3] Menandatangani ...
powershell -NoProfile -ExecutionPolicy Bypass -File tools\sign.ps1 %*
if errorlevel 1 goto :unsigned

:done
echo.
echo Selesai: dist\KeyboardMelayang.exe
if not defined CI pause
exit /b 0

:unsigned
echo.
echo KeyboardMelayang.exe sudah jadi dan bisa dipakai, tetapi BELUM ditandatangani.
if not defined CI pause
exit /b 1

:locked
echo.
echo Kalau Keyboard Melayang dari folder dist sedang terbuka, tutup dulu lalu coba lagi.

:failed
echo.
echo GAGAL. KeyboardMelayang.exe tidak dibuat.
if not defined CI pause
exit /b 1
