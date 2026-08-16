param(
    [string]$RootPath = "D:\work\VisionPLC Fusion\Code"
)

$ErrorActionPreference = "Stop"

$architectureDocument = Get-ChildItem -Path (Join-Path $RootPath "docs") -Filter "02_*.md" |
    Where-Object { $_.Name -like "02_*" } |
    Select-Object -First 1

$checks = @(
    @{ Name = "Document"; Path = if ($architectureDocument) { $architectureDocument.FullName } else { "" }; Layer = "ArchitectureDoc"; IsAbsolute = $true },
    @{ Name = "CommonCore project"; Path = "src\VisionPLC.CommonCore\VisionPLC.CommonCore.csproj"; Layer = "CommonCore" },
    @{ Name = "DeviceDriver.PlcDriver"; Path = "src\VisionPLC.CommonCore\Drivers\PlcDriver"; Layer = "DeviceDriver" },
    @{ Name = "DeviceDriver.VisionCaptureDriver"; Path = "src\VisionPLC.CommonCore\Drivers\VisionCaptureDriver"; Layer = "DeviceDriver" },
    @{ Name = "DeviceDriver.IoTDriver"; Path = "src\VisionPLC.CommonCore\Drivers\IoTDriver"; Layer = "DeviceDriver" },
    @{ Name = "VisionAI.ImagePreprocessing"; Path = "src\VisionPLC.CommonCore\VisionEngine\ImagePreprocessing"; Layer = "VisionAI" },
    @{ Name = "VisionAI.OnnxYolo"; Path = "src\VisionPLC.CommonCore\VisionEngine\OnnxYolo"; Layer = "VisionAI" },
    @{ Name = "VisionAI.VirtualCameraSimulation"; Path = "src\VisionPLC.CommonCore\VisionEngine\VirtualCameraSimulation"; Layer = "VisionAI" },
    @{ Name = "VisionAI.OcrAndMeasurement"; Path = "src\VisionPLC.CommonCore\VisionEngine\OcrAndMeasurement"; Layer = "VisionAI" },
    @{ Name = "DataPersistence.MySQL"; Path = "src\VisionPLC.CommonCore\DataStorage\MySQL"; Layer = "DataPersistence" },
    @{ Name = "DataPersistence.Backup"; Path = "src\VisionPLC.CommonCore\DataStorage\Backup"; Layer = "DataPersistence" },
    @{ Name = "DataPersistence.Transactions"; Path = "src\VisionPLC.CommonCore\DataStorage\Transactions"; Layer = "DataPersistence" },
    @{ Name = "Business.Permission"; Path = "src\VisionPLC.CommonCore\BusinessCommon\Permission"; Layer = "Business" },
    @{ Name = "Business.Audit"; Path = "src\VisionPLC.CommonCore\BusinessCommon\Audit"; Layer = "Business" },
    @{ Name = "Business.Alarm"; Path = "src\VisionPLC.CommonCore\BusinessCommon\Alarm"; Layer = "Business" },
    @{ Name = "Business.Recipe"; Path = "src\VisionPLC.CommonCore\BusinessCommon\Recipe"; Layer = "Business" },
    @{ Name = "Tools.Logging"; Path = "src\VisionPLC.CommonCore\Tools\Logging"; Layer = "Tools" },
    @{ Name = "Tools.ExcelExport"; Path = "src\VisionPLC.CommonCore\Tools\ExcelExport"; Layer = "Tools" },
    @{ Name = "Tools.Chart"; Path = "src\VisionPLC.CommonCore\Tools\Chart"; Layer = "Tools" },
    @{ Name = "Tools.FaultSimulation"; Path = "src\VisionPLC.CommonCore\Tools\FaultSimulation"; Layer = "Tools" },
    @{ Name = "Tools.Watchdog"; Path = "src\VisionPLC.CommonCore\Tools\Watchdog"; Layer = "Tools" },
    @{ Name = "Tools.OfflineNuGet"; Path = "src\VisionPLC.CommonCore\Tools\OfflineNuGet"; Layer = "Tools" },
    @{ Name = "Demo_Light"; Path = "Solution\Demos\Demo_Light\VisionPLC.DemoLight.sln"; Layer = "Demo" },
    @{ Name = "Demo_Standard"; Path = "Solution\Demos\Demo_Standard\VisionPLC.DemoStandard.sln"; Layer = "Demo" },
    @{ Name = "Demo_HighEnd"; Path = "Solution\Demos\Demo_HighEnd\VisionPLC.DemoHighEnd.sln"; Layer = "Demo" },
    @{ Name = "SimResource"; Path = "SimResource"; Layer = "SimResource" },
    @{ Name = "Project Tools"; Path = "Tools"; Layer = "Tools" }
)

$missing = New-Object System.Collections.Generic.List[object]

foreach ($check in $checks) {
    $fullPath = if ($check.IsAbsolute) { $check.Path } else { Join-Path $RootPath $check.Path }
    if (-not (Test-Path $fullPath)) {
        $missing.Add($check)
    }
}

$docPath = if ($architectureDocument) { $architectureDocument.FullName } else { "" }
if ([string]::IsNullOrWhiteSpace($docPath)) {
    throw "Architecture document not found. Expected docs\02_*.md"
}
$docText = Get-Content -Raw -Path $docPath
$docKeywords = @("CommonCore", "DeviceDriver", "VisionAI", "Business", "DataPersistence", "Demo_Light", "Demo_Standard", "Demo_HighEnd", "SimResource", "Tools")
$missingDocKeywords = @($docKeywords | Where-Object { $docText -notlike "*$_*" })

Write-Host "VisionPLC Fusion architecture consistency check"
Write-Host "Root: $RootPath"
Write-Host "Mapped modules: $($checks.Count)"
Write-Host ""

foreach ($layerName in ($checks | ForEach-Object { $_.Layer } | Sort-Object -Unique)) {
    $layerChecks = @($checks | Where-Object { $_.Layer -eq $layerName })
    $passed = @($layerChecks | Where-Object {
        $path = if ($_.IsAbsolute) { $_.Path } else { Join-Path $RootPath $_.Path }
        Test-Path $path
    }).Count
    Write-Host ("{0}: {1}/{2}" -f $layerName, $passed, $layerChecks.Count)
}

Write-Host ""
if ($missing.Count -eq 0 -and $missingDocKeywords.Count -eq 0) {
    Write-Host "ARCHITECTURE_CONSISTENCY_RESULT: PASS"
    exit 0
}

Write-Host "ARCHITECTURE_CONSISTENCY_RESULT: FAIL"
Write-Host ""
Write-Host "Missing code mappings:"
if ($missing.Count -eq 0) {
    Write-Host "  None"
} else {
    $missing | ForEach-Object { Write-Host ("  {0} -> {1}" -f $_.Name, $_.Path) }
}

Write-Host ""
Write-Host "Missing document keywords:"
if ($missingDocKeywords.Count -eq 0) {
    Write-Host "  None"
} else {
    $missingDocKeywords | ForEach-Object { Write-Host "  $_" }
}

exit 1
