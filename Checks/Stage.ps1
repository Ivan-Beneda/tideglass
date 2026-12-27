# Make an isolated release copy. No changes go back to the development project.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Destination, [switch]$Review)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Split-Path $PSScriptRoot))
$dest = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)
if (Test-Path -LiteralPath $dest) { throw 'Choose a new, empty release path.' }
if ($dest.Contains(',') -or $dest.Contains('=')) { throw 'Use a path without commas or equals signs.' }
if ($dest.Length -gt 100) { Write-Warning 'Prefer a shorter root. Long URP paths can fail on Windows.' }
if (Test-Path -LiteralPath (Join-Path $root 'Assets/csc.rsp')) {
    throw 'Existing compiler configuration needs to be merged before staging.'
}
$include = @('Assets','Packages','ProjectSettings','Checks/Package.ps1','PLAY.txt')
if ($Review) {
    # Explicit file list keeps captures, previous builds and node_modules out.
    $include += @('Checks/Editor/PlayerReview.cs','Checks/Privacy.ps1','Checks/Checks.csproj','Checks/Program.cs',
        'Web/index.html','Web/browser.mjs','Web/serve.mjs','Web/Publish.ps1','Web/package.json','Web/package-lock.json')
}
# Enumerate first so a nested destination cannot copy itself.
$files = @(foreach ($name in $include) {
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
if ($Review) { Write-Host 'Review copy ready for the Editor, Windows and WebGL checks.' }
else { Write-Host 'The release copy is ready for TideBuild.Desktop.' }
