# Runs the Unity editor in batch mode, waits, and prints compile errors plus our own log lines.
param([string]$Method, [string]$Log = "Logs\batch.log", [string[]]$Extra = @(), [switch]$NoQuit)
$root = Split-Path $PSScriptRoot -Parent
$version = ((Get-Content "$root\ProjectSettings\ProjectVersion.txt")[0] -split ' ')[1]
$unity = if ($env:UNITY_PATH) { $env:UNITY_PATH } else { "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe" }
if (-not (Test-Path $unity)) { Write-Error "Unity $version not found at $unity. Set UNITY_PATH."; exit 2 }
New-Item -ItemType Directory -Force "$root\Logs" | Out-Null
$logPath = Join-Path $root $Log
$a = @('-batchmode', '-projectPath', "`"$root`"", '-logFile', "`"$logPath`"")
if (-not $NoQuit) { $a += '-quit' }
if ($Method) { $a += @('-executeMethod', $Method) }
$a += $Extra
$sw = [Diagnostics.Stopwatch]::StartNew()
$p = Start-Process -FilePath $unity -ArgumentList $a -PassThru -Wait
Select-String -Path $logPath -Pattern 'error CS\d+|\[Mercurialz\]|Shader error|Exception:|Scripts have compiler errors|Build Finished|No valid Unity' |
    Select-Object -ExpandProperty Line -Unique | Select-Object -First 80
"exit $($p.ExitCode) in $([int]$sw.Elapsed.TotalSeconds)s"
exit $p.ExitCode
