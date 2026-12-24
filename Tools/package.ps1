# Zips the finished builds: CosplayRescue-Windows-x64.zip and CosplayRescue-WebGL.zip, then prints measured sizes.
$root = Split-Path $PSScriptRoot -Parent
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
function Compress-Build([string]$Dir, [string]$Zip, [string]$MustHave) {
    $source = Join-Path $root "Builds/$Dir"
    if (-not (Test-Path (Join-Path $source $MustHave))) { throw "Builds/$Dir/$MustHave is missing. Build first." }
    $target = Join-Path $root "Builds/$Zip"
    if (Test-Path $target) { Remove-Item $target }
    # Forward slashes in entry names keep the archive valid on every host.
    $archive = [IO.Compression.ZipFile]::Open($target, 'Create')
    $files = Get-ChildItem $source -Recurse -File
    foreach ($f in $files) {
        $name = $f.FullName.Substring((Resolve-Path $source).Path.Length + 1).Replace('\', '/')
        $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $f.FullName, $name, 'Optimal')
    }
    $archive.Dispose()
    '{0}: {1} files, folder {2:N1} MB, zip {3:N1} MB, SHA256 {4}' -f $Zip, $files.Count, (($files | Measure-Object Length -Sum).Sum / 1MB), ((Get-Item $target).Length / 1MB), (Get-FileHash $target).Hash
}
Compress-Build 'Windows' 'CosplayRescue-Windows-x64.zip' 'CosplayRescue_Data/globalgamemanagers'
Compress-Build 'WebGL' 'CosplayRescue-WebGL.zip' 'index.html'
