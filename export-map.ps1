$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $ffmpeg = (Get-Command ffmpeg.exe -ErrorAction Stop).Source
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    New-Item -Path dist -ItemType Directory -Force | Out-Null
    & $compiler /nologo /optimize+ /platform:x64 /codepage:65001 /target:exe /main:ExportMap /out:dist\ExportMap.exe /r:System.Web.Extensions.dll Host.cs Ui.cs Scenery.cs tools\ExportMap.cs
    if ($LASTEXITCODE) { throw 'Could not build map exporter.' }
    & .\dist\ExportMap.exe
    if ($LASTEXITCODE) { throw 'Map export failed.' }
    foreach ($image in 'level-art', 'chapters') {
        & $ffmpeg -loglevel error -y -i "dist/$image.png" -c:v libwebp -quality 90 -compression_level 6 "site/$image.webp"
        if ($LASTEXITCODE) { throw "Could not compress $image." }
    }
} finally {
    Pop-Location
}
