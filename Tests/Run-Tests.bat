@echo off
setlocal
set CSC="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set OUT=%TEMP%\NovaTypeTests.exe
%CSC% /nologo /target:exe /codepage:65001 /out:"%OUT%" /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  "%~dp0TypingTests.cs" "%~dp0RemovalTests.cs" "%~dp0..\Removal.cs" "%~dp0..\SinglishEngine.cs" "%~dp0..\Typist.cs" "%~dp0..\KeyboardHook.cs"
if errorlevel 1 exit /b 1
"%OUT%"
set RESULT=%ERRORLEVEL%
del "%OUT%" >nul 2>&1
exit /b %RESULT%
