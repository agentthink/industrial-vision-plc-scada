param(
    [string]$RootPath = "D:\work\VisionPLC Fusion\Code"
)

$ErrorActionPreference = "Stop"

$requiredDirectories = @(
    "docs",
    "SimResource",
    "Solution",
    "Solution\Demos",
    "Solution\Demos\Demo_Light",
    "Solution\Demos\Demo_Standard",
    "Solution\Demos\Demo_HighEnd",
    "src",
    "src\VisionPLC.CommonCore",
    "src\VisionPLC.CommonCore\Drivers",
    "src\VisionPLC.CommonCore\Drivers\PlcDriver",
    "src\VisionPLC.CommonCore\Drivers\VisionCaptureDriver",
    "src\VisionPLC.CommonCore\Drivers\IoTDriver",
    "src\VisionPLC.CommonCore\VisionEngine",
    "src\VisionPLC.CommonCore\VisionEngine\ImagePreprocessing",
    "src\VisionPLC.CommonCore\VisionEngine\OnnxYolo",
    "src\VisionPLC.CommonCore\VisionEngine\VirtualCameraSimulation",
    "src\VisionPLC.CommonCore\VisionEngine\OcrAndMeasurement",
    "src\VisionPLC.CommonCore\DataStorage",
    "src\VisionPLC.CommonCore\DataStorage\MySQL",
    "src\VisionPLC.CommonCore\DataStorage\Backup",
    "src\VisionPLC.CommonCore\DataStorage\Transactions",
    "src\VisionPLC.CommonCore\BusinessCommon",
    "src\VisionPLC.CommonCore\BusinessCommon\Permission",
    "src\VisionPLC.CommonCore\BusinessCommon\Audit",
    "src\VisionPLC.CommonCore\BusinessCommon\Alarm",
    "src\VisionPLC.CommonCore\BusinessCommon\Recipe",
    "src\VisionPLC.CommonCore\Tools",
    "src\VisionPLC.CommonCore\Tools\Logging",
    "src\VisionPLC.CommonCore\Tools\ExcelExport",
    "src\VisionPLC.CommonCore\Tools\Chart",
    "src\VisionPLC.CommonCore\Tools\FaultSimulation",
    "src\VisionPLC.CommonCore\Tools\Watchdog",
    "src\VisionPLC.CommonCore\Tools\OfflineNuGet",
    "tests",
    "tests\VisionPLC.CommonCore.Tests",
    "Tools",
    "Tools\SimResource"
)

$bannedDirectories = @(
    "Solution\Demo_Light",
    "Solution\Demo_Standard",
    "Solution\Demo_HighEnd",
    "src\VisionPLC.CommonCore\DataStorage\SQLite"
)

$exactChildren = @{
    "" = @("docs", "SimResource", "Solution", "src", "tests", "Tools")
    "Solution" = @("Demos")
    "Solution\Demos" = @("Demo_Light", "Demo_Standard", "Demo_HighEnd")
    "src" = @("VisionPLC.CommonCore")
    "src\VisionPLC.CommonCore\DataStorage" = @("Backup", "MySQL", "Transactions")
    "tests" = @("VisionPLC.CommonCore.Tests")
}

function Join-ProjectPath {
    param([string]$RelativePath)

    if ([string]::IsNullOrWhiteSpace($RelativePath)) {
        return $RootPath
    }

    return Join-Path $RootPath $RelativePath
}

function Get-ChildDirectoryNames {
    param([string]$RelativePath)

    $fullPath = Join-ProjectPath $RelativePath
    if (-not (Test-Path $fullPath)) {
        return @()
    }

    return @(Get-ChildItem -Path $fullPath -Directory -Force |
        Where-Object { $_.Name -notin @(".git", ".vs", "bin", "obj") } |
        Select-Object -ExpandProperty Name |
        Sort-Object)
}

$requiredSorted = $requiredDirectories | Sort-Object -Unique
$missing = @($requiredSorted | Where-Object { -not (Test-Path (Join-ProjectPath $_)) })
$bannedFound = @($bannedDirectories | Where-Object { Test-Path (Join-ProjectPath $_) })
$extra = New-Object System.Collections.Generic.List[string]

foreach ($entry in $exactChildren.GetEnumerator()) {
    $relativePath = $entry.Key
    $expectedChildren = @($entry.Value | Sort-Object)
    $actualChildren = @(Get-ChildDirectoryNames $relativePath)

    foreach ($child in $actualChildren) {
        if ($child -notin $expectedChildren) {
            $prefix = if ([string]::IsNullOrWhiteSpace($relativePath)) { "" } else { "$relativePath\" }
            $extra.Add("$prefix$child")
        }
    }
}

Write-Host "VisionPLC Fusion directory structure check"
Write-Host "Root: $RootPath"
Write-Host "Required directories: $($requiredSorted.Count)"
Write-Host "Banned directories: $($bannedDirectories.Count)"
Write-Host ""

if ($missing.Count -eq 0 -and $bannedFound.Count -eq 0 -and $extra.Count -eq 0) {
    Write-Host "RESULT: PASS"
    exit 0
}

Write-Host "RESULT: FAIL"
Write-Host ""

Write-Host "Missing directories:"
if ($missing.Count -eq 0) {
    Write-Host "  None"
} else {
    $missing | ForEach-Object { Write-Host "  $_" }
}

Write-Host ""
Write-Host "Banned directories found:"
if ($bannedFound.Count -eq 0) {
    Write-Host "  None"
} else {
    $bannedFound | ForEach-Object { Write-Host "  $_" }
}

Write-Host ""
Write-Host "Extra directories in strict containers:"
if ($extra.Count -eq 0) {
    Write-Host "  None"
} else {
    $extra | Sort-Object -Unique | ForEach-Object { Write-Host "  $_" }
}

exit 1
