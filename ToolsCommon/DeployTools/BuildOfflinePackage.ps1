param(
    [string]$RootPath = "D:\work\VisionPLC Fusion\Code",
    [string]$OutputZip = "D:\work\VisionPLC Fusion\Code\ToolsCommon\Package\ToolsCommon_OfflineDemo.zip"
)

$publishRoot = Join-Path $RootPath "ToolsCommon\publish"
dotnet publish (Join-Path $RootPath "ToolsCommon\ToolsCommon.WatchDog\ToolsCommon.WatchDog.csproj") -c Release -o (Join-Path $publishRoot "WatchDog")
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet publish (Join-Path $RootPath "ToolsCommon\ToolsCommon.FaultSim.WinForms\ToolsCommon.FaultSim.WinForms.csproj") -c Release -o (Join-Path $publishRoot "FaultSim")
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

New-Item -ItemType Directory -Force (Split-Path -Parent $OutputZip) | Out-Null
if (Test-Path $OutputZip) { Remove-Item $OutputZip -Force }

$items = @(
    (Join-Path $publishRoot "WatchDog"),
    (Join-Path $publishRoot "FaultSim"),
    (Join-Path $RootPath "ToolsCommon\Config"),
    (Join-Path $RootPath "ToolsCommon\DeployTools"),
    (Join-Path $RootPath "ToolsCommon\Doc")
)

Compress-Archive -Path $items -DestinationPath $OutputZip -Force
Write-Host "Offline demo package generated: $OutputZip"
