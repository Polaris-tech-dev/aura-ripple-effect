param(
  [switch]$GuiOnly,
  [switch]$InjectorOnly
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework\v4.0.30319\csc.exe" }
if (-not (Test-Path -LiteralPath $csc)) {
  Write-Error "csc.exe from .NET Framework 4.x was not found. On Windows 10/11 it is normally located under %SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\."
  exit 1
}

if (-not $InjectorOnly) {
  & $csc /nologo /target:winexe /out:"$root\AuraRippleColor.exe" /win32icon:"$root\src\app.ico" /win32manifest:"$root\src\app.manifest" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll "$root\src\AuraRippleColor.cs" "$root\src\MainForm.cs" "$root\src\Effects.cs" "$root\src\Preview.cs" "$root\src\Presets.cs" "$root\src\ProjectGallery.cs"
  if ($LASTEXITCODE -ne 0) { Write-Error "Failed to build AuraRippleColor.exe"; exit 1 }
  Write-Host "Built AuraRippleColor.exe"
}

if (-not $GuiOnly) {
  & $csc /nologo /target:exe /out:"$root\inject_ripple.exe" /r:System.dll /r:System.Core.dll "$root\src\InjectRipple.cs"
  if ($LASTEXITCODE -ne 0) { Write-Error "Failed to build inject_ripple.exe"; exit 1 }
  Write-Host "Built inject_ripple.exe"
}

if (-not (Test-Path -LiteralPath (Join-Path $root "ripple_effect.xml")) -and (Test-Path -LiteralPath (Join-Path $root "profiles\G815LW\effect_base.xml"))) {
  Copy-Item -LiteralPath (Join-Path $root "profiles\G815LW\effect_base.xml") -Destination (Join-Path $root "ripple_effect.xml")
  Write-Host "Initialized ripple_effect.xml from the default G815LW profile (pure white)."
}
