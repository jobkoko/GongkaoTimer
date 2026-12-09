$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$buildDir = Join-Path $root "build"
New-Item -ItemType Directory -Force -Path $buildDir | Out-Null

$netDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $netDir "csc.exe"
$wpfDir = Join-Path $netDir "WPF"

if (!(Test-Path $csc)) {
    throw "Cannot find .NET Framework 4.x csc.exe at $csc"
}

Write-Host "[1/2] Generating GongkaoTimer.ico ..." -ForegroundColor Cyan
$iconGenExe = Join-Path $buildDir "MakeIcon.exe"
$icoPath = Join-Path $buildDir "GongkaoTimer.ico"
& $csc /nologo /optimize+ /target:exe `
    /out:$iconGenExe `
    /reference:System.Drawing.dll `
    (Join-Path $root "scripts\MakeIcon.cs")
if ($LASTEXITCODE -ne 0) { throw "Failed to compile MakeIcon.cs" }

& $iconGenExe $icoPath
if ($LASTEXITCODE -ne 0) { throw "Failed to generate icon" }
Remove-Item -Force $iconGenExe -ErrorAction SilentlyContinue

Write-Host "[2/2] Compiling 公考计时器.exe ..." -ForegroundColor Cyan
$outExe = Join-Path $buildDir "公考计时器.exe"
$sources = Get-ChildItem -Path (Join-Path $root "src") -Recurse -Filter "*.cs" | ForEach-Object { $_.FullName }

$argsList = @(
    "/nologo",
    "/utf8output",
    "/optimize+",
    "/target:winexe",
    "/platform:anycpu",
    "/out:$outExe",
    "/win32icon:$icoPath",
    "/win32manifest:$(Join-Path $root 'app.manifest')",
    "/reference:System.dll",
    "/reference:System.Core.dll",
    "/reference:System.Drawing.dll",
    "/reference:System.Runtime.Serialization.dll",
    "/reference:System.Xaml.dll",
    "/reference:$(Join-Path $wpfDir 'WindowsBase.dll')",
    "/reference:$(Join-Path $wpfDir 'PresentationCore.dll')",
    "/reference:$(Join-Path $wpfDir 'PresentationFramework.dll')"
) + $sources

& $csc @argsList
if ($LASTEXITCODE -ne 0) { throw "Compilation failed!" }

$info = Get-Item $outExe
Write-Host ""
Write-Host "Build succeeded!" -ForegroundColor Green
Write-Host "Output: $($info.FullName) ($([Math]::Round($info.Length / 1KB, 1)) KB)" -ForegroundColor Green
