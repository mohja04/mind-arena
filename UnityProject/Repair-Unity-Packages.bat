@echo off
setlocal
title The Syndicate - Unity Package Cache Repair

echo ==============================================
echo   THE SYNDICATE - SAFE PACKAGE CACHE REPAIR
echo ==============================================
echo.
echo Project folder: %~dp0
echo This repair will:
echo   1. Remove Library\PackageCache
echo   2. Remove Packages\packages-lock.json
echo.
echo It will NOT touch Assets, ProjectSettings, Packages\manifest.json,
echo scenes, scripts, prefabs, or your source files.
echo.

tasklist /FI "IMAGENAME eq Unity.exe" 2>NUL | find /I "Unity.exe" >NUL
if %ERRORLEVEL%==0 (
  echo ERROR: Unity Editor is still running.
  echo Close Unity completely, then run this file again.
  pause
  exit /b 1
)

choice /C YN /N /M "Continue with the package-cache repair? [Y/N] "
if errorlevel 2 exit /b 0

if exist "%~dp0Library\PackageCache" (
  echo Removing Library\PackageCache...
  rmdir /S /Q "%~dp0Library\PackageCache"
  if exist "%~dp0Library\PackageCache" (
    echo ERROR: Could not remove PackageCache. Check permissions or antivirus.
    pause
    exit /b 1
  )
) else (
  echo PackageCache folder not found; skipping.
)

if exist "%~dp0Packages\packages-lock.json" (
  echo Removing generated packages-lock.json...
  del /F /Q "%~dp0Packages\packages-lock.json"
  if exist "%~dp0Packages\packages-lock.json" (
    echo ERROR: Could not remove packages-lock.json.
    pause
    exit /b 1
  )
) else (
  echo packages-lock.json not found; skipping.
)

echo.
echo SUCCESS: The stale package cache and generated lock file were removed.
echo Your manifest.json and all game source files were preserved.
echo.
echo Next:
echo   1. Open Unity Hub.
echo   2. Open this UnityProject folder with Unity 2022.3.62f1.
echo   3. Wait for Package Manager to resolve and download packages.
echo   4. If Unity reports another error, send the first red Console error.
echo.
pause
endlocal
