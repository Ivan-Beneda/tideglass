# Make an isolated release copy. No changes go back to the development project.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Split-Path $PSScriptRoot))
$dest = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)
if (Test-Path -LiteralPath $dest) { throw 'Choose a new, empty release path.' }
if ($dest.Contains(',') -or $dest.Contains('=')) { throw 'Use a path without commas or equals signs.' }
if ($dest.Length -gt 100) { Write-Warning 'Prefer a shorter root. Long URP paths can fail on Windows.' }
if (Test-Path -LiteralPath (Join-Path $root 'Assets/csc.rsp')) {
    throw 'Existing compiler configuration needs to be merged before staging.'
}
# Enumerate first so a nested destination cannot copy itself.
$files = @(foreach ($name in @('Assets','Packages','ProjectSettings','Checks/Package.ps1','PLAY.txt')) {
    $source = Get-Item -LiteralPath (Join-Path $root $name)
    if ($source.PSIsContainer) { Get-ChildItem -LiteralPath $source.FullName -Recurse -File }
    else { $source }
})
foreach ($file in $files) {
    $target = Join-Path $dest ([IO.Path]::GetRelativePath($root, $file.FullName))
    [void][IO.Directory]::CreateDirectory((Split-Path $target))
    [IO.File]::Copy($file.FullName, $target, $false)
    if ((Get-FileHash -LiteralPath $file.FullName).Hash -ne (Get-FileHash -LiteralPath $target).Hash) {
        throw 'Staged copy mismatch'
    }
}
# Map the diagnostic path at compile time. Never use this for interactive debugging.
$rsp = Join-Path $dest 'Assets/csc.rsp'
$option = '-pathmap:"' + $dest + '=/_/Tideglass"'
[IO.File]::WriteAllText($rsp, $option + [char]10, [Text.UTF8Encoding]::new($false))
if ([IO.File]::ReadAllText($rsp).Trim() -cne $option) { throw 'Compiler configuration mismatch' }
Write-Host 'The release copy is ready for TideBuild.Desktop.'
