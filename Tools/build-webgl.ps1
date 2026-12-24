# Builds the WebGL release into Builds/WebGL. Set MERCURIALZ_BROTLI=1 first for the smaller variant that needs server headers.
& "$PSScriptRoot/unity.ps1" -Method Mercurialz.EditorTools.MercurialzMenu.BuildWebGL -Log 'Logs/build-webgl.log' -Extra '-buildTarget','WebGL'
exit $LASTEXITCODE
