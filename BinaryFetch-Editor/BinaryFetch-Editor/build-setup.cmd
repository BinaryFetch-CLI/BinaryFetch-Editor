@echo off
rem Builds the installer and the portable zip.
cd /d "%~dp0"
set "VER="
set /p "VER=Enter version (example v.1.2.3): "
echo(%VER%| findstr /r "^v\.[0-9][0-9]*\.[0-9][0-9]*\.[0-9][0-9]*$" >nul || (set "ERR=Invalid version." & goto fail)
set "NUM=%VER:~2%"

call :findiscc
if not defined ISCC (set "ERR=Inno Setup 6 or newer not found: jrsoftware.org/isdl.php" & goto fail)
echo Using "%ISCC%"

call build.cmd norun %NUM% || (set "ERR=Build failed." & goto fail)
if not exist setup-bin mkdir setup-bin
"%ISCC%" /DAppVer=%NUM% installer\BinaryFetch-Editor.iss || (set "ERR=Installer failed." & goto fail)
powershell -NoProfile -Command "Compress-Archive -Force -Path dist\*,LICENSE -DestinationPath setup-bin\BinaryFetch-Editor-%NUM%-portable.zip" || (set "ERR=Zip failed." & goto fail)
echo Done. See setup-bin\
pause
exit /b 0

:fail
echo %ERR%
pause
exit /b 1

rem Any Inno Setup version: ISCC variable, usual folders (newest first), registry, PATH.
:findiscc
if defined ISCC if exist "%ISCC%" exit /b 0
set "ISCC="
for /l %%v in (30,-1,6) do for %%d in ("%ProgramFiles%" "%ProgramW6432%" "%ProgramFiles(x86)%" "%LOCALAPPDATA%\Programs") do if not defined ISCC if exist "%%~d\Inno Setup %%v\ISCC.exe" set "ISCC=%%~d\Inno Setup %%v\ISCC.exe"
if defined ISCC exit /b 0
for /l %%v in (30,-1,6) do for %%r in (HKCU HKLM) do for %%b in (32 64) do if not defined ISCC for /f "tokens=2,*" %%i in ('reg query "%%r\Software\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup %%v_is1" /v InstallLocation /reg:%%b 2^>nul ^| findstr InstallLocation') do if exist "%%jISCC.exe" set "ISCC=%%jISCC.exe"
if defined ISCC exit /b 0
for %%i in (ISCC.exe) do set "ISCC=%%~$PATH:i"
exit /b 0
