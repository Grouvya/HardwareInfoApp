$ErrorActionPreference = 'Stop'

$scriptDir  = Split-Path -Parent $MyInvocation.MyCommand.Path
$msixDir    = Join-Path $scriptDir 'msix'
$stageDir   = Join-Path $msixDir 'stage'
$assetsDir  = Join-Path $stageDir 'Assets'
$outMsix    = Join-Path $scriptDir 'HardwareInfo_1.0.0.0_x64.msix'
$certCer    = Join-Path $scriptDir 'Grouvya_HardwareInfo.cer'
$legacyPfx  = Join-Path $scriptDir 'Grouvya_HardwareInfo.pfx'
$exePath    = Join-Path $scriptDir 'HardwareInfo.exe'
$iconPng    = Join-Path $scriptDir 'app-icon.png'

# Ensure no private key (.pfx) is left on disk
if (Test-Path $legacyPfx) {
    Remove-Item $legacyPfx -Force
}

# 1. Always rebuild HardwareInfo.exe cleanly before packaging
& (Join-Path $scriptDir 'build.ps1')

# 2. Locate makeappx.exe and signtool.exe (local SDK tools or installed Windows Kits)
$searchRoots = @(
    (Join-Path $scriptDir 'tools\sdk'),
    'C:\Program Files (x86)\Windows Kits\10\bin'
)
$makeappx = $null
$signtool = $null
foreach ($root in $searchRoots) {
    if (Test-Path $root) {
        if (-not $makeappx) {
            $makeappx = Get-ChildItem $root -Recurse -Filter 'makeappx.exe' -ErrorAction SilentlyContinue |
                Where-Object { $_.FullName -match '\\x64\\' } |
                Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
        }
        if (-not $signtool) {
            $signtool = Get-ChildItem $root -Recurse -Filter 'signtool.exe' -ErrorAction SilentlyContinue |
                Where-Object { $_.FullName -match '\\x64\\' } |
                Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
        }
    }
}
if (-not $makeappx -or -not $signtool) {
    throw "Could not find makeappx.exe and signtool.exe. Ensure Windows SDK BuildTools are in tools\sdk."
}

# 3. Create or reuse self-signed code-signing certificate in Windows CurrentUser store (no PFX/password on disk)
$cert = Get-ChildItem Cert:\CurrentUser\My |
    Where-Object { $_.Subject -eq 'CN=Grouvya' -and $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date) } |
    Sort-Object NotAfter -Descending | Select-Object -First 1

if (-not $cert) {
    Write-Host "Creating self-signed code signing certificate (CN=Grouvya) in CurrentUser\My..." -ForegroundColor Cyan
    $cert = New-SelfSignedCertificate `
        -Type Custom `
        -Subject 'CN=Grouvya' `
        -KeyUsage DigitalSignature `
        -FriendlyName 'Grouvya Hardware Info Code Signing' `
        -CertStoreLocation 'Cert:\CurrentUser\My' `
        -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}') `
        -NotAfter (Get-Date).AddYears(5)
}

# Export public certificate (.cer) only — never export private key to disk
Export-Certificate -Cert $cert -FilePath $certCer | Out-Null

# 4. Sign HardwareInfo.exe directly from CurrentUser store
Write-Host "Signing HardwareInfo.exe..." -ForegroundColor Cyan
& $signtool sign /fd SHA256 /s My /sha1 $cert.Thumbprint $exePath
if ($LASTEXITCODE -ne 0) {
    throw "signtool failed on HardwareInfo.exe with exit code $LASTEXITCODE"
}

# 5. Prepare staging folder
if (Test-Path $stageDir) { Remove-Item $stageDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $assetsDir | Out-Null

Copy-Item $exePath (Join-Path $stageDir 'HardwareInfo.exe') -Force
Copy-Item (Join-Path $msixDir 'AppxManifest.xml') (Join-Path $stageDir 'AppxManifest.xml') -Force

# 6. Generate MSIX PNG visual assets from master app-icon.png
Add-Type -AssemblyName System.Drawing
$baseBmp = [System.Drawing.Bitmap]::FromFile($iconPng)

function Save-PngAsset($srcBmp, $width, $height, $destPath) {
    $bmp = New-Object System.Drawing.Bitmap($width, $height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::Transparent)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
    $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality

    $iconSize = [Math]::Min($width, $height)
    $x = [int](($width - $iconSize) / 2)
    $y = [int](($height - $iconSize) / 2)
    $g.DrawImage($srcBmp, $x, $y, $iconSize, $iconSize)
    $g.Dispose()

    $bmp.Save($destPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

Save-PngAsset $baseBmp 44  44  (Join-Path $assetsDir 'Square44x44Logo.png')
Save-PngAsset $baseBmp 150 150 (Join-Path $assetsDir 'Square150x150Logo.png')
Save-PngAsset $baseBmp 50  50  (Join-Path $assetsDir 'StoreLogo.png')
Save-PngAsset $baseBmp 310 150 (Join-Path $assetsDir 'Wide310x150Logo.png')
$baseBmp.Dispose()

# 7. Pack MSIX
if (Test-Path $outMsix) { Remove-Item $outMsix -Force }
Write-Host "Packing MSIX..." -ForegroundColor Cyan
& $makeappx pack /d $stageDir /p $outMsix /o
if ($LASTEXITCODE -ne 0) {
    throw "makeappx failed with exit code $LASTEXITCODE"
}

# 8. Sign MSIX directly from CurrentUser store (no PFX or hardcoded password)
Write-Host "Signing MSIX package..." -ForegroundColor Cyan
& $signtool sign /fd SHA256 /s My /sha1 $cert.Thumbprint $outMsix
if ($LASTEXITCODE -ne 0) {
    throw "signtool failed on MSIX with exit code $LASTEXITCODE"
}

Write-Host "Hardened & Signed EXE:  $exePath" -ForegroundColor Green
Write-Host "Hardened & Signed MSIX: $outMsix" -ForegroundColor Green
Write-Host "Public Certificate:     $certCer (no private key on disk)" -ForegroundColor Green
Write-Host "Cert Thumbprint:        $($cert.Thumbprint)" -ForegroundColor Yellow
