$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'src/Aetheria/Aetheria.csproj'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Install the .NET 10 SDK: https://dotnet.microsoft.com/download/dotnet/10.0'
}

$compiler = Get-Command makensis -ErrorAction SilentlyContinue
if (-not $compiler -and $env:OS -eq 'Windows_NT') {
    $locations = @(
        "${env:ProgramFiles(x86)}\NSIS\makensis.exe",
        "$env:ProgramFiles\NSIS\makensis.exe"
    )
    $path = $locations | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if ($path) { $compiler = Get-Command $path }
}
if (-not $compiler) {
    throw 'Install NSIS 3 (https://nsis.sourceforge.io/Download) and add makensis to PATH. On macOS: brew install makensis.'
}

& dotnet publish $project -c Release -r win-x64 -p:PublishProfile=Windows
if ($LASTEXITCODE -ne 0) { throw 'Publishing the Windows application failed.' }

$metadata = & dotnet msbuild $project -nologo -target:GetAssemblyVersion -getProperty:Version,FileVersion
if ($LASTEXITCODE -ne 0) { throw 'Reading the application version failed.' }
$properties = ($metadata -join "`n" | ConvertFrom-Json).Properties
if ($properties.Version -notmatch '^\d+\.\d+\.\d+$' -or $properties.FileVersion -notmatch '^\d+\.\d+\.\d+\.\d+$') {
    throw 'Installer releases require a numeric Version (major.minor.patch) and FileVersion (four components).'
}

$outputDirectory = Join-Path $PSScriptRoot 'artifacts/installer'
New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
$output = Join-Path $outputDirectory "Aetheria-Setup-$($properties.Version)-win-x64.exe"
$prefix = if ($env:OS -eq 'Windows_NT') { '/' } else { '-' }
$arguments = @(
    "${prefix}WX",
    "${prefix}DAPP_VERSION=$($properties.Version)",
    "${prefix}DAPP_FILE_VERSION=$($properties.FileVersion)",
    "${prefix}DAPP_DIR=$(Join-Path $PSScriptRoot 'artifacts/win-x64')",
    "${prefix}DOUTPUT_FILE=$output",
    (Join-Path $PSScriptRoot 'installer/Aetheria.nsi')
)
& $compiler.Source @arguments
if ($LASTEXITCODE -ne 0) { throw 'Building the Windows installer failed.' }
Write-Host "Windows installer: $output"
