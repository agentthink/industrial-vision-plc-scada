<#
VisionPLC Fusion PlcDriver + VisionEngine automated system smoke test.

The original SOLO script contains pseudo commands such as SoloRunApp and
SoloPlcWrite. This script executes only real local checks and records pseudo,
manual, or resource-blocked checks explicitly.

This file is intentionally ASCII-only for Windows PowerShell 5 compatibility.
#>

[CmdletBinding()]
param(
    [string]$RootPath = "D:\work\VisionPLC Fusion\Code",
    [string]$ReportDir = "D:\TestReport",
    [switch]$Strict
)

$ErrorActionPreference = "Stop"

$slnFile = Join-Path $RootPath "VisionPLC.Fusion.sln"
$visionEngineProject = Join-Path $RootPath "CommonCore\VisionEngine\VisionEngine.csproj"
$commonCoreUnitTest = Join-Path $RootPath "tests\CommonCore.UnitTest\CommonCore.UnitTest.csproj"
$commonCoreTest = Join-Path $RootPath "tests\VisionPLC.CommonCore.Tests\VisionPLC.CommonCore.Tests.csproj"
$standardTest = Join-Path $RootPath "Solution\Demos\Demo_Standard\tests\VisionPLC.DemoStandard.Tests\VisionPLC.DemoStandard.Tests.csproj"
$outputDir = Join-Path $RootPath "TestOutput"
$reportMarkdown = Join-Path $ReportDir "SystemTestResult.md"
$summaryDir = Join-Path $ReportDir "SystemTestResult"
$summaryFile = Join-Path $summaryDir "Summary.txt"
$logDir = Join-Path $ReportDir "SystemTestLog"
$script:HasFailure = $false

function Initialize-Report {
    New-Item -ItemType Directory -Force -Path $ReportDir, $summaryDir, $logDir, $outputDir | Out-Null
    $header = @(
        "# VisionPLC Fusion PlcDriver + VisionEngine System Test Report",
        "",
        "- TestTime: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')",
        "- RootPath: $RootPath",
        "- Solution: $slnFile",
        "",
        "## Stage Records",
        ""
    )
    Set-Content -Path $reportMarkdown -Value $header -Encoding UTF8
    Set-Content -Path $summaryFile -Value @(
        "VisionPLC Fusion System Test Summary",
        "GeneratedAt: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')",
        ""
    ) -Encoding UTF8
}

function Add-ReportLine {
    param([string]$Text)
    Add-Content -Path $reportMarkdown -Value $Text -Encoding UTF8
}

function Add-SummaryLine {
    param([string]$Text)
    Add-Content -Path $summaryFile -Value $Text -Encoding UTF8
}

function Write-Stage {
    param([string]$Title)
    Write-Host ""
    Write-Host "========== [$Title] ==========" -ForegroundColor Cyan
    Add-ReportLine ""
    Add-ReportLine "### $Title"
    Add-ReportLine ""
}

function Add-CheckResult {
    param(
        [string]$Name,
        [string]$Status,
        [string]$Detail
    )

    $color = "White"
    if ($Status -eq "PASS") {
        $color = "Green"
    }
    elseif ($Status -eq "FAIL") {
        $color = "Red"
        $script:HasFailure = $true
    }
    elseif ($Status -like "SKIP*" -or $Status -like "BLOCKED*" -or $Status -eq "PARTIAL_AUTO") {
        $color = "Yellow"
    }

    $line = "- [$Status] $Name : $Detail"
    Write-Host $line -ForegroundColor $color
    Add-ReportLine $line
    Add-SummaryLine $line
}

function Join-ProcessArguments {
    param([string[]]$Arguments)

    return (($Arguments | ForEach-Object {
        if ($_ -match '[\s"]') {
            '"' + ($_ -replace '"', '\"') + '"'
        }
        else {
            $_
        }
    }) -join ' ')
}

