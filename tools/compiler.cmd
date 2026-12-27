@echo off
rem Dipakai build.cmd dan test.cmd: menentukan CSC, REFERENCES, dan DATA.
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Compiler .NET Framework 4 tidak ditemukan di Windows ini.
  exit /b 1
)
set "REFERENCES=/r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Accessibility.dll"
set "DATA=/resource:data\words.txt,words.txt /resource:data\words-en.txt,words-en.txt /resource:data\terms.txt,terms.txt /resource:data\pairs.txt,pairs.txt /resource:data\hidden.txt,hidden.txt /resource:data\dimension-words.txt,dimension-words.txt /resource:data\command-pairs.txt,command-pairs.txt"
exit /b 0
