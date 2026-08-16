[CmdletBinding()]
param(
    [string]$ProjectRoot = "D:\work\VisionPLC Fusion\Code",
    [string]$OutputDir = "D:\work\VisionPLC Fusion\Code\Tools\OfflineNuGet",
    [string]$PackageSource = "https://api.nuget.org/v3/index.json",
    [switch]$IncludeFallbackDemoPackages
)

$ErrorActionPreference = "Stop"

$standardPackages = @(
    "HslCommunication",
    "Emgu.CV",
    "Microsoft.ML.OnnxRuntime",
    "MySqlConnector",
    "ScottPlot",
    "EPPlus",
    "log4net"
)

New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$packagesDir = Join-Path $OutputDir "packages"
New-Item -ItemType Directory -Force -Path $packagesDir | Out-Null

$projects = Get-ChildItem -Path $ProjectRoot -Recurse -Filter *.csproj -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -notmatch "\\(bin|obj|Tools\\OfflineNuGet)\\" }

if ($projects.Count -gt 0) {
    foreach ($project in $projects) {
        Write-Host "Restoring project packages: $($project.FullName)"
        dotnet restore $project.FullName --packages $packagesDir --source $PackageSource
        if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed: $($project.FullName)" }
    }
}

if ($IncludeFallbackDemoPackages -or $projects.Count -eq 0) {
    $tempRoot = Join-Path $env:TEMP ("VisionPLC_NuGetExport_" + [guid]::NewGuid().ToString("N"))
    dotnet new classlib -n VisionPLC.PackageSeed -o $tempRoot -f net8.0 | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Failed to create temporary package seed project." }

    $seedProject = Join-Path $tempRoot "VisionPLC.PackageSeed.csproj"
    foreach ($package in $standardPackages) {
        Write-Host "Adding package: $package"
        dotnet add $seedProject package $package --source $PackageSource
        if ($LASTEXITCODE -ne 0) { throw "Failed to add package: $package" }
    }

    dotnet restore $seedProject --packages $packagesDir --source $PackageSource
    if ($LASTEXITCODE -ne 0) { throw "Failed to restore fallback demo packages." }
}

$manifest = Get-ChildItem -Path $packagesDir -Recurse -Filter *.nupkg |
    Sort-Object FullName |
    ForEach-Object {
        [pscustomobject]@{
            PackageFile = $_.Name
            FullName    = $_.FullName
            SizeMB      = [math]::Round($_.Length / 1MB, 2)
        }
    }

$manifestPath = Join-Path $OutputDir "offline-nuget-manifest.csv"
$manifest | Export-Csv -Path $manifestPath -NoTypeInformation -Encoding UTF8

$zipPath = Join-Path $OutputDir "VisionPLC_OfflineNuGet.zip"
if (Test-Path $zipPath) {
    Remove-Item $zipPath -Force
}
Compress-Archive -Path (Join-Path $packagesDir "*") -DestinationPath $zipPath -Force

Write-Host "Offline NuGet export complete."
Write-Host "Manifest: $manifestPath"
Write-Host "Package zip: $zipPath"
