param(
    [string]$IdentityName,
    [string]$Publisher,
    [string]$PublisherDisplayName,
    [string]$Version
)

$ErrorActionPreference = 'Stop'

$scriptDir  = Split-Path -Parent $MyInvocation.MyCommand.Path
$storeDir   = Join-Path $scriptDir 'store'
$configPath = Join-Path $storeDir 'store-config.json'
$stageDir   = Join-Path $storeDir 'stage'
$assetsDir  = Join-Path $stageDir 'Assets'
$exePath    = Join-Path $scriptDir 'HardwareInfo.exe'
$iconPng    = Join-Path $scriptDir 'app-icon.png'

# Load defaults from store\store-config.json
$cfg = Get-Content $configPath -Raw -Encoding UTF8 | ConvertFrom-Json
if (-not $IdentityName)         { $IdentityName         = $cfg.identityName }
if (-not $Publisher)            { $Publisher            = $cfg.publisher }
if (-not $PublisherDisplayName) { $PublisherDisplayName = $cfg.publisherDisplayName }
if (-not $Version)              { $Version              = $cfg.version }
$DisplayName = $cfg.displayName
if (-not $DisplayName)          { $DisplayName          = 'Hardware Info' }

if ($Publisher -match 'REPLACE-WITH-YOUR-PARTNER-CENTER') {
    Write-Warning "Publisher in store\store-config.json is still the placeholder value."
    Write-Warning "Before uploading to Partner Center, replace it with your exact Publisher ID (CN=...) from Partner Center -> Product identity."
}

# 1. Rebuild hardened HardwareInfo.exe
& (Join-Path $scriptDir 'build.ps1')

# 2. Locate makeappx.exe
$searchRoots = @(
    (Join-Path $scriptDir 'tools\sdk'),
    'C:\Program Files (x86)\Windows Kits\10\bin'
)
$makeappx = $null
foreach ($root in $searchRoots) {
    if (Test-Path $root) {
        $makeappx = Get-ChildItem $root -Recurse -Filter 'makeappx.exe' -ErrorAction SilentlyContinue |
            Where-Object { $_.FullName -match '\\x64\\' } |
            Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
        if ($makeappx) { break }
    }
}
if (-not $makeappx) {
    throw "Could not find makeappx.exe."
}

