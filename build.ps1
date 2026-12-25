[CmdletBinding(DefaultParameterSetName='Local')]
param(
    [switch]$Test,
    [Parameter(Mandatory, ParameterSetName='Sign')]
    [ValidatePattern('^[0-9a-fA-F]{40}$')]
    [string]$SigningThumbprint,
    [Parameter(Mandatory, ParameterSetName='Sign')]
    [ValidatePattern('^https://')]
    [string]$TimestampUrl
)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path -LiteralPath $compiler)) { throw 'Install .NET Framework 4.8 on 64-bit Windows.' }
    $exe = 'dist\ETBMapSelect-v1.0.1.exe'
    if ($PSCmdlet.ParameterSetName -eq 'Sign') {
        $cert = Get-ChildItem Cert:\CurrentUser\My -CodeSigningCert | Where-Object Thumbprint -eq $SigningThumbprint
        if (-not $cert -or -not $cert.HasPrivateKey -or $cert.Subject -eq $cert.Issuer -or -not $cert.Verify()) {
            throw 'A valid, trusted publisher certificate with a signing key is required.'
        }
        $signTool = (Get-Command signtool.exe -CommandType Application -ErrorAction Stop).Source
    }
    New-Item -Path dist -ItemType Directory -Force | Out-Null
    $options = @('/nologo', '/optimize+', '/platform:x64', '/codepage:65001', '/win32icon:assets\ETB.ico')
    & $compiler @options /target:winexe "/out:$exe" Host.cs Ui.cs Scenery.cs
    if ($LASTEXITCODE) { throw 'Build failed.' }
    if ($Test) {
        & $compiler @options /target:exe /out:dist\Checks.exe /main:Checks Host.cs Ui.cs Scenery.cs tests\Checks.cs
        if ($LASTEXITCODE) { throw 'Could not build tests.' }
        foreach ($culture in 'zh-CN', 'en-US', 'zh-TW', 'de-DE') {
            & .\dist\Checks.exe $culture
            if ($LASTEXITCODE) { throw "Test failed for $culture" }
        }
    }
    if ($PSCmdlet.ParameterSetName -eq 'Sign') {
        & $signTool sign /fd SHA256 /sha1 $SigningThumbprint /tr $TimestampUrl /td SHA256 $exe
        if ($LASTEXITCODE) { throw 'Signing or timestamping failed.' }
        & $signTool verify /pa /tw $exe
        if ($LASTEXITCODE) { throw 'Authenticode verification failed.' }
        $signature = Get-AuthenticodeSignature -LiteralPath $exe
        if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Thumbprint -ne $SigningThumbprint -or
            -not $signature.TimeStamperCertificate) { throw 'Unexpected publisher or missing timestamp.' }
    } else {
        Write-Warning 'Unsigned build. Windows SmartScreen may warn on download or launch.'
    }
    $digest = Get-FileHash -Algorithm SHA256 -LiteralPath $exe
    ($digest.Hash.ToLowerInvariant() + '  ' + (Split-Path $exe -Leaf)) |
        Set-Content -LiteralPath 'dist\SHA256SUMS.txt' -Encoding ascii
    $digest
} finally {
    Pop-Location
}
