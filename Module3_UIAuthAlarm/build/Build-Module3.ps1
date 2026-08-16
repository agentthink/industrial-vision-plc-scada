param(
    [ValidateSet("Light", "Standard", "HighEnd")]
    [string]$Version = "Standard",
    [string]$Configuration = "Release"
)

$root = Split-Path -Parent $PSScriptRoot
$output = Join-Path $root "publish\$Version"

switch ($Version) {
    "Light" { $project = Join-Path $root "src\Module3.Light.WinForms\Module3.Light.WinForms.csproj"; $constants = "DEMO_LIGHT%3BMODULE3_LIGHT" }
    "Standard" { $project = Join-Path $root "src\Module3.Standard.WinForms\Module3.Standard.WinForms.csproj"; $constants = "DEMO_STANDARD%3BMODULE3_STANDARD" }
    "HighEnd" { $project = Join-Path $root "src\Module3.HighEnd.Wpf\Module3.HighEnd.Wpf.csproj"; $constants = "DEMO_HIGHEND%3BMODULE3_HIGHEND" }
}

dotnet publish $project -c $Configuration "-p:DefineConstants=$constants" -o $output
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Write-Host "Module3 $Version publish output: $output"
