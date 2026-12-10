param([switch]$Tests, [string]$SevenZipDirectory)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$workspace = Split-Path -Parent $PSScriptRoot
$dependency = 'TrackpadForceClick-2.3.0-Windows-x64-Portable'
$dependencyZip = Join-Path $workspace "TrackpadForceClick\release\$dependency.zip"
if (!$SevenZipDirectory -and (Test-Path -LiteralPath (Join-Path $PSScriptRoot 'tools\7-Zip\7z.exe') -PathType Leaf)) {
    $SevenZipDirectory = Join-Path $PSScriptRoot 'tools\7-Zip'
}
if (!$SevenZipDirectory -and !(Test-Path -LiteralPath $dependencyZip -PathType Leaf)) {
    throw 'Provide the 7-Zip 26.06 files in tools\7-Zip or specify -SevenZipDirectory.'
}

$stage = Join-Path $PSScriptRoot ('obj\portable-' + [guid]::NewGuid().ToString('N'))
$release = Join-Path $PSScriptRoot 'release'
$tools = Join-Path $stage 'tools\7-Zip'
$null = New-Item -ItemType Directory -Force -Path $tools,$release
$files = @('7z.exe', '7z.dll', 'License.txt', 'LGPL-2.1.txt', '7z2606-src.7z')
if ($SevenZipDirectory) {
    foreach ($file in $files) {
        $inputFile = Get-Item -LiteralPath (Join-Path $SevenZipDirectory $file)
        if ($inputFile.PSIsContainer -or $inputFile.Length -eq 0) { throw "Invalid 7-Zip file: $file" }
        Copy-Item -LiteralPath $inputFile.FullName -Destination $tools
    }
} else {
    $archive = [IO.Compression.ZipFile]::OpenRead($dependencyZip)
    try {
        foreach ($file in $files) {
            $entry = $archive.GetEntry("tools/7-Zip/$file")
            if (!$entry -or $entry.Length -eq 0) { throw "Missing dependency package entry: $file" }
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $tools $file))
        }
    } finally { $archive.Dispose() }
}

& (Join-Path $PSScriptRoot 'build.ps1') -OutputDirectory $stage -Tests:$Tests | Out-Host
foreach ($file in @('README.md', 'LICENSE', 'THIRD-PARTY-NOTICES.txt')) {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination $stage
}
$version = [version](Get-Item -LiteralPath (Join-Path $stage 'KeyboardPeek.exe')).VersionInfo.FileVersion
$output = Join-Path $release "KeyboardPeek-$($version.ToString(3))-Windows-x64-Portable.zip"
Compress-Archive -LiteralPath (Get-ChildItem -LiteralPath $stage).FullName -DestinationPath $output -Force
Write-Output $output
