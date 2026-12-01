# Warcraft-cod: offline Windows portable EXE build for PrsfCompilation.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$manifest = Get-Content -LiteralPath (Join-Path $root '.prsfcompilation.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$version = [string]$manifest.version
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid project version.' }
$assemblyVersion = $version + '.0'
$output = $env:PRSFCOMPILATION_BUILD_OUTPUT
if ([string]::IsNullOrWhiteSpace($output)) {
    $output = Join-Path $root 'dist\Warcraft-cod-Windows.zip'
}
$output = [IO.Path]::GetFullPath($output)
if ([IO.Path]::GetExtension($output) -ne '.zip') { throw 'Expected a ZIP output path.' }
$outputParent = [IO.Path]::GetDirectoryName($output)
[void][IO.Directory]::CreateDirectory($outputParent)
$work = $env:PRSFCOMPILATION_BUILD_WORK_DIR
if ([string]::IsNullOrWhiteSpace($work)) { $work = [IO.Path]::GetTempPath() }
[void][IO.Directory]::CreateDirectory($work)
$stage = Join-Path $work ('warcraft-build-' + [Guid]::NewGuid().ToString('N'))
$tempZip = Join-Path $outputParent ('.warcraft-' + [Guid]::NewGuid().ToString('N') + '.zip')
$framework = @(
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319')
    (Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319')
) | Where-Object { Test-Path -LiteralPath (Join-Path $_ 'csc.exe') -PathType Leaf } | Select-Object -First 1
if (-not $framework) { throw 'Microsoft .NET Framework 4.x C# compiler not found. Enable or repair .NET Framework 4.x in Windows.' }
$csc = Join-Path $framework 'csc.exe'
$sourceFolder = Join-Path $root 'System\source'
$sources = @(Get-ChildItem -LiteralPath $sourceFolder -Filter '*.cs' -File | Sort-Object Name | ForEach-Object { $_.FullName })
if ($sources.Count -eq 0) { throw 'No application C# sources found.' }
$iconNames = @('build','combat','food','general','gold','human','lose','magic','map','message','mission','music','nightelf','oil','orc','research','time','undead','upgrade','win','wood')
$required = @('System/data/defaults.tsv','README-HE.txt','UPDATE-HE.txt') + @($iconNames | ForEach-Object { 'System/data/icons/' + $_ + '.png' })
foreach ($relative in $required) {
    if (-not (Test-Path -LiteralPath (Join-Path $root $relative) -PathType Leaf)) { throw "Required file missing: $relative" }
}
try {
    $package = Join-Path $stage 'package'
    [void][IO.Directory]::CreateDirectory($package)
    $assemblyInfo = Join-Path $stage 'AssemblyInfo.cs'
    @"
using System.Reflection;
[assembly: AssemblyTitle("Warcraft-cod")]
[assembly: AssemblyProduct("Warcraft-cod")]
[assembly: AssemblyDescription("PrsfAutoType - Warcraft Edition")]
[assembly: AssemblyVersion("$assemblyVersion")]
[assembly: AssemblyFileVersion("$assemblyVersion")]
[assembly: AssemblyInformationalVersion("$version")]
"@ | Set-Content -LiteralPath $assemblyInfo -Encoding UTF8
    $exe = Join-Path $package 'Warcraft-cod.exe'
    $entry = Join-Path $PSScriptRoot 'WindowsEntryPoint.cs'
    $refs = @('System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Xml.dll')
    $compilerArgs = @('/nologo','/target:winexe','/platform:anycpu','/optimize+','/codepage:65001','/main:PrsfAutoType.WindowsEntryPoint',('/out:' + $exe))
    $compilerArgs += @($refs | ForEach-Object { '/reference:' + (Join-Path $framework $_) })
    $compilerArgs += $sources
    $compilerArgs += @($entry,$assemblyInfo)
    Write-Host "Building Warcraft-cod $version with .NET Framework C# compiler..."
    & $csc @compilerArgs
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw "C# compilation failed (exit $LASTEXITCODE)." }
    Write-Host 'Copying runtime data and documentation...'
    foreach ($relative in $required) {
        $destination = Join-Path $package $relative
        [void][IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($destination))
        Copy-Item -LiteralPath (Join-Path $root $relative) -Destination $destination
    }
    Set-Content -LiteralPath (Join-Path $package 'VERSION.txt') -Value $version -Encoding ASCII
    # Only explicitly selected files are packaged. User settings and logs stay local.
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($package, $tempZip, [IO.Compression.CompressionLevel]::Optimal, $false)
    $archive = [IO.Compression.ZipFile]::OpenRead($tempZip)
    try {
        $names = @($archive.Entries | ForEach-Object { $_.FullName.Replace('\','/') })
        foreach ($relative in (@('Warcraft-cod.exe','VERSION.txt') + $required)) {
            if ($names -notcontains $relative) { throw "ZIP missing file: $relative" }
        }
        if ($names.Count -ne ($required.Count + 2)) { throw 'Unexpected files in portable archive.' }
    } finally { $archive.Dispose() }
    if ([IO.File]::Exists($output)) { [IO.File]::Replace($tempZip,$output,$null) }
    else { [IO.File]::Move($tempZip,$output) }
    Write-Host "Build output: $output"
} finally {
    if ([IO.File]::Exists($tempZip)) { [IO.File]::Delete($tempZip) }
    if ([IO.Directory]::Exists($stage)) { [IO.Directory]::Delete($stage,$true) }
}