# 3. Prepare Store staging directory
if (Test-Path $stageDir) { Remove-Item $stageDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $assetsDir | Out-Null

Copy-Item $exePath (Join-Path $stageDir 'HardwareInfo.exe') -Force

# 4. Generate complete Store-compliant MSIX visual assets from master app-icon.png
Add-Type -AssemblyName System.Drawing
$baseBmp = [System.Drawing.Bitmap]::FromFile($iconPng)

function Save-Asset($srcBmp, $width, $height, $destPath, [double]$scale = 0.86) {
    $bmp = New-Object System.Drawing.Bitmap($width, $height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

    $iconSize = [int]([Math]::Min($width, $height) * $scale)
    if ($iconSize -lt 1) { $iconSize = 1 }
    $x = [int](($width - $iconSize) / 2)
    $y = [int](($height - $iconSize) / 2)
    $g.DrawImage($srcBmp, $x, $y, $iconSize, $iconSize)
    $g.Dispose()

    $bmp.Save($destPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

# Standard tile & app list assets (multiple scales)
Save-Asset $baseBmp 44  44  (Join-Path $assetsDir 'Square44x44Logo.png') 0.92
Save-Asset $baseBmp 88  88  (Join-Path $assetsDir 'Square44x44Logo.scale-200.png') 0.92
Save-Asset $baseBmp 16  16  (Join-Path $assetsDir 'Square44x44Logo.targetsize-16.png') 1.0
Save-Asset $baseBmp 24  24  (Join-Path $assetsDir 'Square44x44Logo.targetsize-24.png') 1.0
Save-Asset $baseBmp 32  32  (Join-Path $assetsDir 'Square44x44Logo.targetsize-32.png') 1.0
Save-Asset $baseBmp 48  48  (Join-Path $assetsDir 'Square44x44Logo.targetsize-48.png') 1.0
Save-Asset $baseBmp 256 256 (Join-Path $assetsDir 'Square44x44Logo.targetsize-256.png') 1.0
Save-Asset $baseBmp 24  24  (Join-Path $assetsDir 'Square44x44Logo.targetsize-24_altform-unplated.png') 1.0
Save-Asset $baseBmp 48  48  (Join-Path $assetsDir 'Square44x44Logo.targetsize-48_altform-unplated.png') 1.0

Save-Asset $baseBmp 71  71  (Join-Path $assetsDir 'SmallTile.png') 0.80
Save-Asset $baseBmp 150 150 (Join-Path $assetsDir 'Square150x150Logo.png') 0.72
Save-Asset $baseBmp 300 300 (Join-Path $assetsDir 'Square150x150Logo.scale-200.png') 0.72
Save-Asset $baseBmp 310 150 (Join-Path $assetsDir 'Wide310x150Logo.png') 0.78
Save-Asset $baseBmp 310 310 (Join-Path $assetsDir 'LargeTile.png') 0.68
Save-Asset $baseBmp 50  50  (Join-Path $assetsDir 'StoreLogo.png') 0.92
Save-Asset $baseBmp 100 100 (Join-Path $assetsDir 'StoreLogo.scale-200.png') 0.92
$baseBmp.Dispose()

# 5. Write Store-compliant AppxManifest.xml
$manifestXml = @"
<?xml version="1.0" encoding="utf-8"?>
<Package
  xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10"
  xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10"
  xmlns:rescap="http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities"
  IgnorableNamespaces="uap rescap">

  <Identity
    Name="$IdentityName"
    Publisher="$Publisher"
    Version="$Version"
    ProcessorArchitecture="x64" />

  <Properties>
    <DisplayName>$DisplayName</DisplayName>
    <PublisherDisplayName>$PublisherDisplayName</PublisherDisplayName>
    <Description>Fast, lightweight, privacy-first Windows 11 hardware and system information utility.</Description>
    <Logo>Assets\StoreLogo.png</Logo>
  </Properties>

  <Dependencies>
    <TargetDeviceFamily Name="Windows.Desktop" MinVersion="10.0.19041.0" MaxVersionTested="10.0.26100.0" />
  </Dependencies>

  <Resources>
    <Resource Language="en-us" />
    <Resource Language="ka-ge" />
  </Resources>

  <Applications>
    <Application
      Id="HardwareInfo"
      Executable="HardwareInfo.exe"
      EntryPoint="Windows.FullTrustApplication">
      <uap:VisualElements
        DisplayName="Hardware Info"
        Description="Windows 11 Hardware Info — created with &lt;3 by Grouvya!"
        BackgroundColor="transparent"
        Square150x150Logo="Assets\Square150x150Logo.png"
        Square44x44Logo="Assets\Square44x44Logo.png">
        <uap:DefaultTile
          ShortName="Hardware Info"
          Square71x71Logo="Assets\SmallTile.png"
          Wide310x150Logo="Assets\Wide310x150Logo.png"
          Square310x310Logo="Assets\LargeTile.png">
          <uap:ShowNameOnTiles>
            <uap:ShowOn Tile="square150x150Logo" />
            <uap:ShowOn Tile="wide310x150Logo" />
            <uap:ShowOn Tile="square310x310Logo" />
          </uap:ShowNameOnTiles>
        </uap:DefaultTile>
      </uap:VisualElements>
    </Application>
  </Applications>

  <Capabilities>
    <rescap:Capability Name="runFullTrust" />
  </Capabilities>
</Package>
"@

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText((Join-Path $stageDir 'AppxManifest.xml'), $manifestXml, $utf8NoBom)

# 6. Pack unsigned Store MSIX (Microsoft Store signs packages during certification)
$outMsix = Join-Path $storeDir ("HardwareInfo_Store_" + $Version + "_x64.msix")
if (Test-Path $outMsix) { Remove-Item $outMsix -Force }

Write-Host "Packing Microsoft Store MSIX..." -ForegroundColor Cyan
& $makeappx pack /d $stageDir /p $outMsix /o
if ($LASTEXITCODE -ne 0) {
    throw "makeappx failed with exit code $LASTEXITCODE"
}

Write-Host "Store MSIX ready: $outMsix" -ForegroundColor Green
Write-Host "Note: Microsoft Store automatically signs uploaded packages during certification." -ForegroundColor DarkGray
