param(
  [string]$Candidate = "",
  [string]$Target = "",
  [string]$Log = "",
  [int]$TimeoutSeconds = 45
)
$ErrorActionPreference = "Stop"
$scriptDir = $PSScriptRoot
$root = Split-Path -Parent $scriptDir

if (-not $Candidate) { $Candidate = Join-Path $root "ripple_effect.xml" }
$template = Join-Path $root "profiles\G815LW\effect_base.xml"
if (-not (Test-Path -LiteralPath $Candidate)) {
  if (Test-Path -LiteralPath $template) {
    Copy-Item -LiteralPath $template -Destination $Candidate -Force
    Write-Output "ripple_effect.xml was missing; copied the default template (pure white)."
  } else {
    Write-Output "ERROR: ripple_effect.xml not found: $Candidate"
    exit 3
  }
}

$script:auraPfn = 'B9ECED6F.AURACreator_qmba6cd70vzyy'
function Get-AuraLocalState {
  try {
    $pkg = Get-AppxPackage -Name 'B9ECED6F.AURACreator' -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($pkg -and $pkg.PackageFamilyName) {
      $script:auraPfn = $pkg.PackageFamilyName
      return (Join-Path $env:LOCALAPPDATA ("Packages\" + $pkg.PackageFamilyName + "\LocalState"))
    }
  } catch { }
  try {
    $dir = Get-ChildItem (Join-Path $env:LOCALAPPDATA "Packages") -Directory -Filter "B9ECED6F.AURACreator_*" -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($dir) {
      $script:auraPfn = $dir.Name
      return (Join-Path $dir.FullName "LocalState")
    }
  } catch { }
  return $null
}
# Resolve the package family name early so launching Aura Creator does not depend on a hard-coded PFN.
$null = Get-AuraLocalState

if (-not $Target) {
  $localState = Get-AuraLocalState
  if (-not $localState -or -not (Test-Path -LiteralPath (Join-Path $localState "UserScripts"))) {
    Write-Output "ERROR: Aura Creator (package B9ECED6F.AURACreator) was not found. Please install Aura Creator 4.7.x first."
    exit 3
  }
  $Target = Join-Path $localState "UserScripts\ripple_probe.xml"
  if (-not (Test-Path -LiteralPath (Join-Path $localState "UserFiles\ripple_probe.xml"))) {
    Write-Output "WARN: project 'ripple_probe' was not found in Aura Creator's UserFiles. See README (profiles/G815LW/ripple_probe.project.xml)."
  }
}
if (-not $Log) { $Log = Join-Path $root "inject_log.json" }

# Locate (or build) the C# injector. Only Windows PowerShell 5.1 + .NET Framework 4.x are required.
$injector = Join-Path $root "inject_ripple.exe"
if (-not (Test-Path -LiteralPath $injector)) {
  $injectorSrc = Join-Path $root "src\InjectRipple.cs"
  $csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v4.0.30319\csc.exe"
  if (-not (Test-Path -LiteralPath $csc)) { $csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework\v4.0.30319\csc.exe" }
  if ((Test-Path -LiteralPath $csc) -and (Test-Path -LiteralPath $injectorSrc)) {
    Write-Output "inject_ripple.exe not found, building it..."
    & $csc /nologo /target:exe /out:"$injector" /r:System.dll /r:System.Core.dll "$injectorSrc" | Out-Null
  }
  if (-not (Test-Path -LiteralPath $injector)) {
    Write-Output "ERROR: inject_ripple.exe is missing. Run build.ps1 first."
    exit 3
  }
}

Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type @"
using System;
using System.Runtime.InteropServices;
public static class AuraWin {
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  public static bool NeedsRestore(IntPtr h) {
    if (h == IntPtr.Zero) return false;
    return IsIconic(h) || !IsWindowVisible(h);
  }
  public static void Restore(IntPtr h) {
    if (h == IntPtr.Zero) return;
    ShowWindow(h, 9); // SW_RESTORE
    SetForegroundWindow(h);
  }
  public static void Minimize(IntPtr h) { if (h != IntPtr.Zero) ShowWindow(h, 6); }
}
"@
$rootEl = [System.Windows.Automation.AutomationElement]::RootElement
$winCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, 'Aura Creator')
function Get-AuraWindow {
  $w = $rootEl.FindFirst([System.Windows.Automation.TreeScope]::Children, $winCond)
  if ($w) { return $w }
  # Fallback for localized window titles: any top-level "Aura*" window that contains FileListComboBox.
  try {
    $all = $rootEl.FindAll([System.Windows.Automation.TreeScope]::Children, [System.Windows.Automation.Condition]::TrueCondition)
    $comboCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'FileListComboBox')
    for ($i = 0; $i -lt $all.Count; $i++) {
      $c = $all.Item($i)
      try {
        if ($c.Current.Name -match 'Aura') {
          $hit = $c.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $comboCond)
          if ($hit) { return $c }
        }
      } catch { }
    }
  } catch { }
  return $null
}
function Get-WinHwnd($w) {
  if (-not $w) { return [IntPtr]::Zero }
  try { return [IntPtr]$w.Current.NativeWindowHandle } catch { return [IntPtr]::Zero }
}
function Get-ById($id) {
  if (-not $win) { return $null }
  $c = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
  return $win.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $c)
}
function Get-SelectedProject {
  $combo = Get-ById "FileListComboBox"
  if (-not $combo) { return $null }
  try {
    $sp = $combo.GetCurrentPattern([System.Windows.Automation.SelectionPattern]::Pattern)
    $sel = $sp.Current.GetSelection()
    if ($sel -and $sel.Count -gt 0) { return $sel.Item(0).Current.Name }
  } catch { }
  return $null
}
function Wait-SaveEnabled([int]$ms) {
  $deadline = (Get-Date).AddMilliseconds($ms)
  while ((Get-Date) -lt $deadline) {
    $b = Get-ById "SaveAndApplyButton"
    if ($b -and $b.Current.IsEnabled) { return $b }
    Start-Sleep -Milliseconds 150
  }
  return (Get-ById "SaveAndApplyButton")
}
function ReMinimize-IfNeeded([IntPtr]$h, [bool]$wasMin) {
  if ($wasMin -and $h -ne [IntPtr]::Zero) { [AuraWin]::Minimize($h) }
}

