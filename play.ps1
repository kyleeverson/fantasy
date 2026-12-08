$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') {
    throw 'The Aetheria desktop application runs on Windows. The game checks can run on any OS.'
}
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw 'Install the .NET 10 SDK: https://dotnet.microsoft.com/download/dotnet/10.0'
}
& dotnet run --project "$PSScriptRoot/src/Aetheria"
exit $LASTEXITCODE
