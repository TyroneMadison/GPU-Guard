@echo off
setlocal enabledelayedexpansion
title Build GPU Guardian
cd /d "%~dp0"

echo.
echo   Building GPU Guardian from source...
echo   This uses the compiler already built into Windows. No internet needed.
echo.

set "CSC="
if exist "%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not defined CSC if exist "%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not defined CSC (
  echo   COULD NOT FIND the .NET compiler csc.exe.
  echo   Your PC appears to be missing .NET Framework 4.x, which is very unusual.
  echo   Tell Claude and we will switch to another method.
  echo.
  pause
  exit /b 1
)

echo   Using compiler: !CSC!
echo.
set "ICONOPT="
if exist "app.ico" set "ICONOPT=/win32icon:app.ico"
"!CSC!" /nologo /target:winexe /out:"GPU-Guardian.exe" /win32manifest:"app.manifest" !ICONOPT! /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "GpuGuardian.cs"

if not exist "GPU-Guardian.exe" (
  echo.
  echo   BUILD FAILED. Please copy the messages above and send them to Claude.
  echo.
  pause
  exit /b 1
)

echo.
echo   Build succeeded: GPU-Guardian.exe
echo   Creating a Desktop shortcut named GPU Guardian...

powershell -NoProfile -ExecutionPolicy Bypass -Command "$w=New-Object -ComObject WScript.Shell; $l=$w.CreateShortcut([Environment]::GetFolderPath('Desktop')+'\GPU Guardian.lnk'); $l.TargetPath='%~dp0GPU-Guardian.exe'; $l.WorkingDirectory='%~dp0'; $l.IconLocation='%~dp0GPU-Guardian.exe,0'; $l.Save()"

echo.
echo   ==================================================
echo    DONE. Look for GPU Guardian on your Desktop.
echo    Double-click it, and click Yes on the permission
echo    prompt so it can read the GPU and manage the cap.
echo   ==================================================
echo.
pause
