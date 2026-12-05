#requires -Version 5.1

$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -ne 'Desktop' -or
    $PSVersionTable.PSVersion.Major -ne 5 -or $PSVersionTable.PSVersion.Minor -ne 1) {
    [Console]::Error.WriteLine('RENDER_HOST Windows PowerShell 5.1 Desktop is required.')
    exit 1
}

# Bind the closed command line here so usage failures cannot echo raw arguments.
$parameters = @{}
$valid = $true
for ($i = 0; $i -lt $args.Count; $i++) {
    $key = $args[$i]
    if ($parameters.ContainsKey($key)) {
        $valid = $false
        break
    }
    if ($key -eq '-Publish') {
        $parameters[$key] = $true
    } elseif (($key -eq '-View' -or $key -eq '-WorkspaceRoot') -and $i + 1 -lt $args.Count) {
        $i++
        $parameters[$key] = $args[$i]
    } else {
        $valid = $false
        break
    }
}
if (-not $valid -or -not $parameters['-View'] -or
    $parameters.ContainsKey('-Publish') -ne $parameters.ContainsKey('-WorkspaceRoot') -or
    ($parameters.ContainsKey('-WorkspaceRoot') -and -not $parameters['-WorkspaceRoot'])) {
    [Console]::Error.WriteLine('RENDER_USAGE Supply View, optionally with Publish and WorkspaceRoot.')
    exit 1
}

try {
    $viewPath = [string]$parameters['-View']
    if (-not [IO.Path]::IsPathRooted($viewPath)) {
        $location = Get-Location -PSProvider FileSystem
        $viewPath = [IO.Path]::GetFullPath([IO.Path]::Combine($location.ProviderPath, $viewPath))
    }
    Add-Type -Path @((Join-Path $PSScriptRoot 'ReviewValidation.cs'),
        (Join-Path $PSScriptRoot 'ReviewRendering.cs')) -ErrorAction Stop
    exit [Codex.Review.Renderer]::Run($viewPath, $parameters['-WorkspaceRoot'], $PSScriptRoot,
        [Console]::OpenStandardOutput(), [Console]::Error)
} catch {
    [Console]::Error.WriteLine('RENDER_START Review renderer could not start.')
    exit 1
}
