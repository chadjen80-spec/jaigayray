# Tests, builds and packages both platforms. Unity allows one editor per project, so the steps run one after another.
foreach ($step in @(@('run-tests.ps1', 'EditMode'), @('run-tests.ps1', 'PlayMode'), @('build-windows.ps1'), @('build-webgl.ps1'), @('package.ps1'))) {
    if ($step.Count -gt 1) { & "$PSScriptRoot/$($step[0])" -Platform $step[1] } else { & "$PSScriptRoot/$($step[0])"; if ($step[0] -eq 'package.ps1') { exit 0 } }
    if ($LASTEXITCODE) { "Stopped at $($step -join ' ')"; exit $LASTEXITCODE }
}
