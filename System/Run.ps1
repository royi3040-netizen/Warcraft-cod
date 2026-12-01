$ErrorActionPreference = 'Stop'
try {
    Add-Type -AssemblyName System.Windows.Forms, System.Drawing
    $sources = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'source') -Filter '*.cs' | ForEach-Object { $_.FullName })
    Add-Type -Path $sources -ReferencedAssemblies 'System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Xml.dll'
    [PrsfAutoType.Program]::Run($PSScriptRoot)
} catch {
    Write-Host $_ -ForegroundColor Red
    [void](Read-Host 'Press Enter to close')
    exit 1
}
