#requires -Version 5.1

param(
    [string]$InputFile,
    [switch]$Stdin,
    [ValidateSet('Json', 'Text', 'Html')][string]$Format = 'Json',
    [string]$OutputRoot
)

$ErrorActionPreference = 'Stop'
$desktop = $PSVersionTable.PSEdition -eq 'Desktop' -and
    $PSVersionTable.PSVersion.Major -eq 5 -and $PSVersionTable.PSVersion.Minor -eq 1
$windowsCore = $PSVersionTable.PSEdition -eq 'Core' -and $IsWindows -and
    $PSVersionTable.PSVersion.Major -eq 7
if (-not ($desktop -or $windowsCore)) {
    [Console]::Error.WriteLine('BATCH_HOST Use Windows PowerShell 5.1 Desktop or PowerShell 7 on Windows.')
    exit 1
}

try {
    if ([bool]$Stdin -eq [bool]$InputFile -or $InputFile -eq '-') {
        [Console]::Error.WriteLine('BATCH_USAGE Supply InputFile or Stdin.')
        exit 1
    }
    if ($Stdin) {
        $InputFile = '-'
    } elseif (-not [IO.Path]::IsPathRooted($InputFile)) {
        $location = Get-Location -PSProvider FileSystem
        $InputFile = [IO.Path]::GetFullPath([IO.Path]::Combine($location.ProviderPath, $InputFile))
    }
    Add-Type -Path @((Join-Path $PSScriptRoot 'ReviewValidation.cs'),
        (Join-Path $PSScriptRoot 'ReviewRendering.cs'), (Join-Path $PSScriptRoot 'ReviewBatch.cs'),
        (Join-Path $PSScriptRoot 'BatchReport.cs')) -ErrorAction Stop
    exit [Codex.Review.ReviewBatch]::Run($InputFile, $Format, $OutputRoot,
        [Console]::OpenStandardOutput(), [Console]::Error)
} catch {
    [Console]::Error.WriteLine('BATCH_START Review batch could not start.')
    exit 1
}
