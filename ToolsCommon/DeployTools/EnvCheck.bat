@echo off
setlocal
echo ===== VisionPLC ToolsCommon Environment Check =====
net session >nul 2>&1
if %errorlevel% neq 0 (
  echo [FAIL] Please run as Administrator.
) else (
  echo [PASS] Administrator privilege.
)
dotnet --version
if %errorlevel% neq 0 echo [FAIL] .NET SDK missing.
dotnet --list-runtimes | findstr Microsoft.WindowsDesktop.App
if %errorlevel% neq 0 echo [FAIL] .NET Desktop Runtime missing.
echo [INFO] Check completed.
endlocal
