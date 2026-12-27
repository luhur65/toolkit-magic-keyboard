@echo off
rem Mengompilasi dan menjalankan tes otomatis.
setlocal
cd /d "%~dp0"
call tools\compiler.cmd || exit /b 1
if not exist dist mkdir dist
"%CSC%" /nologo /target:exe /nowarn:649 /main:KeyboardMelayang.Tests.TestRunner /out:dist\tests.exe %REFERENCES% %DATA% /recurse:src\*.cs /recurse:tests\*.cs
if errorlevel 1 exit /b 1
dist\tests.exe
set "RESULT=%ERRORLEVEL%"
if not defined CI pause
exit /b %RESULT%