$win = Get-AuraWindow
if (-not $win) {
  # Aura Creator is not running: launch it through the Apps folder.
  Write-Output "Aura Creator is not running, starting it..."
  try { Start-Process "explorer.exe" -ArgumentList ("shell:AppsFolder\" + $script:auraPfn + "!App") | Out-Null } catch { }
  $deadline = (Get-Date).AddSeconds(60)
  while ((Get-Date) -lt $deadline) {
    Start-Sleep -Milliseconds 250
    $win = Get-AuraWindow
    if ($win) { break }
  }
}
if (-not $win) {
  Write-Output "ERROR: Aura Creator failed to start or timed out."
  exit 2
}

# If Aura Creator is minimized/hidden or its UI is not ready yet, restore it and wait for the real UI.
$wasMinimized = $false
$aHwnd = Get-WinHwnd $win
if ($aHwnd -ne [IntPtr]::Zero -and [AuraWin]::IsIconic($aHwnd)) { $wasMinimized = $true }
if ($aHwnd -ne [IntPtr]::Zero -and [AuraWin]::NeedsRestore($aHwnd)) {
  [AuraWin]::Restore($aHwnd)
  Start-Sleep -Milliseconds 500
}
$uiReady = $false
$deadline = (Get-Date).AddSeconds(60)
while ((Get-Date) -lt $deadline) {
  $win = Get-AuraWindow
  if ($win) {
    $aHwnd = Get-WinHwnd $win
    if ($aHwnd -ne [IntPtr]::Zero -and [AuraWin]::NeedsRestore($aHwnd)) {
      if ([AuraWin]::IsIconic($aHwnd)) { $wasMinimized = $true }
      [AuraWin]::Restore($aHwnd)
      Start-Sleep -Milliseconds 600
    }
    $combo = Get-ById "FileListComboBox"
    if ($combo -and $combo.Current.IsEnabled) {
      $uiReady = $true
      break
    }
  }
  Start-Sleep -Milliseconds 300
}
if (-not $uiReady) {
  Write-Output "ERROR: Aura Creator UI did not finish loading. Open Aura Creator manually and try again."
  ReMinimize-IfNeeded (Get-WinHwnd (Get-AuraWindow)) $wasMinimized
  exit 5
}
Start-Sleep -Milliseconds 400

$selected = Get-SelectedProject
Write-Output "Selected project: $selected"
$save = $null
if ($selected -eq 'ripple_probe') {
  $save = Wait-SaveEnabled 1200
}
if ($selected -ne 'ripple_probe' -or -not $save -or -not $save.Current.IsEnabled) {
  # Never click Save for love/other projects: switch to ripple_probe first.
  if ($selected -eq 'love') {
    Write-Output "Project 'love' is selected; switching to 'ripple_probe' (love will not be saved or modified)..."
  }
  for ($attempt = 1; $attempt -le 4; $attempt++) {
    $combo = Get-ById "FileListComboBox"
    if (-not $combo) { Start-Sleep -Milliseconds 500; continue }
    try {
      $ep = $combo.GetCurrentPattern([System.Windows.Automation.ExpandCollapsePattern]::Pattern)
      try { $ep.Expand() } catch { }
      Start-Sleep -Milliseconds 700
      $all = $win.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
      $projItem = $null
      for ($i = 0; $i -lt $all.Count; $i++) {
        $e = $all.Item($i)
        if ($e.Current.ControlType.ProgrammaticName -eq 'ControlType.ListItem' -and $e.Current.Name -eq 'ripple_probe' -and -not $e.Current.IsOffscreen) { $projItem = $e; break }
      }
      if ($projItem) {
        try { $sip = $projItem.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern); $sip.Select() }
        catch { $ip = $projItem.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern); $ip.Invoke() }
        Write-Output "Selected project 'ripple_probe', waiting for it to load..."
        break
      } else {
        try { $ep.Collapse() } catch { }
        Write-Output "WARN: project 'ripple_probe' not found in the project dropdown yet (attempt $attempt)"
        Start-Sleep -Milliseconds 500
      }
    } catch {
      Write-Output "WARN: selecting 'ripple_probe' failed (attempt $attempt): $($_.Exception.Message)"
      Start-Sleep -Milliseconds 400
    }
  }
  # Wait until ripple_probe is selected and "Save and Apply" is enabled.
  $deadline = (Get-Date).AddSeconds(25)
  while ((Get-Date) -lt $deadline) {
    $selNow = Get-SelectedProject
    $b = Get-ById "SaveAndApplyButton"
    if ($selNow -eq 'ripple_probe' -and $b -and $b.Current.IsEnabled) { $save = $b; break }
    Start-Sleep -Milliseconds 200
  }
}
$selected = Get-SelectedProject
if ($selected -ne 'ripple_probe') {
  Write-Output "ERROR: Could not confirm that project 'ripple_probe' is selected (current: $selected). Select it manually in Aura Creator and retry."
  ReMinimize-IfNeeded (Get-WinHwnd (Get-AuraWindow)) $wasMinimized
  exit 5
}
if (-not $save) { $save = Wait-SaveEnabled 3000 }
if (-not $save -or -not $save.Current.IsEnabled) {
  Write-Output "ERROR: 'Save and Apply' is not available. Select the 'ripple_probe' project in Aura Creator (not 'love') and retry."
  ReMinimize-IfNeeded (Get-WinHwnd (Get-AuraWindow)) $wasMinimized
  exit 5
}

