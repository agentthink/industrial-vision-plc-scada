@echo off
setlocal EnableExtensions EnableDelayedExpansion
chcp 65001 >nul

set "PROJECT_ROOT=D:\work\VisionPLC Fusion\Code"
set "TOOLS_DIR=%PROJECT_ROOT%\Tools"
set "DOCS_DIR=%PROJECT_ROOT%\docs"
set "FIX_LOG=%DOCS_DIR%\EnvFix_Runtime_Result.txt"
set "AFTER_CHECK_LOG=%DOCS_DIR%\EnvCheck_AfterFix_Result.txt"
set "DOTNET_CHECK_LOG=%DOCS_DIR%\DotNetDesktopCheck_AfterFix.txt"
set "NUGET_DIR=D:\DevTools\NuGet"
set "NUGET_EXE=%NUGET_DIR%\nuget.exe"

if not exist "%TOOLS_DIR%" mkdir "%TOOLS_DIR%"
if not exist "%DOCS_DIR%" mkdir "%DOCS_DIR%"

echo VisionPLC Fusion Windows环境一键修复
echo 项目根目录: %PROJECT_ROOT%
echo.
echo 建议右键选择“以管理员身份运行”。
echo 非管理员模式下将只能修复当前用户PATH和普通目录，无法修复系统PATH或强制释放受保护端口。
echo.

> "%FIX_LOG%" echo Time	Item	Status	Detail
call :log "Directory standard" "START" "Creating standard directories"

if not exist "%PROJECT_ROOT%" mkdir "%PROJECT_ROOT%"
if not exist "%TOOLS_DIR%" mkdir "%TOOLS_DIR%"
if not exist "%DOCS_DIR%" mkdir "%DOCS_DIR%"
if not exist "%PROJECT_ROOT%\SimResource" mkdir "%PROJECT_ROOT%\SimResource"
if not exist "%TOOLS_DIR%\SimResource" mkdir "%TOOLS_DIR%\SimResource"
if not exist "D:\DevTools" mkdir "D:\DevTools"
if not exist "D:\DevSim" mkdir "D:\DevSim"
if not exist "%NUGET_DIR%" mkdir "%NUGET_DIR%"
call :log "Directory standard" "FIXED" "Project, Tools, docs, SimResource, D:\DevTools, D:\DevSim and NuGet folders verified"

net session >nul 2>&1
if "%errorlevel%"=="0" (
    set "IS_ADMIN=1"
    set "SETX_SCOPE=/M"
    call :log "Admin privilege" "PASS" "Running as administrator"
) else (
    set "IS_ADMIN=0"
    set "SETX_SCOPE="
    call :log "Admin privilege" "WARN" "Not administrator. User PATH only; Machine PATH and protected port cleanup require admin"
)

call :add_path "C:\Program Files\dotnet"
if exist "C:\Program Files\Git\cmd" call :add_path "C:\Program Files\Git\cmd"
if exist "D:\DevTools\Git\cmd" call :add_path "D:\DevTools\Git\cmd"
call :add_path "%NUGET_DIR%"
if exist "D:\DevTools\Trae CN" call :add_path "D:\DevTools\Trae CN"
if exist "D:\DevTools\Trae CN\bin" call :add_path "D:\DevTools\Trae CN\bin"
if exist "%LOCALAPPDATA%\Programs\Trae CN" call :add_path "%LOCALAPPDATA%\Programs\Trae CN"
if exist "%LOCALAPPDATA%\Programs\Trae CN\bin" call :add_path "%LOCALAPPDATA%\Programs\Trae CN\bin"

if exist "%NUGET_EXE%" (
    call :log "NuGet CLI" "PASS" "%NUGET_EXE% exists"
) else (
    call :log "NuGet CLI" "START" "Downloading nuget.exe from official dist URL"
    powershell -NoProfile -ExecutionPolicy Bypass -Command "try { Invoke-WebRequest -Uri 'https://dist.nuget.org/win-x86-commandline/latest/nuget.exe' -OutFile '%NUGET_EXE%' -UseBasicParsing; exit 0 } catch { Write-Output $_.Exception.Message; exit 1 }" >> "%FIX_LOG%" 2>&1
    if exist "%NUGET_EXE%" (
        call :log "NuGet CLI" "FIXED" "Downloaded %NUGET_EXE%"
    ) else (
        call :log "NuGet CLI" "WARN" "Download failed. Manually download from https://www.nuget.org/downloads to %NUGET_DIR%"
    )
)

