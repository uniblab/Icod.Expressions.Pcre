param(
    [ValidateSet('all', 'clean', 'restore', 'build', 'test', 'pack', 'validate')]
    [string]$Section = 'all',

    [ValidateSet('Debug', 'Staging', 'Release')]
    [string]$Configuration = 'Debug',

    [string]$ExpectedVersion = ''
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Invoke-DotNet {
    param(
        [Parameter(Mandatory = $true)]
        [string[]]$Arguments
    )

    Write-Host "> dotnet $($Arguments -join ' ')"
    & dotnet @Arguments
    if (0 -ne $LASTEXITCODE) {
        throw "dotnet exited with status $LASTEXITCODE."
    }
}

function Get-RepositorySolution {
    param(
        [Parameter(Mandatory = $true)]
        [string]$RepositoryRoot
    )

    $solutions = @(
        Get-ChildItem -LiteralPath $RepositoryRoot -File |
            Where-Object { $_.Extension -in @('.sln', '.slnx') }
    )

    if (1 -ne $solutions.Count) {
        throw "Expected exactly one root .sln or .slnx file; found $($solutions.Count)."
    }

    return $solutions[0].FullName
}

$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$solutionPath = Get-RepositorySolution -RepositoryRoot $repositoryRoot
$artifactDirectory = Join-Path $repositoryRoot "artifacts/$Configuration"

function Invoke-Clean {
    Write-Host ''
    Write-Host "=== Clean ($Configuration) ==="
    Invoke-DotNet -Arguments @('clean', $solutionPath, '-c', $Configuration)
}

function Invoke-Restore {
    Write-Host ''
    Write-Host '=== Restore ==='
    Invoke-DotNet -Arguments @('restore', $solutionPath)
}

function Invoke-Build {
    Write-Host ''
    Write-Host "=== Build ($Configuration) ==="
    Invoke-DotNet -Arguments @('build', $solutionPath, '-c', $Configuration, '--no-restore')
}

function Invoke-Test {
    Write-Host ''
    Write-Host "=== Test ($Configuration) ==="
    $results = Join-Path $artifactDirectory 'TestResults'
    New-Item -ItemType Directory -Path $results -Force | Out-Null
    $previous = $env:VSTEST_ARTIFACTS_DIRECTORY
    try {
        $env:VSTEST_ARTIFACTS_DIRECTORY = $results
        Invoke-DotNet -Arguments @(
            'test', $solutionPath, '-c', $Configuration, '--no-build', '--no-restore',
            '--logger', 'trx', '--results-directory', $results
        )
    } finally {
        $env:VSTEST_ARTIFACTS_DIRECTORY = $previous
    }
}

function Invoke-Pack {
    Write-Host ''
    Write-Host "=== Pack ($Configuration) ==="
    New-Item -ItemType Directory -Path $artifactDirectory -Force | Out-Null
    Get-ChildItem -LiteralPath $artifactDirectory -Filter 'Icod.Expressions.Pcre.*.nupkg' -File | Remove-Item
    Invoke-DotNet -Arguments @(
        'pack', $solutionPath,
        '-c', $Configuration,
        '--no-build',
        '--no-restore',
        '-o', $artifactDirectory
    )
}

function Invoke-Validate {
    Write-Host ''
    Write-Host "=== Validate ($Configuration) ==="
    & (Join-Path $PSScriptRoot 'VerifyPackageArtifact.ps1') `
        -ArtifactDirectory $artifactDirectory `
        -ExpectedVersion $ExpectedVersion
}

Push-Location $repositoryRoot
try {
    switch ($Section) {
        'all' {
            Invoke-Clean
            Invoke-Restore
            Invoke-Build
            Invoke-Test
            Invoke-Pack
            Invoke-Validate
        }
        'clean' { Invoke-Clean }
        'restore' { Invoke-Restore }
        'build' { Invoke-Build }
        'test' { Invoke-Test }
        'pack' { Invoke-Pack }
        'validate' { Invoke-Validate }
    }
} finally {
    Pop-Location
}
