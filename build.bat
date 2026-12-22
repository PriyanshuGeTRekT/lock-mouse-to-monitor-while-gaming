@echo off
setlocal
cd /d "%~dp0"
echo Building CursorCage (Release)...
dotnet build CursorCage.csproj -c Release -nologo
if errorlevel 1 (
  echo Build failed.
  exit /b 1
)
if not exist dist mkdir dist
copy /y "bin\Release\net48\CursorCage.exe" "dist\CursorCage.exe" >nul
echo.
echo Done: dist\CursorCage.exe
endlocal
