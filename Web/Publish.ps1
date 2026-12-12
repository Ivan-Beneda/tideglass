$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$dist = Join-Path $root 'dist'
[IO.Directory]::CreateDirectory($dist) | Out-Null
$browser = Join-Path $root 'Builds/Browser/Build'
$files = @((Join-Path $PSScriptRoot 'index.html'))
foreach ($name in 'Browser.loader.js','Browser.data.unityweb','Browser.framework.js.unityweb','Browser.wasm.unityweb') {
    $files += Join-Path $browser $name
}
foreach ($file in $files) {
    $target = Join-Path $dist (Split-Path -Leaf $file)
    $hash = (Get-FileHash -LiteralPath $file).Hash
    if ((Test-Path -LiteralPath $target) -and (Get-FileHash -LiteralPath $target).Hash -eq $hash) {continue}
    Copy-Item -LiteralPath $file -Destination $target
    if ((Get-FileHash -LiteralPath $target).Hash -ne $hash) {throw $target}
}
Write-Host "Web player prepared in $dist"
