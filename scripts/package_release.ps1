param(
  [switch]$SkipBuild
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

if (-not $SkipBuild) {
  & (Join-Path $root "build.ps1")
  if ($LASTEXITCODE -ne 0) { throw "build.ps1 failed" }
}

$guiExe = Join-Path $root "AuraRippleColor.exe"
$injectorExe = Join-Path $root "inject_ripple.exe"
foreach ($exe in @($guiExe, $injectorExe)) {
  if (-not (Test-Path -LiteralPath $exe)) { throw "Missing build output: $exe" }
}

$stageParent = Join-Path $env:TEMP ("aura-fx-package-" + [Guid]::NewGuid().ToString("N"))
$stage = Join-Path $stageParent "Aura-FX-Lab"
$outDir = Join-Path $root "site\download"
$zip = Join-Path $outDir "Aura-FX-Lab.zip"
New-Item -ItemType Directory -Path $stage -Force | Out-Null

try {
  Copy-Item -LiteralPath $guiExe -Destination $stage
  Copy-Item -LiteralPath $injectorExe -Destination $stage
  Copy-Item -LiteralPath (Join-Path $root "build.ps1") -Destination $stage
  foreach ($file in @("README.md", "README.zh-CN.md", "DISCLAIMER.md", "LICENSE")) {
    Copy-Item -LiteralPath (Join-Path $root $file) -Destination $stage
  }
  foreach ($dir in @("src", "scripts", "profiles", "docs")) {
    Copy-Item -LiteralPath (Join-Path $root $dir) -Destination $stage -Recurse
  }

  # Runtime files belong to the user's machine, never to the download package.
  foreach ($runtime in @("ripple_effect.xml", "custom_colors.txt", "inject_log.json", "inject_log.json.tmp", "ui_lang.txt")) {
    $stale = Join-Path $stage $runtime
    if (Test-Path -LiteralPath $stale) { Remove-Item -LiteralPath $stale -Force }
  }

  New-Item -ItemType Directory -Path $outDir -Force | Out-Null
  if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
  Compress-Archive -LiteralPath $stage -DestinationPath $zip -CompressionLevel Optimal

  $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
  $shaPath = "$zip.sha256"
  Set-Content -LiteralPath $shaPath -Value ("$hash  Aura-FX-Lab.zip") -Encoding ASCII

  $size = (Get-Item -LiteralPath $zip).Length
  Write-Output "Packaged: $zip"
  Write-Output "Size: $size bytes"
  Write-Output "SHA256: $hash"
}
finally {
  if (Test-Path -LiteralPath $stageParent) { Remove-Item -LiteralPath $stageParent -Recurse -Force -ErrorAction SilentlyContinue }
}
