$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$wpfDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF"

# Ensure main GalaxyBookMask.exe is freshly built first
& (Join-Path $PSScriptRoot "build.ps1")

$source = Join-Path $PSScriptRoot "Setup.cs"
$icon = Join-Path $PSScriptRoot "app.ico"
$manifest = Join-Path $PSScriptRoot "setup.manifest"
$payload = Join-Path $root "GalaxyBookMask.exe"
$outSetup = Join-Path $root "GalaxyBookMaskSetup.exe"

$args = @(
    "/nologo"
    "/codepage:65001"
    "/target:winexe"
    "/optimize+"
    "/platform:anycpu"
    "/win32icon:`"$icon`""
    "/win32manifest:`"$manifest`""
    "/resource:`"$payload`",GalaxyBookMaskSetup.GalaxyBookMask.exe"
    "/out:`"$outSetup`""
    "/r:`"$wpfDir\PresentationFramework.dll`""
    "/r:`"$wpfDir\PresentationCore.dll`""
    "/r:`"$wpfDir\WindowsBase.dll`""
    "/r:`"System.Xaml.dll`""
    "/r:`"System.Drawing.dll`""
    "`"$source`""
)

& $csc @args
if ($LASTEXITCODE -ne 0) {
    throw "Setup compilation failed with exit code $LASTEXITCODE"
}

Write-Output "Setup build succeeded: $outSetup"
