param(
  [string]$Ids = "SaveAndApplyButton",
  [long]$Hwnd = 0
)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type @"
using System; using System.Runtime.InteropServices;
public class MouseX { [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y); [DllImport("user32.dll")] public static extern void mouse_event(uint f,uint dx,uint dy,uint d,UIntPtr e); }
"@
$root = [System.Windows.Automation.AutomationElement]::RootElement
$win = $null
if ($Hwnd -ne 0) {
  try { $win = [System.Windows.Automation.AutomationElement]::FromHandle([IntPtr]$Hwnd) } catch { $win = $null }
}
if (-not $win) {
  $cond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, 'Aura Creator')
  $win = $root.FindFirst([System.Windows.Automation.TreeScope]::Children, $cond)
}
if (-not $win) {
  try {
    $all = $root.FindAll([System.Windows.Automation.TreeScope]::Children, [System.Windows.Automation.Condition]::TrueCondition)
    $comboCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'FileListComboBox')
    for ($i = 0; $i -lt $all.Count; $i++) {
      $c = $all.Item($i)
      if ($c.Current.Name -match 'Aura' -and $c.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $comboCond)) { $win = $c; break }
    }
  } catch { }
}
if (-not $win) { Write-Output "ERROR: Aura Creator window not found"; exit 2 }
function Get-ById($id) {
  $c = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
  return $win.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $c)
}
foreach ($id in $Ids.Split(",")) {
  $el = $null
  for ($i = 0; $i -lt 20; $i++) { $el = Get-ById $id; if ($el) { break }; Start-Sleep -Milliseconds 100 }
  if (-not $el) { Write-Output "not found $id"; exit 3 }
  $done = $false
  if ($el.Current.IsEnabled) {
    try { $p = $el.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern); $p.Invoke(); Write-Output "invoked $id"; $done = $true }
    catch { Write-Output "invoke failed $id : $($_.Exception.Message)" }
  }
  if (-not $done) {
    try { $lp = $el.GetCurrentPattern([System.Windows.Automation.LegacyIAccessiblePattern]::Pattern); $lp.DoDefaultAction(); Write-Output "legacy-invoked $id"; $done = $true }
    catch { Write-Output "legacy failed $id : $($_.Exception.Message)" }
  }
  if (-not $done) {
    try {
      $pt = $el.GetClickablePoint()
      [MouseX]::SetCursorPos([int]$pt.X, [int]$pt.Y) | Out-Null
      Start-Sleep -Milliseconds 80
      [MouseX]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero)
      [MouseX]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero)
      Write-Output "mouse-clicked $id at $($pt.X),$($pt.Y)"; $done = $true
    } catch { Write-Output "mouse failed $id : $($_.Exception.Message)" }
  }
  if (-not $done) { Write-Output "FAILED $id"; exit 4 }
  Start-Sleep -Milliseconds 600
}
