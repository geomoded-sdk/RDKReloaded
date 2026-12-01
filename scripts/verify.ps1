[CmdletBinding()]
param([ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')

$ErrorActionPreference = 'Stop'
$sdks = @(dotnet --list-sdks)
if ($sdks.Count -eq 0) {
    Write-Error 'No .NET SDK is installed. Install a supported .NET 10 SDK, then re-run scripts/verify.ps1.'
}

dotnet build RDKReloaded.sln -c $Configuration --nologo
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
dotnet run --project tests/RdkReloaded.Tests/RdkReloaded.Tests.csproj -c $Configuration --no-build
exit $LASTEXITCODE