Remove-Item -LiteralPath $Log -ErrorAction SilentlyContinue
$argList = @("`"$Candidate`"", "`"$Target`"", "`"$Log`"", "$TimeoutSeconds")
$inj = Start-Process -FilePath $injector -ArgumentList $argList -PassThru -WindowStyle Hidden
# Handshake: wait until the injector recorded the baseline and is polling the UserScripts file.
$ready = $false
$deadline = (Get-Date).AddSeconds(15)
while ((Get-Date) -lt $deadline) {
  if (Test-Path -LiteralPath $Log) {
    try {
      $j0 = Get-Content -LiteralPath $Log -Raw -Encoding UTF8 | ConvertFrom-Json
      if ($j0.phase -eq 'waiting') { $ready = $true; break }
      if ($j0.done) { break }
    } catch { }
  }
  if ($inj.HasExited) { break }
  Start-Sleep -Milliseconds 50
}
if (-not $ready) {
  if (-not $inj.HasExited) { try { $inj.Kill() } catch { } }
  if (Test-Path -LiteralPath $Log) {
    Write-Output "--- inject log"
    Write-Output (Get-Content -LiteralPath $Log -Raw -Encoding UTF8)
  }
  Write-Output "ERROR: injector did not become ready."
  ReMinimize-IfNeeded (Get-WinHwnd (Get-AuraWindow)) $wasMinimized
  exit 4
}

$auraHwnd = Get-WinHwnd $win
& powershell -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File "$scriptDir\uia_invoke.ps1" -Hwnd "$($auraHwnd.ToInt64())" -Ids "SaveAndApplyButton"
$uiaExit = $LASTEXITCODE
for ($i = 0; $i -lt 650; $i++) {
  if (Test-Path -LiteralPath $Log) {
    try { $j = Get-Content -LiteralPath $Log -Raw -Encoding UTF8 | ConvertFrom-Json; if ($j.done) { break } } catch { }
  }
  if ($uiaExit -ne 0 -and $i -gt 15) { break }
  Start-Sleep -Milliseconds 100
}
if ($uiaExit -ne 0) {
  Start-Sleep -Milliseconds 800
  if (-not $inj.HasExited) { try { $inj.Kill() } catch { } }
}
if (-not $inj.HasExited) { $inj.WaitForExit(3000) | Out-Null }

$ok = $false
if (Test-Path -LiteralPath $Log) {
  try { $j = Get-Content -LiteralPath $Log -Raw -Encoding UTF8 | ConvertFrom-Json; $ok = [bool]$j.ok } catch { }
  Write-Output "--- inject log"
  Write-Output (Get-Content -LiteralPath $Log -Raw -Encoding UTF8)
} else {
  Write-Output "inject log not written: injection did not happen"
}

# Always minimize Aura Creator after applying (not Aura FX Lab, which stays open for further tweaks).
Start-Sleep -Milliseconds 400
$auraAfter = Get-WinHwnd (Get-AuraWindow)
if ($auraAfter -ne [IntPtr]::Zero) {
  [AuraWin]::Minimize($auraAfter)
  Write-Output "Minimized Aura Creator."
}
if ($uiaExit -ne 0) { exit $uiaExit }
if (-not $ok) { Write-Output "ERROR: script injection failed."; exit 6 }
exit 0
