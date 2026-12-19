$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

$source = Join-Path $PSScriptRoot "Program.cs"
$icon = Join-Path $PSScriptRoot "app.ico"
$manifest = Join-Path $PSScriptRoot "app.manifest"
$outExe = Join-Path $root "GalaxyBookMask.exe"

if (-not (Test-Path $icon)) {
    & (Join-Path $PSScriptRoot "make_icon.ps1")
}

$args = @(
    "/nologo"
    "/codepage:65001"
    "/target:winexe"
    "/optimize+"
    "/platform:anycpu"
    "/win32icon:`"$icon`""
    "/win32manifest:`"$manifest`""
    "/out:`"$outExe`""
    "/r:`"$wpfDir\PresentationFramework.dll`""
    "/r:`"$wpfDir\PresentationCore.dll`""
    "/r:`"$wpfDir\WindowsBase.dll`""
    "/r:`"System.Xaml.dll`""
    "/r:`"System.Management.dll`""
    "/r:`"System.Drawing.dll`""
    "`"$source`""
)

& $csc @args
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Output "Build succeeded: $outExe"
