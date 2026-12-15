@echo off
cd /d "%~dp0"
if exist "publish\StargazerBmsViewer.exe" (
    start "" "publish\StargazerBmsViewer.exe"
) else if exist "bin\Release\net10.0\StargazerBmsViewer.exe" (
    start "" "bin\Release\net10.0\StargazerBmsViewer.exe"
) else (
    dotnet run --project "StargazerBmsViewer.csproj" -c Release
)
