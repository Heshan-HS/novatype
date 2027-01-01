@echo off
set CSC="C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist %CSC% (
  echo ERROR: .NET Framework csc.exe not found!
  exit /b 1
)
set ICON_FLAG=
if exist "%~dp0novatype.ico" set ICON_FLAG=/win32icon:"%~dp0novatype.ico"
%CSC% /nologo /target:winexe /optimize+ %ICON_FLAG% /out:"%~dp0NovaType.exe" ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  "%~dp0SinglishEngine.cs" "%~dp0Typist.cs" "%~dp0KeyboardHook.cs" "%~dp0NovaTypeApp.cs"
if %ERRORLEVEL% NEQ 0 (
  echo BUILD FAILED!
  exit /b %ERRORLEVEL%
)
echo BUILD SUCCESS: %~dp0NovaType.exe

if not exist "%~dp0dist" mkdir "%~dp0dist"
if exist "%~dp0NovaTypeInstaller.cs" (
  %CSC% /nologo /target:winexe /optimize+ %ICON_FLAG% /out:"%~dp0dist\NovaType-Setup.exe" ^
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:Microsoft.CSharp.dll ^
    /resource:"%~dp0NovaType.exe",NovaType.exe ^
    /resource:"%~dp0novatype.ico",novatype.ico ^
    "%~dp0NovaTypeInstaller.cs" "%~dp0Removal.cs"
  if %ERRORLEVEL% NEQ 0 (
    echo INSTALLER BUILD FAILED!
    exit /b %ERRORLEVEL%
  )
  echo INSTALLER BUILD SUCCESS: %~dp0dist\NovaType-Setup.exe
)
