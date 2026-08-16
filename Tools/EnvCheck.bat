@echo off
setlocal EnableExtensions
chcp 65001 >nul

set "PROJECT_ROOT=D:\work\VisionPLC Fusion\Code"
set "REPORT_DIR=%PROJECT_ROOT%\docs"
set "REPORT_FILE=%REPORT_DIR%\EnvCheck_Runtime_Result.txt"

if not exist "%REPORT_DIR%" mkdir "%REPORT_DIR%"

echo VisionPLC Fusion Windows开发环境自检
echo 项目根目录: %PROJECT_ROOT%
echo 报告输出: %REPORT_FILE%
echo.

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference='Continue';" ^
  "$items=New-Object System.Collections.Generic.List[object];" ^
  "function Add($Name,$Status,$Detail){$items.Add([pscustomobject]@{Check=$Name;Status=$Status;Detail=$Detail})|Out-Null}" ^
  "$isAdmin=([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator);" ^
  "Add '管理员权限' ($(if($isAdmin){'PASS'}else{'FAIL'})) ($(if($isAdmin){'当前为管理员'}else{'请右键以管理员身份运行'}));" ^
  "$os=Get-CimInstance Win32_OperatingSystem; $isWinOk=($os.Version -like '10.*' -or $os.Version -like '11.*') -and $os.OSArchitecture -like '*64*';" ^
  "Add 'Windows版本' ($(if($isWinOk){'PASS'}else{'FAIL'})) ($os.Caption+' '+$os.Version+' '+$os.OSArchitecture);" ^
  "$cs=Get-CimInstance Win32_ComputerSystem; $mem=[math]::Round($cs.TotalPhysicalMemory/1GB,2); Add '内存>=16GB' ($(if($mem -ge 16){'PASS'}else{'WARN'})) ($mem.ToString()+' GB');" ^
  "$disk=Get-CimInstance Win32_LogicalDisk -Filter \"DeviceID='D:'\"; $free=[math]::Round($disk.FreeSpace/1GB,2); Add 'D盘剩余>=20GB' ($(if($free -ge 20){'PASS'}else{'FAIL'})) ($free.ToString()+' GB');" ^
  "$dotnetCmd=Get-Command dotnet -ErrorAction SilentlyContinue; $sdk=if($dotnetCmd){& dotnet --list-sdks 2>$null}else{@()}; Add '.NET 8 SDK x64' ($(if($dotnetCmd -and [bool]($sdk|Where-Object {$_ -match '^8\.'})){'PASS'}else{'FAIL'})) (($sdk -join '; '));" ^
  "$rt=if($dotnetCmd){& dotnet --list-runtimes 2>$null}else{@()}; Add '.NET Desktop Runtime 8' ($(if($dotnetCmd -and [bool]($rt|Where-Object {$_ -match 'Microsoft.WindowsDesktop.App 8\.'})){'PASS'}else{'FAIL'})) ((($rt|Where-Object {$_ -match 'Microsoft.WindowsDesktop.App'}) -join '; '));" ^
  "$gitCmd=Get-Command git -ErrorAction SilentlyContinue; $git=if($gitCmd){& git --version 2>$null}else{@()}; Add 'Git for Windows' ($(if($gitCmd){'PASS'}else{'FAIL'})) ($git -join '; ');" ^
  "$nugetPath=(Get-Command nuget -ErrorAction SilentlyContinue); $nugetDotnet=if($dotnetCmd){& dotnet nuget list source 2>$null}else{@()}; Add 'NuGet环境' ($(if($nugetPath){'PASS'}elseif($dotnetCmd){'WARN'}else{'FAIL'})) ($(if($nugetPath){$nugetPath.Source}else{'nuget.exe未安装；dotnet nuget可用性: '+($nugetDotnet -join ' ')}));" ^
  "$traeCmd=Get-Command trae -ErrorAction SilentlyContinue; $trae=if($traeCmd){& trae --version 2>$null}else{@()}; Add 'Trae CN CLI' ($(if($traeCmd){'PASS'}else{'FAIL'})) ($(if($traeCmd){$trae -join '; '}else{'trae命令未加入PATH'}));" ^
  "$tcp=Get-NetTCPConnection -LocalPort 502 -ErrorAction SilentlyContinue; Add '本地TCP 502端口' ($(if($tcp){'WARN'}else{'PASS'})) ($(if($tcp){($tcp|Select-Object -First 1|ForEach-Object {'占用: '+$_.OwningProcess+' '+$_.State})}else{'空闲，可用于Modbus TCP仿真'}));" ^
  "$items | Format-Table -AutoSize;" ^
  "$items | Format-Table -AutoSize | Out-String | Set-Content -Path '%REPORT_FILE%' -Encoding UTF8;"

echo.
echo 自检完成。详细结果已写入:
echo %REPORT_FILE%
endlocal
