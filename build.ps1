param(
    [ValidateSet('all', 'clean', 'restore', 'build', 'test')]
    [string]$Section = 'all'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$solution = Join-Path $PSScriptRoot 'Icod.Expressions.Pcre.sln'

function Invoke-DotNet {
    param([string[]]$Arguments)

    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($Arguments[0]) exited with status $LASTEXITCODE."
    }
}

if ($Section -in @('all', 'clean')) {
    Invoke-DotNet -Arguments @('clean', $solution, '-c', 'Debug')
}
if ($Section -in @('all', 'restore')) {
    Invoke-DotNet -Arguments @('restore', $solution)
}
if ($Section -in @('all', 'build')) {
    Invoke-DotNet -Arguments @('build', $solution, '-c', 'Debug', '--no-restore')
}
if ($Section -in @('all', 'test')) {
    $results = Join-Path $PSScriptRoot 'tests/TestResults'
    New-Item -ItemType Directory -Path $results -Force | Out-Null
    $previous = $env:VSTEST_ARTIFACTS_DIRECTORY
    try {
        $env:VSTEST_ARTIFACTS_DIRECTORY = $results
        Invoke-DotNet -Arguments @(
            'test', $solution, '-c', 'Debug', '--no-build',
            '--logger', 'trx', '--results-directory', $results
        )
    } finally {
        $env:VSTEST_ARTIFACTS_DIRECTORY = $previous
    }
}
