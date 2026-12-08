param(
    [ValidateSet('win-x64', 'win-arm64')]
    [string]$Runtime = 'win-x64'
)
$ErrorActionPreference = 'Stop'
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Install the .NET 10 SDK: https://dotnet.microsoft.com/download/dotnet/10.0'
}
& dotnet publish "$PSScriptRoot/src/Aetheria/Aetheria.csproj" -c Release -r $Runtime -p:PublishProfile=Windows
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "Windows application: $PSScriptRoot/artifacts/$Runtime/Aetheria.exe"
