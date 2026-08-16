param(
    [string]$SolutionFile = "D:\work\VisionPLC Fusion\Code\VisionPLC.Fusion.sln",
    [string]$OutputDir = "D:\work\VisionPLC Fusion\Code\ToolsCommon\Package\OfflineNuGet"
)

New-Item -ItemType Directory -Force $OutputDir | Out-Null
dotnet restore $SolutionFile --packages $OutputDir
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Compress-Archive -Path "$OutputDir\*" -DestinationPath "$OutputDir.zip" -Force
Write-Host "Offline NuGet package exported: $OutputDir.zip"
