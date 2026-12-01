[CmdletBinding()]
param([ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')

$ErrorActionPreference = 'Stop'
if (-not (Get-Command cmake -ErrorAction SilentlyContinue)) {
    Write-Error 'CMake is required to build native core tests. Install CMake and a supported C++ compiler, then re-run scripts/verify-native.ps1.'
}

$buildRoot = 'build/native-host'
cmake -S native -B $buildRoot -DRDK_BUILD_TESTS=ON
cmake --build $buildRoot --config $Configuration
ctest --test-dir $buildRoot --output-on-failure -C $Configuration
exit $LASTEXITCODE