where dotnet >nul 2>&1
if "%errorlevel%"=="0" (
    dotnet nuget list source | findstr /C:"https://api.nuget.org/v3/index.json" >nul 2>&1
    if "%errorlevel%"=="0" (
        call :log "NuGet source" "PASS" "nuget.org source exists"
    ) else (
        dotnet nuget add source "https://api.nuget.org/v3/index.json" -n "nuget.org" >> "%FIX_LOG%" 2>&1
        if "%errorlevel%"=="0" (
            call :log "NuGet source" "FIXED" "Added nuget.org source"
        ) else (
            dotnet nuget update source "nuget.org" -s "https://api.nuget.org/v3/index.json" >> "%FIX_LOG%" 2>&1
            call :log "NuGet source" "WARN" "Tried to update nuget.org source; recheck with dotnet nuget list source"
        )
    )
) else (
    call :log "NuGet source" "WARN" "dotnet command is unavailable; install .NET 8 SDK manually"
)

call :release_502

if exist "%TOOLS_DIR%\CheckDotNetDesktop.ps1" (
    powershell -NoProfile -ExecutionPolicy Bypass -File "%TOOLS_DIR%\CheckDotNetDesktop.ps1" > "%DOTNET_CHECK_LOG%" 2>&1
    if "%errorlevel%"=="0" (
        call :log ".NET desktop components" "PASS" "WinForms and WPF template build passed"
    ) else (
        call :log ".NET desktop components" "WARN" "Check failed. See DotNetDesktopCheck_AfterFix.txt"
        powershell -NoProfile -ExecutionPolicy Bypass -Command "Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.MessageBox]::Show('.NET desktop check failed. Install .NET 8 SDK x64 and .NET Desktop Runtime 8.0 x64 from https://dotnet.microsoft.com/en-us/download/dotnet/8.0','VisionPLC Fusion EnvFix')" >nul 2>&1
    )
) else (
    call :log ".NET desktop components" "WARN" "CheckDotNetDesktop.ps1 not found"
)

if exist "%TOOLS_DIR%\EnvCheck.bat" (
    call "%TOOLS_DIR%\EnvCheck.bat" > "%AFTER_CHECK_LOG%" 2>&1
    call :log "After-fix environment check" "DONE" "Wrote %AFTER_CHECK_LOG%"
) else (
    call :log "After-fix environment check" "WARN" "EnvCheck.bat not found"
)

echo.
echo 修复流程已结束，请查看:
echo %FIX_LOG%
echo %AFTER_CHECK_LOG%
endlocal
exit /b 0

:log
set "LOG_TIME=%date% %time%"
echo %LOG_TIME%	%~1	%~2	%~3>> "%FIX_LOG%"
echo [%~2] %~1 - %~3
exit /b 0

:add_path
set "PATH_ITEM=%~1"
if "%PATH_ITEM%"=="" exit /b 0
echo ;%PATH%; | findstr /I /C:";%PATH_ITEM%;" >nul 2>&1
if "%errorlevel%"=="0" (
    call :log "PATH" "SKIP" "%PATH_ITEM% already exists in current PATH"
    exit /b 0
)
setx %SETX_SCOPE% PATH "%PATH%;%PATH_ITEM%" >nul 2>&1
if "%errorlevel%"=="0" (
    set "PATH=%PATH%;%PATH_ITEM%"
    call :log "PATH" "FIXED" "Added %PATH_ITEM%"
) else (
    call :log "PATH" "WARN" "Failed to add %PATH_ITEM%; rerun as administrator if Machine PATH is required"
)
exit /b 0

:release_502
set "FOUND_502=0"
for /f "tokens=5" %%P in ('netstat -ano ^| findstr /R /C:":502 .*LISTENING"') do (
    set "FOUND_502=1"
    if "%%P"=="0" (
        call :log "TCP 502" "WARN" "PID 0 is system-owned; skipped"
    ) else if "%%P"=="4" (
        call :log "TCP 502" "WARN" "PID 4 is system-owned; skipped"
    ) else (
        taskkill /PID %%P /F >> "%FIX_LOG%" 2>&1
        if "!errorlevel!"=="0" (
            call :log "TCP 502" "FIXED" "Stopped process %%P"
        ) else (
            call :log "TCP 502" "WARN" "Failed to stop process %%P; rerun as administrator"
        )
    )
)
if "%FOUND_502%"=="0" call :log "TCP 502" "PASS" "Port 502 is free"
exit /b 0
