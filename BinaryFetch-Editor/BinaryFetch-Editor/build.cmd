@echo off
rem Builds BinaryFetch Editor without Visual Studio.
rem Usage: build.cmd [norun] [version]
cd /d "%~dp0"
set "NORUN="
if /i "%~1"=="norun" set "NORUN=1"
set "APPVER=%~2"
if not defined APPVER set "APPVER=1.0.0"

set "SDK="
for /f "tokens=1 delims=." %%a in ('dotnet --list-sdks 2^>nul') do if %%a GEQ 8 set "SDK=1"
if not defined SDK (set "ERR=Install the .NET SDK 8 or newer: dotnet.microsoft.com/download" & goto fail)

echo Running tests...
dotnet run --project BinaryFetch-Editor.Tests -c Release || (set "ERR=Tests failed." & goto fail)

echo Publishing %APPVER%...
if exist dist rmdir /s /q dist
if exist dist (set "ERR=Cannot clear dist. Close BinaryFetch Editor and try again." & goto fail)
dotnet publish BinaryFetch-Editor\BinaryFetch-Editor.csproj -c Release -p:Platform=x64 -p:Version=%APPVER% -p:DebugType=none -o dist || (set "ERR=Publish failed." & goto fail)

echo Done. See dist\BinaryFetch-Editor.exe
if defined NORUN exit /b 0
start "" "dist\BinaryFetch-Editor.exe"
pause
exit /b 0

:fail
echo %ERR%
if not defined NORUN pause
exit /b 1