function Invoke-DotnetCommand {
    param(
        [string]$Name,
        [string[]]$Arguments,
        [bool]$FailOnError = $true,
        [bool]$RecordResult = $true
    )

    Write-Host ""
    Write-Host ">>> $Name" -ForegroundColor Gray
    Write-Host ("dotnet " + (Join-ProcessArguments -Arguments $Arguments)) -ForegroundColor DarkGray

    $safeName = $Name -replace '[\\/:*?"<>| ]', '_'
    $logFile = Join-Path $logDir ("{0}.log" -f $safeName)
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = "dotnet"
    $psi.Arguments = Join-ProcessArguments -Arguments $Arguments
    $psi.WorkingDirectory = $RootPath
    $psi.UseShellExecute = $false
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.CreateNoWindow = $true

    $process = New-Object System.Diagnostics.Process
    $process.StartInfo = $psi
    [void]$process.Start()
    $stdout = $process.StandardOutput.ReadToEnd()
    $stderr = $process.StandardError.ReadToEnd()
    $process.WaitForExit()

    @($stdout, $stderr) | Out-File -FilePath $logFile -Encoding UTF8
    $combined = $stdout + "`n" + $stderr

    if ($RecordResult) {
        if ($process.ExitCode -eq 0) {
            Add-CheckResult $Name "PASS" "Command succeeded. Log: $logFile"
        }
        else {
            $status = "FAIL"
            if (-not $FailOnError) {
                $status = "SKIP_COMMAND"
            }

            Add-CheckResult $Name $status "ExitCode=$($process.ExitCode). Log: $logFile"
            if ($FailOnError -and $Strict) {
                throw "$Name failed."
            }
        }
    }

    return @{
        ExitCode = $process.ExitCode
        Output = $combined
        LogFile = $logFile
    }
}

function Invoke-BuildServerShutdown {
    param([string]$Name)

    $result = Invoke-DotnetCommand -Name $Name -Arguments @("build-server", "shutdown") -FailOnError:$false -RecordResult:$false
    if ($result.ExitCode -eq 0) {
        Add-CheckResult $Name "PASS" "dotnet build-server shutdown completed. Log: $($result.LogFile)"
    }
    else {
        Add-CheckResult $Name "SKIP_COMMAND" "dotnet build-server shutdown returned ExitCode=$($result.ExitCode). Log: $($result.LogFile)"
    }
}

function Stop-ResidualProcesses {
    param(
        [string]$Name,
        [string[]]$ProcessNames
    )

    $stopped = 0
    foreach ($processName in $ProcessNames) {
        $items = Get-Process -Name $processName -ErrorAction SilentlyContinue
        foreach ($item in $items) {
            try {
                Stop-Process -Id $item.Id -Force -ErrorAction Stop
                $stopped++
            }
            catch {
                Add-CheckResult "$Name-$processName-$($item.Id)" "SKIP_COMMAND" "Process could not be stopped: $($_.Exception.Message)"
            }
        }
    }

    Add-CheckResult $Name "PASS" "Stopped $stopped residual processes."
}

