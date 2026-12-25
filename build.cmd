@echo off
setlocal
cd /d "%~dp0" || exit /b 1
if not exist bin mkdir bin
set "csc=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%csc%" /nologo /warnaserror+ /platform:x64 /target:winexe /optimize+ /out:bin\CloudMuteKey.exe CloudMuteKey.cs Receiver.cs Shortcut.cs
if errorlevel 1 exit /b 1
"%csc%" /nologo /warnaserror+ /platform:x64 /out:bin\Tests.exe Tests.cs Receiver.cs Shortcut.cs
if errorlevel 1 exit /b 1
bin\Tests.exe
exit /b %errorlevel%
