# Run on a finished Windows archive or a published WebGL directory. Prints
# member names on failure, never excerpts from diagnostic strings.
[CmdletBinding()]
param([string] $Archive, [string] $Web)
$ErrorActionPreference = 'Stop'
if (!$Archive -and !$Web) { throw 'Supply -Archive, -Web, or both.' }
$profileRoot = [Environment]::GetFolderPath('UserProfile')
$localRoots = @($profileRoot, $profileRoot.Replace('\','/'), $profileRoot.Replace('/','\'),
    $profileRoot.Replace('\','\\')) | Where-Object { $_.Length -gt 3 } | Select-Object -Unique
$encodings = @([Text.Encoding]::UTF8, [Text.Encoding]::Unicode)
$latin = [Text.Encoding]::Latin1
$needles = @(foreach ($rootPath in $localRoots) {
    foreach ($encoding in $encodings) {
        $latin.GetString($encoding.GetBytes($rootPath))
    }
})
function Test-TideglassStream([IO.Stream] $Stream, [string] $Member) {
    if ($Member -match '(?i)(^|[\\/])\.\.([\\/]|$)|[.](pdb|mdb|log|bak|dmp)$|BackUpThisFolder') {
        throw "Unexpected member $Member"
    }
    # Keep one full overlap so a path split over a read boundary is detected.
    $overlap = 1024
    $buffer = [byte[]]::new(1MB + $overlap)
    $carry = 0
    while (($amount = $Stream.Read($buffer, $carry, 1MB)) -gt 0) {
        $length = $carry + $amount
        $text = $latin.GetString($buffer, 0, $length)
        foreach ($needle in $needles) {
            if ($text.Contains($needle, [StringComparison]::OrdinalIgnoreCase)) {
                throw "Local profile marker in $Member"
            }
        }
        $carry = [Math]::Min($length, $overlap)
        [Array]::Copy($buffer, $length - $carry, $buffer, 0, $carry)
    }
}
if ($Archive) {
    $path = (Resolve-Path -LiteralPath $Archive).Path
    $zip = [IO.Compression.ZipFile]::OpenRead($path)
    try {
        foreach ($entry in $zip.Entries) {
            $stream = $entry.Open()
            try { Test-TideglassStream $stream $entry.FullName } finally { $stream.Dispose() }
        }
        Write-Host $zip.Entries.Count 'Windows members checked for local profile markers'
    } finally { $zip.Dispose() }
}
if ($Web) {
    $directory = (Resolve-Path -LiteralPath $Web).Path
    $names = @('index.html','Browser.loader.js','Browser.data.unityweb',
        'Browser.framework.js.unityweb','Browser.wasm.unityweb')
    if (@(Get-ChildItem -LiteralPath $directory -File -Recurse).Count -ne $names.Count) {
        throw 'Unexpected files in the WebGL export.'
    }
    foreach ($name in $names) {
        $file = [IO.File]::OpenRead((Join-Path $directory $name))
        try {
            if ($name.EndsWith('.unityweb')) {
                $inflated = [IO.Compression.GZipStream]::new($file, [IO.Compression.CompressionMode]::Decompress)
                try { Test-TideglassStream $inflated $name } finally { $inflated.Dispose() }
            }
            else { Test-TideglassStream $file $name }
        } finally { $file.Dispose() }
    }
    Write-Host $names.Count 'WebGL members checked, including the expanded gzip payloads'
}
