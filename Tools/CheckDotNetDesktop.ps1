[CmdletBinding()]
param(
    [string]$TargetFramework = "net8.0",
    [string]$WorkDir = "$env:TEMP\VisionPLC_DotNetDesktopCheck"
)

$ErrorActionPreference = "Stop"

function Write-Result {
    param(
        [string]$Name,
        [bool]$Passed,
        [string]$Detail
    )
    [pscustomobject]@{
        Item   = $Name
        Status = if ($Passed) { "PASS" } else { "FAIL" }
        Detail = $Detail
    }
}

$results = New-Object System.Collections.Generic.List[object]
$runtimes = & dotnet --list-runtimes 2>$null
$sdks = & dotnet --list-sdks 2>$null

$hasSdk8 = [bool]($sdks | Where-Object { $_ -match "^8\." })
$hasDesktopRuntime8 = [bool]($runtimes | Where-Object { $_ -match "Microsoft.WindowsDesktop.App 8\." })
$desktopRuntimeDetail = ($runtimes | Where-Object { $_ -match "Microsoft.WindowsDesktop.App" }) -join "; "

$results.Add((Write-Result ".NET 8 SDK" $hasSdk8 ($sdks -join "; "))) | Out-Null
$results.Add((Write-Result "WindowsDesktop Runtime" $hasDesktopRuntime8 $desktopRuntimeDetail)) | Out-Null

if (Test-Path $WorkDir) {
    Remove-Item $WorkDir -Recurse -Force
}
New-Item -ItemType Directory -Path $WorkDir | Out-Null

$winforms = Join-Path $WorkDir "WinFormsCheck"
$wpf = Join-Path $WorkDir "WpfCheck"

& dotnet new winforms -f $TargetFramework -o $winforms --no-restore | Out-Null
& dotnet restore $winforms | Out-Null
& dotnet build $winforms -c Release --no-restore | Out-Null
$results.Add((Write-Result "Windows Forms模板构建" ($LASTEXITCODE -eq 0) $winforms)) | Out-Null

& dotnet new wpf -f $TargetFramework -o $wpf --no-restore | Out-Null
& dotnet restore $wpf | Out-Null
& dotnet build $wpf -c Release --no-restore | Out-Null
$results.Add((Write-Result "WPF模板构建" ($LASTEXITCODE -eq 0) $wpf)) | Out-Null

$results | Format-Table -AutoSize

if (($results | Where-Object Status -eq "FAIL").Count -gt 0) {
    exit 1
}
