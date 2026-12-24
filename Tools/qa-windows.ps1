# Plays the built Windows game automatically, several scenarios at once, and prints the [QA] log lines.
# Usage: qa-windows.ps1 -Scenarios new,clip_spree,low_angle -Seed 1 -TimeoutSec 200
param([string[]]$Scenarios = @('new','clip_spree','low_angle','shadow_fan'), [int]$Seed = 1, [int]$TimeoutSec = 200, [int]$Width = 1280, [int]$Height = 720, [string]$Lang = 'th', [string]$Name = '', [switch]$Keep, [string[]]$Extra = @())
$root = Split-Path $PSScriptRoot -Parent
$exe = "$root\Builds\Windows\CosplayRescue.exe"
$out = "$root\TestResults\qa"
New-Item -ItemType Directory -Force $out | Out-Null
$runs = foreach ($s in ($Scenarios -split ',')) {
    $log = "$out\$s-$Seed$Name.log"; $shots = "$out\$s-$Seed$Name"
    if (Test-Path $shots) { Remove-Item "$shots\*.png" }
    $a = @('-autopilot','-screen-fullscreen','0','-screen-width',$Width,'-screen-height',$Height,'-logFile',"`"$log`"",'-shots',"`"$shots`"",'-qaseed',$Seed,'-lang',$Lang) + $Extra
    if ($s -eq 'tour') { $a += '-tour' } elseif ($s -ne 'new') { $a += @('-incident',$s) }
    $a += @('-qasave',"$s$Name")
    $old = "$env:USERPROFILE\AppData\LocalLow\Mercurialz Media & Game\Cosplay Rescue\qa_$s$Name.json"
    if (-not $Keep) { Remove-Item $old, "$old.bak" -ErrorAction SilentlyContinue }
    [pscustomobject]@{ Name = $s; Log = $log; P = Start-Process $exe -ArgumentList $a -PassThru }
}
$deadline = (Get-Date).AddSeconds($TimeoutSec)
$bad = 0
foreach ($r in $runs) {
    $left = [Math]::Max(1, ($deadline - (Get-Date)).TotalMilliseconds)
    $null = $r.P.Handle
    $ok = $r.P.WaitForExit([int]$left)
    if (-not $ok) { Stop-Process -Id $r.P.Id -Force }
    "== $($r.Name): " + $(if ($ok) { "exit $($r.P.ExitCode)" } else { 'TIMEOUT' })
    if (-not $ok -or $r.P.ExitCode -ne 0) { $bad++ }
    Select-String -Path $r.Log -Pattern '^\[QA\]|Exception|Error' | Select-Object -ExpandProperty Line -First 40
}
exit $bad