function Stop-ProjectDotnetProcesses {
    param([string]$Name)

    $stopped = 0
    $escapedRoot = $RootPath.Replace("\", "\\")
    $items = Get-CimInstance Win32_Process -Filter "Name = 'dotnet.exe'" -ErrorAction SilentlyContinue |
        Where-Object { $_.CommandLine -and $_.CommandLine -like "*$RootPath*" }

    foreach ($item in $items) {
        try {
            Stop-Process -Id $item.ProcessId -Force -ErrorAction Stop
            $stopped++
        }
        catch {
            Add-CheckResult "$Name-dotnet-$($item.ProcessId)" "SKIP_COMMAND" "Project dotnet process could not be stopped: $($_.Exception.Message)"
        }
    }

    Add-CheckResult $Name "PASS" "Stopped $stopped project-scoped dotnet processes."
}

function Test-PathCheck {
    param(
        [string]$Name,
        [string]$Path,
        [bool]$Required = $true
    )

    if (Test-Path $Path) {
        Add-CheckResult $Name "PASS" "Path exists: $Path"
        return $true
    }

    $status = "BLOCKED_RESOURCE"
    if ($Required) {
        $status = "FAIL"
    }

    Add-CheckResult $Name $status "Path missing: $Path"
    return $false
}

function Get-TestList {
    param([string]$ProjectPath)

    if (-not (Test-Path $ProjectPath)) {
        return @()
    }

    $result = Invoke-DotnetCommand -Name ("ListTests_" + ([IO.Path]::GetFileNameWithoutExtension($ProjectPath))) -Arguments @("test", $ProjectPath, "-c", "Release", "--list-tests", "--no-build") -FailOnError:$false -RecordResult:$false
    if ($result.ExitCode -ne 0) {
        $result = Invoke-DotnetCommand -Name ("ListTestsBuild_" + ([IO.Path]::GetFileNameWithoutExtension($ProjectPath))) -Arguments @("test", $ProjectPath, "-c", "Release", "--list-tests") -FailOnError:$false -RecordResult:$false
    }

    return @($result.Output -split "(`r`n|`n|`r)" | ForEach-Object { $_.Trim() } | Where-Object { $_ })
}

function Test-KnownTestFilter {
    param(
        [string[]]$KnownTests,
        [string]$Filter
    )

    foreach ($test in $KnownTests) {
        if ($test -like "*$Filter*") {
            return $true
        }
    }

    return $false
}

function Invoke-TestFilterIfExists {
    param(
        [string]$ProjectPath,
        [string]$Filter,
        [string[]]$KnownTests,
        [string]$DisplayName
    )

    if (-not (Test-Path $ProjectPath)) {
        Add-CheckResult $DisplayName "FAIL" "Test project missing: $ProjectPath"
        return
    }

    $projectDirectory = Split-Path $ProjectPath -Parent
    $filterExistsInSource = Get-ChildItem -Path $projectDirectory -Recurse -Filter "*.cs" -File -ErrorAction SilentlyContinue |
        Select-String -Pattern $Filter -SimpleMatch -Quiet
    if (-not $filterExistsInSource) {
        Add-CheckResult $DisplayName "SKIP_NO_TEST" "No source test matched filter '$Filter'."
        return
    }

    $result = Invoke-DotnetCommand -Name $DisplayName -Arguments @("test", $ProjectPath, "-c", "Release", "--filter", $Filter) -FailOnError:$false -RecordResult:$false
    if ($result.ExitCode -eq 0) {
        Add-CheckResult $DisplayName "PASS" "Filtered test passed. Log: $($result.LogFile)"
    }
    else {
        Add-CheckResult $DisplayName "FAIL" "Filtered test failed. ExitCode=$($result.ExitCode). Log: $($result.LogFile)"
        if ($Strict) {
            throw "$DisplayName failed."
        }
    }
}

function Test-DirectoryHasFiles {
    param(
        [string]$Name,
        [string]$Path,
        [string[]]$Extensions
    )

    if (-not (Test-Path $Path)) {
        Add-CheckResult $Name "BLOCKED_RESOURCE" "Directory missing: $Path"
        return $false
    }

    $files = Get-ChildItem -Path $Path -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object { $Extensions -contains $_.Extension.ToLowerInvariant() }

    if ($files.Count -gt 0) {
        Add-CheckResult $Name "PASS" "Found $($files.Count) resource files."
        return $true
    }

    Add-CheckResult $Name "BLOCKED_RESOURCE" "Directory exists but no matching resource files: $Path"
    return $false
}

Initialize-Report

Write-Stage "Stage1 Environment Init And Cache Reset"
Stop-ResidualProcesses -Name "PreRunProcessCleanup" -ProcessNames @(
    "ModbusSlave",
    "VisionPLCFusion.MainApp",
    "VisionPLC.DemoHighEnd.Wpf",
    "VisionPLC.DemoLight.WinForms",
    "VisionPLC.DemoStandard.WinForms",
    "testhost",
    "vstest.console",
    "VBCSCompiler"
)
Invoke-BuildServerShutdown -Name "BuildServerShutdownBeforeFullBuild"
Stop-ProjectDotnetProcesses -Name "PreBuildProjectDotnetCleanup"
Stop-ResidualProcesses -Name "PreBuildProcessCleanup" -ProcessNames @("testhost", "vstest.console", "VBCSCompiler")

Test-PathCheck -Name "RootPath" -Path $RootPath | Out-Null
Test-PathCheck -Name "SolutionFile" -Path $slnFile | Out-Null
Test-PathCheck -Name "VisionEngineProject" -Path $visionEngineProject | Out-Null
Test-PathCheck -Name "CommonCoreUnitTestProject" -Path $commonCoreUnitTest | Out-Null
Test-PathCheck -Name "CommonCoreTestProject" -Path $commonCoreTest | Out-Null
Test-PathCheck -Name "DemoStandardTestProject" -Path $standardTest | Out-Null

$plcCachePath = Join-Path $RootPath "CommonCore\Drivers\PlcDriver\Cache"
$visionCachePath = Join-Path $RootPath "CommonCore\VisionEngine\Cache\ImageSave"
if (Test-Path $plcCachePath) {
    Remove-Item (Join-Path $plcCachePath "*") -Recurse -Force -ErrorAction SilentlyContinue
}
if (Test-Path $visionCachePath) {
    Remove-Item (Join-Path $visionCachePath "*") -Recurse -Force -ErrorAction SilentlyContinue
}
Get-ChildItem (Join-Path $RootPath "CommonCore") -Filter "Log" -Directory -Recurse -ErrorAction SilentlyContinue |
    ForEach-Object { Remove-Item (Join-Path $_.FullName "*") -Recurse -Force -ErrorAction SilentlyContinue }
Add-CheckResult "CacheReset" "PASS" "PLC cache, VisionEngine image cache, and CommonCore logs were cleaned."

$simResourcePath = Join-Path $RootPath "CommonCore\VisionEngine\SimResource"
$onnxPath = Join-Path $RootPath "CommonCore\VisionEngine\Models\Onnx"
$modbusConfigPath = Join-Path $RootPath "CommonCore\Drivers\PlcDriver\Config\ModbusSlaveConfig.xml"
Test-PathCheck -Name "SimResourceDirectory" -Path $simResourcePath -Required $false | Out-Null
Test-PathCheck -Name "ModbusSlaveConfigXml" -Path $modbusConfigPath -Required $false | Out-Null
Test-DirectoryHasFiles -Name "OkNgImageDataset" -Path $simResourcePath -Extensions @(".bmp", ".jpg", ".jpeg", ".png") | Out-Null
Test-DirectoryHasFiles -Name "OnnxModelFiles" -Path $onnxPath -Extensions @(".onnx") | Out-Null
Add-CheckResult "ExternalModbusSlaveStartup" "SKIP_MANUAL" "SoloRunApp is not a PowerShell command. Start Modbus Slave manually on port 502."
Add-CheckResult "MainAppHostStartup" "SKIP_MANUAL" "VisionPLCFusion.MainApp.exe does not exist in the current repo. Validate Demo executables separately."

Invoke-DotnetCommand -Name "FullReleaseBuild" -Arguments @("build", $slnFile, "-c", "Release", "--no-incremental", "-m:1") | Out-Null

Write-Stage "Stage2 Module Unit Tests"
$plcKnownTests = @()
$commonCoreKnownTests = @()
$standardKnownTests = @()

Invoke-TestFilterIfExists -ProjectPath $commonCoreUnitTest -Filter "PlcSingleStationReadWriteTests" -KnownTests $plcKnownTests -DisplayName "PlcReadWriteTests"
Invoke-TestFilterIfExists -ProjectPath $commonCoreUnitTest -Filter "PlcOfflineCacheReconnectTests" -KnownTests $plcKnownTests -DisplayName "PlcReconnectCacheTests"
Invoke-TestFilterIfExists -ProjectPath $commonCoreUnitTest -Filter "PlcMultiStationConcurrencyTests" -KnownTests $plcKnownTests -DisplayName "PlcMultiStationTests"
Invoke-TestFilterIfExists -ProjectPath $commonCoreUnitTest -Filter "PlcSignalLinkageCallbackTests" -KnownTests $plcKnownTests -DisplayName "PlcSignalLinkTests"
Invoke-TestFilterIfExists -ProjectPath $commonCoreUnitTest -Filter "PlcMachineEndToEndIntegrationTests" -KnownTests $plcKnownTests -DisplayName "PlcEndToEndTests"

Invoke-TestFilterIfExists -ProjectPath $commonCoreTest -Filter "VisionEngineTests" -KnownTests $commonCoreKnownTests -DisplayName "ExistingVisionEngineBasicTests"
Invoke-TestFilterIfExists -ProjectPath $commonCoreTest -Filter "VirtualCameraCycleTest" -KnownTests $commonCoreKnownTests -DisplayName "VirtualCameraCycleTest"
Invoke-TestFilterIfExists -ProjectPath $commonCoreTest -Filter "YoloInferDrawTest" -KnownTests $commonCoreKnownTests -DisplayName "YoloInferDrawTest"
Invoke-TestFilterIfExists -ProjectPath $commonCoreTest -Filter "ModelHotReloadTest" -KnownTests $commonCoreKnownTests -DisplayName "ModelHotReloadTest"
Invoke-TestFilterIfExists -ProjectPath $commonCoreTest -Filter "MultiCameraSyncStressTest" -KnownTests $commonCoreKnownTests -DisplayName "MultiCameraSyncStressTest"

Invoke-DotnetCommand -Name "CommonCoreUnitTestFull" -Arguments @("test", $commonCoreUnitTest, "-c", "Release") | Out-Null
Invoke-DotnetCommand -Name "CommonCoreTestsFull" -Arguments @("test", $commonCoreTest, "-c", "Release") | Out-Null
Invoke-DotnetCommand -Name "DemoStandardTestsFull" -Arguments @("test", $standardTest, "-c", "Release") | Out-Null

Write-Stage "Stage3 Plc And Vision Closed Loop"
Invoke-TestFilterIfExists -ProjectPath $commonCoreUnitTest -Filter "PlcMachineEndToEndIntegrationTests" -KnownTests $plcKnownTests -DisplayName "PlcVirtualClosedLoopAutoTest"
Add-CheckResult "RealModbusSlavePointReadWrite" "SKIP_MANUAL" "SoloPlcWrite and SoloPlcRead are not PowerShell commands. Validate with Modbus Slave or a real Modbus client."
Add-CheckResult "VisionEngineUiInferenceLoop" "BLOCKED_RESOURCE" "Missing OK/NG images or ONNX model; HighEnd WPF is not yet fully bound to VisionEngine UI."
Add-CheckResult "ModelHotReloadWithPlcHeartbeat" "BLOCKED_RESOURCE" "Models/Onnx has no model file, so new_yolo.onnx replacement cannot be validated."

Write-Stage "Stage4 Version Publish Tests"
Invoke-BuildServerShutdown -Name "BuildServerShutdownBeforePublish"
Stop-ProjectDotnetProcesses -Name "PrePublishProjectDotnetCleanup"
Stop-ResidualProcesses -Name "PrePublishProcessCleanup" -ProcessNames @("testhost", "vstest.console", "VBCSCompiler")
Start-Sleep -Seconds 1
Invoke-DotnetCommand -Name "VisionEngineLightPublish" -Arguments @("publish", $visionEngineProject, "-c", "Release", "-p:DefineConstants=LIGHT_VERSION", "-o", (Join-Path $outputDir "Light")) | Out-Null
Invoke-BuildServerShutdown -Name "BuildServerShutdownBeforeStandardPublish"
Stop-ProjectDotnetProcesses -Name "PreStandardPublishProjectDotnetCleanup"
Stop-ResidualProcesses -Name "PreStandardPublishProcessCleanup" -ProcessNames @("testhost", "vstest.console", "VBCSCompiler")
Start-Sleep -Seconds 1
Invoke-DotnetCommand -Name "VisionEngineStandardPublish" -Arguments @("publish", $visionEngineProject, "-c", "Release", "-p:DefineConstants=STANDARD_VERSION", "-o", (Join-Path $outputDir "Standard")) | Out-Null
Invoke-BuildServerShutdown -Name "BuildServerShutdownBeforeHighEndPublish"
Stop-ProjectDotnetProcesses -Name "PreHighEndPublishProjectDotnetCleanup"
Stop-ResidualProcesses -Name "PreHighEndPublishProcessCleanup" -ProcessNames @("testhost", "vstest.console", "VBCSCompiler")
Start-Sleep -Seconds 1
Invoke-DotnetCommand -Name "VisionEngineHighEndPublish" -Arguments @("publish", $visionEngineProject, "-c", "Release", "-p:DefineConstants=HIGHEND_VERSION", "-o", (Join-Path $outputDir "HighEnd")) | Out-Null

Invoke-TestFilterIfExists -ProjectPath $standardTest -Filter "FullLink_LightTest" -KnownTests $standardKnownTests -DisplayName "FullLinkLightTest"
Invoke-TestFilterIfExists -ProjectPath $standardTest -Filter "FullLink_StandardAllFeatureTest" -KnownTests $standardKnownTests -DisplayName "FullLinkStandardAllFeatureTest"
Invoke-TestFilterIfExists -ProjectPath $standardTest -Filter "FullLink_HighEndExtendInterfaceTest" -KnownTests $standardKnownTests -DisplayName "FullLinkHighEndExtendInterfaceTest"

Write-Stage "Stage5 Long Running Stress Tests"
Invoke-TestFilterIfExists -ProjectPath $commonCoreUnitTest -Filter "LongTimeStress_30Min" -KnownTests $plcKnownTests -DisplayName "LongTimeStress30Min"
Invoke-TestFilterIfExists -ProjectPath $commonCoreUnitTest -Filter "PlcReconnectLoop100TimesTest" -KnownTests $plcKnownTests -DisplayName "PlcReconnectLoop100TimesTest"
Invoke-TestFilterIfExists -ProjectPath $commonCoreTest -Filter "ModelHotLoadLoop50TimesTest" -KnownTests $commonCoreKnownTests -DisplayName "ModelHotLoadLoop50TimesTest"
Invoke-TestFilterIfExists -ProjectPath $commonCoreTest -Filter "ImageAsyncWriteHighConcurrencyTest" -KnownTests $commonCoreKnownTests -DisplayName "ImageAsyncWriteHighConcurrencyTest"

Write-Stage "Stage6 Acceptance Checks"
Add-CheckResult "VirtualCameraLoopAndConfidenceSlider" "SKIP_MANUAL" "Requires HighEnd WPF VisionEngine UI binding and manual slider operation."
Add-CheckResult "ModbusMaterialCaptureInferPlcWrite" "PARTIAL_AUTO" "PLC virtual closed-loop tests are automated. Real Modbus Slave plus vision UI inference still requires resources."
Add-CheckResult "EStopAndAlarmPopup" "PARTIAL_AUTO" "PLC emergency-stop logic is automated. UI popup must be checked in the demo UI."
Add-CheckResult "ModelSwitchWithoutRestart" "BLOCKED_RESOURCE" "No ONNX model file is available for hot-swap validation."

Write-Stage "Stage7 Log Archive And Report"
Get-ChildItem (Join-Path $RootPath "CommonCore") -Filter "Log" -Directory -Recurse -ErrorAction SilentlyContinue |
    ForEach-Object {
        Copy-Item (Join-Path $_.FullName "*") $logDir -Recurse -Force -ErrorAction SilentlyContinue
    }
Add-CheckResult "ReportGenerated" "PASS" "Markdown report: $reportMarkdown ; Summary: $summaryFile ; Logs: $logDir"

Write-Stage "Cleanup"
Stop-ResidualProcesses -Name "FinalProcessCleanup" -ProcessNames @("ModbusSlave", "VisionPLCFusion.MainApp", "testhost", "vstest.console", "VBCSCompiler")

if ($script:HasFailure) {
    Add-SummaryLine ""
    Add-SummaryLine "FinalResult: FAIL items exist. See $reportMarkdown."
    Write-Host ""
    Write-Host "FAIL items exist. ReportDir: $ReportDir" -ForegroundColor Red
    if ($Strict) {
        exit 1
    }
}
else {
    Add-SummaryLine ""
    Add-SummaryLine "FinalResult: Executable automated checks completed. SKIP/BLOCKED items require tools, resources, or UI binding."
    Write-Host ""
    Write-Host "Executable automated checks completed. ReportDir: $ReportDir" -ForegroundColor Green
}
