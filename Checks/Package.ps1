# Requires PowerShell 7. A fresh package goes alongside the build folders.
param([string] $Archive, [switch] $Smoke)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$player = Join-Path $root 'Builds/Windows'
if (!$Archive) { $Archive = Join-Path $root 'Builds/Tideglass-Windows-1.4.0.zip' }
$path = [IO.Path]::GetFullPath($Archive)
$sumFile = $path + '.sha256'
if ((Test-Path -LiteralPath $path) -or (Test-Path -LiteralPath $sumFile)) { throw 'Choose an unused archive path.' }
$items = @('D3D12', 'MonoBleedingEdge', 'Tideglass_Data', 'Tideglass.exe',
    'UnityCrashHandler64.exe', 'UnityPlayer.dll', 'dstorage.dll', 'dstoragecore.dll')
$files = @(Get-Item (Join-Path $root 'PLAY.txt'))
$licenseFolder = [IO.Path]::GetFullPath((Join-Path $root 'Assets/Tideglass/Resources'))
foreach ($family in @('GardenDisplay', 'GardenText')) {
    $files += Get-Item -LiteralPath (Join-Path $licenseFolder ($family + '.txt'))
}
foreach ($item in $items) {
    $source = Get-Item -LiteralPath (Join-Path $player $item)
    if ($source.PSIsContainer) {
        $files += Get-ChildItem -LiteralPath $source.FullName -Recurse -File
    } else { $files += $source }
}
$assembly = Join-Path $player 'Tideglass_Data/Managed/Assembly-CSharp.dll'
# A ZIP can leak the build account through CodeView even if it contains no .pdb.
# Inspect our assembly before opening the destination file.
$pe = [Reflection.PortableExecutable.PEReader]::new([IO.File]::OpenRead($assembly))
try {
    foreach ($record in $pe.ReadDebugDirectory()) {
        if ($record.Type -ne 'CodeView') { continue }
        $source = $pe.ReadCodeViewDebugDirectoryData($record).Path
        if ($source -match '(?i)[a-z]:[\\/]users[\\/]|^/(home|Users)/') {
            throw 'The assembly contains a personal build directory. Use Checks/Stage.ps1 and rebuild.'
        }
    }
} finally { $pe.Dispose() }
$hashes = @{}
$zip = [IO.Compression.ZipFile]::Open($path, [IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in $files) {
        $member = if ($file.FullName -eq (Join-Path $root 'PLAY.txt')) {'PLAY.txt'}
        elseif ($file.DirectoryName -eq $licenseFolder) { 'LICENSES/' + $file.Name } else {
            [IO.Path]::GetRelativePath($player, $file.FullName).Replace('\','/')
        }
        if ($member -match '(^|/)\.\./|[.](pdb|log|bak)$|BackUpThisFolder') { throw $member }
        $entry = 'Tideglass/' + $member
        $hashes.Add($entry, (Get-FileHash -LiteralPath $file.FullName).Hash)
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName,
            $entry, [IO.Compression.CompressionLevel]::Optimal)
    }
} finally { $zip.Dispose() }
$archiveFile = [IO.Compression.ZipFile]::OpenRead($path)
try {
    if ($archiveFile.Entries.Count -ne $files.Count) { throw 'Entry count mismatch' }
    foreach ($member in $archiveFile.Entries) {
        $stream = $member.Open()
        try {
            if ((Get-FileHash -InputStream $stream).Hash -ne $hashes[$member.FullName]) {
                throw "Corrupt member $($member.FullName)"
            }
        } finally { $stream.Dispose() }
    }
} finally { $archiveFile.Dispose() }
Write-Host $files.Count 'verified members,' (Get-Item $path).Length 'bytes'
$digest = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash.ToLowerInvariant()
$line = $digest + '  ' + [IO.Path]::GetFileName($path) + [char]10
[IO.File]::WriteAllText($sumFile, $line, [Text.UTF8Encoding]::new($false))
if ([IO.File]::ReadAllText($sumFile) -cne $line) { throw 'Checksum mismatch.' }
Write-Host 'SHA-256' $digest
if ($Smoke) {
    $test = Join-Path $root ('Temp/WindowsTest-' + [guid]::NewGuid().ToString('N'))
    [IO.Compression.ZipFile]::ExtractToDirectory($path, $test)
    $log = Join-Path $test 'player.log'
    $playerArgs = @(
        '-tide-check', '-screen-fullscreen', '0', '-screen-width', '960', '-screen-height', '600',
        '-logFile', ('"' + $log + '"')
    )
    $run = Start-Process -FilePath (Join-Path $test 'Tideglass/Tideglass.exe') -ArgumentList $playerArgs `
        -WorkingDirectory (Join-Path $test 'Tideglass') -WindowStyle Hidden -PassThru
    if (!$run.WaitForExit(165000)) { throw "Check still active, PID $($run.Id)" }
    if ($run.ExitCode -ne 0) { throw "Player exited $($run.ExitCode)" }
    if (Select-String -LiteralPath $log -Pattern 'Exception:|Assertion failed|GUI Error:') { throw 'Runtime error' }
    $line = Select-String -LiteralPath $log -SimpleMatch 'Tideglass player check passed levels 48/48'
    if (!$line) { throw 'Missing 48-level completion marker' }
    Write-Host $line.Line
}
