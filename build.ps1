$ErrorActionPreference = 'Stop'

$scriptDir    = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc          = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$refBase      = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$outExe       = Join-Path $scriptDir 'HardwareInfo.exe'
$iconFile     = Join-Path $scriptDir 'app.ico'
$manifestFile = Join-Path $scriptDir 'app.manifest'

if (-not (Test-Path $csc)) {
    throw "C# compiler not found at $csc"
}

$argsList = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    '/highentropyva+',
    '/debug-',
    '/codepage:65001',
    "/out:$outExe",
    "/reference:$refBase\WPF\PresentationCore.dll",
    "/reference:$refBase\WPF\PresentationFramework.dll",
    "/reference:$refBase\WPF\WindowsBase.dll",
    "/reference:$refBase\System.Xaml.dll",
    "/reference:$refBase\System.Management.dll",
    "/reference:$refBase\System.Drawing.dll",
    "/reference:$refBase\System.Windows.Forms.dll",
    "/reference:$refBase\System.Core.dll"
)

if (Test-Path $iconFile) {
    $argsList += "/win32icon:$iconFile"
}
if (Test-Path $manifestFile) {
    $argsList += "/win32manifest:$manifestFile"
}

$argsList += @(
    (Join-Path $scriptDir 'AppSettings.cs'),
    (Join-Path $scriptDir 'Localization.cs'),
    (Join-Path $scriptDir 'HardwareModels.cs'),
    (Join-Path $scriptDir 'LiveTelemetrySampler.cs'),
    (Join-Path $scriptDir 'QuickBenchmark.cs'),
    (Join-Path $scriptDir 'HardwareCollector.cs'),
    (Join-Path $scriptDir 'ReportExporter.cs'),
    (Join-Path $scriptDir 'SpecCardExporter.cs'),
    (Join-Path $scriptDir 'CompactHudWindow.cs'),
    (Join-Path $scriptDir 'MainWindow.cs'),
    (Join-Path $scriptDir 'Program.cs')
)

Write-Host "Compiling HardwareInfo.exe (hardened x64 + High-Entropy ASLR + asInvoker)..." -ForegroundColor Cyan
& $csc @argsList

if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}

Write-Host "Build succeeded: $outExe" -ForegroundColor Green
