# Runs Unity tests in batch mode and prints a summary.
# Usage: run-tests.ps1 -Platform EditMode|PlayMode [-Filter Mercurialz.Tests.FlowTests]
param([ValidateSet('EditMode','PlayMode')][string]$Platform = 'EditMode', [string]$Filter, [string]$Name = $Platform)
$root = Split-Path $PSScriptRoot -Parent
New-Item -ItemType Directory -Force "$root\TestResults" | Out-Null
$xml = "$root\TestResults\$Name.xml"
if (Test-Path $xml) { Remove-Item $xml }
$extra = @('-runTests', '-testPlatform', $Platform, '-testResults', "`"$xml`"")
if ($Filter) { $extra += @('-testFilter', "`"$Filter`"") }
& "$PSScriptRoot\unity.ps1" -Log "Logs\test-$Name.log" -Extra $extra -NoQuit
$code = $LASTEXITCODE
if (-not (Test-Path $xml)) { "No test results were written. See Logs\test-$Name.log"; exit 1 }
$r = ([xml](Get-Content $xml -Encoding UTF8))
$t = $r.'test-run'
"$Name`: $($t.passed) passed, $($t.failed) failed, $($t.skipped) skipped, $([int][double]$t.duration)s"
$r.SelectNodes('//test-case[@result="Failed"]') | ForEach-Object { "FAILED $($_.fullname)`n$($_.failure.message.InnerText)" }
exit $code
