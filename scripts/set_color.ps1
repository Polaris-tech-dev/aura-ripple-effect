param(
  [Parameter(Position=0)][string]$Color,
  [switch]$NoApply,
  [string]$Path = ""
)
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if (-not $Path) { $Path = Join-Path $root "ripple_effect.xml" }
if (-not (Test-Path -LiteralPath $Path)) {
  $template = Join-Path $root "profiles\G815LW\effect_base.xml"
  if (Test-Path -LiteralPath $template) { Copy-Item -LiteralPath $template -Destination $Path -Force }
}

$presets = @{
  "white"="#FFFFFF"; "red"="#FF0000"; "orange"="#FF8000"; "yellow"="#FFFF00";
  "green"="#00FF00"; "cyan"="#00FFFF"; "blue"="#0000FF"; "purple"="#8000FF";
  "pink"="#FF3399"; "ice"="#66CCFF"; "warm"="#FFB060"
}
if (-not $Color) {
  Write-Host "可选纯色: white red orange yellow green cyan blue purple pink ice warm"
  $Color = Read-Host "输入颜色（#RRGGBB 或 预设名）"
}
$Color = $Color.Trim()
if ($presets.ContainsKey($Color.ToLower())) { $Color = $presets[$Color.ToLower()] }
$hex = $Color.TrimStart("#")
if ($hex -match '^[0-9A-Fa-f]{3}$') { $hex = (($hex.ToCharArray() | ForEach-Object { "$_"*2 }) -join "") }
if ($hex -notmatch '^[0-9A-Fa-f]{6}$') { Write-Host "颜色格式无效: $Color （示例 #FF6600 或 red）"; exit 1 }

$r = [Convert]::ToInt32($hex.Substring(0,2),16) / 255.0
$g = [Convert]::ToInt32($hex.Substring(2,2),16) / 255.0
$b = [Convert]::ToInt32($hex.Substring(4,2),16) / 255.0
$max = [Math]::Max($r, [Math]::Max($g, $b))
$min = [Math]::Min($r, [Math]::Min($g, $b))
$l = ($max + $min) / 2.0
if ($max -eq $min) {
  $h = 0.0; $s = 0.0
} else {
  $d = $max - $min
  if ($l -gt 0.5) { $s = $d / (2.0 - $max - $min) } else { $s = $d / ($max + $min) }
  if ($max -eq $r) { $h = ($g - $b) / $d + $(if ($g -lt $b) { 6 } else { 0 }) }
  elseif ($max -eq $g) { $h = ($b - $r) / $d + 2 }
  else { $h = ($r - $g) / $d + 4 }
  $h = $h / 6.0
}
$inv = [Globalization.CultureInfo]::InvariantCulture
$hs = $h.ToString("0.############", $inv)
$ss = $s.ToString("0.############", $inv)
$ls = $l.ToString("0.############", $inv)

$txt = [IO.File]::ReadAllText($Path)
$newBlock = "<initColor><hue>$hs</hue><saturation>$ss</saturation><lightness>$ls</lightness><alpha>1</alpha></initColor>"
$rx = New-Object System.Text.RegularExpressions.Regex("(?s)<initColor>.*?</initColor>")
if ($rx.Matches($txt).Count -ne 1) { Write-Host "错误: $Path 中未找到唯一的 initColor"; exit 1 }
$txt = $rx.Replace($txt, $newBlock, 1)
[IO.File]::WriteAllText($Path, $txt, (New-Object System.Text.UTF8Encoding($true)))

Write-Host ("颜色已写入脚本: #{0}  ->  hue={1} sat={2} light={3}" -f $hex.ToUpper(), $hs, $ss, $ls)
if ($NoApply) { Write-Host "(-NoApply: 仅修改文件，未重新注入)"; exit 0 }

& (Join-Path $PSScriptRoot "apply_ripple.ps1")
exit $LASTEXITCODE

