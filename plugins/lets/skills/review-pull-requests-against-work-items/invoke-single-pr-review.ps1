#requires -Version 5.1

$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -cne 'Desktop' -or
    $PSVersionTable.PSVersion.Major -ne 5 -or $PSVersionTable.PSVersion.Minor -ne 1) {
    [Console]::Error.WriteLine('SINGLE_PR_HOST Windows PowerShell 5.1 Desktop is required.')
    exit 2
}

# Keep the distributed entry point closed and avoid echoing raw arguments on error.
$required = @('-Phase', '-CaseRoot', '-RequestSha256')
$actionOnly = @('-PreviewId', '-PreviewSha256', '-ReceiptSha256')
$parameters = @{}
$valid = ($args.Count % 2) -eq 0
for ($i = 0; $valid -and $i -lt $args.Count; $i += 2) {
    $key = [string]$args[$i]
    $value = [string]$args[$i + 1]
    if (($required + $actionOnly) -cnotcontains $key -or $parameters.ContainsKey($key) -or !$value) {
        $valid = $false
        break
    }
    $parameters[$key] = $value
}

if (!$valid -or !$parameters['-CaseRoot'] -or !$parameters['-RequestSha256'] -or
    @('preview', 'action') -cnotcontains $parameters['-Phase'] -or
    ($parameters['-Phase'] -ceq 'preview' -and ($actionOnly | Where-Object { $parameters.ContainsKey($_) }))) {
    [Console]::Error.WriteLine('SINGLE_PR_USAGE Supply Phase, CaseRoot, RequestSha256 and action-specific pins.')
    exit 2
}

# Pass actual nulls for absent optional strings through PowerShell's method binder.
$previewId = [NullString]::Value
$previewPin = [NullString]::Value
$receiptPin = [NullString]::Value
if ($parameters.ContainsKey('-PreviewId')) { $previewId = $parameters['-PreviewId'] }
if ($parameters.ContainsKey('-PreviewSha256')) { $previewPin = $parameters['-PreviewSha256'] }
if ($parameters.ContainsKey('-ReceiptSha256')) { $receiptPin = $parameters['-ReceiptSha256'] }

try {
    Add-Type -Path @((Join-Path $PSScriptRoot 'ReviewValidation.cs'),
        (Join-Path $PSScriptRoot 'ReviewRendering.cs'),
        (Join-Path $PSScriptRoot 'SinglePrReview.cs')) -ErrorAction Stop
    exit [Codex.Review.SinglePrReview]::Run($parameters['-Phase'], $parameters['-CaseRoot'],
        $parameters['-RequestSha256'], $previewId, $previewPin, $receiptPin, $PSScriptRoot,
        [Console]::OpenStandardOutput(), $null)
} catch {
    [Console]::Error.WriteLine('SINGLE_PR_START Single-PR review could not start or report its outcome.')
    exit 2
}
