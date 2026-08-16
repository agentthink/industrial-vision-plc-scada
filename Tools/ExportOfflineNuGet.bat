@echo off
setlocal
chcp 65001 >nul

set "PROJECT_ROOT=D:\work\VisionPLC Fusion\Code"
set "OUTPUT_DIR=%PROJECT_ROOT%\Tools\OfflineNuGet"

powershell -NoProfile -ExecutionPolicy Bypass -File "%PROJECT_ROOT%\Tools\ExportOfflineNuGet.ps1" -ProjectRoot "%PROJECT_ROOT%" -OutputDir "%OUTPUT_DIR%" -IncludeFallbackDemoPackages

endlocal
