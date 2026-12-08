@echo off
rem Builds bin\RgbSync.exe with the C# compiler that ships with Windows (.NET Framework 4.x).
setlocal
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%~dp0bin" mkdir "%~dp0bin"
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /out:"%~dp0bin\RgbSync.exe" ^
  /win32icon:"%~dp0src\app.ico" /resource:"%~dp0src\app.ico",app.ico ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll ^
  "%~dp0src\*.cs"
