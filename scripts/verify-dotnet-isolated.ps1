[CmdletBinding()]
param(
    [string]$Dotnet = $env:RDK_DOTNET,
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Dotnet)) {
    $command = Get-Command dotnet -ErrorAction SilentlyContinue
    if ($command) { $Dotnet = $command.Source }
}
if ([string]::IsNullOrWhiteSpace($Dotnet) -or -not (Test-Path $Dotnet)) {
    Write-Error 'Set RDK_DOTNET or pass -Dotnet <path-to-dotnet.exe> for an installed .NET SDK.'
}

# Temporary SDKs may lack optional CodeStyle targets. Isolate MSBuild workers and skip only those analyzers locally.
$env:MSBUILDDISABLENODEREUSE = '1'
$env:DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER = '1'
& $Dotnet build tests/RdkReloaded.Tests/RdkReloaded.Tests.csproj -c $Configuration --disable-build-servers -m:1 -p:EnableNETAnalyzers=false -p:UseSharedCompilation=false
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $Dotnet run --project tests/RdkReloaded.Tests/RdkReloaded.Tests.csproj -c $Configuration --no-build --disable-build-servers
exit $LASTEXITCODE
