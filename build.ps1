$ErrorActionPreference = 'Stop'

$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$compiler = Join-Path $framework 'csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'Windows .NET Framework C# derleyicisi bulunamadı.'
}

$output = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $output | Out-Null
$exe = Join-Path $output 'dosoli.exe'
$trayIcon = Join-Path $PSScriptRoot 'assets\dosoli-tray.ico'
$logo = Join-Path $PSScriptRoot 'assets\dosoli-logo.png'
$manifest = Join-Path $PSScriptRoot 'src\dosoli.manifest'
$sources = Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' -File |
    ForEach-Object FullName

& $compiler /nologo /target:winexe /platform:anycpu /optimize+ /warnaserror+ /codepage:65001 `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.Linq.dll /r:Microsoft.CSharp.dll `
    "/win32manifest:$manifest" "/win32icon:$trayIcon" "/resource:$trayIcon,Dosoli.TrayIcon" `
    "/resource:$logo,Dosoli.Logo" "/out:$exe" $sources
if ($LASTEXITCODE -ne 0) { throw 'Dosoli derlenemedi.' }
Write-Output $exe
