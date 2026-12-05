#requires -Version 5.1

[CmdletBinding()]
param(
    [string] $Candidate,
    [string] $Manifest,
    [string] $SourceRoot
)

$ErrorActionPreference = 'Stop'

function Get-ReviewInputPath([string] $Path) {
    if ([IO.Path]::IsPathRooted($Path)) {
        return $Path
    }
    $location = Get-Location -PSProvider FileSystem
    return [IO.Path]::GetFullPath([IO.Path]::Combine($location.ProviderPath, $Path))
}

try {
    if ($PSVersionTable.PSEdition -ne 'Desktop' -or
        $PSVersionTable.PSVersion.Major -ne 5 -or $PSVersionTable.PSVersion.Minor -ne 1) {
        throw 'Windows PowerShell 5.1 is required.'
    }
    if (-not $Candidate -or -not $Manifest -or -not $SourceRoot) {
        throw 'Supply Candidate, Manifest and SourceRoot.'
    }

    Add-Type -Path (Join-Path $PSScriptRoot 'ReviewValidation.cs') -ErrorAction Stop
    $candidatePath = Get-ReviewInputPath $Candidate
    $manifestPath = Get-ReviewInputPath $Manifest
    $bytes = [Codex.Review.Validator]::Evaluate($candidatePath, $manifestPath, $SourceRoot, $PSScriptRoot)
    $stdout = [Console]::OpenStandardOutput()
    $stdout.Write($bytes, 0, $bytes.Length)
    $stdout.Flush()
    exit 0
} catch {
    [Console]::Error.WriteLine('Review validation could not complete ({0}).', $_.Exception.GetType().Name)
    exit 1
}
