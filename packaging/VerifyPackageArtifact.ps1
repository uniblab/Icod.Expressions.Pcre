param(
    [Parameter(Mandatory = $true)]
    [string]$ArtifactDirectory,

    [string]$ExpectedVersion = ''
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$packages = @(Get-ChildItem -LiteralPath $ArtifactDirectory -Filter '*.nupkg' -File)
if ($packages.Count -ne 1) {
    throw "Expected one NuGet package in '$ArtifactDirectory', found $($packages.Count)."
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [System.IO.Compression.ZipFile]::OpenRead($packages[0].FullName)
try {
    $id = 'Icod.Expressions.Pcre'
    $nuspec = $archive.GetEntry("$id.nuspec")
    if ($null -eq $nuspec) {
        throw "Missing $id.nuspec."
    }

    $reader = [System.IO.StreamReader]::new($nuspec.Open())
    try {
        [xml]$manifest = $reader.ReadToEnd()
    } finally {
        $reader.Dispose()
    }

    $metadata = $manifest.package.metadata
    if ($metadata.id -cne $id) {
        throw "Expected package '$id', found '$($metadata.id)'."
    }
    if ($ExpectedVersion -and $metadata.version -cne $ExpectedVersion) {
        throw "Release tag expects '$ExpectedVersion', found '$($metadata.version)'."
    }
    if ($metadata.license.type -cne 'expression' -or $metadata.license.InnerText -cne 'LGPL-3.0-or-later') {
        throw 'Expected the LGPL-3.0-or-later license expression.'
    }
    if ($metadata.readme -cne 'README.md') {
        throw 'The package must declare README.md.'
    }

    foreach ($path in @("lib/net8.0/$id.dll", 'README.md', 'LICENSE')) {
        $entry = $archive.GetEntry($path)
        if ($null -eq $entry -or $entry.Length -eq 0) {
            throw "Missing or empty package entry '$path'."
        }
    }

    Write-Host "Verified $id $($metadata.version) in $($packages[0].Name)."
} finally {
    $archive.Dispose()
}
