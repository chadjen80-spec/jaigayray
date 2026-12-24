# Builds the Windows release into Builds/Windows.
& "$PSScriptRoot/unity.ps1" -Method Mercurialz.EditorTools.MercurialzMenu.BuildWindows -Log 'Logs/build-windows.log' -Extra '-buildTarget','Win64'
exit $LASTEXITCODE
