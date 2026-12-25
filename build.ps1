param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path -LiteralPath $compiler)) { throw 'Install .NET Framework 4.8 on 64-bit Windows.' }
    New-Item -Path dist -ItemType Directory -Force | Out-Null
    $options = @('/nologo', '/optimize+', '/platform:x64', '/codepage:65001', '/win32icon:assets\ETB.ico')
    & $compiler @options /target:winexe /out:dist\ETBMapSelect-v1.0.0.exe Host.cs Ui.cs Scenery.cs
    if ($LASTEXITCODE) { throw 'Build failed.' }
    if ($Test) {
        & $compiler @options /target:exe /out:dist\Checks.exe /main:Checks Host.cs Ui.cs Scenery.cs tests\Checks.cs
        if ($LASTEXITCODE) { throw 'Could not build tests.' }
        foreach ($culture in 'zh-CN', 'en-US', 'zh-TW', 'de-DE') {
            & .\dist\Checks.exe $culture
            if ($LASTEXITCODE) { throw "Test failed for $culture" }
        }
    }
    Get-FileHash -Algorithm SHA256 -LiteralPath 'dist\ETBMapSelect-v1.0.0.exe'
} finally {
    Pop-Location
}
