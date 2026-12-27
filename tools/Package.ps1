# Package the prebuilt interface from a fixed list. Never copy the user's bin or x86 directory.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Add-Type -AssemblyName System.IO.Compression.FileSystem
$root = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $root 'bin\KFBExport.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Run build.cmd test first.' }
$version = [Reflection.AssemblyName]::GetAssemblyName($exe).Version.ToString(3)
$name = "KFB-Export-GUI-$version-Windows"
$out = Join-Path $root 'dist'
[void][IO.Directory]::CreateDirectory($out)
$entries = [ordered]@{
    'KFBExport.exe' = 'bin\KFBExport.exe'
    'START-HERE.txt' = 'docs\START-HERE.txt'
    'LICENSE' = 'LICENSE'
    'THIRD_PARTY.md' = 'THIRD_PARTY.md'
    'x86/README.txt' = 'docs\x86-files.txt'
}
$archivePath = Join-Path $out "$name.zip"
$temp = Join-Path $out ([Guid]::NewGuid().ToString('N') + '.tmp')
try {
    $zip = [IO.Compression.ZipFile]::Open($temp,'Create')
    try {
        foreach ($entry in $entries.GetEnumerator()) {
            $path = Join-Path $root $entry.Value
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$path,"$name/$($entry.Key)")
        }
    } finally { $zip.Dispose() }
    $read = [IO.Compression.ZipFile]::OpenRead($temp)
    try {
        if ($read.Entries.Count -ne $entries.Count) { throw 'Unexpected archive size.' }
        foreach ($key in $entries.Keys) {
            $item = $read.GetEntry("$name/$key")
            if ($null -eq $item -or $item.Length -eq 0) { throw "Missing item $key" }
        }
    } finally { $read.Dispose() }
    Move-Item -LiteralPath $temp -Destination $archivePath -Force
} finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
}
$hash = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $out 'SHA256SUMS.txt'),"$hash  $name.zip" + [Environment]::NewLine,[Text.Encoding]::ASCII)
Write-Output "Verified GUI archive and checksum in $out"
