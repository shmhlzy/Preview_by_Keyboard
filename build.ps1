param([switch]$Tests, [string]$OutputDirectory)
$ErrorActionPreference = 'Stop'

$preview = Join-Path $PSScriptRoot 'shared-preview'
$framework = Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$obj = Join-Path $PSScriptRoot 'obj'
$destination = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { Join-Path $PSScriptRoot 'release' }

$null = New-Item -ItemType Directory -Force -Path $destination,$obj
$icon = Join-Path $obj 'KeyboardPeek.ico'
& (Join-Path $PSScriptRoot 'make-icon.ps1') -Path $icon

$sdkRoots = @()
if ($env:WindowsSdkDir) { $sdkRoots += $env:WindowsSdkDir }
if (${env:ProgramFiles(x86)}) { $sdkRoots += (Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10') }
$windowsMetadata = foreach ($sdk in ($sdkRoots | Select-Object -Unique)) {
    $versions = Get-ChildItem -LiteralPath (Join-Path $sdk 'UnionMetadata') -Directory -ErrorAction SilentlyContinue |
        Where-Object Name -Match '^\d+\.\d+\.\d+\.\d+$' | Sort-Object { [version]$_.Name } -Descending
    foreach ($version in $versions) {
        $file = Join-Path $version.FullName 'Windows.winmd'
        if (Test-Path -LiteralPath $file -PathType Leaf) { $file; break }
    }
}
$windowsMetadata = $windowsMetadata | Select-Object -First 1
if (!$windowsMetadata) { throw 'Windows SDK UnionMetadata/Windows.winmd is required.' }

$sources = @((Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs').FullName)
$sources += @((Get-ChildItem -LiteralPath (Join-Path $preview 'src') -Filter '*.cs' -File).FullName)
$symbols = 'KEYBOARD_PEEK'

$compilerArgs = @('/nologo','/codepage:65001','/platform:x64',"/define:$symbols",'/optimize+','/warn:4','/warnaserror+',
    ('/win32manifest:' + (Join-Path $PSScriptRoot 'src\app.manifest')), ('/r:' + $windowsMetadata), "/win32icon:$icon")
foreach ($assembly in @('System.Windows.Forms','System.Drawing','System.Core','System.Xml','Microsoft.CSharp',
    'System.IO.Compression','System.Xaml','System.Runtime','System.Runtime.WindowsRuntime','System.Data')) {
    $compilerArgs += "/r:$assembly.dll"
}
foreach ($assembly in @('WindowsBase','PresentationCore','PresentationFramework','UIAutomationClient','UIAutomationTypes')) {
    $compilerArgs += ('/r:' + (Join-Path $framework "WPF\$assembly.dll"))
}
$cadRuntime = @(& (Join-Path $PSScriptRoot 'restore-cad-runtime.ps1') -ObjectDirectory $obj)
$compilerArgs += @($cadRuntime | ForEach-Object { '/r:' + $_ })

$app = Join-Path $destination 'KeyboardPeek.exe'
& $compiler @compilerArgs '/target:winexe' '/main:KeyboardPeek.Program' "/out:$app" @sources
if ($LASTEXITCODE -ne 0) { throw 'KeyboardPeek build failed.' }
Copy-Item -LiteralPath $cadRuntime -Destination $destination -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'CAD-DEPENDENCIES.txt') -Destination $destination -Force
if ($Tests) {
    $checksFolder = $obj
    $null = New-Item -ItemType Directory -Force -Path $checksFolder
    $checks = Join-Path $checksFolder 'KeyboardPeek.Checks.exe'
    $checkSources = @((Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'tests') -Filter '*.cs').FullName)
    $checkSources += @((Get-ChildItem -LiteralPath (Join-Path $preview 'tests') -Filter '*.cs' -File).FullName)
    
    & $compiler @compilerArgs '/target:exe' '/main:KeyboardPeek.Checks' "/out:$checks" @sources @checkSources
    if ($LASTEXITCODE -ne 0) { throw 'KeyboardPeek checks could not be compiled.' }
    Copy-Item -LiteralPath $cadRuntime -Destination $checksFolder -Force
    & $checks --sync-preview
    if ($LASTEXITCODE) { throw "Preview sync checks failed." }
    & $checks
    if ($LASTEXITCODE -ne 0) { throw 'KeyboardPeek checks failed.' }
    & $checks --pdf-worker $app
    if ($LASTEXITCODE -ne 0) { throw 'KeyboardPeek packaged PDF worker check failed.' }
    & $checks --dwg-worker $app
    if ($LASTEXITCODE -ne 0) { throw 'KeyboardPeek packaged DWG worker check failed.' }
}
Write-Output $app
