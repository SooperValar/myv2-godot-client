@echo off
rem Builds the client, lets Godot prepare any new fonts and pictures, then starts the launcher.
setlocal
set "GODOT=%LOCALAPPDATA%\Microsoft\WinGet\Packages\GodotEngine.GodotEngine.Mono_Microsoft.Winget.Source_8wekyb3d8bbwe\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe"
cd /d "%~dp0"

if not exist "%GODOT%" (
    echo Godot 4.7.2 .NET was not found at:
    echo %GODOT%
    pause
    exit /b 1
)

echo Building the client...
dotnet build game\TheLastGate.csproj -c Debug
if errorlevel 1 (
    echo The build failed. Send Claude the text above.
    pause
    exit /b 1
)

echo Preparing new fonts and pictures...
"%GODOT%" --headless --path game --import

echo Starting the launcher...
"%GODOT%" --path game
